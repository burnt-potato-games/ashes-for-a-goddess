// AI-assisted: Claude Code, 25.11.2026, keeps what the player already saw (Merve 25.11: "after he sends his answer suddenly it's changed"): ends the stream once the JSON reply object is complete, and on a time-out turns the streamed part into a valid reply cut at its last full sentence instead of swapping in a fallback line. Reviewed by: pending.
using System.Text;
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    public static class PartialReply
    {
        /// <summary>True once the text holds one whole top-level JSON object (the model may keep writing after it).</summary>
        public static bool IsCompleteObject(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int depth = 0;
            bool inString = false, escaped = false, started = false;
            foreach (char ch in text)
            {
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }
                if (ch == '"') inString = true;
                else if (ch == '{') { depth++; started = true; }
                else if (ch == '}' && started && --depth == 0) return true;
            }
            return false;
        }

        /// <summary>
        /// A cut-off stream as a valid reply: the "reply" string (whole, or up to its last full sentence) and the
        /// emotion if it was finished. Null when too little was written to keep.
        /// </summary>
        public static string Salvage(string partial)
        {
            string reply = ReadString(partial, "reply", out bool closed);
            if (reply == null) return null;
            if (!closed) reply = UpToLastSentence(reply);
            reply = reply.Trim();
            if (reply.Length < 12) return null;
            var obj = new JObject { ["reply"] = reply, ["suggestions"] = new JArray() };
            string emotion = ReadString(partial, "emotion", out bool emotionClosed);
            if (emotion != null && emotionClosed) obj["emotion"] = emotion;
            return obj.ToString(Newtonsoft.Json.Formatting.None);
        }

        /// <summary>
        /// A rejected reply (broken JSON, or a sentence that says too much) as the longest run of whole sentences from its
        /// start that passes the check. Null when not even the first sentence does.
        /// </summary>
        public static string KeepGood(string raw, System.Func<string, bool> isGood)
        {
            string saved = Salvage(raw);
            if (saved == null) return null;
            if (isGood(saved)) return saved;
            JObject obj = JObject.Parse(saved);
            string reply = (string)obj["reply"];
            for (string cut = UpToLastSentence(reply.Substring(0, reply.Length - 1)); cut.Length >= 12; cut = UpToLastSentence(cut.Substring(0, cut.Length - 1)))
            {
                obj["reply"] = cut.Trim();
                string text = obj.ToString(Newtonsoft.Json.Formatting.None);
                if (isGood(text)) return text;
            }
            return null;
        }

        public static string UpToLastSentence(string text)
        {
            int cut = -1;
            for (int i = 0; i < text.Length; i++)
                if (text[i] == '.' || text[i] == '!' || text[i] == '?' || text[i] == '…') cut = i;
            return cut >= 0 ? text.Substring(0, cut + 1) : "";
        }

        // The value of "key": "..." in a partial JSON text; closed = the closing quote was written.
        private static string ReadString(string text, string key, out bool closed)
        {
            closed = false;
            if (string.IsNullOrEmpty(text)) return null;
            int k = text.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal);
            if (k < 0) return null;
            int colon = text.IndexOf(':', k + key.Length + 2);
            if (colon < 0) return null;
            int quote = text.IndexOf('"', colon + 1);
            if (quote < 0) return null;
            var value = new StringBuilder();
            for (int i = quote + 1; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\\' && i + 1 < text.Length)
                {
                    char next = text[++i];
                    value.Append(next == 'n' ? ' ' : next == 't' ? ' ' : next);
                    continue;
                }
                if (ch == '"') { closed = true; return value.ToString(); }
                value.Append(ch);
            }
            return value.ToString();
        }
    }
}
