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
            if (trimmed.StartsWith('('))
            {
                string inner = trimmed.EndsWith(')') ? trimmed[1..^1] : trimmed[1..];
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

    /// <summary>
    /// Builds an attribute list (used by the simulator); reserved characters of the values are escaped. An empty
    /// <paramref name="separator"/> gives the comma-less list of the ICOM Next's <c>bmw-vci</c>.
    /// </summary>
    public static string Format(IEnumerable<SlpAttribute> attributes, string separator = ",") =>
        string.Join(separator, attributes.Select(a => a.Value == null ? Escape(a.Name) : $"({Escape(a.Name)}={EscapeValue(a.Value)})"));

    /// <summary>
    /// The items of the list: every top-level <c>(…)</c> group is one attribute, whether a comma follows it or not, and text
    /// between them up to a comma or a parenthesis is a keyword.
    /// </summary>
    /// <remarks>
    /// The ICOM Next sends the attributes of <c>bmw-vci</c> without the commas SLP requires between them:
    /// <c>(DevClass=BMW-VCI)(FirmwareRev=126)(MacAddress=…)</c>. The ITool Radar reads that too.
    /// </remarks>
    static IEnumerable<string> SplitTopLevel(string list)
    {
        int i = 0;
        while (i < list.Length)
        {
            char c = list[i];
            if (c == ',' || char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c == '(')
            {
                // Up to the matching parenthesis; a group that is never closed runs to the end
                int depth = 0, start = i;
                for (; i < list.Length; i++)
                {
                    if (list[i] == '(')
                        depth++;
                    else if (list[i] == ')' && --depth == 0)
                        break;
                }
                i = Math.Min(i + 1, list.Length);
                yield return list[start..i];
            }
            else
            {
                int start = i;
                while (i < list.Length && list[i] != ',' && list[i] != '(')
                    i++;
                yield return list[start..i];
            }
        }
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
