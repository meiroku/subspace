using System.Text;
using System.Text.RegularExpressions;

namespace Subspace.Cli.Configuration;

/// <summary>
/// Simple TOML parser for the subset used in Subspace config files.
/// Supports: key = value, [section], [[array-of-tables]], strings, numbers, booleans, arrays.
/// </summary>
public class SimpleTomlParser
{
    public class TomlDocument
    {
        public Dictionary<string, object> Root { get; } = new();
        public Dictionary<string, Dictionary<string, object>> Sections { get; } = new();
        public Dictionary<string, List<Dictionary<string, object>>> ArraySections { get; } = new();
    }

    public static TomlDocument Parse(string content)
    {
        var doc = new TomlDocument();
        var lines = content.Split('\n');
        var currentSection = ""; // empty means root
        var currentArraySection = "";
        var currentArrayIndex = -1;

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();

            // Skip empty lines and comments
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                continue;

            // Section header [section]
            var sectionMatch = Regex.Match(line, @"^\[([^\[\]]+)\]$");
            if (sectionMatch.Success)
            {
                currentSection = sectionMatch.Groups[1].Value;
                currentArraySection = "";
                currentArrayIndex = -1;
                if (!doc.Sections.ContainsKey(currentSection))
                    doc.Sections[currentSection] = new Dictionary<string, object>();
                continue;
            }

            // Array section header [[array]]
            var arraySectionMatch = Regex.Match(line, @"^\[\[([^\[\]]+)\]\]$");
            if (arraySectionMatch.Success)
            {
                currentArraySection = arraySectionMatch.Groups[1].Value;
                currentSection = "";
                if (!doc.ArraySections.ContainsKey(currentArraySection))
                    doc.ArraySections[currentArraySection] = new List<Dictionary<string, object>>();
                doc.ArraySections[currentArraySection].Add(new Dictionary<string, object>());
                currentArrayIndex = doc.ArraySections[currentArraySection].Count - 1;
                continue;
            }

            // Key = value
            var keyValueMatch = Regex.Match(line, @"^([a-zA-Z0-9_\.]+)\s*=\s*(.+)$");
            if (keyValueMatch.Success)
            {
                var key = keyValueMatch.Groups[1].Value;
                var valueStr = keyValueMatch.Groups[2].Value.Trim();
                var value = ParseValue(valueStr);

                if (currentArraySection != "" && currentArrayIndex >= 0)
                {
                    doc.ArraySections[currentArraySection][currentArrayIndex][key] = value;
                }
                else if (currentSection != "")
                {
                    doc.Sections[currentSection][key] = value;
                }
                else
                {
                    doc.Root[key] = value;
                }
            }
        }

        return doc;
    }

    private static object ParseValue(string valueStr)
    {
        // Remove trailing comments
        var commentIndex = valueStr.IndexOf(" #");
        if (commentIndex >= 0)
            valueStr = valueStr.Substring(0, commentIndex).Trim();

        // String
        if (valueStr.StartsWith("\"") && valueStr.EndsWith("\""))
            return valueStr.Substring(1, valueStr.Length - 2);

        if (valueStr.StartsWith("'") && valueStr.EndsWith("'"))
            return valueStr.Substring(1, valueStr.Length - 2);

        // Boolean
        if (valueStr == "true") return true;
        if (valueStr == "false") return false;

        // Array
        if (valueStr.StartsWith("[") && valueStr.EndsWith("]"))
        {
            var inner = valueStr.Substring(1, valueStr.Length - 2).Trim();
            if (string.IsNullOrWhiteSpace(inner))
                return new List<object>();
            var items = inner.Split(',')
                .Select(s => ParseValue(s.Trim()))
                .ToList();
            return items;
        }

        // Inline table
        if (valueStr.StartsWith("{") && valueStr.EndsWith("}"))
        {
            var inner = valueStr.Substring(1, valueStr.Length - 2).Trim();
            var dict = new Dictionary<string, object>();
            if (!string.IsNullOrWhiteSpace(inner))
            {
                foreach (var pair in inner.Split(','))
                {
                    var kv = pair.Split('=');
                    if (kv.Length == 2)
                    {
                        dict[kv[0].Trim()] = ParseValue(kv[1].Trim());
                    }
                }
            }
            return dict;
        }

        // Number
        if (int.TryParse(valueStr, out var intVal)) return intVal;
        if (double.TryParse(valueStr, out var doubleVal)) return doubleVal;

        // Date/time (simplified)
        if (Regex.IsMatch(valueStr, @"^\d{4}-\d{2}-\d{2}"))
            return valueStr;

        return valueStr;
    }

    public static string ToToml(TomlDocument doc)
    {
        var sb = new StringBuilder();

        // Root keys
        foreach (var kv in doc.Root)
        {
            sb.AppendLine($"{kv.Key} = {FormatValue(kv.Value)}");
        }
        if (doc.Root.Count > 0 && (doc.Sections.Count > 0 || doc.ArraySections.Count > 0))
            sb.AppendLine();

        // Sections
        foreach (var section in doc.Sections)
        {
            sb.AppendLine($"[{section.Key}]");
            foreach (var kv in section.Value)
            {
                sb.AppendLine($"{kv.Key} = {FormatValue(kv.Value)}");
            }
            sb.AppendLine();
        }

        // Array sections
        foreach (var arraySection in doc.ArraySections)
        {
            foreach (var item in arraySection.Value)
            {
                sb.AppendLine($"[[{arraySection.Key}]]");
                foreach (var kv in item)
                {
                    sb.AppendLine($"{kv.Key} = {FormatValue(kv.Value)}");
                }
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    private static string FormatValue(object value)
    {
        return value switch
        {
            string s => $"\"{s}\"",
            bool b => b ? "true" : "false",
            int i => i.ToString(),
            double d => d.ToString(),
            List<object> list => "[" + string.Join(", ", list.Select(FormatValue)) + "]",
            Dictionary<string, object> dict => "{" + string.Join(", ", dict.Select(kv => $"{kv.Key} = {FormatValue(kv.Value)}")) + "}",
            _ => value.ToString() ?? "\"\""
        };
    }
}
