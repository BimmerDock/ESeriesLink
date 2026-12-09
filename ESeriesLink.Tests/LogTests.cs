using ESeriesLink.Services;
using Xunit;

namespace ESeriesLink.Tests;

public class LogTests
{
    [Fact]
    public void Day_files_older_than_the_limit_are_removed_others_stay()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "LinkLogTests_" + Guid.NewGuid().ToString("N")));
        try
        {
            foreach (var name in new[] { "ESeriesLink_2026-10-01.log", "ESeriesLink_2026-11-08.log", "ESeriesLink_2026-11-09.log",
                         "ESeriesLink_2026-12-09.log", "ESeriesLink_broken.log", "notes.txt" })
                File.WriteAllText(Path.Combine(folder.FullName, name), "x");

            int removed = Log.RemoveOld(folder, new DateTime(2026, 11, 9, 15, 0, 0));

            Assert.Equal(2, removed);
            Assert.Equal(["ESeriesLink_2026-11-09.log", "ESeriesLink_2026-12-09.log", "ESeriesLink_broken.log", "notes.txt"],
                folder.GetFiles().Select(f => f.Name).Order());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
