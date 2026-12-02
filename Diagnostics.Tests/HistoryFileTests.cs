using Xunit;

namespace Diagnostics.Tests;

public sealed class HistoryFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "diagnostics-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private string File_ => Path.Combine(_folder, "player", "history.txt");

    private static ConsoleModel Make()
    {
        var registry = new Registry();
        registry.Add(new Setting<int>("render.scale", "The share of the window.", 1));
        return new ConsoleModel(registry);
    }

    [Fact]
    public void The_History_Is_Written_At_Exit_And_Read_At_Start_And_The_Arrows_Recall_It()
    {
        var first = Make();
        var file = new HistoryFile(File_);
        file.Read(first);
        Assert.Empty(first.History);
        Assert.False(file.Write(first));
        Assert.False(File.Exists(File_));

        first.Submit("render.scale 2");
        first.Submit("help");
        first.Submit("help");
        Assert.True(file.Write(first));
        Assert.False(file.Write(first));
        Assert.Equal("render.scale 2\nhelp\n", File.ReadAllText(File_));
        Assert.False(File.Exists(File_ + ".tmp"));

        // A later run reads the lines before its own, and the up arrow recalls the newest.
        var second = Make();
        var again = new HistoryFile(File_);
        again.Read(second);
        Assert.Equal(["render.scale 2", "help"], second.History);
        second.Submit("render.scale 3");
        second.Edit("");
        second.Navigate(-1);
        Assert.Equal("render.scale 3", second.Typed);
        again.Dispose();

        // Disposing wrote the line entered, and the file stops writing after it.
        Assert.Equal("render.scale 2\nhelp\nrender.scale 3\n", File.ReadAllText(File_));
        second.Submit("late");
        Assert.False(again.Write(second));
        Assert.Equal("render.scale 2\nhelp\nrender.scale 3\n", File.ReadAllText(File_));
    }

    [Fact]
    public void The_File_Holds_The_Newest_Hundred_Lines_And_Reads_Only_Lines()
    {
        var console = Make();
        for (var i = 0; i < 130; i++) console.Submit("render.scale " + i);
        Assert.Equal(100, console.History.Count);
        using (var file = new HistoryFile(File_))
        {
            file.Read(console);
            Assert.True(file.Write(console));
        }

        Assert.Equal(100, File.ReadAllLines(File_).Length);
        Assert.Equal("render.scale 30", File.ReadAllLines(File_)[0]);

        // A file of more lines than a hundred, with blanks and a repeat and the lines of both
        // line ends, keeps the newest hundred of its lines and the lines entered after them.
        File.WriteAllText(File_, string.Join("\r\n", Enumerable.Range(0, 150).Select(i => i % 10 == 0 ? "" : "  line " + i + (i == 5 ? "\nsplit" : ""))) + "\r\nline 149\r\n");
        var third = Make();
        third.Submit("last");
        new HistoryFile(File_).Read(third);
        Assert.Equal(100, third.History.Count);
        Assert.Equal("last", third.History[^1]);
        Assert.Equal("line 149", third.History[^2]);
        Assert.DoesNotContain("", third.History);
        Assert.Equal(1, third.History.Count(line => line == "line 149"));
    }

    [Fact]
    public void A_Line_With_A_Line_End_Is_Written_As_One_Line_And_A_Failed_Write_Is_Told_At_Exit()
    {
        var console = Make();
        console.Submit("help\nrender.scale");
        Assert.Equal("help render.scale\n", HistoryFile.Text(console));

        // A folder where the file belongs makes the write fail, which the exit tells, not throws.
        Directory.CreateDirectory(File_);
        var told = new List<string>();
        var file = new HistoryFile(File_);
        file.Trouble += told.Add;
        file.Read(console);
        Assert.ThrowsAny<Exception>(() => file.Write(console));
        file.Dispose();
        Assert.Single(told);
        Assert.Contains("history.txt is not written", told[0]);
    }

    [Fact]
    public void A_Game_Has_Its_History_Beside_Its_Settings()
    {
        var history = HistoryFile.For("Lantern");
        var settings = SettingsFile.For("Lantern");
        Assert.Equal("history.txt", Path.GetFileName(history.Path));
        Assert.Equal(Path.GetDirectoryName(settings.Path), Path.GetDirectoryName(history.Path));
        Assert.Throws<ArgumentException>(() => HistoryFile.For(" "));
    }
}
