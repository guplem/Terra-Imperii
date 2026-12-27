using Godot;
using Terra.Play.Build;
using Terra.Sim.Buildings;

namespace Terra.Game.Buildings;

/// <summary>Makes the meshes of one bridge from the pieces of its model.</summary>
/// <param name="work">The parts of the bridge.</param>
/// <param name="pieces">The pieces of the model.</param>
/// <param name="place">From the bridge to the node of the mesh.</param>
/// <param name="first">The number of the first variant, so that two bridges are not the same.</param>
internal sealed class DeckMeshes(DeckWork work, DeckPieces pieces, DeckPlace place, int first)
{
    private const float SpanLength = 4;
    private const float RampLength = 2;

    /// <summary>A bridge over flat water, for a photo.</summary>
    public static ArrayMesh Photo(DeckPieces pieces)
    {
        if (pieces.Has("Pier1"))
        {
            return PhotoOfArches(pieces);
        }
        const float end = SpanLength + (2 * RampLength);
        var weld = new DeckPieces.Weld(pieces, (lateral, along, high) =>
            new(-lateral, high + (0.9f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(along / end, 0, 1))), (end / 2) - along));
        weld.Lay("Beams", 0, RampLength, SpanLength);
        weld.Lay("Beams", RampLength, end - RampLength, SpanLength);
        weld.Lay("Beams", end - RampLength, end, SpanLength);
        weld.Lay("RampFloor", 0, RampLength, RampLength);
        weld.Lay("Floor1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampFloor", end, end - RampLength, RampLength);
        weld.Lay("RampRail", 0, RampLength, RampLength);
        weld.Lay("Rail1", RampLength, end - RampLength, SpanLength);
        weld.Lay("RampRail", end, end - RampLength, RampLength);
        weld.Stand("Heads", 0, 1);
        weld.Stand("Heads", end, -1);
        foreach (var along in (float[])[RampLength, end - RampLength])
        {
            weld.Stand("Cap1", along, 1);
        }
        return weld.Build();
    }

    private static ArrayMesh PhotoOfArches(DeckPieces pieces)
    {
        const float end = ArchStones.Arch + (2 * ArchStones.Ramp);
        const float arch = ArchStones.Arch;
        const float ramp = ArchStones.Ramp;
        var weld = new DeckPieces.Weld(pieces, (lateral, along, high) =>
            new(-lateral, high + (1.2f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(along / end, 0, 1))), (end / 2) - along));
        foreach (var (start, stop, turn) in (ReadOnlySpan<(float, float, int)>)[(0, ramp, 1), (end, ramp + arch, -1)])
        {
            foreach (var name in (ReadOnlySpan<string>)["RampWall", "RampBand", "RampRoad", "RampRail"])
            {
                weld.Lay(name, start, stop, ramp);
            }
            weld.Stand("Heads", start, turn);
            weld.Stand("Abutment", stop, turn);
        }
        foreach (var name in (ReadOnlySpan<string>)["Arch1", "Wall1", "FirstTooth", "LastTooth", "Band", "Road1", "Rail1"])
        {
            weld.Lay(name, ramp, ramp + arch, arch);
        }
        return weld.Build();
    }

    /// <summary>The ready bridge.</summary>
    public ArrayMesh Whole()
    {
        var weld = new DeckPieces.Weld(pieces, place);
        foreach (var piece in work.Pieces)
        {
            Put(weld, piece);
        }
        return weld.Build();
    }

    /// <summary>A piece with all its things in place.</summary>
    public ArrayMesh Of(DeckPiece piece)
    {
        var weld = new DeckPieces.Weld(pieces, place);
        Put(weld, piece);
        return weld.Build();
    }

    /// <summary>One thing of a piece at its last place: a log, a board, a pile, or the rail of one side.</summary>
    public ArrayMesh Of(DeckItem item)
    {
        if (work.Style == DeckStyle.Arches)
        {
            return Stone(item);
        }
        var piece = work.Pieces.First(piece => piece.Part == item.Part && piece.Span == item.Span);
        var boards = work.Boards(item.Span);

        // The floor rises in a curve, but nobody carries a bent log.
        Vector3 Straight(float lateral, float along, float high) =>
            place(lateral, piece.From, high).Lerp(place(lateral, piece.To, high), (along - piece.From) / (piece.To - piece.From));
        var weld = new DeckPieces.Weld(pieces, item.Part is DeckPart.Beams or DeckPart.Rail ? Straight : place)
        {
            IsPart = (lateral, along) => item.Part switch
            {
                DeckPart.Cap => true,
                DeckPart.Beams => item.Number == (lateral < -0.33f ? 0 : lateral < 0.36f ? 1 : 2),
                DeckPart.Floor => item.Number == Mathf.Clamp(Mathf.FloorToInt((along - piece.From) / (piece.To - piece.From) * boards), 0, boards - 1),
                _ => item.Number == (lateral < 0 ? 0 : 1),
            },
        };
        Put(weld, piece);
        return weld.Build();
    }

    // A stone at its last place, or a thing of the builders with its tail at 0.
    private ArrayMesh Stone(DeckItem item)
    {
        if (item.Part is not (DeckPart.Centre or DeckPart.Stage or DeckPart.Sled))
        {
            var stone = new DeckPieces.Weld(pieces, place) { Only = (item.Part, item.Number) };
            Put(stone, work.Pieces.First(piece => piece.Part == item.Part && piece.Span == item.Span));
            return stone.Build();
        }
        var tail = item.Part == DeckPart.Stage ? ArchPlan.InStage(item.Number) : default;
        var stretch = item.Part == DeckPart.Centre ? (work.Ends[2] - work.Ends[1]) / ArchStones.Arch : 1;
        var weld = new DeckPieces.Weld(pieces, (lateral, along, high) => new(lateral - tail.X, high, along - tail.Y))
        {
            Only = item.Part == DeckPart.Stage ? (item.Part, item.Number) : null,
        };
        weld.Lay($"{item.Part}", 0, stretch, 1);
        return weld.Build();
    }

    private void Put(DeckPieces.Weld weld, DeckPiece piece)
    {
        var (part, span, from, to) = piece;
        var number = span + first;
        var isRamp = work.IsRamp(span);
        // The model of a ramp begins on the bank.
        var isLast = work.IsLast(span);
        var (start, end) = isLast ? (to, from) : (from, to);
        if (work.Style == DeckStyle.Arches)
        {
            PutArch(weld, piece, start, end);
            return;
        }
        var length = isRamp ? RampLength : SpanLength;
        switch (part)
        {
            case DeckPart.Piles or DeckPart.Cap:
                weld.Stand(pieces.Pick($"{part}", number), to, 1);
                break;
            case DeckPart.Beams:
                weld.Lay("Beams", from, to, SpanLength);
                break;
            case DeckPart.Floor:
                weld.Lay(isRamp ? "RampFloor" : pieces.Pick("Floor", number), start, end, length);
                break;
            default:
                weld.Lay(isRamp ? "RampRail" : pieces.Pick("Rail", number), start, end, length);
                if (isRamp)
                {
                    // The first posts on the bank.
                    weld.Stand("Heads", start, isLast ? -1 : 1);
                }
                break;
        }
    }

    private void PutArch(DeckPieces.Weld weld, DeckPiece piece, float start, float end)
    {
        var (part, span, _, to) = piece;
        var number = span + first;
        var isRamp = work.IsRamp(span);
        var length = isRamp ? ArchStones.Ramp : ArchStones.Arch;
        var turn = work.IsLast(span) ? -1 : 1;
        void Lay(string name) => weld.Lay(isRamp ? $"Ramp{name}" : pieces.Pick(name, number), start, end, length);
        switch (part)
        {
            case DeckPart.Pier:
                weld.Stand(pieces.Pick("Pier", number), to, 1);
                break;
            case DeckPart.Abutment:
                weld.Stand("Abutment", end, turn);
                break;
            case DeckPart.Ring:
                Lay("Arch");
                break;
            case DeckPart.Wall:
                Lay("Wall");
                if (!isRamp)
                {
                    // Each second row of blocks goes over the pier, but it ends at the bank.
                    weld.Lay(span == 1 ? "FirstTooth" : "Tooth", start, end, length);
                }
                if (work.IsLast(span + 1))
                {
                    weld.Lay("LastTooth", start, end, length);
                }
                break;
            case DeckPart.Paving:
                Lay("Road");
                break;
            case DeckPart.Parapet:
                Lay("Rail");
                break;
            case DeckPart.Head:
                weld.Stand("Heads", start, turn);
                break;
            default:
                Lay($"{part}");
                break;
        }
    }
}
