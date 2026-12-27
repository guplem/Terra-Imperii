using System.Numerics;

namespace Terra.Play.Build;

/// <summary>A thing that one or two hands move: a log, a board, a pile, the beam of a cap or the rail of one side.</summary>
public readonly record struct DeckItem(DeckPart Part, int Span, int Number);

/// <summary>
/// Where an item is: its two ends, and its turn around its own line. X goes from the middle line to the side, Y is over the
/// floor, and Z goes along the bridge.
/// </summary>
public readonly record struct DeckPose(Vector3 Tail, Vector3 Front, float Roll = 0)
{
    public DeckPose To(DeckPose other, float share) =>
        new(Vector3.Lerp(Tail, other.Tail, share), Vector3.Lerp(Front, other.Front, share), Roll + ((other.Roll - Roll) * share));

    public DeckPose Moved(Vector3 way) => new(Tail + way, Front + way, Roll);
}

/// <summary>What the hands of a builder do.</summary>
public enum DeckHands : byte
{
    Free,

    /// <summary>Both hands are before the body.</summary>
    Hold,

    /// <summary>A thing is on the right shoulder.</summary>
    Shoulder,

    /// <summary>A rope goes over the right shoulder to the load behind.</summary>
    Rope,

    /// <summary>The back is bent, and the hands are at the feet.</summary>
    Down,
    Hammer,
    Nail,

    /// <summary>Stones lie in both arms.</summary>
    Arms,

    /// <summary>A rope holds the thing that goes down beside the floor.</summary>
    Lower,
    Basket,

    /// <summary>The basket is empty again.</summary>
    Empty,
}

/// <summary>Where each thing of a bridge lies: in the load that somebody pulls, and in the ready bridge.</summary>
internal sealed class DeckPlaces(DeckWork work)
{
    /// <summary>From the top of a pile to its foot. The forms are in `footbridge.py`.</summary>
    public const float PileLength = 5.72f;
    public const float Radius = 0.13f;
    public const float Top = 1.1f;
    public const float Deep = -4.6f;
    private const float Side = 1.09f;
    private const float Foot = 1.51f;

    private static readonly float[] LogSides = [-0.68f, 0.02f, 0.7f];

    /// <summary>Where an item is in the ready bridge.</summary>
    public DeckPose Rest(DeckItem item)
    {
        var (from, to) = (work.Ends[item.Span], work.Ends[item.Span + 1]);
        var side = item.Number == 0 ? -1 : 1;
        var board = from + ((item.Number + 0.5f) * (to - from) / work.Boards(item.Span));
        return item.Part switch
        {
            DeckPart.Beams => new(new(LogSides[item.Number], -0.19f, from), new(LogSides[item.Number], -0.19f, to)),
            DeckPart.Floor => new(new(-1.04f, -0.055f, board), new(1.04f, -0.055f, board)),
            DeckPart.Piles => new(new(side * Side, Top, to), new(side * Foot, Deep, to)),
            DeckPart.Cap => new(new(-1.45f, -0.39f, to), new(1.45f, -0.39f, to)),
            _ => new(new(side * Side, 0.5f, from), new(side * Side, 0.5f, to)),
        };
    }

    /// <summary>Where an item lies in the load of a span. The front of the load is at 0.</summary>
    public DeckPose InLoad(DeckItem item, int load)
    {
        // The last load has no piles, so all of it lies lower.
        var low = work.IsLast(load) ? 0 : 2 * Radius;
        var length = work.Ends[item.Span + 1] - work.Ends[item.Span];
        var side = item.Number == 0 ? -1 : 1;
        switch (item.Part)
        {
            case DeckPart.Piles:
                return new(new(side * 0.3f, Radius, -PileLength), new(side * 0.3f, Radius, 0));
            case DeckPart.Cap:
                return new(new(0, Radius, -5.6f), new(0, Radius, -2.7f), MathF.PI);
            case DeckPart.Beams:
                var log = new Vector3(item.Number == 2 ? 0.3f : -0.3f, low + 0.11f + (item.Number == 1 ? 0.21f : 0), -0.1f);
                return new(log - new Vector3(0, 0, length), log);
            case DeckPart.Floor:
                var all = work.Boards(item.Span);
                var right = Math.Min(9, all);
                var (x, below) = item.Number < right ? (0.3f, right - 1 - item.Number) : (-0.3f, all - 1 - item.Number);
                var board = new Vector3(x, low + (x > 0 ? 0.25f : 0.46f) + (below * 0.067f), -0.2f);
                return new(board - new Vector3(0, 0, 2.08f), board);
            default:
                // The post of a rail goes down behind the boards.
                var high = low + 0.76f + (item.Span == load ? 0.1f : 0);
                return new(new(side * 0.06f, high, -2.5f - (length / 2)), new(side * 0.06f, high, -2.5f + (length / 2)));
        }
    }
}
