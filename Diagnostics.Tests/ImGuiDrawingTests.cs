using ImGuiNET;
using Xunit;

namespace Diagnostics.Tests;

/// <summary>
/// The console and the panel drawn with ImGui into a picture on the CPU, and steered through
/// ImGui's own keys. ImGui's context is one for the process, so every fact that draws is in this
/// class, whose facts run one after another.
/// </summary>
public sealed class ImGuiDrawingTests
{
    private enum Quality { Low, Medium, High }

    private static Registry Make()
    {
        var registry = new Registry();
        registry.Add(new Setting<bool>("render.vsync", "Whether a frame waits for the display.", true));
        registry.Add(new Setting<float>("render.scale", "The share of the window's size a frame is drawn at.", 1) { Low = 0.5, High = 2, Step = 0.25 });
        registry.Add(new Setting<Quality>("render.quality", "How fine the frame is drawn.", Quality.Medium));
        registry.Add(new Setting<bool>("render.meshlets", "Whether meshes are drawn as meshlets.", false) { AtNextStart = true });
        registry.Add(new Setting<int>("sound.voices", "How many sounds play at once.", 32) { Low = 1, High = 64 });
        registry.Add(new Command("entity.count", "Counts the scene's entities.", "entity.count [<kind>]", _ => new Answer("7 entities")));
        return registry;
    }

    // The folder the pictures go to where the environment names one, a day's folder of the dump.
    private static void Keep(ImGuiFrames frames, string name)
    {
        if (Environment.GetEnvironmentVariable("DIAGNOSTICS_PICTURES") is { Length: > 0 } folder)
            ImGuiFrames.WritePng(Path.Combine(folder, name), frames.Picture, frames.Width, frames.Height);
    }

    [Fact]
    public void A_Closed_Console_And_Panel_Draw_Nothing_And_Open_Ones_Draw()
    {
        var registry = Make();
        var (console, panel) = (new ConsoleModel(registry), new PanelModel(registry));
        var (drawnConsole, drawnPanel) = (new ImGuiConsole(console), new ImGuiPanel(panel));
        using var frames = new ImGuiFrames(960, 540);
        void Draw()
        {
            drawnConsole.Draw(frames.Size);
            drawnPanel.Draw(frames.Size);
        }

        frames.Frame(Draw);
        Assert.Equal((0, 0), (frames.Vertices, frames.Drawn()));

        console.Open = true;
        frames.Frame(Draw);
        var consoleAlone = frames.Drawn();
        Assert.True(frames.Vertices > 0 && consoleAlone > 1000, $"{frames.Vertices} vertices and {consoleAlone} pixels");

        // The console stands in the top 40% of the window and nowhere under it.
        var below = Enumerable.Range((int)(540 * 0.4f) + 1, 540 - (int)(540 * 0.4f) - 1)
            .Sum(y => Enumerable.Range(0, 960).Count(x => frames.Picture[(y * 960 + x) * 4] != 255));
        Assert.Equal(0, below);

        // A window sized to what it holds is measured in its first frame and drawn from its second.
        console.Open = false;
        panel.Open = true;
        frames.Frame(Draw);
        frames.Frame(Draw);
        Assert.True(frames.Drawn() > 1000, $"{frames.Drawn()} pixels");
    }

    [Fact]
    public void A_Line_Typed_Into_The_Console_Is_Completed_Submitted_And_Recalled()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);

        // The field takes the keyboard as the console opens.
        frames.Frame(Draw);
        frames.Frame(Draw);
        Assert.True(drawn.Typing);

        // The player's edit shows the popup and the ghost, and Tab fills the selected candidate.
        frames.Type("render.v", Draw);
        Assert.Equal(("render.v", true, "sync"), (console.Typed, console.PopupShown, console.Ghost));
        frames.Tap(ImGuiKey.Tab, Draw);
        Assert.Equal(("render.vsync ", false), (console.Typed, console.PopupShown));
        frames.Type("off", Draw);
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.Equal(["render.vsync off"], console.History);
        Assert.Equal("off", registry.FindSetting("render.vsync")!.Text);
        Assert.Equal("", console.Typed);

        // The field has the keyboard again, and with no popup up brings the line back.
        frames.Frame(Draw);
        Assert.True(drawn.Typing);
        frames.Tap(ImGuiKey.UpArrow, Draw);
        Assert.Equal("render.vsync off", console.Typed);
        Assert.False(console.PopupShown);
    }

    [Fact]
    public void While_The_Popup_Shows_The_Arrows_Move_Its_Selection_And_Tab_Fills_It()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);

        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Type("render.s", Draw);
        Assert.Equal(["render.scale"], console.Candidates);
        frames.Type("c", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);

        // The popup is a box above the field and the ghost follows the text, so the frame with
        // the popup hidden, the same line set by the program, differs from it in many pixels.
        var shown = frames.Picture.ToArray();
        console.Typed = "render.sc";
        frames.Frame(Draw);
        var differing = Enumerable.Range(0, shown.Length / 4).Count(i => !shown.AsSpan(i * 4, 4).SequenceEqual(frames.Picture.AsSpan(i * 4, 4)));
        Assert.True(differing > 800, $"{differing} pixels differ with the popup hidden");
        console.Edit("render.s");
        console.Edit("render.sc");
        frames.Frame(Draw);

        // Up moves the selection, which wraps on to the one candidate, and recalls no line though
        // the history holds one.
        console.Submit("render.vsync");
        frames.Tap(ImGuiKey.UpArrow, Draw);
        Assert.Equal(("render.sc", 0), (console.Typed, console.SelectedIndex));
        frames.Tap(ImGuiKey.DownArrow, Draw);
        Assert.Equal("render.sc", console.Typed);

        // Tab fills the candidate and hides the popup.
        frames.Tap(ImGuiKey.Tab, Draw);
        Assert.Equal(("render.scale ", false), (console.Typed, console.PopupShown));
    }

    [Fact]
    public void A_Long_Page_Shows_What_Fits_The_Window_And_Keeps_The_Selected_Row_In_It_By_Keys_And_Pad()
    {
        var registry = new Registry();
        var panel = new PanelModel(registry) { Open = true };
        for (var i = 0; i < 30; i++) panel.Root.AddAction($"Row {i}", "nothing");
        var drawn = new ImGuiPanel(panel);
        using var frames = new ImGuiFrames(640, 240);
        void Draw() => drawn.Draw(frames.Size);

        frames.Frame(Draw);
        frames.Frame(Draw);
        var visible = panel.Visible;
        Assert.InRange(visible, 3, 29);

        // Down by the keys and by the pad's direction alike, the selected row always in the window.
        foreach (var key in new[] { ImGuiKey.DownArrow, ImGuiKey.GamepadDpadDown })
            for (var i = 0; i < 12; i++)
            {
                frames.Tap(key, Draw);
                Assert.InRange(panel.Selected, panel.Top, panel.Top + visible - 1);
            }

        Assert.Equal(24, panel.Selected);
        Assert.Equal(24 - visible + 1, panel.Top);
        foreach (var key in new[] { ImGuiKey.UpArrow, ImGuiKey.GamepadDpadUp })
            for (var i = 0; i < 24; i++)
            {
                frames.Tap(key, Draw);
                Assert.InRange(panel.Selected, panel.Top, panel.Top + visible - 1);
            }

        Assert.Equal((0, 0), (panel.Selected, panel.Top));
    }

    [Fact]
    public void A_Text_Rows_Field_Is_Typed_Into_And_Enter_Writes_The_Setting_While_Escape_Puts_It_Away()
    {
        var registry = new Registry();
        var title = new Setting<string>("window.title", "The title.", "Game", apply: value => value.Length > 8 ? "No more than 8 characters." : null);
        registry.Add(title);
        registry.Add(new Setting<bool>("window.vsync", "Whether a frame waits.", true));
        var panel = new PanelModel(registry) { Open = true };
        var drawn = new ImGuiPanel(panel);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);

        frames.Frame(Draw);
        frames.Tap(ImGuiKey.Enter, Draw);
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.Equal("Game", panel.Editing);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // The Enter that opened the field did not set it, the field opens with its text selected
        // as ImGui's keyboard focus does, and what is typed goes to the model.
        Assert.Equal("Game", title.Value);
        Assert.True(ImGui.GetIO().WantTextInput);
        frames.Type("Gamer", Draw);
        Assert.Equal("Gamer", panel.Editing);
        Assert.Equal("Game", title.Value);
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.Equal(("Gamer", null), (title.Value, panel.Editing));

        // A refused text stays in the field, and Escape puts the field away with nothing written.
        frames.Tap(ImGuiKey.Enter, Draw);
        frames.Frame(Draw);
        frames.Type("Far too long", Draw);
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.Equal(("Far too long", "Gamer"), (panel.Editing, title.Value));
        Assert.Equal(Answer.Refused, panel.Answer?.Code);
        frames.Tap(ImGuiKey.Escape, Draw);
        Assert.Equal((null, "Gamer", "window"), (panel.Editing, title.Value, panel.Title));
    }

    [Fact]
    public void The_Panel_Is_Steered_By_ImGuis_Arrows_Enter_And_Escape()
    {
        var registry = Make();
        var panel = new PanelModel(registry) { Open = true };
        panel.Root.AddText("Game").AddAction("Count the entities", "entity.count");
        var drawn = new ImGuiPanel(panel);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);

        frames.Frame(Draw);
        Keep(frames, "panel-first-page.png");
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.Equal("render", panel.Title);
        frames.Tap(ImGuiKey.RightArrow, Draw);
        frames.Tap(ImGuiKey.DownArrow, Draw);
        frames.Tap(ImGuiKey.DownArrow, Draw);
        frames.Tap(ImGuiKey.RightArrow, Draw);
        Assert.Equal(["on", "Medium", "1.25", "on"], panel.Rows.Select(row => row.Value));
        Assert.Equal(2, panel.Selected);
        Keep(frames, "panel-render-page.png");

        // A pad's lower face button accepts and its right one goes back, as Enter and Escape do.
        frames.Tap(ImGuiKey.GamepadFaceRight, Draw);
        Assert.Equal("Settings", panel.Title);
        frames.Tap(ImGuiKey.Escape, Draw);
        Assert.False(panel.Open);
        frames.Frame(Draw);
        Assert.Equal(0, frames.Vertices);

        // A host that steers the model itself turns the reading off.
        panel.Open = true;
        drawn.ReadsKeys = false;
        frames.Tap(ImGuiKey.DownArrow, Draw);
        Assert.Equal(0, panel.Selected);
    }

    [Fact]
    public void The_Panel_Is_Drawn_On_A_Long_Page_At_Its_Reset_Row_And_With_A_Text_Field_For_Pictures()
    {
        var registry = Make();
        foreach (var group in new[] { "audio", "input", "network", "window", "ui", "world", "physics", "debug" })
            registry.Add(new Setting<bool>($"{group}.enabled", "Whether the group is on.", true));
        var panel = new PanelModel(registry) { Open = true };
        var drawn = new ImGuiPanel(panel);
        using var frames = new ImGuiFrames(640, 360);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // The first page is longer than the window, and the foot row is reached by the arrows, the
        // window following it so the place shows which rows of how many are drawn.
        var rows = panel.Rows.Count;
        Assert.True(panel.Visible < rows, $"{panel.Visible} of {rows} rows");
        for (var i = 1; i < rows; i++) frames.Tap(ImGuiKey.DownArrow, Draw);
        Assert.Equal("Reset all settings", panel.Rows[panel.Selected].Label);
        Keep(frames, "panel-long-page.png");

        // A text setting's row open in its field, with the text typed over the selected one.
        var title = new Setting<string>("window.title", "The title.", "Game");
        var texts = new Registry();
        texts.Add(title);
        texts.Add(new Setting<bool>("window.vsync", "Whether a frame waits.", true));
        var edited = new PanelModel(texts) { Open = true };
        var field = new ImGuiPanel(edited);
        using var other = new ImGuiFrames(640, 200);
        void DrawField() => field.Draw(other.Size);
        other.Frame(DrawField);
        other.Tap(ImGuiKey.Enter, DrawField);
        other.Tap(ImGuiKey.Enter, DrawField);
        other.Frame(DrawField);
        other.Frame(DrawField);
        other.Type("Lantern", DrawField);
        Assert.Equal("Lantern", edited.Editing);
        Keep(other, "panel-text-field.png");
    }

    [Fact]
    public void The_Console_Leaves_No_Strip_Under_Its_Field_With_A_Hint_Or_Without()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // The window ends at the 216th row. Going up from the row over its border through the
        // window's own color reaches the field, and what lies between is the strip under it.
        var height = (int)MathF.Round(540 * 0.4f);
        var ground = frames.Picture[((height - 3) * 960 + 480) * 4];
        bool Plain(int y) => Enumerable.Range(16, 928).All(x => frames.Picture[(y * 960 + x) * 4] == ground);
        int Strip()
        {
            var rows = 0;
            while (Plain(height - 2 - rows)) rows++;
            return rows;
        }

        Assert.True(Strip() <= ImGui.GetStyle().WindowPadding.Y + 2, $"{Strip()} rows under the field");
        Assert.Equal("", console.Hint);

        // The hint stands over the field, so a hint adds nothing under it.
        frames.Type("render.vsync", Draw);
        frames.Frame(Draw);
        Assert.True(console.Hint.Length > 0);
        Assert.True(Strip() <= ImGui.GetStyle().WindowPadding.Y + 2, $"{Strip()} rows under the field and a hint");
    }

    [Fact]
    public void The_Log_And_The_Field_Keep_Their_Place_With_And_Without_Candidates_And_The_Line()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        console.Submit("help render.scale");
        console.Submit("render.scale 3");
        console.Write(ConsoleLevel.Warning, "The shader cache is cold.");
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // The window's ground is where nothing stands, read at the right edge of the log.
        var height = (int)MathF.Round(540 * 0.4f);
        var ground = frames.Picture[(100 * 960 + 940) * 4];
        bool Field(int y) => frames.Picture[(y * 960 + 700) * 4] != ground;

        // The field's top row, going up from the window's foot through the rows that are not
        // ground, and the log's rows, which end over the line's row and so over the field's top.
        int Top()
        {
            var y = height - 4;
            while (Field(y)) y--;
            y = height - 4;
            while (!Field(y)) y--;
            while (Field(y)) y--;
            return y + 1;
        }

        var line = (int)ImGui.GetTextLineHeightWithSpacing();
        byte[] Log() => frames.Picture[..((Top() - line - 1) * 960 * 4)];

        // Nothing typed, with no candidates and no line.
        var (top, log) = (Top(), Log());
        Assert.False(console.PopupShown);
        Assert.Equal("", console.Hint);
        Assert.True(top > height - 40, $"the field's top at {top}");

        // A line the host set whose name has a hint, with no candidates, since it was not edited.
        console.Typed = "render.vsync";
        frames.Frame(Draw);
        frames.Frame(Draw);
        Assert.True(!console.PopupShown && console.Hint.Length > 0);
        Assert.Equal(top, Top());
        Assert.Equal(log, Log());

        // Candidates with no line, and then candidates with a line.
        console.Typed = "";
        frames.Frame(Draw);
        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown && console.Hint.Length == 0);
        Assert.Equal(top, Top());
        Assert.Equal(log, Log());

        frames.Type("nder.vsyn", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown, $"popup {console.PopupShown}, typed {console.Typed}");
        Assert.True(console.Hint.Length > 0);
        Assert.Equal(top, Top());
        Assert.Equal(log, Log());
    }

    [Fact]
    public void The_Popup_Opens_Under_The_Field_Over_What_Is_Below_The_Console_And_Not_Over_The_Log()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        console.Submit("entity.count");
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // Below the window's foot is the host's scene, here the white sheet.
        var height = (int)MathF.Round(540 * 0.4f);
        bool Sheet(int y) => Enumerable.Range(0, 960).All(x => frames.Picture[(y * 960 + x) * 4] == 255);
        Assert.True(Enumerable.Range(height + 1, 540 - height - 1).All(Sheet));

        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);
        var below = Enumerable.Range(height + 1, 540 - height - 1).Where(y => !Sheet(y)).ToArray();
        var rows = Math.Min(ConsoleModel.PopupRows, console.Candidates.Count);
        var rowHeight = ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemSpacing.Y;
        Assert.True(below.Length >= (rows - 1) * rowHeight, $"{below.Length} rows below the window");
        Assert.Equal(below[^1] - below[0] + 1, below.Length);
    }

    [Fact]
    public void A_Line_The_Host_Sets_Stays_While_The_Field_Has_The_Keyboard()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console);
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Type("ab", Draw);
        Assert.True(drawn.Typing);
        Assert.Equal("ab", console.Typed);

        // The field keeps its own text while it has the keyboard, so the line the host set has to
        // reach it, and the player's next key goes on from there.
        console.Typed = "render.vsync";
        frames.Frame(Draw);
        Assert.Equal("render.vsync", console.Typed);
        frames.Frame(Draw);
        Assert.Equal("render.vsync", console.Typed);
        frames.Type("!", Draw);
        Assert.Equal("render.vsync!", console.Typed);
    }

    [Fact]
    public void A_Collapsed_Line_Shows_Its_Count_After_Its_Text_Only_Where_It_Is_Over_One()
    {
        // The rightmost drawn pixel of the console's first line, written once and then twice.
        int Right(int times)
        {
            var console = new ConsoleModel(new Registry()) { Open = true };
            var drawn = new ImGuiConsole(console);
            using var frames = new ImGuiFrames(960, 540);
            void Draw() => drawn.Draw(frames.Size);
            for (var i = 0; i < times; i++) console.Write(ConsoleLevel.Warning, "The shader cache is cold.");
            frames.Frame(Draw);
            frames.Frame(Draw);
            // The text is lighter than the window it stands on.
            var ground = frames.Picture[(20 * 960 + 940) * 4 + 2];
            for (var x = 900; x > 0; x--)
                for (var y = 8; y < 28; y++)
                    if (Math.Abs(frames.Picture[(y * 960 + x) * 4 + 2] - ground) > 40) return x;
            return 0;
        }

        var (once, twice, again) = (Right(1), Right(2), Right(1));
        Assert.Equal(once, again);
        Assert.True(twice > once + 10, $"{once} for one writing, {twice} for two");
    }

    [Fact]
    public void A_Line_Wider_Than_The_Window_Wraps_And_The_Log_Has_No_Horizontal_Scrollbar()
    {
        // The pixels off the ground below the first line, where only a wrapped second line, or
        // a scrollbar along the log's lower edge, leaves any.
        int Below(string text)
        {
            var console = new ConsoleModel(new Registry()) { Open = true };
            var drawn = new ImGuiConsole(console);
            using var frames = new ImGuiFrames(960, 540);
            void Draw() => drawn.Draw(frames.Size);
            console.Write(ConsoleLevel.Warning, text);
            frames.Frame(Draw);
            frames.Frame(Draw);
            var ground = frames.Picture[(20 * 960 + 940) * 4 + 2];
            var ink = 0;
            for (var y = 30; y < 60; y++)
                for (var x = 0; x < 900; x++)
                    if (Math.Abs(frames.Picture[(y * 960 + x) * 4 + 2] - ground) > 40) ink++;
            return ink;
        }

        var wide = string.Join(' ', Enumerable.Repeat("The shader cache is cold.", 12));
        Assert.Equal(0, Below("The shader cache is cold."));
        Assert.True(Below(wide) > 0);
    }

    [Fact]
    public void A_Selected_Row_That_Only_Reads_Carries_No_Marks_Round_Its_Value()
    {
        // The vertices of the panel's page with the one setting selected, where the two marks
        // round its value add glyphs to the frame where there are any.
        int Drawn(bool readOnly)
        {
            var registry = new Registry();
            registry.Add(new Setting<string>("build.mode", "The mode.", "dev") { ReadOnly = readOnly });
            var panel = new PanelModel(registry) { Open = true };
            var drawn = new ImGuiPanel(panel);
            using var frames = new ImGuiFrames(960, 540);
            void Draw() => drawn.Draw(frames.Size);
            frames.Frame(Draw);
            frames.Tap(ImGuiKey.Enter, Draw);
            frames.Frame(Draw);
            Assert.True(panel.Rows[0].Selected);
            return frames.Vertices;
        }

        var (reads, steps) = (Drawn(true), Drawn(false));
        Assert.True(reads < steps, $"{reads} vertices where it reads, {steps} where it steps");
    }

    // How far a pixel's channels part, which is nothing in a gray.
    private static int Hue(byte[] picture, int pixel) =>
        Math.Max(picture[pixel * 4], Math.Max(picture[pixel * 4 + 1], picture[pixel * 4 + 2]))
        - Math.Min(picture[pixel * 4], Math.Min(picture[pixel * 4 + 1], picture[pixel * 4 + 2]));

    [Fact]
    public void The_Console_And_The_Panel_Carry_No_Hue_Of_The_Hosts_Theme_And_Failures_Keep_Theirs()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var panel = new PanelModel(registry);
        var (drawnConsole, drawnPanel) = (new ImGuiConsole(console) { Height = 0.5f }, new ImGuiPanel(panel));
        using var frames = new ImGuiFrames(960, 540);

        // A host theme that is blue everywhere a console could take a color from.
        var colors = ImGui.GetStyle().Colors;
        for (var i = 0; i < (int)ImGuiCol.COUNT; i++) colors[i] = new(0.1f, 0.3f, 0.9f, 1f);
        var before = Enumerable.Range(0, (int)ImGuiCol.COUNT).Select(i => ImGui.GetStyle().Colors[i]).ToArray();
        var kept = true;
        void Draw()
        {
            drawnConsole.Draw(frames.Size);
            drawnPanel.Draw(frames.Size);
            // The host's own windows keep its theme, the palette being popped after the drawing.
            kept &= Enumerable.Range(0, (int)ImGuiCol.COUNT).All(i => ImGui.GetStyle().Colors[i] == before[i]);
        }

        console.Submit("help render.scale");
        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);

        Assert.Equal(0, Enumerable.Range(0, 960 * 540).Count(i => Hue(frames.Picture, i) > 4));
        Assert.True(kept);

        // The panel, steered to a row, has none either.
        (console.Open, panel.Open) = (false, true);
        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Tap(ImGuiKey.Enter, Draw);
        Assert.True(frames.Drawn() > 3000);
        Assert.Equal(0, Enumerable.Range(0, 960 * 540).Count(i => Hue(frames.Picture, i) > 4));
        (console.Open, panel.Open) = (true, false);

        // A warning and an error line are the lines that stand out by their hue.
        console.Write(ConsoleLevel.Warning, "The shader cache is cold.");
        console.Write(ConsoleLevel.Error, "The device was lost.");
        frames.Frame(Draw);
        frames.Frame(Draw);
        var failures = Enumerable.Range(0, 960 * 540).Count(i => Hue(frames.Picture, i) > 60);
        Assert.True(failures > 40, $"{failures} pixels of a hue");
        Assert.True(kept);
    }

    [Fact]
    public void The_Popup_Joins_The_Field_With_No_Row_Of_Window_Ground_Between_And_Equal_Edges()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console) { Height = 0.5f };
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        console.Submit("entity.count");
        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);

        // The window's own ground is the color of its empty part, where no text stands, and below
        // the window lies the host's scene, here the white sheet.
        var picture = frames.Picture;
        int Red(int x, int y) => picture[(y * 960 + x) * 4];
        var height = (int)MathF.Round(540 * 0.5f);
        var ground = Red(700, 100);
        bool Ink(int x, int y) => Red(x, y) != (y < height ? ground : 255);

        // Down the right of the box, from under the window's border to the box's foot, the rows
        // that are not ground are one run, the field and the popup as one.
        var rows = Enumerable.Range(4, 540 - 4).Where(y => Ink(700, y)).ToArray();
        Assert.True(rows.Length > 100, $"{rows.Length} rows");
        Assert.Equal(rows[^1] - rows[0] + 1, rows.Length);
        Assert.True(rows[^1] > height + 60, $"the box ends at {rows[^1]}");

        // The left and the right edge of a row of the field and of the popup are the same.
        (int Left, int Right) Edges(int y) => (
            Enumerable.Range(0, 960).First(x => Ink(x, y) && x > 4),
            Enumerable.Range(0, 960).Last(x => Ink(x, y) && x < 955));
        Assert.Equal(Edges(rows[0] + 6), Edges(rows[^1] - 4));
    }

    [Fact]
    public void The_Field_Takes_The_Popups_Black_While_The_Popup_Shows_And_Keeps_Its_Ground_Otherwise()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console) { Height = 0.5f };
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        console.Submit("entity.count");
        frames.Frame(Draw);
        frames.Frame(Draw);
        int Red(int x, int y) => frames.Picture[(y * 960 + x) * 4];

        // With no popup, the field is the half-alpha ground over the window's, the lighter of two.
        var field = Enumerable.Range(4, 270 - 8).Where(y => Red(700, y) != Red(700, 100)).ToArray();
        var alone = Red(700, field[^1] - 4);
        Assert.True(alone > 0, $"{alone} for the field alone");

        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);

        // With it, the field and the popup's rows below the window are one shade, the box's
        // inside a single black over the console's ground and over the scene alike.
        var joined = Red(700, field[^1] - 4);
        // The selected row is banded, so the popup's black is the darkest of its first rows.
        var popup = Enumerable.Range(270 + 2, 40).Min(y => Red(700, y));
        Assert.Equal(popup, joined);
        Assert.True(joined < alone, $"{joined} joined and {alone} alone");
    }

    [Fact]
    public void The_Field_Runs_The_Windows_Whole_Width_At_Its_Foot_With_No_Padding_Or_Border_Round_It()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console) { Height = 0.5f };
        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        console.Submit("entity.count");
        frames.Frame(Draw);
        frames.Frame(Draw);
        int Red(int x, int y) => frames.Picture[(y * 960 + x) * 4];

        // The window is 270 rows high, and the field's rows are darker than the log's ground.
        var ground = Red(480, 100);
        foreach (var y in new[] { 252, 260, 269 })
        {
            var inside = Red(480, y);
            Assert.True(inside < ground, $"{inside} in row {y} against {ground}");
            Assert.Equal(inside, Red(0, y));
            Assert.Equal(inside, Red(959, y));
        }

        // The row under the window is the scene's, and the window has no scroll of its own.
        Assert.Equal(255, Red(480, 271));
        Assert.Equal(ground, Red(0, 100));
    }

    [Fact]
    public void The_Panels_Ground_Is_The_Popups_Black_Opaque_With_The_Same_Selected_Band()
    {
        var registry = Make();
        var console = new ConsoleModel(registry) { Open = true };
        var panel = new PanelModel(registry);
        var (drawnConsole, drawnPanel) = (new ImGuiConsole(console) { Height = 0.5f }, new ImGuiPanel(panel));
        using var frames = new ImGuiFrames(960, 540);
        void Draw()
        {
            drawnConsole.Draw(frames.Size);
            drawnPanel.Draw(frames.Size);
        }

        frames.Frame(Draw);
        frames.Frame(Draw);
        frames.Type("re", Draw);
        frames.Frame(Draw);
        Assert.True(console.PopupShown);
        int Red(int x, int y) => frames.Picture[(y * 960 + x) * 4];

        // The popup's rows below the window, over the white sheet, the darkest taken as the
        // selected row is banded.
        var popup = Enumerable.Range(270 + 2, 40).Min(y => Red(700, y));
        Assert.Equal(0, popup);

        // The panel's empty ground, right of its title, over the same sheet. Opaque black over
        // white is black, where half alpha would leave a gray.
        (console.Open, panel.Open) = (false, true);
        frames.Frame(Draw);
        frames.Frame(Draw);
        var top = Enumerable.Range(0, 540).First(y => Red(700, y) != 255);
        var ground = Red(700, top + 6);
        Assert.Equal(popup, ground);
        Assert.Equal(0, ground);

        // The selected row's band is the console's selected row's gray.
        frames.Tap(ImGuiKey.DownArrow, Draw);
        var band = Enumerable.Range(top, 200).Select(y => Red(300, y)).Where(r => r != 0 && r != 255).ToArray();
        Assert.NotEmpty(band);
        Assert.Contains(88, band);
    }

    [Fact]
    public void The_Console_Is_Drawn_With_Its_Popup_And_Ghost_For_A_Picture()
    {
        var registry = Make();
        registry.Add(new Setting<string>("gfx.renderer", "Which renderer draws.", "main"));
        var console = new ConsoleModel(registry) { Open = true };
        var drawn = new ImGuiConsole(console) { Height = 0.7f };
        console.Submit("help render.scale");
        console.Submit("render.scale 3");
        console.Write(ConsoleLevel.Warning, "The shader cache is cold.");
        console.Write(ConsoleLevel.Warning, "The shader cache is cold.");
        console.Submit("entity.count");
        console.Submit("render.vsync off");

        using var frames = new ImGuiFrames(960, 540);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);

        // Six candidates, the first five that begin with the typed word and one whose later part
        // does, the second selected.
        frames.Type("re", Draw);
        console.Navigate(1);
        frames.Frame(Draw);
        Assert.Equal(6, console.Candidates.Count);
        Assert.Equal("nder.quality", console.Ghost);
        Assert.True(frames.Drawn() > 5000, $"{frames.Drawn()} pixels");
        Keep(frames, "console-popup.png");
    }

    // A strip's bar colors as the picture holds them, the fast, slow and stalled frames.
    private static (int Fast, int Slow, int Stall) Bars(ImGuiFrames frames)
    {
        int Count(byte r, byte g, byte b)
        {
            var count = 0;
            for (var i = 0; i < frames.Picture.Length; i += 4)
                if (frames.Picture[i] == r && frames.Picture[i + 1] == g && frames.Picture[i + 2] == b) count++;
            return count;
        }

        return (Count(80, 220, 100), Count(240, 200, 60), Count(240, 80, 70));
    }

    // The first and last rows and columns of what is not the white ground, within a box of the
    // picture, or null where the box is all ground.
    private static (int Left, int Top, int Right, int Bottom)? Extent(ImGuiFrames frames, int left, int top, int right, int bottom)
    {
        (int Left, int Top, int Right, int Bottom)? found = null;
        for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            {
                var at = (y * frames.Width + x) * 4;
                if (frames.Picture[at] == 255 && frames.Picture[at + 1] == 255 && frames.Picture[at + 2] == 255) continue;
                found = found is { } f ? (Math.Min(f.Left, x), Math.Min(f.Top, y), Math.Max(f.Right, x), Math.Max(f.Bottom, y)) : (x, y, x, y);
            }

        return found;
    }

    [Fact]
    public void The_Console_Is_Drawn_With_A_Hosts_Log_At_Its_Levels_For_A_Picture()
    {
        var console = new ConsoleModel(Make()) { Open = true };
        var drawn = new ImGuiConsole(console) { Height = 0.5f };
        var info = console.Writer();
        var warnings = console.Writer(ConsoleLevel.Warning);
        info.WriteLine("Loaded the scene Lantern in 41 ms.");
        info.WriteLine("Audio device opened at 48000 Hz.");
        warnings.WriteLine("The shader cache is cold.");
        console.Write(ConsoleLevel.Error, "The device was lost.");
        info.WriteLine("Rebuilt the swap chain.");

        using var frames = new ImGuiFrames(960, 270);
        void Draw() => drawn.Draw(frames.Size);
        frames.Frame(Draw);
        frames.Frame(Draw);
        Assert.Equal(
            [ConsoleLevel.Info, ConsoleLevel.Info, ConsoleLevel.Warning, ConsoleLevel.Error, ConsoleLevel.Info],
            console.Lines().Select(line => line.Level));
        Assert.True(frames.Drawn() > 2000, $"{frames.Drawn()} pixels");
        Keep(frames, "console-host-log.png");
    }

    [Fact]
    public void A_Hidden_Overlay_Draws_Nothing_And_A_Shown_One_Draws_Its_Frame_Times_As_A_Strip()
    {
        var overlay = new OverlayModel();
        var drawn = new ImGuiOverlay(overlay);
        using var frames = new ImGuiFrames(640, 200);
        void Draw() => drawn.Draw(frames.Size);
        for (var i = 0; i < OverlayModel.StripFrames; i++) overlay.Frame(0.010);

        frames.Frame(Draw);
        Assert.Equal((0, 0), (frames.Vertices, frames.Drawn()));

        // The strip stands under the one line the overlay holds, a bar a frame, all of them fast.
        overlay.Shown = true;
        frames.Frame(Draw);
        var (fast, slow, stall) = Bars(frames);
        Assert.Equal(OverlayModel.StripFrames * 10, fast);
        Assert.Equal((0, 0), (slow, stall));

        // Frames slower than 60 and than 30 a second push the oldest off at the left.
        for (var i = 0; i < 40; i++) overlay.Frame(0.025);
        for (var i = 0; i < 20; i++) overlay.Frame(0.045);
        frames.Frame(Draw);
        (fast, slow, stall) = Bars(frames);
        Assert.Equal(180 * 10, fast);
        Assert.Equal(40 * 24, slow);
        Assert.Equal(20 * 44, stall);

        // The bars end at the strip's foot, under the line of the head, within 240 columns.
        var strip = Extent(frames, 0, 0, 640, 200)!.Value;
        Assert.True(strip.Right < 640 && strip.Bottom < 200);
    }

    [Fact]
    public void The_Overlay_Stands_As_Two_Columns_Under_A_Strip_And_Goes_Down_Where_The_Window_Is_Narrow()
    {
        var overlay = new OverlayModel();
        overlay.RemoveSection("frame");
        overlay.AddSection("version", OverlayPlace.Head, () => ["Lantern 1.4"]);
        overlay.AddSection("beside", OverlayPlace.Beside, () => ["on 6 of 8 cores"]);
        overlay.AddSection("scene", OverlayPlace.Left, () => ["entities 7", "lights 3"]);
        overlay.AddSection("passes", OverlayPlace.Right, () => ["shadow 1.2 ms", "forward 3.4 ms"]);
        overlay.Shown = true;
        for (var i = 0; i < OverlayModel.StripFrames; i++) overlay.Frame(0.016);
        var drawn = new ImGuiOverlay(overlay);

        // Wide, the right column is at the top of the window against its right edge, the strip
        // under the head's line at the left, the left column under the strip.
        using (var wide = new ImGuiFrames(960, 200))
        {
            wide.Frame(() => drawn.Draw(wide.Size));
            var right = Extent(wide, 600, 0, 960, 60)!.Value;
            Assert.True(right.Top <= 4 && right.Right >= 950, $"{right}");
            var left = Extent(wide, 0, 0, 100, 200)!.Value;
            Assert.True(left.Top <= 4 && left.Bottom > 90, $"{left}");
            Assert.NotNull(Extent(wide, 260, 0, 500, 24));
        }

        // Narrow, the right column's lines would meet the strip, so they stand under it.
        overlay.RemoveSection("beside");
        overlay.Refresh();
        using var narrow = new ImGuiFrames(340, 220);
        narrow.Frame(() => drawn.Draw(narrow.Size));
        Assert.Null(Extent(narrow, 250, 22, 340, 52));
        var down = Extent(narrow, 250, 52, 340, 220)!.Value;
        Assert.True(down.Top >= 52 && down.Right >= 330, $"{down}");
    }

    [Fact]
    public void A_Line_Wider_Than_The_Window_Is_Broken_And_Stands_Whole_Over_Its_Rows()
    {
        var overlay = new OverlayModel();
        overlay.RemoveSection("frame");
        overlay.AddSection("long", OverlayPlace.Left, () => ["driver 595.10, memory 12 of 24 GB used, display 3840 by 2160 at 144 Hz"]);
        overlay.Shown = true;
        var drawn = new ImGuiOverlay(overlay);

        using var frames = new ImGuiFrames(300, 200);
        frames.Frame(() => drawn.Draw(frames.Size));
        var lines = Extent(frames, 0, 52, 300, 200)!.Value;
        Assert.True(lines.Right < 300, $"{lines}");
        Assert.True(lines.Bottom - lines.Top > 2 * 14, $"{lines}");
    }

    [Fact]
    public void The_Overlay_Is_Drawn_With_Its_Strip_And_Columns_For_A_Picture()
    {
        var overlay = new OverlayModel();
        overlay.RemoveSection("frame");
        overlay.AddSection("frame", OverlayPlace.Head, () => ["62 fps, 16.1 ms, 15.8 ms average, 48 fps 1% low"]);
        overlay.AddSection("version", OverlayPlace.Head, () => ["Lantern 1.4"]);
        overlay.AddSection("beside", OverlayPlace.Beside, () => ["gpu 6.3 ms", "cpu 4.1 ms"]);
        overlay.AddSection("scene", OverlayPlace.Left, () => ["camera 12.0, 1.8, -4.5", "entities 1,204", "lights 6, shadows 2"]);
        overlay.AddSection("system", OverlayPlace.Right, () => ["Linux 7.3, 8 cores", "memory 3.4 of 16 GB", "display 1920 by 1080 at 144 Hz"]);
        overlay.Shown = true;
        // A level run, a stretch under 30 frames a second and a few stalls, the oldest at the left.
        var times = new double[OverlayModel.StripFrames];
        for (var i = 0; i < times.Length; i++)
            times[i] = i is > 90 and < 130 ? 0.024 + 0.006 * Math.Sin(i) : i is 150 or 151 or 190 ? 0.046 : 0.0145 + 0.002 * Math.Sin(i * 0.7);
        foreach (var seconds in times) overlay.Frame(seconds);
        var drawn = new ImGuiOverlay(overlay);

        using var frames = new ImGuiFrames(640, 220);
        frames.Frame(() => drawn.Draw(frames.Size));
        var (fast, slow, stall) = Bars(frames);
        Assert.True(fast > 0 && slow > 0 && stall > 0, $"{fast} fast, {slow} slow, {stall} stalled");
        Keep(frames, "overlay-strip-and-columns.png");
    }
}
