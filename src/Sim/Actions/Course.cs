using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Actions;

/// <summary>
/// The way that a walker has in front, as the rules know it now. It asks the same questions as the walk itself and changes
/// nothing. A new wall, or a swim that the person did not choose yet, can still change the way.
/// </summary>
public static class Course
{
    /// <param name="world">The world.</param>
    /// <param name="ways">A cache of the one who asks.</param>
    /// <param name="person">The walker.</param>
    /// <param name="most">The answer ends after this number of cells.</param>
    /// <returns>The place of the person, and each corner after it. It is empty for somebody who does not walk.</returns>
    public static IReadOnlyList<Position> Of(World world, Ways ways, Entity person, int most)
    {
        if (!world.TryGet<Doing>(person, out var doing) || doing.Act is not { Deed: Deed.Walk or Deed.Enter } act
            || ActionRules.Check(world, person, act) != Refusal.None || !world.TryGet<Position>(person, out var from))
        {
            return [];
        }
        var target = new Entity(act.Target);
        world.TryGet<Building>(target, out var house);
        if (act.Deed == Deed.Enter && house != null && house.Holds(from))
        {
            return [from, Reach.Spot(house, person)];
        }
        var course = new List<Position> { from };
        var led = Carriers.Led(world, person);
        var roads = Carriers.WaysOf(world, ways, person);
        roads.Refresh(world);
        var at = roads.StartOf(from);
        var goal = act.Target == 0 ? Cell.Of(act.Place!) : Reach.Goal(world, target);
        if (led == null && roads.OutOfSlant(from) is { } outside)
        {
            course.Add(outside);
            at = roads.StartOf(outside);
        }
        if (world.TryGet<Swim>(person, out var swim) && swim.Goal == goal)
        {
            if (!swim.IsOnTheWay)
            {
                Follow(world, roads, person, led, at, swim.From, most, course);
            }
            course.Add(Reach.Spot(swim.To, person));
            at = swim.To;
        }
        if (!roads.CanReach(world, at, goal) && (goal = roads.EndOf(goal)) is var end && !roads.CanReach(world, at, end))
        {
            return course.Count > 1 ? course : [];
        }
        if (!Follow(world, roads, person, led, at, goal, most, course))
        {
            return course;
        }
        var place = act.Target == 0 ? act.Place! : house != null ? null : world.Get<Position>(target);
        course.Add(place != null && goal == Cell.Of(place) ? place : ActionSystem.Spot(goal, person, led));
        if (act.Deed == Deed.Enter && house != null)
        {
            course.Add(Doorway.In(house, course[^1]));
        }
        return course;
    }

    // It is false when the way is longer than the answer may be.
    private static bool Follow(World world, Ways roads, Entity person, Entity? led, Cell at, Cell goal, int most, List<Position> course)
    {
        while (at != goal)
        {
            var next = roads.Foresee(world, person, at, goal);
            if (next == at || course.Count > most)
            {
                return false;
            }
            if (next != goal)
            {
                course.Add(ActionSystem.Spot(world, roads, person, led, at, next));
            }
            at = next;
        }
        return true;
    }
}
