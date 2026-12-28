using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Herding;
using Terra.Sim.Sight;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Terrain.Maps;
using Terra.Sim.Water;
using Terra.Sim.Wilds;

namespace Terra.Sim.Terrain;

public static class NewGame
{
    /// <summary>The names of the maps of real places, for <see cref="GameChoices.Place"/>.</summary>
    public static IReadOnlyList<string> Maps => RealMap.Names;

    /// <summary>The length of one side of a land in millimetres. The name of a real place, or nothing for a new land of this size.</summary>
    public static int SideOf(string place, LandScale scale = LandScale.Small) =>
        (place.Length == 0 ? LandDraft.SideOf(scale) : RealMap.Load(place).Columns) * Land.CellSize;

    /// <summary>The name of the real place that this land shows, or null. A game from before the choices does not know it.</summary>
    public static string? MapOf(Land land) => RealMap.NameOf(land);

    /// <summary>
    /// A world with its land and its first village, and with the neighbors that somebody chose. The choices decide all of
    /// it. A land with too few good places has fewer neighbors.
    /// </summary>
    public static World Create(GameChoices choices, IReadOnlyList<ISystem> systems)
    {
        var place = choices.Place.Length > 0 ? RealMap.Load(choices.Place) : null;
        var seed = place is not null && choices.Number == 0 ? place.Seed : choices.Number;
        var world = new World(seed, systems);
        if (place is not null)
        {
            LandGenerator.Fill(world, place, choices.Materials);
        }
        else
        {
            LandGenerator.Fill(world, seed, choices.Materials, choices.Scale);
        }
        world.Set(world.All<Land>()[0].Entity, choices);
        world.Set(world.All<Land>()[0].Entity, Climate.For(place is null ? null : choices.Place, seed));
        Culture.Settle(world, choices.People);
        Village.Settle(world, seed);
        // All places before the first hut, so that a village never changes the place of the next one.
        NeighborList neighbors = [.. choices.Neighbors.Take(GameChoices.MostNeighbors)];
        var names = NeighborSite.Names([.. neighbors.Select(neighbor => neighbor.People)], seed);
        var places = neighbors.Count == 0 ? [] : NeighborSite.Find(world, place is null ? choices.Scale : LandScale.Small);
        foreach (var (at, seat) in NeighborSeats.Of(neighbors, world.All<Land>()[0].Component.Start, places).Index())
        {
            var site = places[seat - 1];
            var city = world.Create();
            world.Set(city, new City(names[at], site));
            world.Set(city, Character.Create(seed, at).With(neighbors[at].Trait));
            world.Set(city, new Leadership(neighbors[at].Skill));
            Culture.Settle(world, neighbors[at].People, city.Id);
            Village.Settle(world, seed, city.Id);
        }
        WildStage.Grow(world, seed);
        HerdStage.Settle(world, seed);
        StageSystem.Begin(world);
        Sights.Begin(world, choices.Vision);
        return world;
    }
}
