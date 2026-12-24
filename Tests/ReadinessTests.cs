using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class ReadinessTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private string Protocol => AcceptanceRun.Location(_dir.Path);
    private string Html => Path.Combine(_dir.Path,"report.html");
    public void Dispose() => _dir.Dispose();

    [Fact]
    public void MatrixCoversNineCasesAndAllRequirements()
    {
        Assert.Equal(Enumerable.Range(1,9),AcceptanceRun.Steps.Select(s => s.Id));
        for (int n = 1; n <= 12; n++)
            Assert.Contains(AcceptanceRun.Steps,s => s.Requirements.Split(", ").Contains($"Ф-{n:00}"));
    }

    [Fact]
    public void NoFileMeansNoPassedChecks()
    {
        var run = AcceptanceRun.Load(Protocol);
        Assert.Equal(9,run.Pending);
        Assert.False(run.Dirty);
        Assert.False(Directory.Exists(Path.GetDirectoryName(Protocol)));
    }

    [Fact]
    public void PersistedResultsRemainEditableAfterRestart()
    {
        var run = new AcceptanceRun();
        run.Set(6,Verdict.Failed,"нет сети");
        run.Set(8,Verdict.Pending,"цвет часов");
        run.Set(1,Verdict.Passed,"");
        Assert.True(run.Dirty);
        run.Save(Protocol);
        Assert.False(run.Dirty);
        var next = AcceptanceRun.Load(Protocol);
        Assert.Equal(1,next.Passed);
        Assert.Equal(1,next.Failed);
        Assert.Equal(7,next.Pending);
        Assert.Equal(run[6],next[6]);
        Assert.Equal("цвет часов",next[8].Note);
        next.Set(6,Verdict.Passed,"проверено");
        next.Save(Protocol);
        Assert.Equal(2,AcceptanceRun.Load(Protocol).Passed);
    }

    [Fact]
    public void IdenticalInputDoesNotChangeTimestamp()
    {
        var run = new AcceptanceRun();
        run.Set(4,Verdict.Passed,"есть снег");
        run.Save(Protocol);
        var previous = run[4];
        run.Set(4,Verdict.Passed,"есть снег");
        Assert.Same(previous,run[4]);
        Assert.False(run.Dirty);
    }

    [Fact]
    public void InvalidInputCannotChangeACheck()
    {
        var run = new AcceptanceRun();
        Assert.Throws<ArgumentException>(() => run.Set(1,(Verdict)7,""));
        Assert.Throws<ArgumentException>(() => run.Set(10,Verdict.Passed,""));
        Assert.Throws<ArgumentException>(() => run.Set(1,Verdict.Passed,new string('X',AcceptanceRun.Limit+1)));
        Assert.False(run.Dirty);
    }

    [Theory]
    [InlineData("build")]
    [InlineData("duplicate")]
    [InlineData("missing")]
    [InlineData("id")]
    [InlineData("status")]
    [InlineData("unobserved")]
    [InlineData("version")]
    [InlineData("long")]
    [InlineData("null")]
    public void RejectsMalformedProtocolWithoutOverwritingIt(string defect)
    {
        new AcceptanceRun().Save(Protocol);
        var doc = JsonNode.Parse(File.ReadAllText(Protocol))!.AsObject();
        var rows = doc["Rows"]!.AsArray();
        switch (defect)
        {
            case "build": doc["Build"] = "previous"; break;
            case "duplicate": rows[1]!["Id"] = 1; break;
            case "missing": rows.RemoveAt(2); break;
            case "id": rows[0]!["Id"] = 100; break;
            case "status": rows[1]!["Status"] = 7; break;
            case "unobserved": rows[0]!["Status"] = 1; break;
            case "version": doc["Version"] = 99; break;
            case "long": rows[1]!["Note"] = new string('a',601); break;
            case "null": rows[1] = null; break;
        }
        var original = doc.ToJsonString();
        File.WriteAllText(Protocol,original);
        Assert.Throws<InvalidDataException>(() => AcceptanceRun.Load(Protocol));
        Assert.Equal(original,File.ReadAllText(Protocol));
    }

    [Fact]
    public void RejectsLargeOrBrokenJson()
    {
        new AcceptanceRun().Save(Protocol);
        File.WriteAllText(Protocol,"{");
        Assert.ThrowsAny<JsonException>(() => AcceptanceRun.Load(Protocol));
        File.WriteAllBytes(Protocol,new byte[131073]);
        Assert.Throws<InvalidDataException>(() => AcceptanceRun.Load(Protocol));
    }

    [Fact]
    public void FailedSaveKeepsEditedState()
    {
        var run = new AcceptanceRun();
        run.Set(1,Verdict.Passed,"окно");
        var occupied = Path.Combine(_dir.Path,"blocked");
        File.WriteAllText(occupied,"unchanged");
        Assert.ThrowsAny<IOException>(() => run.Save(Path.Combine(occupied,"data.json")));
        Assert.True(run.Dirty);
        Assert.Equal("unchanged",File.ReadAllText(occupied));
    }

    [Fact]
    public void ExportEscapesTextAndDoesNotCertifyAnything()
    {
        var run = new AcceptanceRun();
        run.Set(6,Verdict.Pending,"<script>alert(1)</script>");
        run.Export(Html,[new("A & B","<b>test</b>",true)],DateTimeOffset.Now);
        var html = File.ReadAllText(Html);
        Assert.Contains("&lt;script&gt;",html);
        Assert.Contains("&lt;b&gt;",html);
        Assert.Contains("A &amp; B",html);
        Assert.DoesNotContain("<script",html);
        Assert.DoesNotContain(_dir.Path,html);
        Assert.Equal(9,run.Pending);
        Assert.True(run.Dirty);
    }

    [Fact]
    public void WorksWithoutDiagnostics()
    {
        new AcceptanceRun().Export(Html,[],null);
        Assert.Contains("Не выполнялась.",File.ReadAllText(Html));
    }

    [Fact]
    public void HtmlCannotOverwriteProject()
    {
        var path = Path.Combine(_dir.Path,"settings.json");
        File.WriteAllText(path,"original");
        Assert.Throws<InvalidDataException>(() => new AcceptanceRun().Export(path,[],null));
        Assert.Equal("original",File.ReadAllText(path));
    }

    [Fact]
    public void ProbeDoesNotCreateBackupDirectory()
    {
        Assert.False(Readiness.Backup(_dir.Path).Attention);
        Assert.False(Directory.Exists(new WallpaperStore(_dir.Path).Folder));
    }

    [Fact]
    public void SolidColorHasNoFileDependency()
    {
        var store = new WallpaperStore(_dir.Path);
        using var guard = store.Lock();
        var backup = store.Capture(new WallpaperState("",WallpaperPosition.Fill,0x446682));
        store.Save(new(1,backup,null,null,null,null));
        Assert.False(Readiness.Backup(_dir.Path).Attention);
    }

    [Theory]
    [InlineData("matching",false)]
    [InlineData("deleted",true)]
    [InlineData("tampered",true)]
    [InlineData("pending",true)]
    [InlineData("original-gone",false)]
    public void ChecksTheCopyIndependentlyOfOriginal(string state, bool warning)
    {
        var store = new WallpaperStore(_dir.Path);
        using var guard = store.Lock();
        var source = Path.Combine(_dir.Path,"image.jpg");
        File.WriteAllText(source,"sample");
        var backup = store.Capture(new WallpaperState(source,WallpaperPosition.Fit));
        store.Save(new(1,backup,state == "pending" ? backup : null,null,null,null));
        if (state == "deleted") File.Delete(backup.CopyPath);
        if (state == "tampered") File.WriteAllText(backup.CopyPath,"changed");
        if (state == "original-gone") File.Delete(source);
        var journal = File.ReadAllText(store.JournalPath);
        Assert.Equal(warning,Readiness.Backup(_dir.Path).Attention);
        Assert.Equal(journal,File.ReadAllText(store.JournalPath));
    }
}
