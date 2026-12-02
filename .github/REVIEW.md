# Review

The repository is empty. No run yet, the workflow coming with item 2.

## Now

The module holds what both engines carry twice today for a developer and a player at the keyboard.
Each engine has a registry of console commands filled by a `[Command]` attribute, a host that runs a
line, and an overlay's model of lines, nearly the same in shape and apart in keys and names. Neither
has a registry of settings, and neither hosts the Modeling module's commands. The module writes
these once. Its core holds commands, settings and the content of the overlay, the console and the
settings panel as plain data with no graphics reference, and a second small part beside it draws the
console and the panel with ImGui for a host that takes it. Inside the module no engine is named or
targeted, the API is general with hooks a host fills. The order is the other modules', the
documents, the skeleton, the design, the code, then the engines taking it.

1. **The documents, one commit.** AGENTS.md, README.md with the link row first (`[Devlog]` and
    `[Cheatsheet]` to this repository's files, a blank line, then `# Diagnostics`),
    `.github/STYLE.md`, `COMMITS.md` and `CODE_OF_CONDUCT.md`, LICENSE, `.gitignore` with
    `/.github/dump/` in it and `.gitattributes`, each as Materials and Sky have them with the
    module's name in place. DEVLOG.md and CHEATSHEET.md begin here, the cheatsheet listing nothing
    the module does not have yet. The Tools module comes as a submodule at `modules/Tools` for the
    shared checks and scripts, pinned by its `scripts/pin.py`. This commit is the first test of the
    commit form here (N 7.2 and N 7.6), and it carries NORM.md and this file.

2. **The skeleton, one commit after item 1.** `Diagnostics.slnx`, `Diagnostics/Diagnostics.csproj`
    as a class library on net10.0 with assembly and package id `3DEngine.Diagnostics` and the
    namespace `Diagnostics`, `Diagnostics.ImGui/` as the second library that alone references ImGui,
    `Diagnostics.Tests/` on xunit with a test that the core loads, a test that the core's assembly
    references no ImGui and no graphics assembly, and the shared checks from Tools,
    `build/version.txt` at `0.1`, and `.github/workflows/build.yml` on a push with `test (os)` on
    ubuntu-24.04, windows-latest and macos-15, the strict build and the suite, as the other modules'
    workflow has it. Green on the three systems before item 4. The module is never published as a
    package, the engines embed it.

3. **The design, as the first Reply, written beside items 1 and 2.** From a read of both engines'
    console, overlay and options code and of Modeling's commands, in at most sixty lines, the public
    shapes before any code. A command (a dotted name, a summary, its arguments, a run that returns
    text or a failure code), a setting (a dotted name in the same namespace as commands, a type, a
    default, a range or choices, a getter and a setter a host gives, whether it takes effect at the
    next start, whether the environment overrides it), the registry holding both for the process,
    the console's model (a line in, lines out, history, completion by prefix), the overlay's model
    (named lines a host fills each frame), the panel's model (pages of settings steered by up, down,
    left, right, accept and back, so a pad and arrows serve alike), the keys as rebindable actions
    with defaults F1 hide the interface, F2 screenshot, F3 overlay, F4 settings panel, F5 console
    (the screenshot itself stays a host's), and the settings file (one a game in the player's
    folder, name and value lines, only values that differ from their default, unknown names kept).
    Name what each engine would delete on taking it and what stays theirs. Questions that are a
    host's to answer go in the Reply and wait for review before item 4.

4. **The core's registry and console, after item 3 is reviewed.** Commands and settings with their
    tests first (a name twice refused, a setting out of its range refused with its reason, a line
    parsed with quotes, completion, the file written and read back with only changed values, a value
    the environment overrides shown as such), no drawing yet. Then the overlay's and the panel's
    models, then the ImGui part, each its own commit with a picture where there is something to see
    (N 4.8 to N 4.10).

5. **The drawn console and panel take the overlay's neutral look, one commit.** Light gray text
   (224, 224, 224) on black at half alpha, the entered line's echo and the ghost text a dimmer gray,
   the popup's chosen row, the scrollbar and the borders in neutral grays, and nothing read from the
   host's ImGui theme, the palette pushed around the two drawings and popped after. Warning and
   error lines keep their hue. A CPU-drawn fact holds that the console carries no blue cast outside
   those rows. The pictures are retaken on a white sheet with a title, the console with a warning,
   an error and the popup open, and the panel. The popup of candidates joins the input field, its
   lower edge on the field's upper edge with no gap, as wide as the field, the candidates' text over
   the typed text, a fact holding the join.

6. **Five things a host found missing in the settings.** A host that registered some fifty settings
    found five gaps and worked round none, so the core closes them in one commit with tests for
    each. A setting can be made to read only, shown in the panel and the console with its value and
    answered as not settable when a set is tried, with no word about a next start. A setter can
    refuse a value with a reason, the console prints the reason, the panel's row stays at its old
    value and the stored value does not change, which serves a set the host cannot apply at that
    time. Whole numbers gain kinds without a sign, of four and of eight bytes, with their range
    checked on a set. A number refuses both infinities beside NaN, with or without a High. A saved
    setting keeps the value a player set, through the console, the panel or the file, and a value
    the program itself wrote through its getter is not saved, so the file holds the player's choices
    alone. The registry raises an event as a setting is added, and the saved file is applied to a
    setting added after the start and written when such a setting is set, not only at the close. The
    cheatsheet, the guide and the README's settings paragraph follow in the same commit, and the
    README's captures are retaken only if what they show changes. No host is named.

7. **The settings file can be told to stop.** A settings file keeps listening to the registry after
    the program that read it has closed, so a setting added later writes a closed program's file.
    The file gains a way to stop, by Dispose, after which it hears no event of the registry and
    writes nothing, with a last write at the stop where a value is unsaved. A test adds a setting
    after the stop and finds the file as it was. One commit, the cheatsheet with it.

8. **The console's popup opens downward and the answer line sits above the field.** The candidates
    open above the input field and cover the log, and the line that shows a setting's value while
    typing appears under the field and pushes the console's content up as it comes and goes. Both
    turn round so that nothing moves. The candidates open below the field, joined to it as they are,
    over the free part of the screen, and the log above stays whole and readable. The line with the
    value or the help of what is typed has one row of its own kept directly above the field, there
    whether filled or empty, so the log and the field hold their place as it changes. Where a host's
    console leaves no room below the field for the candidates, the Reply says so with the measure
    before anything else is built. The model's tests hold the field's and the log's place the same
    with and without candidates and with and without the line, and the README's console capture is
    retaken.

9. **One panel open at a time.** The overlay, the settings panel and the console each open on a key
    of their own and stay open beside one another. Opening one closes the others, so the overlay's
    key closes the panel and the console, the panel's key the overlay and the console, and the
    console's key the other two, and the same key pressed again closes its own. The rule lives in
    the module's core as one state a host reads, so every host behaves alike without code of its
    own, and a panel a host adds by the same shape joins the rule. The key that hides the interface
    and the key that takes a picture change nothing of it. Tests hold each of the three pairs and
    the return to none open, and the cheatsheet says it.

10. **The settings panel on the popup's black.** The settings panel draws on a faint gray backing
    and is hard to read over a bright scene, where the console's candidates on their opaque black
    read well. The panel takes the same ground, opaque black with the popup's text color, selection
    bar and border, from the one place the neutral look keeps them, so the two cannot drift apart.
    The rows' marks, the title and the page's path keep their layout. A drawing test holds that the
    panel's ground and the popup's are the same color and opaque, and the README's panel capture is
    retaken over a bright ground.

11. **An open console or settings panel holds all input.** With the settings panel open a pad's
    stick or an arrow key that changes a row also reaches the program behind it, so a scene's own
    controls move while a setting is switched. The core gives one answer a host reads each frame,
    whether a panel that takes input is open, true for the console and the settings panel and for a
    host's panel that joins as taking input, and false for the overlay, which only shows. A host
    holds keyboard, pointer and pad from its program while it is true. The keys that open and close
    the panels, hide the interface and take a picture still act. Tests hold the answer for each
    panel alone, for none, and for the overlay, and the cheatsheet says it.

12. **A text setting that offers choices from a function.** A host has settings whose choices are
    known only as the program runs, such as the sizes a screen lists beside a native choice, or a
    few offered shares where any other may be typed. A choice setting takes an enum's names alone.
    So a text setting gains an optional function giving its offered choices, asked for each time the
    panel opens the row or the console completes the value. The panel shows them as a list to step
    through with free entry beside it, the console completes them, and a value outside the list is
    still passed to the setting's apply, which accepts or refuses it with its reason as any setting
    does. The setting's help names the form it takes. A setting may also be marked as shown in no
    panel row while the console still reads and sets it, where the module has no such mark yet.
    Tests hold the list asked afresh each time, a typed value outside it applied, a refused value
    leaving the setting as it was, and the unshown mark. The cheatsheet and the README follow, and
    no host is named.

13. **A page's rows in an order the host gives.** A page lists its settings by name, so a host
    cannot put the row a player reaches for first at the top. A setting gains an optional order, a
    whole number, and a page lists its settings by that order first and by name among equals, a
    setting with none standing after those that carry one. The console's listing and its completion
    stay by name. Tests hold a page with mixed orders, equals falling back to the name, and the
    console's listing unchanged. The cheatsheet and the README follow, and no host is named.

14. **The panel scrolls to keep the selected row in view.** Seen on 2026-11-25 in the settings panel
    on a long list, its vertical scroll bar below the visible rows, where moving the selection down
    past the last visible row leaves the list where it was and the selected row out of sight. The
    panel scrolls so the selected row is always visible, at the bottom edge when moving down and the
    top edge when moving up, by keys and by the pad alike; a test of the model's visible window
    following the selection. One commit, small.


15. **A reset-all row on the settings panel.** Asked on 2026-11-28, a player who has changed many
    settings by hand having no quick way back. The panel's first page gains an action row at its
    foot, "Reset all settings", which on accept puts every setting that is not read only or locked
    back to its default, through each setting's own reset so the hosts' setters run and the file is
    written with no changed values left, and shows in the answer line how many were reset; a setting
    that takes effect at the next start says so as it does today. The console gains the same as
    `reset all` beside `reset <name>`. Tests hold a registry with changed, read-only and locked
    settings reset, the count, and the file afterward holding none of them. The cheatsheet and the
    README follow. One commit, small, this module's session's when it is started. Done at 669be6f
    on 2026-11-28, pushed at 17:17, 176 tests green: Registry.ResetAll resets each setting that
    takes a set through its own reset, the answer counting them and those taking effect at the next
    start, the console's reset all and the panel's last row on its first page. Its run 46164320207
    is green on the three systems at 17:19.

16. **The README's captures retaken.** Chosen on 2026-12-02 from the session's read of the tree
    against the README. The five captures of 2026-11-21 and 22 predate the panel's text field, the
    page's place line, the reset row and the overlay, so the panel is retaken on a long page with
    the reset row and the text field gets a capture of its own, in the overlay's neutral look, white
    ground and dark text where a sheet frames them. One commit.

17. **The overlay drawn in the ImGui part, with the frame times.** Chosen on 2026-12-02 from the
    session's read of the tree against the README. The overlay's model has four places, sections and
    the frame statistics, and the ImGui part draws the console and the panel but not the overlay, so
    each host redraws it; an ImGuiOverlay draws the model in the neutral look, and the frame
    statistics' last 240 frames draw as a strip beside the numbers, so the engines' own strips and
    stats go when they next take the module, by the design reply's list. Read against both engines'
    overlay layouts and captured. One commit.

18. **A host's log reaches the console.** Chosen on 2026-12-02 from the session's read of the tree
    against the README. The console takes a written line with its level and raises an event, and
    nothing in the tree feeds it from a host's log; a sink the host binds, a writer or a function
    taking level and text, with no package taken by the core, and a test that a line written through
    it shows in the console at its level. One commit.

19. **The command history kept across runs.** Chosen on 2026-12-02 from the session's read of the
    tree against the README. The history is a hundred lines in memory and goes at exit while the
    settings file persists; the history is kept beside the settings in the same style and place,
    read at start and written at exit, bounded by its hundred lines, with a test of the round trip.
    One commit after item 18.

## Verdicts

None yet.

## Decisions

1. **The core is free of any graphics reference, the ImGui part stands beside it.** A host without
    ImGui draws the models its own way.

2. **Settings are saved to one file a game in the player's folder,** only values that differ from
    their default. A game's earlier options fold into it on the game's side.

3. **The keys are the same for every host and rebindable.** F1 hides the interface, F2 takes a
    screenshot, F3 shows the overlay, F4 the settings panel, F5 the console.

4. **The settings panel is a paged list steered by arrows or a pad,** not a window for a mouse.

5. **Commands and settings share one namespace by dotted prefix, and the registry is the
    process's.** The command's shape is Modeling's with a failure code added.

## Replies

Item 3's first Reply, the design, read against 3DEngine's `6e5acdbf`, BevyCSharp's `789886e0`,
Modeling's `b8d6834c` and the voxel game's `0106269f`. Every type is in the namespace `Diagnostics`,
the ImGui library's too, since a namespace ending in `ImGui` hides the binding's `ImGui` class.

**A name** is lowercase words joined by dots, and one name is a command or a setting, never both,
so a name added twice is refused whichever it was.

**A command** is `Command(Name, Summary, Usage, Arguments, Func<CommandLine, Answer> Run)`, an
argument `Argument(Name, Kind, Optional, TakesLine)` as BevyCSharp's `CommandParameter`. A
`CommandLine` gives `Rest`, the line after the name as typed, and `Words`, split at blanks with
double quotes and backslash escapes, so Modeling's whole-line run and the engines' typed words are
both one adapter. `Answer(Text, Code)` is done where `Code` is null, a code in capitals as
Modeling's, the module's own being `NO_SUCH_COMMAND`, `BAD_ARGUMENT`, `OUT_OF_RANGE` and `FAILED`
for a run that threw.

**A setting** is `Setting<T>` over bool, int, float, an enum's choices or text, with `Name`,
`Summary`, `Default`, `Low`, `High` and `Step` or `Choices`, a `Get` and a `Set` the host gives (the
module holds the value where it gives none), `AtNextStart`, `Saved`, `EnvironmentVariable` and
`Changed`. `TrySet(text)` answers a refusal with its reason, the range or the choices. A setting
for the next start keeps the set value as `Pending` and `Get` stays the running one. A variable
set in the environment gives the value, `Overridden` reads true, and a set is kept for the file
and answered as overridden. Values are text in the invariant culture.

**The registry** is `Registry`, an instance a test makes, with `Registry.Process` the process's
one. `Add`, `Remove`, `Find`, `Commands`, `Settings`, `Starting(prefix)` and `Run(line)`. A line
naming a setting reads it with no word after and sets it with one, `render.vsync off`, and `help`,
`list` and `reset` are the module's own commands.

**The console** is `ConsoleModel(registry)`, `Submit(line)` echoing the line and its answer into a
plain list of 2,000 `ConsoleLine(Text, Level)`, `Write(level, text)` for a host's log, the line
being entered as `Typed` with `Edit`, its `Candidates` (the names that begin with the word, then
those at a later dotted part, a setting's choices after its name), their `SelectedIndex`, `Ghost`
and `PopupShown` once the player edited, `Navigate` for up and down, `Accept` for Tab, `Enter`,
the history and `Hint`. The level colors a line and filters none.

**The overlay** is `OverlayModel` with four places, `Head`, `Beside`, `Left` and `Right`, as both
engines lay it out. A host adds `Section(name, place, Func<IEnumerable<string>>)` and calls
`Frame(seconds)`, which keeps 240 frame times, gives `Stats` (now, average, 1% low) and asks the
sections again four times a second. The module fills no line itself but the frame's.

**The panel** is `PanelModel(registry)`, a page for each first word of the settings' names and a
host's own pages, its rows a setting, an action running a command, a page or text, read as label,
value and marks for pending and overridden. `Press(Up | Down | Left | Right | Accept | Back)` is all
it takes, left and right stepping by `Step` or to the next choice. Repeating a held key is the
host's.

**The keys** are `KeyAction` (HideInterface, Screenshot, Overlay, Panel, Console), each a text
setting `keys.<action>` holding a key's name, F1 to F5 by default, so the console, the panel and
the file rebind them. A host gives `KeyDown(name)`, `KeyUp(name)` and whether a field is typing,
and the module answers the action, taken on release where no other key went down as both engines
take F3, with Shift for the overlay's detail. It toggles its own models and raises
`ScreenshotAsked` for the host.

**The file** is `SettingsFile(path)`, with `SettingsFile.For(game)` under the system's application
data folder, UTF-8 lines of a name, a space and a value, saved settings that differ from their
default alone, sorted by name, a line of an unknown name kept as it is, a refused value reported
and its setting at its default, written through a temporary file and only where the text changed.
A changed default needs no version, since the file never held it.

**3DEngine deletes** `ConsoleCommands`, `ConsoleCommand`, `CommandParameter`, the overlay's lists,
sections, strip and `Stats`, the chord rule of `DebugKeys`, and `EditMeshCommands`' `model.*`, and
gains the typed console. **BevyCSharp deletes** the same registry, `ConsoleLog`'s ring,
`ConsoleView`, `ImGuiConsole`, the model half of `Debug.Overlay`, the key statics and
`ConsoleModelCommands`. The games drop their panels' rows, `Option`, `OptionsFile` and `setting`.
**Theirs stay** the `[Command]` attribute and generators, which emit `Registry.Process.Add`, lending
the world, `Fail`, `Hold` and `Later`, the sockets, the numbers' sources, applying a setting,
reading keys, drawing the overlay, screenshots, recording and their own commands' names.

Questions a host answers, held until reviewed.

1. Does `[Command]` stay each engine's, as proposed, or move here with the generators kept there?
2. A late answer (`Hold`, `Later`) stays the host's, which writes it to the console. Agreed?
3. F3 with F4 is a game's chord in two games. The release rule leaves chords to the host, so F4
   alone opens the panel and the chord stands. Is that the wanted reading?

Item 12, done. `Setting.Offer`, a `Func<IReadOnlyList<string>>?` set at construction, gives a text
setting's choices and is asked each time `Choices` is read, so the panel's step and the console's
completion see the list as it stands. `Setting.InPanel`, a `bool` set at construction and true by
default, leaves a setting out of the panel's pages while the console and the settings file read and
set it. A value outside the offer reaches `apply`, which refuses it as `Answer.Refused` and leaves
the setting as it was. The panel draws no text field, so free entry there is the console's, and a
choice with a blank is stepped in the panel but not completed in the console. Disputed if a field
is wanted in the panel.

Item 13, done. `Setting.Order`, an `int?` set at construction, puts a setting ahead of those with
none on the page the registry makes for its group, by that number and then by name. The console's
listing and completion stay by name, and a page a host builds lists its rows as they are added.

Item 12's open question, done. A text setting with no offer is edited in a field in the panel.
`PanelModel.Editing` (`string?`) is the field's text while a row is edited, `PanelModel.Edit(string)`
gives it as typed, `PanelRow.Editing` marks the row, accept sets it and back puts it away. A refused
text leaves the field open with its reason, and a row that only reads opens none. `ImGuiPanel` draws
the field and gives it the keyboard. Tests write the setting from the model and through ImGui's keys.

Item 14, done. `PanelModel.Visible` is how many rows a host shows, 0 for all, and `PanelModel.Top`
is the first row shown, which follows the selection by the least it can, one down at the last row
and one up at the first, by keys and by the pad alike, and which each page keeps. `ImGuiPanel` sets
the count from its window, draws only those rows, so no scroll bar stands, and says which rows of
how many it shows. Tests hold the model's window and the ImGui panel on a long page by both inputs.

Item 15, done. `Registry.ResetAll()` resets each setting that is not read only or locked through
its own `Reset`, and answers how many stood off their default and were reset, with how many of
those wait for the next start and any a host refused by name. The console's `reset all` runs it,
so a setting named `all` has no short form of reset, and the panel's first page ends in the row
"Reset all settings", shown where the registry holds a setting that takes a set. A row of a page a
host builds is unchanged. Tests hold the count, the locked and read only settings left alone, the
host's setter run, and the file holding the locked setting's line alone.

Item 16, done. The README opens on the console and on two panel captures taken from the
drawing tests with `DIAGNOSTICS_PICTURES` set: the panel on a first page longer than its window at
the foot row that resets every setting, the title line saying 4-11 of 11, and a text setting's row
open in its field with the text typed. Both stand on the popup's black on a white sheet, and a
test of the two keeps them drawable on every machine. The render page capture of 2026-11-22 is no
longer in the README.

Item 17, done. `ImGuiOverlay` in the ImGui library draws the `OverlayModel` on the host's
foreground list in the neutral look, the head's lines at the top left with the strip of the last
240 frames' times under them and the lines beside it, the left column under both and the right
column at the top right. The layout is read against both engines' overlays, the margins, the gap, the
backing, the strip's 48 high by 50 ms with its bars green to 60 frames a second, yellow to 30 and
red past it, a right line that would meet the left or the strip going down, and a line wider than
the window broken after its last comma that fits. The engines drop their own strips and stats
when they next take the module and draw this, the head's line from the model giving the rate, the
time, the average and the 1% low. Tests hold a hidden overlay drawing nothing, the strip's bars by
color and count as frames slow and the oldest go off, the columns' places in a wide and a narrow
window, and a line broken. The README holds the capture, taken from the drawing tests, on a
white sheet with a title.

Item 18, done. `ConsoleModel.Writer(level)` answers a `TextWriter` a host binds to its log, one for
each level it separates, whose every finished line, at `\n` or `\r\n`, is written into the console
at that level as `Write` takes it, a repeat counted on the line before. Flushing leaves the text
after the last line end in the writer and disposing it writes that text as a line, and a text in
pieces joins into its line. A log that calls a function with a level and a text binds
`ConsoleModel.Write` itself, as `Action<ConsoleLevel, string>`, so the core takes no package and
holds no logging type. The writer lets go of its own lock before it writes into the console, whose
event is raised there, and it is safe from two threads. The README says that the console's own
`LineWritten` is not bound back to a log that writes here. Tests hold the lines at their levels from
a writer in pieces, a line end of two characters, an unfinished line flushed and disposed, a closed
writer refusing, the function form, and two threads writing whole lines. The README holds the
capture, the console drawn from the drawing tests with a log's lines at Info, Warning and Error, on
a white sheet with a title.

Item 19, done. `HistoryFile` keeps the console's history beside the settings in the same style
and place, `history.txt` in the game's folder from `HistoryFile.For`, or at a path a host gives. A
host reads it as the console is made and writes it as the program ends, and disposing it writes
once more where the history changed and tells a failed write through `Trouble`. The file is UTF-8
with a line to a history line, written through a file beside it that takes its place and only where
its text would change, and a missing file reads as no history. `ConsoleModel.Remember` takes the
lines the file holds before those already entered, trimmed, blanks left out, a repeat in a row held
once, and bounded by the history's hundred, the newest. A line that holds a line end is written as
one line. Tests hold the round trip across two runs with the up arrow recalling the newest, the
bound with a file of a hundred and fifty lines, blanks, a repeat and a line end of two characters,
the line end in a line, a failed write told at the dispose, and the file beside the settings. The
example program is unchanged and the README binding block is not widened. No picture is taken, since
the history has no drawing of its own beyond the arrows' recall, which the console's pictures show.
