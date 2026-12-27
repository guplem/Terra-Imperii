using Terra.Play.Maps.Drawing;

namespace Terra.Play.Setup;

/// <summary>A flat box in the units of the interface.</summary>
public readonly record struct Box(double Left, double Top, double Right, double Bottom)
{
    public bool Meets(Box other) => Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;

    public bool IsInside(double from, double to) => Left >= from && Top >= from && Right <= to && Bottom <= to;
}

/// <summary>Where the mark of a city stands on the map, with its name.</summary>
/// <param name="X">The middle of the foot of the mark.</param>
/// <param name="Y">The foot of the mark.</param>
/// <param name="IsBeside">The mark is not on the true place, so a line must lead there.</param>
/// <param name="Mark">The room of the mark.</param>
/// <param name="Name">The room of the name.</param>
public readonly record struct MarkPlace(double X, double Y, bool IsBeside, Box Mark, Box Name);

/// <summary>
/// Finds a place for the mark and the name of each city on the map of a new game. They hide no river, no stone, no other city, no
/// other name and no true place.
/// </summary>
public static class MarkPlaces
{
    /// <summary>The height of a line of letters.</summary>
    public const double Line = 26;

    /// <summary>The radius of the dot on a true place.</summary>
    public const double Dot = 3.5;

    private const double HalfWidth = 19;
    private const double Height = 39;
    private const double BelowFoot = 4;
    private const double Gap = 1;

    private const int Turns = 16;
    private const double FirstStep = 16;
    private const double Step = 6;
    private const int Steps = 14;

    // What a place costs. A covered thing costs more than any way.
    private const double Covered = 1_000;
    private const double OffTheLand = 200;
    private const double OnKept = 300;
    private const double MarkOnSea = 100;
    private const double NameOnSea = 10;
    private const double OtherSide = 4;
    private const double Beside = 6;

    /// <summary>The places, in the order of the cities. The first ones choose first.</summary>
    /// <param name="cities">The true place of each city, and the width of its name.</param>
    /// <param name="side">The side of the map.</param>
    /// <param name="room">What a mark may cover.</param>
    /// <param name="around">How much room each true place needs to all sides.</param>
    public static IReadOnlyList<MarkPlace> Of(IReadOnlyList<(double X, double Y, double Width)> cities, double side, MapRoom room, double around = Dot)
    {
        Box[] dots = [.. cities.Select(city => new Box(city.X - around - 1, city.Y - around - 1, city.X + around + 1, city.Y + around + 1))];
        List<MarkPlace> places = [];
        foreach (var (at, city) in cities.Index())
        {
            double Cost(MarkPlace place)
            {
                var (mark, name) = (place.Mark, place.Name);
                var covered = dots.Where((_, i) => i != at || place.IsBeside).Count(dot => dot.Meets(mark) || dot.Meets(name))
                    + places.Count(other => other.Mark.Meets(mark) || other.Mark.Meets(name) || other.Name.Meets(mark) || other.Name.Meets(name));
                var (onMark, onName) = (In(room, mark, side), In(room, name, side));
                return (covered * Covered) + (mark.IsInside(0, side) && name.IsInside(0, side) ? 0 : Covered)
                    + (mark.IsInside(LandDrawing.Rim * side, (1 - LandDrawing.Rim) * side) && name.IsInside(LandDrawing.Rim * side, (1 - LandDrawing.Rim) * side) ? 0 : OffTheLand)
                    + (onMark.Kept + onName.Kept is var kept and > 0 ? OnKept * (1 + kept) : 0) + (MarkOnSea * onMark.Sea) + (NameOnSea * onName.Sea)
                    + (place.IsBeside ? Beside : 0) + Math.Sqrt(Math.Pow(place.X - city.X, 2) + Math.Pow(place.Y - city.Y, 2));
            }
            places.Add(Feet(city.X, city.Y)
                .SelectMany(foot => Names(foot.X, foot.Y, city.Width).Select((name, i) => (Place: new MarkPlace(foot.X, foot.Y, foot.IsBeside, MarkAt(foot.X, foot.Y), name), More: i == 0 ? 0 : OtherSide)))
                .MinBy(each => Cost(each.Place) + each.More).Place);
        }
        return places;
    }

    private static (double Kept, double Sea) In(MapRoom room, Box box, double side) => room.In(box.Left / side, box.Top / side, box.Right / side, box.Bottom / side);

    private static Box MarkAt(double x, double y) => new(x - HalfWidth, y - Height, x + HalfWidth, y + BelowFoot);

    // The true place itself, and then rings around it.
    private static IEnumerable<(double X, double Y, bool IsBeside)> Feet(double x, double y)
    {
        yield return (x, y, false);
        for (var i = 0; i < Steps * Turns; i++)
        {
            var (away, (sin, cos)) = (FirstStep + (i / Turns * Step), Math.SinCos(i % Turns * Math.Tau / Turns));

            // The mark is above its foot, so the middle of the mark goes around the place and not the foot.
            yield return (x + (cos * (away + 8)), y + (sin * (away + 8)) + (Height / 2 * (1 - Math.Abs(sin))) + (sin > 0 ? Height * sin : 0), true);
        }
    }

    // Below is the usual place.
    private static Box[] Names(double x, double y, double width)
    {
        var mark = MarkAt(x, y);
        Box At(double left, double top) => new(left, top, left + width, top + Line);
        return
        [
            At(x - (width / 2), mark.Bottom + Gap),
            At(mark.Right + Gap, mark.Bottom - Line),
            At(mark.Left - Gap - width, mark.Bottom - Line),
            At(x - (width / 2), mark.Top - Gap - Line),
        ];
    }
}
