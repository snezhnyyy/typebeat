// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using NUnit.Framework;
using typebeat.Game.Beatmaps;
using typebeat.Game.Online.API;
using typebeat.Game.Replays;
using typebeat.Game.Replays.Legacy;
using typebeat.Game.Rulesets.Mods;
using typebeat.Game.Rulesets.Scoring;
using typebeat.Game.Rulesets.TypeBeat.Beatmaps;
using typebeat.Game.Rulesets.TypeBeat.Gameplay;
using typebeat.Game.Rulesets.TypeBeat.Mods;
using typebeat.Game.Rulesets.TypeBeat.Objects;
using typebeat.Game.Rulesets.TypeBeat.Replays;
using typebeat.Game.Rulesets.TypeBeat.Scoring;
using typebeat.Game.Scoring;
using typebeat.Game.Screens.Play;
using typebeat.Game.Tests.Beatmaps;
using typebeat.Game.Utils;

namespace typebeat.Game.Rulesets.TypeBeat.Tests.NonVisual
{
    [TestFixture]
    public class CyrillicTest
    {
        [TestCase("hello love night", "хеллоу лав найт")]
        [TestCase("live, read", "лайв, ред")]
        [TestCase("made", "мейд")]
        [TestCase("Yes, yay", "Ес, ей")]
        [TestCase("music, youth", "мьюзик, юс")]
        [TestCase("shmoogle ckighph", "шмугл кайф")]
        [TestCase("Hello LOVE, Night!", "Хеллоу Лав, Найт!")]
        [TestCase("Anime, manga, senpai, kawaii, nya, nyan", "Аниме, манга, семпай, каваи, ня, нян")]
        [TestCase("Don't, I’m, it's!", "Доунт, Айм, итс!")]
        [TestCase("'hello'-night 123", "'хеллоу'-найт 123")]
        [TestCase("  ", "  ")]
        [TestCase("?!' 123…", "?!' 123…")]
        [TestCase("", "")]
        public void TranscribesWordsAndKeepsSeparators(string input, string expected)
            => Assert.That(CyrillicTranscriber.Transcribe(input), Is.EqualTo(expected));

        [TestCase("arigatou shimashita gakkou kyou", "аригато симасита гакко ке")]
        [TestCase("kakkoii kitte zasshi kippu matcha", "каккои китте дзасси киппу маття")]
        [TestCase("okaasan ookii suugaku oneesan", "окасан оки сугаку онесан")]
        [TestCase("konbanwa kanpai kanmuri shin'ya", "конбанва канпаи канмури синя")]
        [TestCase("baby love", "бейби лав")]
        [TestCase("made", "маде")]
        [TestCase("desu sama san chan kun", "десу сама сан тян кун")]
        [TestCase("Yo ye kye", "Е е кье")]
        public void TranscribesRomajiAndFallsBackToKnownEnglishWords(string input, string expected)
            => Assert.That(CyrillicTranscriber.Transcribe(input, japanese: true), Is.EqualTo(expected));

        [TestCase(false)]
        [TestCase(true)]
        public void GeneratedLettersOmitEAndYo(bool japanese)
        {
            string result = CyrillicTranscriber.Transcribe("Hello Senpai Desu Yo kyou read baby Qebq", japanese);
            Assert.That(result.IndexOfAny(new[] { 'э', 'Э', 'ё', 'Ё' }), Is.EqualTo(-1));
        }

        [Test]
        public void JapaneseMapPlaysCyrillicWithRussianInputAndScoring()
        {
            var source = beatmap(word("nya", 1000, "にゃ"), word("anime", 2000), word("arigatou", 3000, "ありがとう"),
                word("shimashita", 4000), word("gakkou", 5000, "学校"), word("kyou", 6000), word("love", 7000));
            source.BeatmapInfo.Metadata.Language = BeatmapLanguage.Japanese;
            Mod[] mods = { new TypeBeatModCyrillic() };
            var playable = new TestWorkingBeatmap(source).GetPlayableBeatmap(source.BeatmapInfo.Ruleset, mods, CancellationToken.None);
            var objects = playable.HitObjects.OfType<TypeBeatHitObject>().ToArray();
            var engine = TypeBeatReplayScorer.CreateEngine(playable, objects, mods, RateWindowRule.ScaledByRate);
            const string expected = "ня аниме аригато симасита гакко ке лав";

            Assert.Multiple(() =>
            {
                Assert.That(objects.Single().Line.Original, Is.EqualTo(expected));
                Assert.That(TypeBeatModPolyglot.LanguageFor(playable), Is.EqualTo("russian"));
                Assert.That(engine.UsesJapaneseRomaji, Is.False);
                Assert.That(engine.Lines.Single().DisplayText, Is.EqualTo(expected));
                Assert.That(engine.Lines.Single().Cells.All(c => c.Expected is ' ' or (>= 'а' and <= 'я' and not 'э')), Is.True);
                Assert.That(TypeBeatScoreProcessor.JapaneseComboFor(playable), Is.Null);
                Assert.That(PerformancePointsDisplay.CanCalculate(playable, mods), Is.True);
            });
        }

        [Test]
        public void EnglishMapUsesJapaneseOriginalAsAWordHintAndReplacesOtherScripts()
        {
            var map = beatmap(word("anime", 1000), word("shimashita", 2000, "しました"), word("hello", 3000, "안녕"), word("cafe", 4000, "café"));
            new TypeBeatModCyrillic().ApplyToBeatmap(map);
            Assert.That(map.HitObjects.Single().Line.Units.Select(u => u.Original), Is.EqualTo(new[] { "аниме", "симасита", "хеллоу", "кафей" }));
        }

        [Test]
        public void ReplacesNonCyrillicLineOriginalAndRetainsPendingWordSlots()
        {
            var map = beatmap(word("anime", 1000));
            map.BeatmapInfo.Metadata.Language = BeatmapLanguage.Japanese;
            var hitObject = map.HitObjects.Single();
            var kana = new UnromanisedWord(0, "きょう", 500, 950);
            var unreadable = new UnromanisedWord(1, "𠮷", 2300, 3000);
            hitObject.Line = new LyricLine
            {
                RawText = "anime",
                Original = "きょう アニメ 𠮷",
                StartTime = 0,
                EndTime = 6000,
                SingEndTime = 3000,
                Units = hitObject.Line.Units,
                UnromanisedWords = new[] { kana, unreadable },
            };

            new TypeBeatModCyrillic().ApplyToBeatmap(map);
            Assert.That(hitObject.Line.Original, Is.EqualTo("ке аниме 𠮷"));
            Assert.That(hitObject.Line.UnromanisedWords, Is.EqualTo(new[] { kana with { Original = "ке" }, unreadable }));
        }

        [Test]
        public void AppliesOnlyToThePlayableCopyAndPreservesWordOriginals()
        {
            var source = beatmap(word("hello", 1000), word("love", 2100, "Ёж"));
            var working = new TestWorkingBeatmap(source);
            var ruleset = new TypeBeatRuleset();
            var mod = new TypeBeatModCyrillic();
            var original = source.HitObjects.Single().Line;
            var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo, new[] { mod }, CancellationToken.None);
            var converted = (TypeBeatHitObject)playable.HitObjects.Single();

            Assert.Multiple(() =>
            {
                Assert.That(mod.IsAvailableFor(new TestWorkingBeatmap(beatmap(word("hello", 1000)))), Is.True);
                Assert.That(mod.IsAvailableFor(new TestWorkingBeatmap(new TypeBeatBeatmap())), Is.False);
                Assert.That(converted.Polyglot, Is.True);
                Assert.That(converted.PolyglotLanguage, Is.EqualTo("russian"));
                Assert.That(TypeBeatModPolyglot.LanguageFor(playable), Is.EqualTo("russian"));
                Assert.That(converted.Line.RawText, Is.EqualTo("hello love"));
                Assert.That(converted.Line.Original, Is.EqualTo("хеллоу Ёж"));
                Assert.That(converted.Line.Units.Select(u => u.Original), Is.EqualTo(new[] { "хеллоу", "Ёж" }));
                Assert.That(source.HitObjects.Single().Line, Is.SameAs(original));
                Assert.That(source.HitObjects.Single().Polyglot, Is.False);
                Assert.That(original.Original, Is.Null);
                Assert.That(original.Units[0].Original, Is.Null);
            });

            var noMod = (TypeBeatHitObject)working.GetPlayableBeatmap(ruleset.RulesetInfo, Array.Empty<Mod>(), CancellationToken.None).HitObjects.Single();
            Assert.That(noMod.NestedHitObjects.OfType<TypeBeatCharObject>().Select(o => o.Expected), Is.EqualTo("hello love".ToCharArray()));
        }

        [Test]
        public void KeepsAnAuthoredLineOnlyOriginalPlayable()
        {
            var map = beatmap(word("hello", 1000));
            var hitObject = map.HitObjects.Single();
            hitObject.Line = new LyricLine
            {
                RawText = "hello",
                Original = "Всё это эхо",
                StartTime = 0,
                EndTime = 6000,
                SingEndTime = 2000,
                Units = hitObject.Line.Units,
            };

            new TypeBeatModCyrillic().ApplyToBeatmap(map);
            Assert.That(hitObject.Line.Original, Is.EqualTo("Всё это эхо"));
            Assert.That(TypingLine.ForMods(hitObject.Line, false, true, hitObject.PolyglotLanguage).DisplayText, Is.EqualTo("всё это эхо"));
        }

        [Test]
        public void IsLocalOnlyAndUsesPolyglotCompatibilityRules()
        {
            var mod = new TypeBeatModCyrillic();
            Assert.Multiple(() =>
            {
                Assert.That(mod.Type, Is.EqualTo(ModType.Conversion));
                Assert.That(mod.Ranked, Is.False);
                Assert.That(mod.IsRankedFor(null), Is.False);
                Assert.That(mod.IsLocalOnlyFor(null), Is.True);
                Assert.That(SubmittingPlayer.IsLocalOnly(new[] { mod }), Is.True);
                Assert.That(new TypeBeatModPolyglot().IncompatibleMods, Does.Contain(typeof(TypeBeatModCyrillic)));
                Assert.That(ModUtils.CheckCompatibleSet(new Mod[] { mod, new TypeBeatModPolyglot() }), Is.False);
                Assert.That(ModUtils.CheckCompatibleSet(new Mod[] { mod, new TypeBeatModShorthand() }), Is.False);
                Assert.That(ModUtils.CheckCompatibleSet(new Mod[] { mod, new TypeBeatModSpaceless() }), Is.False);
                Assert.That(ModUtils.CheckCompatibleSet(new Mod[] { mod, new TypeBeatModLiterate() }), Is.True);
            });
        }

        [Test]
        public void TypesAndRescoresCyrillicAfterModAndReplaySerialization()
        {
            var working = new TestWorkingBeatmap(beatmap(word("hello", 1000, subdivide: true), word("night", 2100)));
            var ruleset = new TypeBeatRuleset();
            var wireMod = new APIMod(new TypeBeatModCyrillic());
            var storedMod = JsonConvert.DeserializeObject<APIMod>(JsonConvert.SerializeObject(wireMod))!;
            Mod[] mods = { storedMod.ToMod(ruleset) };
            Assert.That(storedMod.Acronym, Is.EqualTo("RU"));
            Assert.That(mods.Single(), Is.TypeOf<TypeBeatModCyrillic>());

            var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo, mods, CancellationToken.None);
            var objects = playable.HitObjects.OfType<TypeBeatHitObject>().ToArray();
            Assert.That(PerformancePointsDisplay.CanCalculate(playable, mods), Is.True);
            var engine = TypeBeatReplayScorer.CreateEngine(playable, objects, mods, RateWindowRule.ScaledByRate);
            var cells = engine.Lines.Single().Cells;
            const string typed = "хеллоу найт";
            Assert.That(cells.Select(c => c.Expected), Is.EqualTo(typed.ToCharArray()));
            Assert.That(cells[3].TargetTime, Is.EqualTo(1500), "The second syllable starts at the authored boundary.");
            Assert.That(objects.Single().NestedHitObjects.OfType<TypeBeatCharObject>().Select(o => o.Expected), Is.EqualTo(typed.ToCharArray()));

            var replay = new Replay();
            replay.Frames.Add(TypeBeatReplayFrame.CreateConfigFrame(0, true));
            int index = 0;
            foreach (char c in PolyglotText.InputCharacters(typed))
            {
                double time = Math.Round(cells[index++].TargetTime);
                engine.Update(time);
                engine.ProcessKey(c, time);

                var legacy = new TypeBeatReplayFrame(time, c).ToLegacy(playable);
                var frame = new TypeBeatReplayFrame();
                frame.FromLegacy(new LegacyReplayFrame(legacy.Time, legacy.MouseX ?? 0, legacy.MouseY ?? 0, legacy.ButtonState), playable);
                frame.Time = legacy.Time;
                replay.Frames.Add(frame);
            }

            Assert.That(cells.All(c => c.State == CellState.Correct), Is.True);
            var score = TypeBeatReplayScorer.Score(playable, mods, replay, TypoRule.Deferred, ComboRestoreRule.OnFix);
            Assert.That(score.Statistics[HitResult.Great], Is.EqualTo(typed.Length));
            Assert.That(score.Rank, Is.EqualTo(ScoreRank.X));
        }

        private static TimedUnit word(string text, double start, string? original = null, bool subdivide = false) => new TimedUnit
        {
            Text = text,
            Original = original,
            StartTime = start,
            EndTime = start + 1000,
            SyllableBoundaries = subdivide ? new[] { start + 500 } : Array.Empty<double>(),
            SyllableSplits = subdivide ? new[] { 3 } : Array.Empty<int>(),
        };

        private static TypeBeatBeatmap beatmap(params TimedUnit[] units)
        {
            var map = new TypeBeatBeatmap();
            map.BeatmapInfo.Ruleset = new TypeBeatRuleset().RulesetInfo;
            map.BeatmapInfo.Metadata.Language = BeatmapLanguage.English;
            map.HitObjects.Add(new TypeBeatHitObject
            {
                Line = new LyricLine
                {
                    RawText = string.Join(' ', units.Select(u => u.Text)),
                    StartTime = 0,
                    EndTime = Math.Max(6000, units[^1].EndTime + 1000),
                    SingEndTime = units[^1].EndTime,
                    Units = units,
                },
                Granularity = TimingGranularity.Word,
            });
            return map;
        }
    }
}
