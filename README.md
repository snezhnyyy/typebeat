# type!beat — fun fork with the Cyrillic (RU) mod

> **This is an unofficial, just-for-fun fork** of [Sparpp/typebeat](https://github.com/Sparpp/typebeat). It is not affiliated with the original project. Nothing here is meant to be taken seriously, so feel free to ignore it. The original game is below; please go and support it.
>
> **Это неофициальный фановый форк** [Sparpp/typebeat](https://github.com/Sparpp/typebeat). Можно не обращать внимания. Оригинальная игра описана ниже.

## What is the Cyrillic (RU) mod?

Russian songs have very few maps, so this mod lets you play **any English or Japanese map in Russian letters**. The lyric on screen and the keys you type are Cyrillic, on your normal Russian keyboard layout.

| Lyric in the map | What you play with the mod |
|---|---|
| `hello` | `хеллоу` |
| `love` | `лав` |
| `anime` | `аниме` |
| `nya` (or `にゃ`) | `ня` |
| `arigatou` | `аригато` |

Select it in the mod menu: **Mods → Conversion → Cyrillic (RU)**. The map needs no edits.

### Rules of the transcription
- **English** words are transcribed **by sound** using the [CMU Pronouncing Dictionary](https://github.com/cmusphinx/cmudict) (ARPAbet to Russian letters). A word that is not in the dictionary (slang, names) gets a letter-by-letter fallback.
- **Japanese** maps (and Japanese words inside other maps) go romaji to Cyrillic by Polivanov-style rules: `shi` is `си`, `tsu` is `цу`, `kya` is `кя`, doubled consonants are doubled, and so on. Loanwords such as `anime`, `manga`, `senpai` and `kawaii` are always read the Japanese way.
- **`э` and `ё` are always written as `е`**, so you never have to reach for those keys.
- Lyrics that are already written in Cyrillic in the map (a real Russian map) are left untouched.
- Words with several pronunciations use the first one in the dictionary.

### Scores and leaderboards
The mod is **local only**: scores and replays are saved on your machine and are **not submitted** to the online leaderboards. The server rates maps by their original (English) text, so Cyrillic scores would not match it.

## How it works (for the curious)

The game stores each word as `text` (ASCII romanisation) plus an optional `original`. The existing **Polyglot** mod already plays `original` instead of `text` and judges the OS-committed character, with Latin and Cyrillic supported.

`TypeBeatModCyrillic` is a subclass of `TypeBeatModPolyglot`. On conversion it generates a Cyrillic `original` for every word from its `text`, then lets the Polyglot code path do the rest, so replays, ranking maths and star rating work with no extra changes. The language is forced to `russian` so the game uses the Cyrillic rules and never switches on Japanese IME or furigana.

| File | What it does |
|---|---|
| [`Mods/TypeBeatModCyrillic.cs`](typebeat.Game.Rulesets.TypeBeat/Mods/TypeBeatModCyrillic.cs) | The mod. Builds the Cyrillic originals, marks the mod local-only, declares incompatible mods (Polyglot, Shorthand, Spaceless). |
| [`Beatmaps/CyrillicTranscriber.cs`](typebeat.Game.Rulesets.TypeBeat/Beatmaps/CyrillicTranscriber.cs) | English (CMUdict) and Japanese (romaji) transcription, exceptions list, fallback, `э`/`ё` folding. |
| [`Resources/cyrillic/cmudict.dict`](typebeat.Game.Rulesets.TypeBeat/Resources/cyrillic) | The pronunciation dictionary, embedded in the game and loaded lazily. Licence in `LICENSE.cmudict.txt`. |
| [`Tests/NonVisual/CyrillicTest.cs`](typebeat.Game.Rulesets.TypeBeat.Tests/NonVisual/CyrillicTest.cs) | Unit tests: transcription, the mod, and a full typing play-through with a replay. |

Small changes to existing files: `TypeBeatModPolyglot.cs` (virtual hooks so the subclass can set the language), `TypeBeatRuleset.cs` (registers the mod), `PolyglotRatingSupport.cs` and `TypeBeatPerformanceCalculator.cs` (treat the mod like Polyglot).

## Build and play

Requires the [.NET SDK](https://dotnet.microsoft.com/download) (see `global.json`), same as the original:

```
git clone https://github.com/snezhnyyy/typebeat
cd typebeat
git switch feature/cyrillic-english-mod
dotnet run --project typebeat.Desktop
```

Tests: `dotnet test typebeat.Game.Rulesets.TypeBeat.Tests --filter "FullyQualifiedName~Cyrillic"`

## Credits
- [Sparpp/typebeat](https://github.com/Sparpp/typebeat) for the game and [ppy/osu](https://github.com/ppy/osu) for osu!lazer it is forked from.
- [CMU Pronouncing Dictionary](https://github.com/cmusphinx/cmudict), Carnegie Mellon University (BSD-style licence, kept in the repo).
- The mod itself was written with the help of AI (Claude and Codex), so expect rough edges.

---

# type!beat

o/

Fork of [osu!lazer](https://github.com/ppy/osu) (PLEASE CHECK THEM OUT!!!)

Instead of circle clicking, you type out the lyrics synced up with the song

[![Website](https://img.shields.io/badge/website-typebeat.sh-blue)](https://typebeat.sh/)
[![Discord](https://img.shields.io/badge/discord-join-5865F2?logo=discord&logoColor=white)](https://discord.gg/yAR2PDPgBB)
[![YouTube](https://img.shields.io/badge/youtube-@typebeatgame-FF0000?logo=youtube&logoColor=white)](https://www.youtube.com/@typebeatgame)

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/download); see
[`global.json`](global.json) for the pinned version.

```
git clone https://github.com/Sparpp/typebeat
cd typebeat
dotnet run --project typebeat.Desktop
```

Or open `typebeat.sln` (`typebeat.Desktop.slnf` for the desktop-only subset) in
your IDE.

The game's art, audio and fonts come from the
[`typebeat.Game.Resources`](https://www.nuget.org/packages/typebeat.Game.Resources)
NuGet package. You don't need to download it yourself: the first build (or
`dotnet restore`) fetches it from nuget.org along with the other dependencies,
at the version in
[`typebeat.Game/typebeat.Game.csproj`](typebeat.Game/typebeat.Game.csproj).

## Environment variables

Runtime (the game):

| Variable | Effect |
|---|---|
| `TYPEBEAT_API_URL` | Base URL of the type!beat server, for example `http://localhost:5089` while developing against a local server. Redirects every online call (API, website links, downloads); a trailing `/` is ignored. Unset, every build uses the production server. Debug builds never submit scores to a production host (the play is still saved locally, and a notification says so); pointing this at any other server re-enables submission there. |
| `OSU_EXTERNAL_UPDATE_PROVIDER` | Any non-empty value says a package manager owns the install: the Velopack updater and the per-launch file association registration are skipped. Inherited from osu!lazer. |
| `OSU_WEBSOCKET_SERVER` | `1` starts the local websocket server on the desktop client. Off otherwise. Inherited from osu!lazer. |
| `OSU_WEBSOCKET_SERVER_PORT` | Port the websocket server listens on when `OSU_WEBSOCKET_SERVER=1`. Default `49727`; a value that is not a number is ignored. Inherited from osu!lazer. |
| `OSU_EXTERNAL_UPDATE_STREAM` | Fixes the release stream (`Lazer` or `Tachyon`, case-insensitive) for an install managed through `OSU_EXTERNAL_UPDATE_PROVIDER`, instead of the player's setting. Inherited from osu!lazer. |
| `OSU_DISABLE_ERROR_REPORTING` | `1` skips setting up the error reporter. Inherited from osu!lazer. |

Tests (`typebeat.Game.Rulesets.TypeBeat.Tests`), for the real-map pins whose map files are not in this repo:

| Variable | Effect |
|---|---|
| `TYPEBEAT_MAPS_DIR` | Directory holding the real-map fixtures. Tests that need it skip when it is unset or the file is absent. |
| `TYPEBEAT_GAP_OSU_DIR` | Directory of `.osu` fixtures for the instrumental-gap, syllable and autoplay pins. Those skip when it is unset. |
| `TYPEBEAT_TTML_DIR` | Directory of `.ttml` examples for the shipped-TTML test. Unset, the test looks for a `ttml/` folder by walking up from the test assembly; a directory that does not exist counts as missing. |
| `TYPEBEAT_REQUIRE_FIXTURES` | `1` makes a missing fixture fail the test instead of skipping it. Leave it unset where the fixtures are not present. |

## Layout

| Path | What |
|---|---|
| `typebeat.Game` | Game shell, menus, editor, and online client (shared osu!-framework layer) |
| `typebeat.Game.Rulesets.TypeBeat` | The typing ruleset: scoring, lyric stage, timing engine |
| `typebeat.Desktop` | Desktop entry point and packaging |
| `lyriclab/` | Standalone Python tool that auto-aligns lyrics to audio into word/syllable timing |

## Licence

type!beat is MIT-licensed; see [LICENCE](LICENCE). It is a derivative work of
osu!lazer, © ppy Pty Ltd, also under the MIT Licence; that copyright notice is
retained as required.

The **"osu!" name and logo are trademarks of ppy Pty Ltd** and are *not* covered
by the MIT Licence.
