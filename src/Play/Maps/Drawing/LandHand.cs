using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>Finds the places of the mountains, the trees, the stones and the grass, and draws them from far to near.</summary>
internal sealed class LandHand(MapHand hand)
{
    // The lowest land that gets a hill, in metres, and the metres between the lowest and the highest sign. A land with
    // higher mountains takes its own highest one, so that they still differ.
    private const float LowestHill = 8;
    private const float LowestSign = 13;
    private const float Span = 62;
    private const float LeastRough = 0.9f;

    // The share of the full height where a soft hill becomes a mountain.
    private const float Mountain = 0.27f;
    private const float Wood = 1.55f;

    private readonly List<(Vector2 At, Vector2 Reach)> _taken = [];
    private readonly List<(float Row, Action Draw)> _signs = [];
    private readonly List<Vector2> _hills = [];
    private readonly float _sign = hand.Frame.Sign;
    private readonly bool _isSmall = hand.Frame.IsSmall;

    public void Draw()
    {
        var (chart, unit) = (hand.Chart, hand.Frame.Unit);
        // The stones come first, because no city may hide them. The mark of the city makes room.
        foreach (var zone in chart.Zones)
        {
            var (at, room) = (hand.Frame.On(zone.Middle), new Vector2(24, 16) * _sign);
            if (IsFree(at, room))
            {
                Take(at, room, 10 * unit, zone.Material switch
                {
                    Material.Stone => () => PlantForms.Stones(hand, at),
                    Material.Ore => () => PlantForms.Ore(hand, at),
                    Material.Clay => () => PlantForms.Clay(hand, at),
                    _ => throw new InvalidOperationException($"{zone.Material} has no sign."),
                });
            }
        }
        foreach (var city in chart.Cities)
        {
            _taken.Add((hand.Frame.On(city) - new Vector2(0, 6 * unit), new Vector2(26, 18) * unit));
        }
        Hills();
        HillsOfQuarries();
        Woods();
        if (!_isSmall)
        {
            Grass();
        }
        if (chart.IsBare)
        {
            Dunes();
        }
        foreach (var (_, draw) in _signs.OrderBy(sign => sign.Row))
        {
            draw();
        }
    }

    // The highest place comes first. Then each lower one gets a sign where there is room.
    private void Hills()
    {
        const int step = 3;
        List<(float High, Vector2 At)> places = [];
        for (var row = step - 1; row < Fields.Side; row += step)
        {
            for (var column = step - 1; column < Fields.Side; column += step)
            {
                var at = (row * Fields.Side) + column;
                var height = hand.Chart.Height[at];
                var high = height + ((height - hand.Chart.HeightAround[at]) * 1.3f);
                if (height > LowestHill && high > LowestSign && hand.Chart.Rough[at] > LeastRough)
                {
                    places.Add((high, Fields.PlaceOf(column, row)));
                }
            }
        }
        var span = places.Select(place => place.High - LowestSign).Append(Span).Max();
        foreach (var (high, place) in places.OrderByDescending(place => place.High))
        {
            var (tall, some, other) = ((high - LowestSign) / span, hand.Dice.Next(), hand.Dice.Next());
            var size = new Vector2((36 + (58 * MathF.Pow(tall, 0.8f))) * (0.82f + (0.5f * some)), (12 + (52 * tall)) * (0.85f + (0.35f * other))) * _sign;
            var foot = hand.Frame.On(place) + new Vector2((other - 0.5f) * 10 * _sign, (size.Y * 0.35f) + ((some - 0.5f) * 8 * _sign));
            var isMountain = tall >= Mountain;
            var room = new Vector2(size.X * (isMountain ? 0.41f : 0.5f), MathF.Max(size.Y * (isMountain ? 0.38f : 0.62f), 8 * _sign));
            if (IsFree(foot, room) && IsOnLand(foot, size * 0.95f, _isSmall ? 19 : 9))
            {
                var seed = hand.Dice.Next();
                _hills.Add(foot);
                Take(foot, room, 0, () =>
                {
                    if (isMountain)
                    {
                        HillForms.Mountain(hand, foot, size, tall, seed);
                    }
                    else
                    {
                        HillForms.Hill(hand, foot, size, seed);
                    }
                });
            }
        }
    }

    // A quarry can lie on a hill that stands alone, such as one at a coast. Then its stones take the room of the hill. But
    // people know the place by the hill, so it stands behind the stones.
    private void HillsOfQuarries()
    {
        const float alone = 9;
        var (chart, frame, size, near) = (hand.Chart, hand.Frame, new Vector2(56, 34) * _sign, 40 * hand.Frame.Unit);
        float Over(Vector2 pixel) => hand.At(chart.Height, pixel) - hand.At(chart.HeightAround, pixel);
        var around = Enumerable.Range(-8, 17).SelectMany(x => Enumerable.Range(-8, 17).Select(y => new Vector2(x, y) * near / 8)).Where(away => away.Length() <= near).ToList();
        foreach (var stones in chart.Zones.Where(zone => zone.Material == Material.Stone).Select(zone => frame.On(zone.Middle)))
        {
            var top = around.Select(away => stones + away).MaxBy(Over);
            if (Over(top) <= alone || _hills.Exists(hill => Vector2.Distance(hill, top) < 40 * _sign))
            {
                continue;
            }
            // The large sign of a small picture can reach the sea. Then the hill moves to the nearest place with room.
            var feet = around.OrderBy(away => away.LengthSquared()).Select(away => top + away + new Vector2(0, size.Y * 0.35f)).Select(foot => foot with { Y = MathF.Min(foot.Y, stones.Y) });
            foreach (var foot in feet.Where(foot => IsOnLand(foot, size * 0.7f, 0)).Take(1))
            {
                Take(foot, size * new Vector2(0.4f, 0.4f), 0, () => HillForms.Mountain(hand, foot, size, 0.35f, 0.6f));
            }
        }
    }

    private void Woods()
    {
        var (frame, dice, step) = (hand.Frame, hand.Dice, (_isSmall ? 15 : 17.5f) * _sign);
        for (var row = 0; row * step * 0.62f < frame.End - frame.Start; row++)
        {
            for (var column = 0; column * step < frame.End - frame.Start; column++)
            {
                var foot = new Vector2(frame.Start) + (new Vector2(column + (row % 2 / 2f) + 0.2f + dice.Between(-0.2f, 0.2f), (row * 0.62f) + 0.6f + dice.Between(-0.16f, 0.16f)) * step);
                var (leaves, needles, size) = (hand.At(hand.Chart.Leaves, foot), hand.At(hand.Chart.Needles, foot), dice.Between(0.88f, 1.18f) * _sign);
                if (leaves + needles > Wood && IsOnLand(foot, new Vector2(8, 17) * _sign, _isSmall ? 18 : 6) && IsFree(foot, new Vector2(5, 3) * _sign))
                {
                    var (isPine, seed) = (dice.Next() * (leaves + needles) < needles, dice.Next());
                    _signs.Add((foot.Y, isPine ? () => PlantForms.Cypress(hand, foot, size, seed) : () => PlantForms.Tree(hand, foot, size, seed)));
                }
            }
        }
    }

    // Green grass on the good fields, and some dry grass on the other open land.
    private void Grass()
    {
        const int tries = 1_100;
        var (chart, unit) = (hand.Chart, hand.Frame.Unit);
        for (var i = 0; i < tries; i++)
        {
            var foot = hand.Anywhere();
            var isGreen = hand.At(chart.Fertile, foot) > 0.55f;
            var isOpen = (hand.At(chart.Height, foot) < 14 || hand.At(chart.Rough, foot) < LeastRough) && hand.At(chart.Leaves, foot) + hand.At(chart.Needles, foot) < 1.3f;
            var room = (isGreen ? new Vector2(11, 7) : new Vector2(24, 15)) * unit;
            if (isOpen && (isGreen || !chart.IsBare) && IsOnLand(foot, new Vector2(12, 8) * unit, 12) && IsFree(foot, room))
            {
                Take(foot, room * 0.9f, 0, () => PlantForms.Grass(hand, foot, isGreen));
            }
        }
    }

    // Dry land with no tree far around gets the soft lines of sand, so a desert is not an empty sheet.
    private void Dunes()
    {
        const int tries = 1_500;
        var (chart, unit) = (hand.Chart, _sign);
        for (var i = 0; i < tries; i++)
        {
            var foot = hand.Anywhere();
            if (hand.At(chart.Fertile, foot) < 0.25f && hand.At(chart.WoodsAround, foot) < 0.05f && IsOnLand(foot, new Vector2(40, 12) * unit, 24) && IsFree(foot, new Vector2(22, 12) * unit))
            {
                var wide = hand.Dice.Between(18, 40) * unit;
                Take(foot, new Vector2(wide * 1.25f, 14 * unit), 0, () => HillForms.Dune(hand, foot, wide));
            }
        }
    }

    private void Take(Vector2 at, Vector2 reach, float nearer, Action draw)
    {
        _taken.Add((at, reach));
        _signs.Add((at.Y + nearer, draw));
    }

    private bool IsFree(Vector2 at, Vector2 reach) => _taken.TrueForAll(other => ((at - other.At) / (reach + other.Reach)).LengthSquared() >= 1);

    // The foot and the top stand on dry land, inside the map, and some units away from a river.
    private bool IsOnLand(Vector2 foot, Vector2 size, float fromRiver)
    {
        Vector2[] places = [.. Enumerable.Range(-2, 5).Select(i => foot + new Vector2(i * size.X / 4, 0)), foot - new Vector2(0, size.Y / 2), foot - new Vector2(0, size.Y)];
        var edge = 3 * hand.Frame.Unit;
        return Array.TrueForAll(places, place =>
            place.X > hand.Frame.Start + edge && place.Y > hand.Frame.Start + edge && place.X < hand.Frame.End - edge && place.Y < hand.Frame.End - edge
            && hand.At(hand.Chart.Dry, place) > 0.55f && hand.Away(hand.Chart.FromRiver, place) > fromRiver);
    }
}
