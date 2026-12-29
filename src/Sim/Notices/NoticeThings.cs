using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Lives;

namespace Terra.Sim.Notices;

/// <summary>The one thing of each notice. A click on the notice selects it, so it is always true: somebody who left is not there any more.</summary>
public static class NoticeThings
{
    private const int Us = Ownership.FirstCity;

    /// <summary>The number of the person, the building or the grave, or 0 when nothing true is there.</summary>
    /// <param name="world">The world as the player sees it. Who is in the fog is not there.</param>
    /// <param name="notice">The notice.</param>
    public static int Of(World world, Notice notice) =>
        IsHere(world, notice.Place) ? notice.Place
        : IsHere(world, notice.Then) ? notice.Then
        : notice.Kind switch
        {
            NoticeKind.KnowledgeFades or NoticeKind.Learned or NoticeKind.Forgotten => First(world, building => building.Role == Role.School) is not 0 and var school ? school : Heart(world),
            NoticeKind.SoldiersGather or NoticeKind.SoldiersCome or NoticeKind.SoldiersLeft => Heart(world),
            NoticeKind.DealAgreed or NoticeKind.DealRefused when First(world, building => building.Role == Role.Square) is not 0 and var square => square,
            _ when notice.City != 0 => Envoy(world, notice.City) is not 0 and var envoy ? envoy : Heart(world),
            _ => 0,
        };

    /// <summary>The store, where visitors go. Before the city has one, they go to its other buildings.</summary>
    private static int Heart(World world) => JourneySteps.Store(world, Us, _ => true)?.Id ?? First(world, _ => true);

    private static int First(World world, Func<Building, bool> isWanted) =>
        Ownership.All<Building>(world, Us).Where(item => isWanted(item.Component)).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>Somebody of this city who stands here with words or a present, or 0.</summary>
    private static int Envoy(World world, int city) => world.All<Journey>()
        .Where(item => item.Component is { Host: Us, Stage: Stage.Wait or Stage.Deliver }
            && (item.Component.Choices.Count > 0 || item.Component.Purpose == Purpose.BringGift) && Ownership.Of(world, item.Entity) == city)
        .Select(item => item.Entity.Id).FirstOrDefault();

    private static bool IsHere(World world, int id)
    {
        var thing = new Entity(id);
        if (id == 0)
        {
            return false;
        }
        if (world.Has<Citizen>(thing))
        {
            // A guest at home is not here any more, also when the player can see that city.
            return Ownership.Of(world, thing) == Us || world.Has<Duty>(thing) || world.Has<Traveller>(thing)
                || (world.TryGet<Journey>(thing, out var journey) && journey is { Host: Us, Stage: not (Stage.Load or Stage.Go) });
        }
        return world.Has<Building>(thing) || world.Has<Grave>(thing);
    }
}
