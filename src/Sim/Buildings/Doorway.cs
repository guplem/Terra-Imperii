using Terra.Sim.Actions;
using Terra.Sim.Core;

namespace Terra.Sim.Buildings;

/// <summary>
/// The way of a person through the front of a slanted building. The cells are only near to the door, so the body goes through
/// the true door of the model.
/// </summary>
internal static class Doorway
{
    // In millimetres from the front.
    private const int Before = 500;

    // Who only walks by keeps farther off.
    private const int Posts = Stride.Girth;

    // So near to the line through the door, the body does not touch a post.
    private const int Straight = 120;
    private const int Porch = 3_500;

    // From the front of a well to the person who draws the water.
    private const int BeforeRing = 400;

    /// <summary>The place just before the door.</summary>
    public static Position Step(Building building) => building.Walls.Out(building.DoorAside, building.Walls.HalfDeep + Before);

    /// <summary>In the opening itself. Whoever comes out first goes straight on, so no shoulder touches a post.</summary>
    public static bool IsBetweenPosts(Building building, Position at) => building.Walls is var walls && walls.Into(at) is var (aside, ahead)
        && Math.Abs(aside - building.DoorAside) <= Straight && ahead >= walls.HalfDeep && ahead < walls.HalfDeep + Posts;

    /// <summary>On the way between the entrance and the front.</summary>
    public static bool IsAt(Building building, Position at)
    {
        if (building.Slant == null)
        {
            return false;
        }
        var walls = building.Walls;
        var ((aside, ahead), (end, _)) = (walls.Into(at), walls.Into(building.Entrance.Center));
        const int air = 1_400;
        return ahead >= walls.HalfDeep && ahead <= walls.HalfDeep + Porch && aside >= Math.Min(building.DoorAside, end) - air && aside <= Math.Max(building.DoorAside, end) + air;
    }

    // The ground of a small house has a yard in front of the true wall. So everybody keeps to the line of the door until the
    // middle of the house, and turns only there. In the middle of a well is a ring of stones, so there they stay before it.
    internal static Position Hall(Building building) => building.Walls.Out(building.DoorAside, building.Role == Role.Water ? building.Walls.HalfDeep - BeforeRing : 0);

    /// <summary>The next place inside of a person who goes to an own place, or null when the way to it is free.</summary>
    public static Position? Within(Building building, Position at) => building.Slant != null && building.Role != Role.Water && building.Walls.Into(at) is var (aside, ahead)
        && ahead > Straight && Math.Abs(aside - building.DoorAside) <= Straight ? Hall(building) : null;

    /// <summary>The next place of a person who goes in and is still outside.</summary>
    public static Position In(Building building, Position at)
    {
        if (building.Slant == null)
        {
            return building.Door.Center;
        }
        return Math.Abs(building.Walls.Into(at).Aside - building.DoorAside) > Straight ? Step(building) : Hall(building);
    }

    /// <summary>The next place of a person who is inside and goes out.</summary>
    public static Position Out(Building building, Position at) =>
        Math.Abs(building.Walls.Into(at).Aside - building.DoorAside) > Straight ? Hall(building) : Step(building);
}
