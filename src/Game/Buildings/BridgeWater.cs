using Godot;
using Terra.Play.Build;
using Terra.Sim.Buildings;

namespace Terra.Game.Buildings;

// What of a bridge stands in the river.
internal sealed partial class BridgeView
{
    // The form of the posts in `footbridge.py`: from the middle, over the floor and below it, and how far the foot goes out.
    private const float Side = 1.09f;
    private const float Top = 1.1f;
    private const float Deep = 4.6f;
    private const float Foot = 0.42f;

    // The height of the ground below a place of the floor.
    private float Bed(float along)
    {
        if (_work.Style == DeckStyle.Arches)
        {
            // Nobody sees a stone that is in the ground on both sides.
            float[] sides = [-_work.Half - 0.3f, 0, _work.Half + 0.3f];
            return sides.Min(side => HeightOf(World(side, along))) - Position.Y - Place(0, along, 0).Y;
        }
        var (left, right) = (World(-Side - Foot, along), World(Side + Foot, along));
        return ((_land.HeightAt(left.X, left.Y) + _land.HeightAt(right.X, right.Y)) / 2) - _land.FloorOf(Building, left.X, left.Y);
    }

    // The piles that stand in the bed of the river, also while people still hit them.
    private IEnumerable<(int Side, float Along)> StandingPiles()
    {
        foreach (var piece in _work.Pieces.Where(piece => piece.Part == DeckPart.Pier && (Shown >= 1 || _crew?.IsPlaced(new(DeckPart.Pier, piece.Span, 58)) != false)))
        {
            // The river meets the sharp ends of a pier.
            yield return (-1, piece.To);
            yield return (1, piece.To);
        }
        foreach (var piece in _work.Pieces.Where(piece => piece.Part == DeckPart.Piles))
        {
            for (var side = 0; side < 2; side++)
            {
                var pose = Shown >= 1 || _crew is null ? null : _crew.PoseOf(new(DeckPart.Piles, piece.Span, side));
                if (Shown >= 1 || (pose is { } now && Mathf.Abs(now.Front.Z - now.Tail.Z) < 0.5f))
                {
                    yield return ((side * 2) - 1, piece.To);
                }
            }
        }
    }

    // The river makes foam at the piles that stand in it.
    private void Stir()
    {
        List<Vector2> places = [];
        foreach (var (side, along) in StandingPiles())
        {
            var post = World(side * Side, along);
            var (water, top) = (_land.WaterAt(post.X, post.Y), _land.FloorOf(Building, post.X, post.Y) + Top);
            var at = _work.Style == DeckStyle.Arches ? World(side * 2.9f, along) : World(side * (Side + (Foot * (top - water) / (Top + Deep))), along);
            if (_land.DepthAt(at.X, at.Y) > 0)
            {
                places.Add(at);
            }
        }
        _land.StirAt(this, places);
    }
}
