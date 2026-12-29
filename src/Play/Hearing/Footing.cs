using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Hearing;

/// <summary>What is under a foot.</summary>
public enum Footing : byte
{
    Earth,
    Paved,
    Wood,
    Snow,
    Water,
}

public static class Footings
{
    // A thin layer of snow makes no sound.
    private const float LeastSnow = 0.5f;
    private const float LeastWater = 0.05f;

    /// <summary>The ground of a step.</summary>
    /// <param name="world">The world.</param>
    /// <param name="at">The place of the foot.</param>
    /// <param name="snow">From 0 to 1. Many feet clean the roads, and a roof keeps the floors dry.</param>
    /// <param name="water">The depth of the water that the player sees there, in metres, also in a canal.</param>
    public static Footing Of(World world, Position at, float snow, float water)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            // A road can lie over a canal as a bridge. The water in it counts below, because the rules fill it before the eye sees it.
            if (building.Role != Role.Canal && building.Holds(at) && !world.Has<Site>(entity) && !world.Has<Demolition>(entity))
            {
                return Floor(building);
            }
        }
        return water > LeastWater ? Footing.Water : snow > LeastSnow ? Footing.Snow : Footing.Earth;
    }

    // As the models show it: the Roman store has boards, and the rich houses have tiles.
    private static Footing Floor(Building building) => building switch
    {
        { Role: Role.Store } when ModelNames.Of(building.Type, building.Builders) is "store" or "timber/store" => Footing.Wood,
        { Kind.Deck.Style: DeckStyle.Arches } => Footing.Paved,
        { Role: Role.Bridge } => Footing.Wood,
        { Role: Role.Road } or { Role: Role.Temple, Kind.Stage: > 1 } or { Role: Role.Home, Kind.Stage: >= 3 } => Footing.Paved,
        _ => Footing.Earth,
    };
}
