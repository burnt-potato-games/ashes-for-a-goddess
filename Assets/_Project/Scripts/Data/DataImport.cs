// AI-assisted: Claude Code, 17.11.2026, turns the CSV tables in Assets/_Project/Data/CSV into data rows (Phase 4; plain C# so Edit Mode tests can run it). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ashes.Data
{
    /// <summary>
    /// CSV layout (one file per table, header row first; lists inside a cell use "|"):
    /// Characters.csv: Id, DisplayName, Pronouns, Voice, Wants, Fears, SpeechRules, Knows, MustNotSay, Emotions, FallbackEmotion, TurnLimit, UsesLLM
    /// CharacterSecrets.csv: Character, Chapter, Text
    /// CharacterValues.csv: Character, Name, Start, MaxIncrease, MaxDecrease
    /// SpoilerKeywords.csv: Character, Keyword, UnlockChapter
    /// Scenes.csv: Id, Chapter, Place, Time, GoalText, Facts, TurnLimit, Characters, Opener, ClosingFull, ClosingWeaker, StockSuggestions
    /// SceneBeats.csv: Scene, Id, Rule, Required
    /// Clues.csv: Id, Chapter, Holder, Source, JournalText, Topic, PromptHint, RequiresClue
    /// FallbackLines.csv: Id, Character, Type, Scene, Beat, Emotion, Clue, Line, AIAssisted
    /// LoreBible.csv: Id, Text
    /// </summary>
    public static class DataImport
    {
        public const char ListSeparator = '|';

        public static List<CharacterCard> Characters(string charactersCsv, string secretsCsv, string valuesCsv, string spoilersCsv, List<string> errors)
        {
            var cards = new List<CharacterCard>();
            foreach (CsvRow row in CsvReader.Read(charactersCsv))
            {
                cards.Add(new CharacterCard
                {
                    Id = row["Id"],
                    DisplayName = row["DisplayName"],
                    Pronouns = row["Pronouns"],
                    Voice = row["Voice"],
                    Wants = row["Wants"],
                    Fears = row["Fears"],
                    SpeechRules = row["SpeechRules"],
                    Knows = row["Knows"],
                    MustNotSay = row["MustNotSay"],
                    Emotions = SplitList(row["Emotions"]).Select(e => e.ToLowerInvariant()).ToList(),
                    FallbackEmotion = Or(row["FallbackEmotion"], "neutral").ToLowerInvariant(),
                    TurnLimit = Int(row, "TurnLimit", 5, "Characters", errors),
                    UsesLLM = Bool(row["UsesLLM"], true),
                });
            }

            foreach (CsvRow row in CsvReader.Read(secretsCsv))
            {
                CharacterCard card = Owner(cards, row["Character"], "CharacterSecrets", row, errors);
                card?.Secrets.Add(new ChapterSecret { Chapter = Int(row, "Chapter", 1, "CharacterSecrets", errors), Text = row["Text"] });
            }
            foreach (CsvRow row in CsvReader.Read(valuesCsv))
            {
                CharacterCard card = Owner(cards, row["Character"], "CharacterValues", row, errors);
                card?.Values.Add(new RelationshipValueDef
                {
                    Name = row["Name"].ToLowerInvariant(),
                    Start = Int(row, "Start", 0, "CharacterValues", errors),
                    MaxIncrease = Int(row, "MaxIncrease", 8, "CharacterValues", errors),
                    MaxDecrease = Int(row, "MaxDecrease", 8, "CharacterValues", errors),
                });
            }
            foreach (CsvRow row in CsvReader.Read(spoilersCsv))
            {
                CharacterCard card = Owner(cards, row["Character"], "SpoilerKeywords", row, errors);
                card?.SpoilerKeywords.Add(new SpoilerKeyword { Keyword = row["Keyword"], UnlockChapter = Int(row, "UnlockChapter", 0, "SpoilerKeywords", errors) });
            }
            foreach (CharacterCard card in cards)
            {
                card.Secrets.Sort((a, b) => a.Chapter.CompareTo(b.Chapter));
            }
            return cards;
        }

        public static List<SceneCard> Scenes(string scenesCsv, string beatsCsv, List<string> errors)
        {
            var scenes = new List<SceneCard>();
            foreach (CsvRow row in CsvReader.Read(scenesCsv))
            {
                scenes.Add(new SceneCard
                {
                    Id = row["Id"],
                    Chapter = Int(row, "Chapter", 1, "Scenes", errors),
                    Place = row["Place"],
                    Time = row["Time"],
                    GoalText = row["GoalText"],
                    Facts = row["Facts"],
                    TurnLimit = Int(row, "TurnLimit", 5, "Scenes", errors),
                    Characters = SplitList(row["Characters"]),
                    Opener = row["Opener"],
                    ClosingFull = row["ClosingFull"],
                    ClosingWeaker = row["ClosingWeaker"],
                    StockSuggestions = SplitList(row["StockSuggestions"]),
                });
            }
            foreach (CsvRow row in CsvReader.Read(beatsCsv))
            {
                SceneCard scene = scenes.FirstOrDefault(s => Same(s.Id, row["Scene"]));
                if (scene == null)
                {
                    errors?.Add("SceneBeats line " + row.LineNumber + ": unknown scene '" + row["Scene"] + "'");
                    continue;
                }
                scene.Beats.Add(new BeatDef { Id = row["Id"].ToLowerInvariant(), Rule = row["Rule"], Required = Bool(row["Required"], false) });
            }
            return scenes;
        }

        public static List<ClueData> Clues(string cluesCsv, List<string> errors)
        {
            var clues = new List<ClueData>();
            foreach (CsvRow row in CsvReader.Read(cluesCsv))
            {
                if (!TryClueSource(row["Source"], out ClueSource source))
                {
                    errors?.Add("Clues line " + row.LineNumber + ": unknown Source '" + row["Source"] + "' (talk, eavesdrop, dance reward, object)");
                }
                clues.Add(new ClueData
                {
                    Id = row["Id"].ToLowerInvariant(),
                    Chapter = Int(row, "Chapter", 1, "Clues", errors),
                    Holder = row["Holder"],
                    Source = source,
                    JournalText = row["JournalText"],
                    Topic = row["Topic"],
                    PromptHint = row["PromptHint"],
                    RequiresClue = row["RequiresClue"].ToLowerInvariant(),
                });
            }
            return clues;
        }

        public static List<FallbackLine> FallbackLines(string csv, List<string> errors)
        {
            var lines = new List<FallbackLine>();
            foreach (CsvRow row in CsvReader.Read(csv))
            {
                FallbackType type = FallbackType.Content;
                string typeText = row["Type"];
                if (typeText.Length > 0 && !Enum.TryParse(typeText, true, out type))
                {
                    errors?.Add("FallbackLines line " + row.LineNumber + ": unknown Type '" + typeText + "' (Content, Hesitate)");
                }
                lines.Add(new FallbackLine
                {
                    Id = row["Id"],
                    Character = row["Character"],
                    Type = type,
                    Scene = Or(row["Scene"], FallbackLine.Any),
                    Beat = Or(row["Beat"], FallbackLine.Any).ToLowerInvariant(),
                    Emotion = Or(row["Emotion"], "neutral").ToLowerInvariant(),
                    Clue = row["Clue"].ToLowerInvariant(),
                    Line = row["Line"],
                    AIAssisted = Bool(row["AIAssisted"], false),
                });
            }
            return lines;
        }

        /// <summary>The lore bible is one row; several rows are joined with blank lines.</summary>
        public static string LoreBibleText(string csv)
        {
            return string.Join("\n\n", CsvReader.Read(csv).Select(r => r["Text"]).Where(t => t.Length > 0));
        }

        public static bool TryClueSource(string text, out ClueSource source)
        {
            string key = new string((text ?? "").Where(char.IsLetter).ToArray()).ToLowerInvariant();
            // "talk (after any other clue)" in the Master Lore doc still reads as talk.
            if (key.StartsWith("talk")) { source = ClueSource.Talk; return true; }
            if (key.StartsWith("eavesdrop")) { source = ClueSource.Eavesdrop; return true; }
            if (key.StartsWith("dance")) { source = ClueSource.DanceReward; return true; }
            if (key.StartsWith("object")) { source = ClueSource.Object; return true; }
            source = ClueSource.Talk;
            return false;
        }

        public static List<string> SplitList(string cell)
        {
            return (cell ?? "").Split(ListSeparator).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        }

        public static bool Bool(string cell, bool fallback)
        {
            switch ((cell ?? "").Trim().ToLowerInvariant())
            {
                case "true": case "yes": case "1": case "y": return true;
                case "false": case "no": case "0": case "n": return false;
                default: return fallback;
            }
        }

        private static int Int(CsvRow row, string column, int fallback, string table, List<string> errors)
        {
            string cell = row[column];
            if (cell.Length == 0)
            {
                return fallback;
            }
            if (int.TryParse(cell, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                return value;
            }
            errors?.Add(table + " line " + row.LineNumber + ": " + column + " '" + cell + "' is not a whole number");
            return fallback;
        }

        private static CharacterCard Owner(List<CharacterCard> cards, string id, string table, CsvRow row, List<string> errors)
        {
            CharacterCard card = cards.FirstOrDefault(c => Same(c.Id, id));
            if (card == null)
            {
                errors?.Add(table + " line " + row.LineNumber + ": unknown character '" + id + "'");
            }
            return card;
        }

        private static string Or(string value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value;

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
