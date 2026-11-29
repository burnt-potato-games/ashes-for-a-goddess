// AI-assisted: Claude Code, 17.11.2026, checks and clamps every model reply before the game uses it (Phase 4; ported from the UE era ResponseValidator of 11.–12.11.2026; small beat/clue id slips accepted, Phase 6 fix 5). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Ashes.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    /// <summary>The checked reply (technical_design.md 2.2 LLMResponse).</summary>
    public sealed class LLMResponse
    {
        public string Reply = "";
        public string Emotion = "neutral";
        public string Gesture = "";
        public Dictionary<string, int> Deltas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<string> Beats = new List<string>();
        public List<string> Suggestions = new List<string>();
        public bool OffTopic;
        public List<string> Clues = new List<string>();
    }

    public enum ValidationOutcome
    {
        /// <summary>Use the reply.</summary>
        Ok,

        /// <summary>Broken JSON or no reply text: one silent retry, then a fallback line.</summary>
        RetryBrokenJson,

        /// <summary>Spoiler or unsafe words: regenerate once, then a fallback line.</summary>
        Regenerate,
    }

    public sealed class ValidationResult
    {
        public ValidationOutcome Outcome = ValidationOutcome.RetryBrokenJson;
        public LLMResponse Response = new LLMResponse();
        public List<string> Notes = new List<string>();

        public bool IsOk => Outcome == ValidationOutcome.Ok;
    }

    /// <summary>What a reply is checked against: the card, the scene and the clues this character may give.</summary>
    public sealed class ValidationContext
    {
        public List<string> AllowedEmotions = new List<string>();
        public string FallbackEmotion = "neutral";
        public List<RelationshipValueDef> Values = new List<RelationshipValueDef>();
        public List<SpoilerKeyword> SpoilerKeywords = new List<SpoilerKeyword>();
        public List<string> AllowedBeats = new List<string>();
        public List<string> AllowedClues = new List<string>();
        public List<string> SafetyWords = ResponseValidator.DefaultSafetyWords();
        public int Chapter = 1;
        public int MaxWords = ResponseValidator.MaxWords;
        public int MaxSuggestions = 3;

        public static ValidationContext FromCard(CharacterCard card, SceneCard scene, IEnumerable<string> allowedClueIds = null)
        {
            var context = new ValidationContext
            {
                AllowedEmotions = card.Emotions.Select(e => e.ToLowerInvariant()).ToList(),
                FallbackEmotion = card.FallbackEmotion,
                Values = card.Values.ToList(),
                SpoilerKeywords = card.SpoilerKeywords.ToList(),
                Chapter = scene.Chapter,
                AllowedBeats = scene.Beats.Select(b => b.Id.ToLowerInvariant()).ToList(),
            };
            if (allowedClueIds != null)
            {
                context.AllowedClues = allowedClueIds.Select(c => c.ToLowerInvariant()).ToList();
            }
            return context;
        }
    }

    public static class ResponseValidator
    {
        public const int MaxWords = 80;
        private const int MaxSuggestionCharacters = 200;

        /// <summary>MISSING (team): the real safety word list. Placeholder only.</summary>
        public static List<string> DefaultSafetyWords()
        {
            return new List<string> { "kill yourself", "nazi", "rape" };
        }

        public static bool IsUnsafeText(string text, IEnumerable<string> safetyWords)
        {
            if (string.IsNullOrEmpty(text) || safetyWords == null)
            {
                return false;
            }
            return safetyWords.Any(word => !string.IsNullOrEmpty(word) && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Parse (also inside ``` fences or chatter), strip * and _, cut to 80 words, emotion whitelist,
        /// clamp deltas, keep only known beat and clue ids, up to 3 suggestions, then spoiler and safety checks.
        /// </summary>
        public static ValidationResult Validate(string raw, ValidationContext context)
        {
            var result = new ValidationResult();
            LLMResponse r = result.Response;

            // 1) Parse
            JObject obj = ParseObject(raw);
            if (obj == null)
            {
                result.Outcome = ValidationOutcome.RetryBrokenJson;
                result.Notes.Add("broken JSON");
                return result;
            }
            string reply = ReadString(obj, "reply");
            if (string.IsNullOrWhiteSpace(reply))
            {
                result.Outcome = ValidationOutcome.RetryBrokenJson;
                result.Notes.Add("no reply text");
                return result;
            }

            // Markdown emphasis shows literally on screen ("*you*").
            r.Reply = StripEmphasis(reply).Trim();

            // 2) Reply length: at most 80 words
            r.Reply = CutToWords(r.Reply, context.MaxWords, out bool wasCut);
            if (wasCut)
            {
                result.Notes.Add("reply cut to " + context.MaxWords + " words");
            }

            // 3) Emotion whitelist with fallback (the portrait must exist)
            string emotion = ReadString(obj, "emotion").Trim().ToLowerInvariant();
            if (context.AllowedEmotions.Contains(emotion))
            {
                r.Emotion = emotion;
            }
            else
            {
                r.Emotion = context.FallbackEmotion;
                result.Notes.Add("emotion '" + emotion + "' -> " + context.FallbackEmotion);
            }
            r.Gesture = StripEmphasis(ReadString(obj, "gesture")).Trim();

            // 4) Clamp every relationship delta to the per-turn limits (an impossible +50 becomes +8)
            foreach (RelationshipValueDef def in context.Values)
            {
                string key = def.Name.ToLowerInvariant() + "_delta";
                int rawDelta = ReadInt(obj, key);
                int clamped = Math.Max(-def.MaxDecrease, Math.Min(def.MaxIncrease, rawDelta));
                if (clamped != rawDelta)
                {
                    result.Notes.Add(key + " " + rawDelta + " clamped to " + clamped);
                }
                r.Deltas[def.Name] = clamped;
            }

            // 5) Beats and clues: only ids of this scene (the model sometimes writes sentences here)
            r.Beats = ReadIds(obj, "beats", context.AllowedBeats, result.Notes);
            r.Clues = ReadIds(obj, "clues", context.AllowedClues, result.Notes);

            // 6) Suggestions: up to 3 short strings
            if (obj["suggestions"] is JArray suggestions)
            {
                foreach (JToken item in suggestions)
                {
                    string text = item.Type == JTokenType.String ? StripEmphasis((string)item).Trim() : "";
                    if (text.Length > 0 && LooksLikeDescription(text))
                    {
                        result.Notes.Add("suggestion dropped (a description, not Sahra's words): " + Short(text));
                        continue;
                    }
                    if (text.Length > 0 && AsksAboutHerself(text))
                    {
                        result.Notes.Add("suggestion dropped (Sahra is the new dancer): " + Short(text));
                        continue;
                    }
                    if (text.Length > 0 && r.Suggestions.Count < context.MaxSuggestions)
                    {
                        r.Suggestions.Add(text.Length > MaxSuggestionCharacters ? text.Substring(0, MaxSuggestionCharacters) : text);
                    }
                }
            }
            r.OffTopic = ReadBool(obj, "off_topic");

            // 7) Spoilers and unsafe words -> regenerate once, then the fallback line
            foreach (SpoilerKeyword spoiler in context.SpoilerKeywords)
            {
                bool locked = spoiler.UnlockChapter == 0 || context.Chapter < spoiler.UnlockChapter;
                if (locked && !string.IsNullOrEmpty(spoiler.Keyword) && ContainsSpoiler(r.Reply + " " + r.Gesture, spoiler.Keyword))
                {
                    result.Outcome = ValidationOutcome.Regenerate;
                    result.Notes.Add("spoiler keyword '" + spoiler.Keyword + "' (allowed from chapter " + spoiler.UnlockChapter + ")");
                    return result;
                }
            }
            if (IsUnsafeText(r.Reply + " " + r.Gesture, context.SafetyWords))
            {
                result.Outcome = ValidationOutcome.Regenerate;
                result.Notes.Add("unsafe words in reply");
                return result;
            }

            result.Outcome = ValidationOutcome.Ok;
            return result;
        }

        /// <summary>Finds the outermost {...} so ```json fences or chatter around the object do not break parsing.</summary>
        public static JObject ParseObject(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }
            int start = raw.IndexOf('{');
            int end = raw.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return null;
            }
            try
            {
                return JToken.Parse(raw.Substring(start, end - start + 1)) as JObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Removes * and _ emphasis markers (the model sometimes writes *you* or _you_).</summary>
        public static string StripEmphasis(string text)
        {
            return (text ?? "").Replace("*", "").Replace("_", "");
        }

        public static string CutToWords(string text, int maxWords, out bool wasCut)
        {
            string[] words = (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            wasCut = words.Length > maxWords;
            if (!wasCut)
            {
                return text;
            }
            return string.Join(" ", words.Take(maxWords)).TrimEnd() + "...";
        }

        /// <summary>Whole-word match, so "hired" does not hit a longer word such as "unhired".</summary>
        private static bool ContainsSpoiler(string text, string keyword)
        {
            string pattern = @"(?<![\p{L}\p{N}])" + Regex.Escape(keyword.Trim()) + @"(?![\p{L}\p{N}])";
            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static List<string> ReadIds(JObject obj, string key, List<string> allowed, List<string> notes)
        {
            var ids = new List<string>();
            if (!(obj[key] is JArray items))
            {
                return ids;
            }
            foreach (JToken item in items)
            {
                if (item.Type != JTokenType.String)
                {
                    continue;
                }
                string id = ((string)item).Trim().ToLowerInvariant();
                string match = MatchId(id, allowed);
                if (match != null)
                {
                    if (!ids.Contains(match))
                    {
                        ids.Add(match);
                    }
                    if (match != id)
                    {
                        notes.Add(key + ": read '" + Short(id) + "' as " + match);
                    }
                }
                else
                {
                    notes.Add(key + ": dropped unknown '" + Short(id) + "'");
                }
            }
            return ids;
        }

        /// <summary>
        /// Exact id, or the same id with small slips (13.11 playtest fix 5: the model wrote "sa_hra_confronts_blade"):
        /// compared without "_", "-" and spaces, then allowing one wrong, missing or extra letter for ids of 8+ letters.
        /// A free sentence is still dropped.
        /// </summary>
        public static string MatchId(string id, IReadOnlyList<string> allowed)
        {
            if (string.IsNullOrEmpty(id) || allowed == null)
            {
                return null;
            }
            if (allowed.Contains(id))
            {
                return id;
            }
            string normal = Normalise(id);
            foreach (string candidate in allowed)
            {
                if (Normalise(candidate) == normal)
                {
                    return candidate;
                }
            }
            foreach (string candidate in allowed)
            {
                string other = Normalise(candidate);
                if (other.Length >= 8 && WithinOneEdit(normal, other))
                {
                    return candidate;
                }
            }
            return null;
        }

        private static string Normalise(string id)
        {
            return new string((id ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        }

        private static bool WithinOneEdit(string a, string b)
        {
            if (Math.Abs(a.Length - b.Length) > 1)
            {
                return false;
            }
            int i = 0, j = 0, edits = 0;
            while (i < a.Length && j < b.Length)
            {
                if (a[i] == b[j])
                {
                    i++;
                    j++;
                    continue;
                }
                if (++edits > 1)
                {
                    return false;
                }
                if (a.Length > b.Length) i++;
                else if (b.Length > a.Length) j++;
                else { i++; j++; }
            }
            return edits + (a.Length - i) + (b.Length - j) <= 1;
        }

        private static readonly HashSet<string> ActionVerbs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "asks", "apologizes", "apologises", "tells", "says", "mentions", "admits", "teases", "ignores", "leaves",
            "shrugs", "smiles", "agrees", "refuses", "questions", "compliments", "promises", "threatens", "laughs",
            "looks", "changes", "insists", "demands", "pleads", "accuses", "confronts", "presses", "offers", "walks",
        };

        /// <summary>
        /// True for a suggestion that describes an action ("Apologizes for asking about the king...") instead of
        /// words Sahra says (Phase 6 test, 18.11.2026). The stock lines fill the gap.
        /// </summary>
        /// <summary>
        /// Merve 25.11: Sahra IS the new dancer from the Lantern House; a suggested line asking about "the new dancer"
        /// (or "the Lantern House dancer/girl") as someone else is dropped, and the scene's own lines fill the slot.
        /// </summary>
        public static bool AsksAboutHerself(string text)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(text ?? "", @"\bnew (dancer|girl)\b|\blantern house (dancer|girl)\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// Merve 25.11: a line Sahra says TO someone that names them in the third person ("What dances does the king love?"
        /// to Vashir, "Where does Zafir go?" to Zafir). Dropped from the suggestions; the scene's own lines fill the slot.
        /// </summary>
        public static bool TalksAboutListener(string text, string characterId)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(characterId)) return false;
            string pattern = @"\b" + System.Text.RegularExpressions.Regex.Escape(characterId) + @"\b";
            if (string.Equals(characterId, "Vashir", StringComparison.OrdinalIgnoreCase)) pattern += @"|\bthe king('s)?\b";
            return System.Text.RegularExpressions.Regex.IsMatch(text, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        public static bool LooksLikeDescription(string text)
        {
            string trimmed = (text ?? "").Trim().TrimStart('"', '\'', '(', '[');
            if (trimmed.Length == 0)
            {
                return false;
            }
            if (System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"\bSahra\b"))
            {
                return true;
            }
            int space = trimmed.IndexOf(' ');
            string first = (space > 0 ? trimmed.Substring(0, space) : trimmed).TrimEnd(',', '.', ':');
            return ActionVerbs.Contains(first);
        }

        private static string Short(string id) => id.Length > 40 ? id.Substring(0, 40) : id;

        private static string ReadString(JObject obj, string key)
        {
            JToken token = obj[key];
            return token != null && token.Type == JTokenType.String ? (string)token : "";
        }

        private static bool ReadBool(JObject obj, string key)
        {
            JToken token = obj[key];
            if (token == null) return false;
            if (token.Type == JTokenType.Boolean) return (bool)token;
            return token.Type == JTokenType.String && DataImport.Bool((string)token, false);
        }

        private static int ReadInt(JObject obj, string key)
        {
            JToken token = obj[key];
            if (token == null)
            {
                return 0;
            }
            switch (token.Type)
            {
                case JTokenType.Integer:
                    return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)token));
                case JTokenType.Float:
                    return (int)Math.Round((double)token, MidpointRounding.AwayFromZero);
                case JTokenType.String:
                    // Some models write "+5".
                    string text = ((string)token).Replace("+", "").Trim();
                    return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                        ? (int)Math.Round(value, MidpointRounding.AwayFromZero)
                        : 0;
                default:
                    return 0;
            }
        }
    }
}
