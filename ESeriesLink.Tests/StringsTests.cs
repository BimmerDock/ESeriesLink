using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ESeriesLink.Localization;

namespace ESeriesLink.Tests;

public partial class StringsTests
{
    [Fact]
    public void Every_key_is_unique_and_translated()
    {
        var all = Strings.All.ToList();
        Assert.Equal(all.Count, all.Select(e => e.Key).Distinct().Count());
        Assert.All(all, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.En), e.Key);
            Assert.False(string.IsNullOrWhiteSpace(e.Hu), e.Key);
            // The same placeholders in both languages
            Assert.Equal(Placeholders(e.En), Placeholders(e.Hu));
        });
    }

    [Fact]
    public void Every_key_used_in_the_app_exists()
    {
        string app = Path.Combine(SourceFolder(), "..", "ESeriesLink");
        var used = new SortedSet<string>();
        foreach (string file in Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
                     .Where(f => (f.EndsWith(".xaml") || f.EndsWith(".cs")) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
        {
            // The texts themselves (and the examples in Loc's comments) are not uses
            if (file.Contains($"{Path.DirectorySeparatorChar}Localization{Path.DirectorySeparatorChar}"))
                continue;
            string text = File.ReadAllText(file);
            foreach (Match m in XamlKey().Matches(text))
                used.Add(m.Groups[1].Value);
            foreach (Match m in CodeKey().Matches(text))
            {
                // "Device.Status." + status: put together below
                if (!m.Groups[1].Value.EndsWith('.'))
                    used.Add(m.Groups[1].Value);
            }
        }
        // Keys put together in code
        foreach (string status in Enum.GetNames<ViewModels.DeviceStatus>())
        {
            used.Add("Device.Status." + status);
            if (status != "Silent")
                used.Add("Device.Hint." + status);
        }

        Assert.NotEmpty(used);
        Assert.Equal([], used.Where(k => !Strings.Table.ContainsKey(k)).ToArray());
    }

    static string[] Placeholders(string text) => Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Distinct().Order().ToArray();

    static string SourceFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex(@"\{l:T ([\w.]+)\}")]
    private static partial Regex XamlKey();

    // Every string literal shaped like a key of one of the areas
    [GeneratedRegex(@"""((?:App|Nav|Shell|Common|Update|Error|Exit|Devices?|Activity|Network|Settings|About)\.[\w.]+)""")]
    private static partial Regex CodeKey();
}
