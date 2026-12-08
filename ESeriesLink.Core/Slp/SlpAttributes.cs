using System.Globalization;
using System.Text;

namespace ESeriesLink.Core.Slp;

/// <summary>One attribute of an SLP service: a tag with a value, or a keyword (a tag alone, <see cref="Value"/> null).</summary>
public sealed record SlpAttribute(string Name, string? Value)
{
    public override string ToString() => Value == null ? Name : $"{Name}={Value}";
}

/// <summary>
/// The attribute list of SLP (RFC 2608, 5.): <c>(tag=value),(tag=value),keyword</c>. Reserved characters are escaped as
/// a backslash and two hex digits (<c>\2C</c> for a comma).
/// </summary>
/// <remarks>
/// SLP would split a value at its commas into several values. The ICOM does not escape commas in free text
/// (<c>description=ICOM, I + ME-Actia, IR11643F</c>), so the value is kept as one string, like the ITool Radar shows it.
/// </remarks>
public static class SlpAttributes
{
    public static IReadOnlyList<SlpAttribute> Parse(string list)
    {
        var result = new List<SlpAttribute>();
        foreach (string item in SplitTopLevel(list))
        {
            string trimmed = item.Trim();
            if (trimmed.Length == 0)
                continue;
            if (trimmed.StartsWith('(') && trimmed.EndsWith(')'))
            {
                string inner = trimmed[1..^1];
                int eq = inner.IndexOf('=');
                if (eq < 0)
                    result.Add(new SlpAttribute(Unescape(inner.Trim()), null));
                else
                    result.Add(new SlpAttribute(Unescape(inner[..eq].Trim()), Unescape(inner[(eq + 1)..])));
            }
            else
            {
                result.Add(new SlpAttribute(Unescape(trimmed), null));
            }
        }
        return result;
    }

    /// <summary>Builds an attribute list (used by the simulator); reserved characters of the values are escaped.</summary>
    public static string Format(IEnumerable<SlpAttribute> attributes) =>
        string.Join(",", attributes.Select(a => a.Value == null ? Escape(a.Name) : $"({Escape(a.Name)}={EscapeValue(a.Value)})"));

    /// <summary>Splits at the commas that are not inside parentheses.</summary>
    static IEnumerable<string> SplitTopLevel(string list)
    {
        int depth = 0, start = 0;
        for (int i = 0; i < list.Length; i++)
        {
            switch (list[i])
            {
                case '(':
                    depth++;
                    break;
                case ')':
                    depth = Math.Max(0, depth - 1);
                    break;
                case ',' when depth == 0:
                    yield return list[start..i];
                    start = i + 1;
                    break;
            }
        }
        if (start < list.Length)
            yield return list[start..];
    }

    static string Unescape(string text)
    {
        if (!text.Contains('\\'))
            return text;
        var bytes = new List<byte>();
        var result = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 2 < text.Length
                && byte.TryParse(text.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                bytes.Add(b);
                i += 2;
                continue;
            }
            Flush();
            result.Append(text[i]);
        }
        Flush();
        return result.ToString();

        void Flush()
        {
            if (bytes.Count == 0)
                return;
            result.Append(Encoding.UTF8.GetString(bytes.ToArray()));
            bytes.Clear();
        }
    }

    // Reserved in tags and values: ( ) , \ ! < = > ~ and control characters; * is reserved in tags only
    const string ReservedInValue = "(),\\!<=>~";

    static string EscapeValue(string value) => EscapeWith(value, ReservedInValue);

    static string Escape(string tag) => EscapeWith(tag, ReservedInValue + "*");

    static string EscapeWith(string text, string reserved)
    {
        var result = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (reserved.Contains(c) || c < 0x20)
                result.Append('\\').Append(((int)c).ToString("X2", CultureInfo.InvariantCulture));
            else
                result.Append(c);
        }
        return result.ToString();
    }
}
