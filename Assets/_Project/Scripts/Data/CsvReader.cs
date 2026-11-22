// AI-assisted: Claude Code, 17.11.2026, small CSV reader (quotes, commas and line breaks inside quotes, BOM) for the data importer (Phase 4). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Text;

namespace Ashes.Data
{
    /// <summary>One CSV row read by header name; a missing column reads as "".</summary>
    public sealed class CsvRow
    {
        private readonly Dictionary<string, string> _cells;

        public CsvRow(Dictionary<string, string> cells, int lineNumber)
        {
            _cells = cells;
            LineNumber = lineNumber;
        }

        /// <summary>1-based line in the file where the row starts (header = 1).</summary>
        public int LineNumber { get; }

        public string this[string column] => _cells.TryGetValue(column, out string value) ? value : "";

        public bool Has(string column) => _cells.ContainsKey(column);
    }

    public static class CsvReader
    {
        /// <summary>Reads text with a header row. Empty lines are skipped; cells are trimmed.</summary>
        public static List<CsvRow> Read(string text)
        {
            var rows = new List<CsvRow>();
            List<(List<string> cells, int line)> records = ReadRecords(text ?? "");
            if (records.Count == 0)
            {
                return rows;
            }

            List<string> header = records[0].cells;
            for (int r = 1; r < records.Count; r++)
            {
                List<string> cells = records[r].cells;
                if (cells.Count == 1 && cells[0].Length == 0)
                {
                    continue;
                }
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < header.Count; c++)
                {
                    string name = header[c].Trim();
                    if (name.Length > 0 && !map.ContainsKey(name))
                    {
                        map[name] = c < cells.Count ? cells[c].Trim() : "";
                    }
                }
                rows.Add(new CsvRow(map, records[r].line));
            }
            return rows;
        }

        private static List<(List<string>, int)> ReadRecords(string text)
        {
            var records = new List<(List<string>, int)>();
            var cells = new List<string>();
            var cell = new StringBuilder();
            bool inQuotes = false;
            int line = 1;
            int recordLine = 1;
            int start = text.Length > 0 && text[0] == '﻿' ? 1 : 0;

            for (int i = start; i < text.Length; i++)
            {
                char ch = text[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        if (ch == '\n')
                        {
                            line++;
                        }
                        if (ch != '\r')
                        {
                            cell.Append(ch);
                        }
                    }
                    continue;
                }

                switch (ch)
                {
                    case '"':
                        inQuotes = true;
                        break;
                    case ',':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        break;
                    case '\r':
                        break;
                    case '\n':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        records.Add((cells, recordLine));
                        cells = new List<string>();
                        line++;
                        recordLine = line;
                        break;
                    default:
                        cell.Append(ch);
                        break;
                }
            }

            if (cell.Length > 0 || cells.Count > 0)
            {
                cells.Add(cell.ToString());
                records.Add((cells, recordLine));
            }
            return records;
        }
    }
}
