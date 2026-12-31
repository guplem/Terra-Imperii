using System.Collections.Frozen;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Farming;

/// <summary>This farm takes over the field of the old one as soon as it is ready. It has the field alone when the old one is gone.</summary>
/// <param name="Old">The number of the entity of the old farm.</param>
public sealed record TakesOver(int Old);

/// <summary>
/// A better farm takes over the field of the old one, with all that grows there. The field lies around the old farm, so the new
/// house stands beside it. People work in the old farm until the new one is ready, and only then they take it down. So a site
/// that waits for goods, or that the player cancels, costs no harvest.
/// </summary>
public static class FarmChange
{
    /// <summary>In cells. A field of the largest size is not farther from its middle to its edge.</summary>
    private const int Search = 14;

    /// <summary>A house that has more cells between it and the field does not stand beside it.</summary>
    private const int Beside = 2;

    /// <summary>The new farm beside the field. With no such place, it is the usual one, and <see cref="Check"/> says no.</summary>
    /// <param name="world">The world.</param>
    /// <param name="old">The farm that goes away.</param>
    /// <param name="usual">The new farm with the entrance of the old one.</param>
    /// <param name="city">The city that builds.</param>
    internal static Building PlaceFor(World world, Entity old, Building usual, int city)
    {
        if (!CanTake(world, old, usual, city, out var field))
        {
            return usual;
        }
        var before = world.Get<Building>(old);
        var plots = field!.Cells.ToFrozenSet();
        var around = plots.SelectMany(cell => Square(cell, Beside)).ToHashSet();
        var (left, right) = (plots.Min(cell => cell.C) - Farthest(usual), plots.Max(cell => cell.C) + Farthest(usual));
        var (top, bottom) = (plots.Min(cell => cell.R) - Farthest(usual), plots.Max(cell => cell.R) + Farthest(usual));
        foreach (var (dc, dr) in Offsets)
        {
            var middle = new Position(before.Middle.X + (dc * Land.CellSize), before.Middle.Z + (dr * Land.CellSize));
            var cell = Cell.Of(middle);
            if (cell.C < left || cell.C > right || cell.R < top || cell.R > bottom || plots.Contains(cell))
            {
                continue;
            }

            // The door looks to the field: first the side that turns most to the old farm.
            foreach (var turn in Enumerable.Range(0, 4).OrderByDescending(turn => Toward(before.Degrees + (turn * 90), -dc, -dr)).ThenBy(turn => turn))
            {
                var place = usual.StandAt(middle, (before.Degrees + (turn * 90)) % 360);

                // The cheap questions come first, because most places lie on the field.
                if (place.Cells().Any(around.Contains) && IsBeside(place, before, plots) && Placement.Check(world, place, city) == Refusal.None)
                {
                    return place;
                }
            }
        }
        return usual;
    }

    private static int Farthest(Building house) => Beside + Math.Max(house.Kind.Width, house.Kind.Depth);

    // The nearest first. All cities look in the same order.
    private static readonly (int Dc, int Dr)[] Offsets =
        [.. Enumerable.Range(-Search, (2 * Search) + 1).SelectMany(dc => Enumerable.Range(-Search, (2 * Search) + 1).Select(dr => (dc, dr))).OrderBy(at => (at.dc * at.dc) + (at.dr * at.dr))];

    private static IEnumerable<Cell> Square(Cell cell, int wide) =>
        Enumerable.Range(-wide, (2 * wide) + 1).SelectMany(dc => Enumerable.Range(-wide, (2 * wide) + 1).Select(dr => new Cell(cell.C + dc, cell.R + dr)));

    // The front looks to the south with 0 degrees, and to the west with 90. A small lean does not count.
    private static int Toward(int degrees, int dc, int dr) => ((degrees + 45) / 90 % 4) switch
    {
        0 => dr,
        1 => -dc,
        2 => -dr,
        _ => dc,
    };

    /// <summary>Says if this farm can take over the field.</summary>
    internal static Refusal Check(World world, Entity old, Building next, int city)
    {
        var refusal = Problem(world, old, next, city, out var field);
        return refusal != Refusal.None ? refusal
            : field!.Cells.Any(cell => Farms.IsTooFar(next, cell)) ? Refusal.TooFarFromTheFarm
            : !IsBeside(next, world.Get<Building>(old), field.Cells.ToFrozenSet()) ? Refusal.SomethingInTheWay
            : Placement.Check(world, next, city);
    }

    // What no place can change, so nobody has to look for one.
    private static bool CanTake(World world, Entity old, Building next, int city, out Field? field) => Problem(world, old, next, city, out field) == Refusal.None;

    private static Refusal Problem(World world, Entity old, Building next, int city, out Field? field)
    {
        field = world.TryGet<Field>(old, out var its) ? its : null;
        return field is not { Cells.Count: > 0 } || world.Get<Building>(old).Kind.Gathers != next.Kind.Gathers ? Refusal.WrongPlace
            : world.Has<Site>(old) || world.Has<Demolition>(old) || After(world, old) != null ? Refusal.NotReady
            : field.Cells.Count > next.Kind.MostPlots ? Refusal.TooLarge
            : Knowledge.KnowledgeRules.Check(world, new(next.Type, next.Builders), city);
    }

    // The old farm still stands, and its goods lie before its door.
    private static bool IsBeside(Building farm, Building old, FrozenSet<Cell> plots) =>
        !plots.Contains(farm.Entrance) && !farm.Covers(old.Entrance) && !old.Covers(farm.Entrance)
        && !farm.Cells().Any(cell => plots.Contains(cell) || old.Covers(cell)) && !plots.Any(cell => Farms.IsTooFar(farm, cell));

    /// <summary>The farm or the site that takes the place of this one, or null.</summary>
    internal static Entity? After(World world, Entity old)
    {
        var all = world.All<TakesOver>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Old == old.Id)
            {
                return all[i].Entity;
            }
        }
        return null;
    }

    /// <summary>The new farm has the field already, so this one cannot open again.</summary>
    public static bool IsReplaced(World world, Entity old) => After(world, old) is { } farm && !world.Has<Site>(farm);

    /// <summary>The site of the new farm begins. The old one goes on.</summary>
    internal static void Begin(World world, Entity old, Building next, int city)
    {
        var site = Construction.Found(world, next, false, city);
        world.Set(site, new Heir(Territory.Age(world, old)));
        world.Set(site, new TakesOver(old.Id));
    }

    /// <summary>The new farm is ready. The field and the farmers go there, and people take the old one down.</summary>
    internal static void Open(World world, Entity farm)
    {
        if (!world.TryGet<TakesOver>(farm, out var after))
        {
            return;
        }
        var old = new Entity(after.Old);
        if (!world.Has<Building>(old))
        {
            // The player took it down before. The field already came here.
            Widen(world, farm);
            return;
        }
        Give(world, old, farm);
        if (!world.Has<Demolition>(old))
        {
            Crews.Hand(world, [.. world.All<Job>().Where(item => item.Component.Workplace == old.Id)], farm);
            Demolishing.Start(world, old, null);
        }
    }

    /// <summary>The old farm is down. The field grows over its place.</summary>
    /// <param name="world">The world.</param>
    /// <param name="old">The old farm, just before it goes away.</param>
    internal static void Leave(World world, Entity old)
    {
        if (After(world, old) is { } farm && world.Has<Field>(old))
        {
            Give(world, old, farm);
        }
    }

    /// <summary>The plots that the larger farm would add to the field when it is ready.</summary>
    internal static IEnumerable<Cell> NewPlots(World world, Entity old, Building next, int city) => world.TryGet<Field>(old, out var field)
        ? Farms.Suggest(world, next, next.Kind.MostPlots, city: city, before: field.Cells).Except(field.Cells) : [];

    /// <summary>The field gets all the plots that the farm can have, as far as there is room.</summary>
    internal static void Widen(World world, Entity farm)
    {
        world.Remove<TakesOver>(farm);
        if (!world.TryGet<Field>(farm, out var field))
        {
            return;
        }
        var building = world.Get<Building>(farm);
        var plots = field.Take(world);
        Farms.AddField(world, farm, Farms.Suggest(world, building, building.Kind.MostPlots, city: Cities.Ownership.Of(world, farm), before: field.Cells));
        field = world.Get<Field>(farm);
        for (var i = 0; i < plots.Length; i++)
        {
            world.Set(field.Plot(i), plots[i]);
        }
    }

    private static void Give(World world, Entity old, Entity farm)
    {
        var field = world.Get<Field>(old);
        for (var i = 0; i < field.Cells.Count; i++)
        {
            world.Set(field.Plot(i), world.Get<Plot>(field.Plot(i)) with { Farm = farm.Id });
        }
        world.Set(farm, field);
        world.Remove<Field>(old);
    }
}
