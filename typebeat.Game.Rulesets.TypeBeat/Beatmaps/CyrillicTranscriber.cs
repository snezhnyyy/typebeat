// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace typebeat.Game.Rulesets.TypeBeat.Beatmaps
{
    /// <summary>Renders English and Japanese lyric text in Russian letters.</summary>
    public static partial class CyrillicTranscriber
    {
        private const string dictionary_resource = "typebeat.Game.Rulesets.TypeBeat.Resources.cyrillic.cmudict.dict";

        private static readonly Lazy<Dictionary<string, string>> pronunciations = new Lazy<Dictionary<string, string>>(readDictionary);
        private static readonly ConcurrentDictionary<string, string> words = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static readonly ConcurrentDictionary<string, string> japaneseWords = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        // Internal apostrophes belong to the pronunciation lookup. Quotes, hyphens and other
        // separators stay outside the match and pass through verbatim.
        [GeneratedRegex("[A-Za-z]+(?:['\u2019][A-Za-z]+)*")]
        private static partial Regex latinWord();

        public static string Transcribe(string text, bool japanese = false) => latinWord().Replace(text, match =>
        {
            string source = match.Value;
            string word = source.ToLowerInvariant().Replace('\u2019', '\'');
            string result = japanese ? japaneseWords.GetOrAdd(word, transcribeJapaneseWord) : words.GetOrAdd(word, transcribeEnglishWord);
            return char.IsUpper(source[0]) ? char.ToUpperInvariant(result[0]) + result[1..] : result;
        }).Replace('э', 'е').Replace('Э', 'Е').Replace('ё', 'е').Replace('Ё', 'Е');

        private static string? loanword(string word) => word switch
        {
            "anime" => "аниме", "manga" => "манга", "senpai" => "сэмпай",
            "kawaii" => "каваи", "nya" => "ня", "nyan" => "нян",
            _ => null,
        };

        private static string transcribeJapaneseWord(string word)
        {
            string? conventional = loanword(word) ?? word switch
            {
                "desu" => "дэсу", "sama" => "сама", "san" => "сан", "chan" => "тян", "kun" => "кун",
                _ => null,
            };
            if (conventional != null)
                return conventional;

            var result = new StringBuilder(word.Length);
            bool complete = true;
            for (int i = 0; i < word.Length;)
            {
                ReadOnlySpan<char> tail = word.AsSpan(i);
                char current = word[i];
                char next = i + 1 < word.Length ? word[i + 1] : '\0';
                // Hepburn writes っ as the first consonant of the next syllable (t before ch).
                bool doubled = (current == next && "kstpgzdbmfv".Contains(current)) || tail.StartsWith("tch", StringComparison.Ordinal);
                if (doubled && matchJapaneseSyllable(tail[1..], out _) is string repeated)
                {
                    result.Append(repeated[0]);
                    i++;
                    continue;
                }

                string? syllable = matchJapaneseSyllable(tail, out int length);
                if (syllable != null)
                {
                    // Long vowels are written once. Hepburn ou represents long o, including yo + u.
                    bool longVowel = length == 1 && i > 0 && "aiueo".Contains(current)
                                     && (current == word[i - 1] || current == 'u' && word[i - 1] == 'o');
                    if (!longVowel)
                        result.Append(syllable);
                    i += current == 'n' && length == 1 && next == '\'' ? 2 : length;
                    continue;
                }

                complete = false;
                result.Append(spell(current.ToString()));
                i++;
            }

            return !complete && pronunciations.Value.ContainsKey(word) ? transcribeEnglishWord(word) : result.ToString();
        }

        private static string? matchJapaneseSyllable(ReadOnlySpan<char> text, out int length)
        {
            for (length = Math.Min(3, text.Length); length > 0; length--)
            {
                if (japaneseSyllable(text[..length]) is string syllable)
                    return syllable;
            }

            return null;
        }

        private static string? japaneseSyllable(ReadOnlySpan<char> syllable) => syllable switch
        {
            "a" => "а", "i" => "и", "u" => "у", "e" => "э", "o" => "о", "n" => "н",
            "ka" => "ка", "ki" => "ки", "ku" => "ку", "ke" => "кэ", "ko" => "ко",
            "sa" => "са", "shi" => "си", "su" => "су", "se" => "сэ", "so" => "со",
            "ta" => "та", "chi" => "ти", "tsu" => "цу", "te" => "тэ", "to" => "то",
            "na" => "на", "ni" => "ни", "nu" => "ну", "ne" => "нэ", "no" => "но",
            "ha" => "ха", "hi" => "хи", "fu" => "фу", "he" => "хэ", "ho" => "хо",
            "ma" => "ма", "mi" => "ми", "mu" => "му", "me" => "мэ", "mo" => "мо",
            "ya" => "я", "yu" => "ю", "yo" => "ё", "ye" => "е",
            "ra" => "ра", "ri" => "ри", "ru" => "ру", "re" => "рэ", "ro" => "ро",
            "wa" => "ва", "wo" => "о", "wi" => "ви", "we" => "вэ",
            "ga" => "га", "gi" => "ги", "gu" => "гу", "ge" => "гэ", "go" => "го",
            "za" => "дза", "ji" => "дзи", "zu" => "дзу", "ze" => "дзэ", "zo" => "дзо",
            "da" => "да", "de" => "дэ", "do" => "до",
            "ba" => "ба", "bi" => "би", "bu" => "бу", "be" => "бэ", "bo" => "бо",
            "pa" => "па", "pi" => "пи", "pu" => "пу", "pe" => "пэ", "po" => "по",
            "kya" => "кя", "kyu" => "кю", "kyo" => "кё", "kye" => "кье",
            "sha" => "ся", "shu" => "сю", "sho" => "сё", "she" => "се",
            "cha" => "тя", "chu" => "тю", "cho" => "тё", "che" => "те",
            "nya" => "ня", "nyu" => "ню", "nyo" => "нё", "nye" => "нье",
            "hya" => "хя", "hyu" => "хю", "hyo" => "хё", "hye" => "хье",
            "mya" => "мя", "myu" => "мю", "myo" => "мё", "mye" => "мье",
            "rya" => "ря", "ryu" => "рю", "ryo" => "рё", "rye" => "рье",
            "gya" => "гя", "gyu" => "гю", "gyo" => "гё", "gye" => "гье",
            "ja" => "дзя", "ju" => "дзю", "jo" => "дзё", "je" => "дзе",
            "bya" => "бя", "byu" => "бю", "byo" => "бё", "bye" => "бье",
            "pya" => "пя", "pyu" => "пю", "pyo" => "пё", "pye" => "пье",
            "fa" => "фа", "fi" => "фи", "fe" => "фэ", "fo" => "фо", "fyu" => "фю",
            "va" => "ва", "vi" => "ви", "vu" => "ву", "ve" => "вэ", "vo" => "во", "vyu" => "вю",
            "ti" => "ти", "di" => "ди", "tu" => "ту", "du" => "ду", "tyu" => "тю", "dyu" => "дю",
            "tsa" => "ца", "tsi" => "ци", "tse" => "цэ", "tso" => "цо",
            "kwa" => "ква", "kwi" => "кви", "kwe" => "квэ", "kwo" => "кво", "gwa" => "гва",
            "si" => "си", "zi" => "дзи",
            _ => null,
        };

        private static Dictionary<string, string> readDictionary()
        {
            using Stream stream = typeof(CyrillicTranscriber).Assembly.GetManifestResourceStream(dictionary_resource)
                                  ?? throw new InvalidOperationException($"Missing resource {dictionary_resource}.");
            using var reader = new StreamReader(stream);
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            while (reader.ReadLine() is { } line)
            {
                int comment = line.IndexOf('#');
                ReadOnlySpan<char> entry = (comment >= 0 ? line.AsSpan(0, comment) : line.AsSpan()).Trim();
                int separator = entry.IndexOfAny(' ', '\t');
                if (separator < 0)
                    continue;

                ReadOnlySpan<char> word = entry[..separator];
                if (word.Contains('('))
                    continue;

                result.TryAdd(word.ToString(), entry[separator..].TrimStart().ToString());
            }

            return result;
        }

        private static string transcribeEnglishWord(string word)
        {
            if (loanword(word) is string conventional)
                return conventional;

            if (!pronunciations.Value.TryGetValue(word, out string? pronunciation))
                return spell(word);

            // The unstressed first vowel in CMUdict's primary reading is conventionally written э.
            if (word == "hello")
                return "хэллоу";

            string[] phones = pronunciation.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var result = new StringBuilder(phones.Length);
            for (int i = 0; i < phones.Length; i++)
            {
                string phone = unstressedPhone(phones[i]);
                string next = i + 1 < phones.Length ? unstressedPhone(phones[i + 1]) : string.Empty;

                if (phone == "Y" && yVowel(next) is string vowel)
                {
                    if (result.Length > 0 && "бвгдзклмнпрстфх".Contains(result[^1]))
                        result.Append('ь');
                    result.Append(vowel);
                    i++;
                    continue;
                }

                string? letters = phone switch
                {
                    "AA" or "AH" => "а", "AE" or "EH" => "э", "AO" => "о",
                    "IH" or "IY" => "и", "UH" or "UW" => "у", "ER" => "ер",
                    "AY" => "ай", "AW" => "ау", "EY" => "эй", "OW" => "оу", "OY" => "ой",
                    "B" => "б", "D" => "д", "F" => "ф", "G" => "г", "HH" => "х",
                    "K" => "к", "L" => "л", "M" => "м", "N" => "н", "NG" => "нг",
                    "P" => "п", "R" => "р", "S" or "TH" => "с", "T" => "т", "V" => "в",
                    "W" => next is "AH" or "AA" or "AY" ? "у" : "в", "Y" => "й", "Z" or "DH" => "з",
                    "CH" => "ч", "JH" => "дж", "SH" => "ш", "ZH" => "ж",
                    _ => null,
                };

                if (letters == null)
                    return spell(word);
                result.Append(letters);
            }

            return result.Length > 0 ? result.ToString() : spell(word);
        }

        private static string unstressedPhone(string phone) => char.IsAsciiDigit(phone[^1]) ? phone[..^1] : phone;

        private static string? yVowel(string phone) => phone switch
        {
            "UW" or "UH" => "ю",
            "AA" or "AE" or "AH" => "я",
            // Е already carries the y-glide here, including when it is followed by й.
            "EH" => "е",
            "EY" => "ей",
            _ => null,
        };

        private static string spell(string word)
        {
            const string letters = "абкдефгхийклмнопкрстуввкиз";
            var result = new StringBuilder(word.Length);

            for (int i = 0; i < word.Length; i++)
            {
                ReadOnlySpan<char> tail = word.AsSpan(i);
                if (tail.StartsWith("igh", StringComparison.Ordinal))
                {
                    result.Append("ай");
                    i += 2;
                    continue;
                }

                string? pair = tail.Length >= 2 ? tail[..2] switch
                {
                    "sh" => "ш", "ch" => "ч", "th" => "з", "ph" => "ф", "ck" => "к", "ng" => "нг",
                    "wh" => "у", "qu" => "кв", "oo" => "у", "ee" or "ea" => "и", "ai" or "ay" => "эй",
                    "ou" or "ow" => "ау", "oi" or "oy" => "ой", "au" or "aw" => "о", _ => null,
                } : null;

                if (pair != null)
                {
                    result.Append(pair);
                    i++;
                    continue;
                }

                char letter = word[i];
                char next = i + 1 < word.Length ? word[i + 1] : '\0';
                switch (letter)
                {
                    case '\'':
                    case 'e' when i == word.Length - 1 && word.Length >= 4 && word.AsSpan(0, i - 1).IndexOfAny("aeiouy") >= 0:
                        break;

                    case 'c' when next is 'e' or 'i' or 'y':
                        result.Append('с');
                        break;

                    case 'j':
                        result.Append("дж");
                        break;

                    case 'x':
                        result.Append("кс");
                        break;

                    default:
                        result.Append(letters[letter - 'a']);
                        break;
                }
            }

            return result.ToString();
        }
    }
}
