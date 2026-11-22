// AI-assisted: Claude Code, 17.11.2026, plain C# reader for streamed chat replies ("data: {...}" lines) (Phase 3). Reviewed by: pending.
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Feed it bytes as they arrive; it returns the text pieces (choices[0].delta.content).
    /// Handles lines split across network chunks and the final "data: [DONE]".
    /// </summary>
    public sealed class ServerSentEventsParser
    {
        private readonly StringBuilder _pending = new StringBuilder();
        private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
        private readonly StringBuilder _all = new StringBuilder();

        /// <summary>True after "data: [DONE]".</summary>
        public bool Done { get; private set; }

        /// <summary>All text received so far.</summary>
        public string Text => _all.ToString();

        /// <summary>Error message the server sent in the stream, if any.</summary>
        public string ServerError { get; private set; } = "";

        /// <summary>Adds raw bytes; returns the new text pieces in order.</summary>
        public List<string> Feed(byte[] data, int length)
        {
            char[] chars = new char[_decoder.GetCharCount(data, 0, length)];
            _decoder.GetChars(data, 0, length, chars, 0);
            return Feed(new string(chars));
        }

        /// <summary>Adds already decoded text; returns the new text pieces in order.</summary>
        public List<string> Feed(string chunk)
        {
            var pieces = new List<string>();
            _pending.Append(chunk);
            string buffer = _pending.ToString();
            int lineEnd;
            int start = 0;
            while ((lineEnd = buffer.IndexOf('\n', start)) >= 0)
            {
                string line = buffer.Substring(start, lineEnd - start).TrimEnd('\r');
                start = lineEnd + 1;
                string piece = ReadLine(line);
                if (!string.IsNullOrEmpty(piece))
                {
                    pieces.Add(piece);
                    _all.Append(piece);
                }
            }
            _pending.Clear();
            _pending.Append(buffer.Substring(start));
            return pieces;
        }

        private string ReadLine(string line)
        {
            if (!line.StartsWith("data:"))
            {
                return null;
            }
            string payload = line.Substring(5).Trim();
            if (payload == "[DONE]")
            {
                Done = true;
                return null;
            }
            if (payload.Length == 0)
            {
                return null;
            }
            try
            {
                JObject json = JObject.Parse(payload);
                if (json["error"] != null)
                {
                    ServerError = json["error"].ToString();
                    return null;
                }
                JToken content = json.SelectToken("choices[0].delta.content") ?? json.SelectToken("choices[0].message.content");
                return content != null && content.Type == JTokenType.String ? (string)content : null;
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null; // a broken chunk is skipped; the validator judges the whole reply
            }
        }
    }
}
