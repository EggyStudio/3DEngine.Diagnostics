using System.Text;

namespace Diagnostics;

/// <summary>
/// The console's history kept across runs in one text file beside the settings, a line for each
/// line entered, oldest first.
/// </summary>
/// <remarks>
/// <para>
/// The file is UTF-8 with a line to a history line, and holds at most the hundred lines the
/// history holds, the newest. A host reads it once the console is made, so the player's arrows
/// recall what an earlier run entered, and writes it as the program ends, on its own thread as the
/// console's <see cref="ConsoleModel.Submit"/> runs. A line that holds a line end is written as
/// one line, its line ends as blanks, since the file ends a history line at one.
/// </para>
/// <para>
/// A missing file reads as an empty history. A line the file holds that is blank is not a history
/// line, and a line twice in a row is held once, as the history holds it. The text goes to a file
/// beside the path first, which then takes the path's place, so a program stopped midway leaves
/// the file as it was, and the file is written only where its text would change.
/// </para>
/// <para>
/// A host disposes the file as its program stops. The file then writes once more where the history
/// changed, and writes nothing again. A write that fails then is told through
/// <see cref="Trouble"/>, since a program stopping has nowhere to take the exception.
/// </para>
/// </remarks>
public sealed class HistoryFile : IDisposable
{
    private readonly object _gate = new();
    private ConsoleModel? _console;
    private string? _held;
    private bool _stopped;

    /// <summary>Makes the file at a path, which is read and written when asked.</summary>
    /// <param name="path">The file's path.</param>
    public HistoryFile(string path) => Path = path ?? throw new ArgumentNullException(nameof(path));

    /// <summary>The file's path.</summary>
    public string Path { get; }

    /// <summary>
    /// Raised with a sentence where the file could not be written as the program stops.
    /// </summary>
    public event Action<string>? Trouble;

    /// <summary>
    /// The file of a game in the player's folder, <c>history.txt</c> in the folder of the game's
    /// name beside its <c>settings.txt</c>.
    /// </summary>
    /// <param name="game">The game's name, a folder's name.</param>
    public static HistoryFile For(string game)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(game);
        var data = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new HistoryFile(System.IO.Path.Combine(data, game, "history.txt"));
    }

    /// <summary>
    /// Reads the file into a console's history, before the lines entered this run.
    /// </summary>
    /// <remarks>
    /// The lines come before any the console already holds, the newest hundred of them all kept. A
    /// file that was disposed cannot read again.
    /// </remarks>
    /// <param name="console">The console whose history takes the lines.</param>
    public void Read(ConsoleModel console)
    {
        ArgumentNullException.ThrowIfNull(console);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            _console = console;
            _held = File.Exists(Path) ? File.ReadAllText(Path, Encoding.UTF8).ReplaceLineEndings("\n") : "";
            console.Remember(_held.Split('\n'));
        }
    }

    /// <summary>
    /// Writes the file from a console's history where its text would change, and says whether it
    /// wrote.
    /// </summary>
    /// <remarks>A file that was disposed writes nothing.</remarks>
    /// <param name="console">The console whose history is kept.</param>
    public bool Write(ConsoleModel console)
    {
        ArgumentNullException.ThrowIfNull(console);
        lock (_gate)
        {
            if (_stopped) return false;
            var text = Text(console);
            if (text == _held) return false;
            if (System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path)) is { Length: > 0 } folder)
                Directory.CreateDirectory(folder);
            var beside = Path + ".tmp";
            File.WriteAllText(beside, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(beside, Path, overwrite: true);
            _held = text;
            return true;
        }
    }

    /// <summary>
    /// Writes the file once more where the history changed, and writes nothing again.
    /// </summary>
    /// <remarks>A second call does nothing.</remarks>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_stopped) return;
            try
            {
                if (_console is { } console) Write(console);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Trouble?.Invoke($"{System.IO.Path.GetFileName(Path)} is not written. {error.Message}");
            }

            _stopped = true;
        }
    }

    /// <summary>The text <see cref="Write"/> writes for a console's history.</summary>
    /// <param name="console">The console whose history is kept.</param>
    public static string Text(ConsoleModel console)
    {
        ArgumentNullException.ThrowIfNull(console);
        var text = new StringBuilder();
        foreach (var line in console.History) text.Append(line.ReplaceLineEndings(" ")).Append('\n');
        return text.ToString();
    }
}
