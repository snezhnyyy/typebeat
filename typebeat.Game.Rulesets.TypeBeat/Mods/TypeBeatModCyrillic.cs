// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using System.Text;
using osu.Framework.Localisation;
using typebeat.Game.Beatmaps;
using typebeat.Game.Rulesets.TypeBeat.Beatmaps;
using typebeat.Game.Rulesets.TypeBeat.Objects;

namespace typebeat.Game.Rulesets.TypeBeat.Mods
{
    public class TypeBeatModCyrillic : TypeBeatModPolyglot
    {
        public override string Name => "Cyrillic";

        public override string Acronym => "RU";

        public override LocalisableString Description => "Type English lyrics in Russian letters (by sound)";

        public override bool Ranked => false;

        public override bool LocalOnly => true;

        public override bool IsLocalOnlyFor(BeatmapInfo? beatmap) => LocalOnly;

        public override Type[] IncompatibleMods => new[] { typeof(TypeBeatModPolyglot), typeof(TypeBeatModShorthand), typeof(TypeBeatModSpaceless) };

        public override LocalisableString UnavailableReason => "This map has no lyrics";

        public override bool IsAvailableFor(IWorkingBeatmap? beatmap)
        {
            if (beatmap == null)
                return true;

            try
            {
                return beatmap.Beatmap.HitObjects.OfType<TypeBeatHitObject>().Any(h => !string.IsNullOrWhiteSpace(h.Line.RawText)
                    || !string.IsNullOrWhiteSpace(h.Line.Original) || h.Line.UnromanisedWords.Count > 0);
            }
            catch (Exception)
            {
                return false;
            }
        }

        protected override string GetLanguage(IBeatmap beatmap) => "russian";

        public override void ApplyToBeatmap(IBeatmap beatmap)
        {
            bool japanese = beatmap.BeatmapInfo.Metadata.Language == BeatmapLanguage.Japanese;
            foreach (var hitObject in beatmap.HitObjects.OfType<TypeBeatHitObject>())
                hitObject.Line = transcribeLine(hitObject.Line, japanese);

            base.ApplyToBeatmap(beatmap);
        }

        private static LyricLine transcribeLine(LyricLine line, bool japanese)
        {
            var units = line.Units.Count == 0 && line.RawText.Length > 0
                ? LrcParser.InterpolateUnits(line.RawText, line.StartTime, line.SingEndTime)
                : line.Units;
            bool keepLineOriginal = hasCyrillic(line.Original);
            // Polyglot uses the line-level original when no timed word supplies its own.
            bool useLineOriginal = keepLineOriginal && line.UnromanisedWords.Count == 0 && units.All(u => u.Original == null);
            var lineWords = LyricOriginals.CollapseWhitespace(line.Original).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            bool alignedLine = line.UnromanisedWords.Count == 0 && lineWords.Length == units.Count;
            var transcribed = useLineOriginal ? units : units.Select((u, i) =>
            {
                if (hasCyrillic(u.Original))
                    return u;
                string? original = u.Original ?? (alignedLine ? lineWords[i] : null);
                bool useJapanese = japanese || hasJapanese(original);
                string replacement = u.Text.Length > 0 || original == null
                    ? CyrillicTranscriber.Transcribe(u.Text, useJapanese)
                    : transcribeOriginal(original, useJapanese);
                return LrcParser.WithOriginal(u, replacement);
            }).ToArray();
            var pending = line.UnromanisedWords.Select(w => w with { Original = transcribeOriginal(w.Original, japanese || hasJapanese(w.Original)) }).ToArray();
            string? caption = line.Original;
            if (!keepLineOriginal)
            {
                var words = pending.Select(w => (w.Position, w.Original))
                                   .Concat(transcribed.Select((u, i) => (Position: i, Original: u.Original ?? u.Text)))
                                   .OrderBy(w => w.Position);
                caption = string.Join(' ', words.Select(w => w.Original));
                if (caption.Length == 0)
                    caption = null;
            }

            // The converter shares lyric payloads with the source map. Replace the payload only on
            // this playable copy so an ensuing play with different mods sees the source lyrics.
            return new LyricLine
            {
                RawText = line.RawText,
                Original = caption,
                Units = transcribed,
                StartTime = line.StartTime,
                EndTime = line.EndTime,
                SingEndTime = line.SingEndTime,
                SealGraceMs = line.SealGraceMs,
                Estimated = line.Estimated,
                UnromanisedWords = pending,
                BackingVocals = line.BackingVocals,
            };
        }

        private static string transcribeOriginal(string original, bool japanese)
        {
            if (hasCyrillic(original))
                return original;

            var romanised = LyricOriginals.RomaniseWord(original, japanese ? "japanese" : null);
            return romanised.Text.Length == 0 ? original : CyrillicTranscriber.Transcribe(romanised.Text, japanese);
        }

        private static bool hasCyrillic(string? text) => text?.Any(c => char.IsLetter(c) && c is >= '\u0400' and <= '\u052f' or >= '\ua640' and <= '\ua69f') == true;

        private static bool hasJapanese(string? text) => text?.EnumerateRunes().Any(r => r.IsBmp
            ? Kawazu.Utilities.IsKana((char)r.Value) || Kawazu.Utilities.IsKanji((char)r.Value) || r.Value is >= 0xff66 and <= 0xff9f
            : r.Value is >= 0x20000 and <= 0x2fa1f or >= 0x30000 and <= 0x323af) == true;
    }
}
