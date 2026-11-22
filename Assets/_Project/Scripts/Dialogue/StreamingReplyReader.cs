// AI-assisted: Claude Code, 17.11.2026, reads the "reply" field out of the model's JSON while it streams, so words show as they arrive (Phase 5; emotion and suggestions read early so the portrait and choices don't wait for the end: Phase 7 playtest fix, 18.11.2026). Reviewed by: pending.
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Feed it the raw pieces from ILLMProvider's onToken. Reply returns the part of the "reply" string
    /// written so far (JSON escapes decoded). The model writes "reply" first (PromptBuilder asks for it),
    /// so the first words show before the rest of the JSON arrives.
    /// </summary>
    public sealed class StreamingReplyReader
    {
        private readonly StringBuilder _raw = new StringBuilder();
        private int _scanFrom;
        private int _valueStart = -1;
        private readonly StringBuilder _reply = new StringBuilder();
        private int _decodedUpTo;

        private static readonly Regex EmotionPattern = new Regex("\"emotion\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        private static readonly Regex SuggestionsStart = new Regex("\"suggestions\"\\s*:\\s*\\[");
        private static readonly Regex NextItem = new Regex("\\G\\s*,?\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        private readonly List<string> _suggestions = new List<string>();

        public string Reply => _reply.ToString();

        /// <summary>The "emotion" value once it has fully arrived; "" before.</summary>
        public string Emotion { get; private set; } = "";

        /// <summary>The suggestions whose closing quote has arrived, in order.</summary>
        public IReadOnlyList<string> Suggestions => _suggestions;

        /// <summary>True once the closing quote of "reply" has arrived.</summary>
        public bool IsComplete { get; private set; }

        public void Reset()
        {
            _raw.Clear();
            _reply.Clear();
            _scanFrom = 0;
            _valueStart = -1;
            _decodedUpTo = 0;
            IsComplete = false;
            Emotion = "";
            _suggestions.Clear();
        }

        /// <summary>
        /// Looks for a finished "emotion" value and finished suggestions in what has arrived so far.
        /// Returns true when either changed. Call after Feed.
        /// </summary>
        public bool ReadExtras()
        {
            string text = _raw.ToString();
            bool changed = false;
            if (Emotion.Length == 0)
            {
                Match emotion = EmotionPattern.Match(text);
                if (emotion.Success)
                {
                    Emotion = Unescape(emotion.Groups[1].Value).Trim().ToLowerInvariant();
                    changed = Emotion.Length > 0;
                }
            }
            Match start = SuggestionsStart.Match(text);
            if (start.Success)
            {
                int at = start.Index + start.Length;
                var items = new List<string>();
                Match item = NextItem.Match(text, at);
                while (item.Success)
                {
                    items.Add(Unescape(item.Groups[1].Value).Trim());
                    at = item.Index + item.Length;
                    item = NextItem.Match(text, at);
                }
                if (items.Count > _suggestions.Count)
                {
                    _suggestions.Clear();
                    _suggestions.AddRange(items);
                    changed = true;
                }
            }
            return changed;
        }

        private static string Unescape(string jsonStringBody)
        {
            try
            {
                return JsonConvert.DeserializeObject<string>("\"" + jsonStringBody + "\"") ?? "";
            }
            catch (JsonException)
            {
                return jsonStringBody;
            }
        }

        /// <summary>Adds a piece; returns true when Reply changed.</summary>
        public bool Feed(string piece)
        {
            if (string.IsNullOrEmpty(piece))
            {
                return false;
            }
            _raw.Append(piece); // kept after the reply ends, for ReadExtras
            if (IsComplete)
            {
                return false;
            }
            if (_valueStart < 0 && !FindValueStart())
            {
                return false;
            }
            return Decode();
        }

        private bool FindValueStart()
        {
            string text = _raw.ToString();
            int key = text.IndexOf("\"reply\"", _scanFrom, System.StringComparison.Ordinal);
            if (key < 0)
            {
                _scanFrom = System.Math.Max(0, text.Length - 8);
                return false;
            }
            int i = key + 7;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            if (i >= text.Length) return false;
            if (text[i] != ':')
            {
                _scanFrom = key + 1;
                return FindValueStart();
            }
            i++;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            if (i >= text.Length) return false;
            if (text[i] != '"')
            {
                IsComplete = true; // not a string; the validator will reject it
                return false;
            }
            _valueStart = i + 1;
            _decodedUpTo = _valueStart;
            return true;
        }

        private bool Decode()
        {
            bool changed = false;
            int i = _decodedUpTo;
            while (i < _raw.Length)
            {
                char ch = _raw[i];
                if (ch == '"')
                {
                    IsComplete = true;
                    i++;
                    break;
                }
                if (ch != '\\')
                {
                    _reply.Append(ch);
                    changed = true;
                    i++;
                    continue;
                }
                // Escape: wait until the whole sequence has arrived.
                if (i + 1 >= _raw.Length) break;
                char next = _raw[i + 1];
                if (next == 'u')
                {
                    if (i + 6 > _raw.Length) break;
                    string hex = _raw.ToString(i + 2, 4);
                    if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int code))
                    {
                        _reply.Append((char)code);
                        changed = true;
                    }
                    i += 6;
                    continue;
                }
                switch (next)
                {
                    case 'n': _reply.Append('\n'); break;
                    case 't': _reply.Append('\t'); break;
                    case 'r': break;
                    case 'b': case 'f': break;
                    default: _reply.Append(next); break; // \" \\ \/
                }
                changed = true;
                i += 2;
            }
            _decodedUpTo = i;
            return changed;
        }
    }
}
