using System.Numerics;
using ImGuiNET;

namespace Diagnostics;

/// <summary>Draws an <see cref="OverlayModel"/> with Dear ImGui, in a host's ImGui frame.</summary>
/// <remarks>
/// <para>
/// The overlay is two columns of lines on the host's foreground, each on a backing of black at
/// half alpha and light gray text, with no window, header or border, in the neutral look of the
/// console and the panel. It takes no mouse and no key and no color from the host's theme. The
/// head's lines stand at the top left with the strip of the last 240 frames' times under them and
/// the lines beside it next to it, the left column's lines under both, and the right column's at
/// the top right.
/// </para>
/// <para>
/// A line of the right column that would meet a line of the left, or the strip, goes down under
/// what it would meet and the lines after it follow, so a narrow window keeps the columns apart
/// with every line whole and in its order. A line wider than the window is broken after its last
/// comma that fits, or its last space, and its pieces stand one under the other. The strip is a
/// bar a frame, green to 60 frames a second, yellow to 30 and red past it, with faint rows at the
/// two rates, and holds no bar at its left until 240 frames have been kept. The font is the
/// host's, and the sizes are in ImGui's units.
/// </para>
/// <para>
/// <see cref="Draw"/> is called on the host's thread between the host's <c>NewFrame</c> and
/// <c>Render</c>, and the host calls <see cref="OverlayModel.Frame"/> once a frame as it does for
/// any drawing of the model.
/// </para>
/// </remarks>
/// <param name="model">The overlay drawn.</param>
public sealed class ImGuiOverlay(OverlayModel model)
{
    // Three pixels of backing around a line's text on each side, the columns two in from the
    // window's edges and eight at least between them, as the debug overlay of an engine sets them.
    private const float Pad = 3f, Margin = 2f, Gap = 8f, Rule = 2f;

    // The strip, a bar a frame and a bit more than a unit a millisecond up, its top 50
    // milliseconds, so a frame of 20 a second fills it.
    private const float StripHeight = 48f, StripTop = 50f;

    private static readonly Vector4 Fast = new(80 / 255f, 220 / 255f, 100 / 255f, 1f),
        Slow = new(240 / 255f, 200 / 255f, 60 / 255f, 1f),
        Stall = new(240 / 255f, 80 / 255f, 70 / 255f, 1f),
        Faint = new(160 / 255f, 160 / 255f, 160 / 255f, 160 / 255f);

    private readonly OverlayModel _model = model ?? throw new ArgumentNullException(nameof(model));

    /// <summary>Draws the overlay where its model is shown, and nothing where it is not.</summary>
    /// <param name="window">The host's window's size in ImGui's units.</param>
    public void Draw(Vector2 window)
    {
        if (!_model.Shown) return;

        var line = ImGui.GetTextLineHeight() + Rule;
        var (boxes, strip) = Place(_model, window.X, text => ImGui.CalcTextSize(text).X, line);
        var list = ImGui.GetForegroundDrawList();
        var backing = NeutralLook.U32(NeutralLook.Ground);
        var ink = NeutralLook.U32(NeutralLook.Text);
        foreach (var (text, x, y, wide) in boxes)
        {
            list.AddRectFilled(new Vector2(x, y), new Vector2(x + wide, y + line), backing);
            list.AddText(new Vector2(x + Pad, y + Rule / 2f), ink, text);
        }

        DrawStrip(list, new Vector2(Margin, strip), _model.FrameTimes);
    }

    /// <summary>A line of the overlay where it is drawn, with its backing's box.</summary>
    internal readonly record struct Box(string Text, float X, float Y, float Wide);

    /// <summary>
    /// Places the overlay's lines in a window of the width given, and answers them with the
    /// strip's top, the lines' text measured by a function of the host's font.
    /// </summary>
    /// <param name="overlay">The overlay whose lines are placed.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="measure">A text's width in the host's font.</param>
    /// <param name="line">A line's height with its backing.</param>
    internal static (List<Box> Lines, float Strip) Place(OverlayModel overlay, float width, Func<string, float> measure, float line)
    {
        var boxes = new List<Box>();
        float Left(string text, float x, float y)
        {
            foreach (var piece in Pieces(text, width - Margin - x, measure))
            {
                if (piece.Length > 0) boxes.Add(new(piece, x, y, measure(piece) + 2 * Pad));
                y += line;
            }

            return y;
        }

        var y = Margin;
        foreach (var text in overlay.Lines(OverlayPlace.Head)) y = Left(text, Margin, y);
        var strip = y;
        var beside = y;
        foreach (var text in overlay.Lines(OverlayPlace.Beside)) beside = Left(text, Margin + OverlayModel.StripFrames + Pad, beside);
        y = MathF.Max(y + StripHeight + Pad, beside);
        foreach (var text in overlay.Lines(OverlayPlace.Left)) y = Left(text, Margin, y);

        // What the right column keeps clear of, the left's lines and the strip, each as its right
        // edge with the gap, its top and its bottom.
        var taken = boxes.Select(box => (Right: box.X + box.Wide + Gap, Top: box.Y, Bottom: box.Y + line)).ToList();
        taken.Add((Margin + OverlayModel.StripFrames + Gap, strip, strip + StripHeight));

        y = Margin;
        foreach (var text in overlay.Lines(OverlayPlace.Right))
            foreach (var piece in Pieces(text, width - 2 * Margin, measure))
            {
                if (piece.Length > 0)
                {
                    var wide = measure(piece) + 2 * Pad;
                    var x = width - Margin - wide;
                    // Down under each thing met, until the line meets none, which ends, as each
                    // step goes below what it met.
                    while (taken.FindIndex(t => t.Right > x && t.Top < y + line && y < t.Bottom) is var met and >= 0) y = taken[met].Bottom;
                    boxes.Add(new(piece, x, y, wide));
                }

                y += line;
            }

        return (boxes, strip);
    }

    // A line in pieces whose backings are no wider than the room given, each broken after the last
    // comma that fits, or at the last space, and a word wider than the room a piece of its own.
    private static List<string> Pieces(string text, float room, Func<string, float> measure)
    {
        var pieces = new List<string>();
        while (measure(text) + 2 * Pad > room)
        {
            int Fitting(string mark)
            {
                for (var at = text.LastIndexOf(mark, StringComparison.Ordinal); at > 0; at = text.LastIndexOf(mark, at - 1, StringComparison.Ordinal))
                    if (measure(text[..(at + mark.Length - 1)]) + 2 * Pad <= room) return at + mark.Length - 1;
                return -1;
            }

            var cut = Fitting(", ") is var comma and > 0 ? comma : Fitting(" ");
            // Past the line's indent, so an indented line's first word is a piece, not its indent.
            if (cut < 0) cut = text.IndexOf(' ', text.Length - text.TrimStart().Length);
            if (cut < 0) break;
            pieces.Add(text[..cut].TrimEnd());
            text = text[cut..].TrimStart();
        }

        pieces.Add(text);
        return pieces;
    }

    // The frames' times as bars, a column a frame with the newest at the right, on black at half
    // with faint rows at 60 and 30 frames a second.
    private static void DrawStrip(ImDrawListPtr list, Vector2 at, IReadOnlyList<float> times)
    {
        var frames = OverlayModel.StripFrames;
        list.AddRectFilled(at, at + new Vector2(frames, StripHeight), NeutralLook.U32(NeutralLook.Ground));
        foreach (var fps in (ReadOnlySpan<float>)[60f, 30f])
        {
            var y = at.Y + StripHeight - MathF.Round(1000f / fps / StripTop * StripHeight);
            list.AddRectFilled(new Vector2(at.X, y), new Vector2(at.X + frames, y + 1f), NeutralLook.U32(Faint));
        }

        var empty = frames - times.Count;
        for (var i = 0; i < times.Count; i++)
        {
            var ms = times[i];
            var bar = Math.Clamp(MathF.Ceiling(ms / StripTop * StripHeight), 1f, StripHeight);
            var color = ms <= 1000f / 60 + 0.5f ? Fast : ms <= 1000f / 30 + 0.5f ? Slow : Stall;
            var x = at.X + empty + i;
            list.AddRectFilled(new Vector2(x, at.Y + StripHeight - bar), new Vector2(x + 1f, at.Y + StripHeight), NeutralLook.U32(color));
        }
    }
}
