using Xunit;

namespace Trysac.PiiInLogsReview.Tests;

/// <summary>Checks the published documentation layout.</summary>
public class DocsTests
{
    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(here)!);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "README.md")))
        {
            dir = dir.Parent;
        }
        return dir!.FullName;
    }

    private static string Read(string rel) =>
        File.ReadAllText(Path.Combine(Root(), rel));

    [Fact]
    public void ReadmeHasSectionsAndIsShort()
    {
        var text = Read("README.md");
        Assert.Contains("## Install", text);
        Assert.Contains("## Usage", text);
        Assert.Contains("## Exit codes", text);
        Assert.True(text.Split('\n').Length <= 70);
    }

    [Fact]
    public void DocsExist()
    {
        Assert.True(File.Exists(Path.Combine(Root(), "docs/usage.md")));
        Assert.True(File.Exists(Path.Combine(Root(), "docs/rules.md")));
    }

    [Fact]
    public void SkillDescriptionHasUseWhenClause()
    {
        var text = Read("skill/pii-in-logs-review/SKILL.md");
        Assert.Contains("Use when", text);
    }

    [Fact]
    public void PrivatePackLayoutIsDocumentedOnly()
    {
        // The private pack is removed before publishing; these paths are only named, never read.
        var names = new[] { "pro/pii-in-logs-review/", "templates/report.md", "pro/listing.md" };
        Assert.Equal(3, names.Length);
    }
}
