using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>A piece of a bridge, in the order in which people build it. The first five are of wood.</summary>
public enum DeckPart
{
    Beams,
    Floor,

    /// <summary>The posts at the far end of a span. They go down into the bed of the river.</summary>
    Piles,

    /// <summary>The beam between the piles, below the floor.</summary>
    Cap,
    Rail,

    /// <summary>The end of the bank, on which the first arch stands.</summary>
    Abutment,
    Pier,

    /// <summary>The stones of the arch.</summary>
    Ring,
    Wall,

    /// <summary>The flat stones on the wall.</summary>
    Band,

    /// <summary>Rubble between the walls.</summary>
    Fill,
    Paving,
    Parapet,

    /// <summary>The pillars at the bank.</summary>
    Head,

    /// <summary>The wood below a new arch. People need this and the next two only during the work.</summary>
    Centre,

    /// <summary>The floor of the builders over the water.</summary>
    Stage,
    Sled,
}

/// <summary>One piece from one place of the bridge to another one, in metres from the front end.</summary>
/// <param name="Part">What it is.</param>
/// <param name="Span">The number of the span. The first one and the last one are the ramps.</param>
/// <param name="From">The near end.</param>
/// <param name="To">The far end. Piles stand there.</param>
public readonly record struct DeckPiece(DeckPart Part, int Span, float From, float To);

/// <summary>The parts of a bridge: where each span begins, and what stands there when the bridge is ready.</summary>
public sealed class DeckWork
{
    // The length that a span of wood would like to have, and the longest arch.
    private const float Span = 4;
    private const float Arch = 7;

    private static readonly DeckPart[] Wood = [DeckPart.Beams, DeckPart.Floor, DeckPart.Piles, DeckPart.Cap, DeckPart.Rail];
    private static readonly DeckPart[] Bank = [DeckPart.Abutment, DeckPart.Wall, DeckPart.Band, DeckPart.Fill, DeckPart.Paving, DeckPart.Parapet, DeckPart.Head];
    private static readonly DeckPart[] Stone = [DeckPart.Pier, DeckPart.Ring, DeckPart.Wall, DeckPart.Band, DeckPart.Fill, DeckPart.Paving, DeckPart.Parapet];

    // The boards of the pieces "Floor" and "RampFloor" in `footbridge.py`.
    private const int SpanBoards = 15;
    private const int RampBoards = 7;

    private readonly float[] _ends;

    public DeckWork(Building bridge)
    {
        const float cell = Land.CellSize / 1000f;
        Style = bridge.Kind.Deck!.Style;
        Half = bridge.Kind.Width * cell / 2;
        var ramp = bridge.Kind.Deck.Ramp * cell;
        Length = bridge.Kind.Depth * cell;
        var over = Length - (2 * ramp);
        var count = Math.Max(1, Style == DeckStyle.Arches ? (int)MathF.Ceiling(over / Arch) : (int)MathF.Round(over / Span));
        _ends = [0, .. Enumerable.Range(0, count + 1).Select(i => ramp + ((Length - (2 * ramp)) * i / count)), Length];
        Pieces =
        [
            .. Enumerable.Range(0, Spans).SelectMany(span => PartsOf(span).Select(part => new DeckPiece(part, span, _ends[span], _ends[span + 1])))
                .Where(piece => piece.Part is not (DeckPart.Piles or DeckPart.Cap) || !IsLast(piece.Span))

                // The last arch stands on the other bank.
                .Where(piece => piece.Part != DeckPart.Pier || !IsLast(piece.Span + 1)),
        ];
    }

    public DeckStyle Style { get; }

    public float Length { get; }

    /// <summary>From the middle line to the edge of its cells.</summary>
    public float Half { get; }

    /// <summary>The middle line of the goods on the bank, beside the bridge.</summary>
    public float Store => Style == DeckStyle.Arches ? -Crossings.StackAside / 1000f : LogPlan.Store;

    public int Spans => _ends.Length - 1;

    /// <summary>All pieces of the ready bridge.</summary>
    public IReadOnlyList<DeckPiece> Pieces { get; }

    /// <summary>The ends of the spans, in metres from the front end.</summary>
    public IReadOnlyList<float> Ends => _ends;

    private DeckPart[] PartsOf(int span) => Style == DeckStyle.Logs ? Wood : IsRamp(span) ? Bank : Stone;

    public bool IsRamp(int span) => span == 0 || IsLast(span);

    public bool IsLast(int span) => span == Spans - 1;

    /// <summary>The boards of a span.</summary>
    public int Boards(int span) => IsRamp(span) ? RampBoards : SpanBoards;

    /// <summary>The far end of the last board that lies, in metres.</summary>
    /// <param name="isThere">Says if a board of a span lies there.</param>
    public float FloorTo(Func<int, int, bool> isThere)
    {
        for (var span = 0; span < Spans; span++)
        {
            var boards = Boards(span);
            for (var board = 0; board < boards; board++)
            {
                if (!isThere(span, board))
                {
                    return Ends[span] + ((Ends[span + 1] - Ends[span]) * board / boards);
                }
            }
        }
        return Length;
    }
}
