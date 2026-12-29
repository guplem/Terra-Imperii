using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;

namespace Terra.Play.Wishes;

/// <summary>Some families have the savings for a comfort, and no store near them sells it.</summary>
/// <param name="Good">What they would buy.</param>
/// <param name="Homes">Their homes.</param>
/// <param name="All">All homes of the city.</param>
/// <param name="Missing">The building that the city lacks to make it, or null when only a place near them that sells is missing.</param>
public sealed record ComfortWish(Good Good, IReadOnlyList<int> Homes, int All, BuildingType? Missing) : Wish
{
    /// <summary>One or two families alone are no wish of the city.</summary>
    private const int Least = 3;

    public override string Key => KeyOf(Good);

    public override float Share(World world) => Way(world).Share;

    /// <summary>The homes that do not wait for it.</summary>
    public override MeterState Way(World world) => new(All - Homes.Count, All);

    private static string KeyOf(Good good) => $"comfort:{good}";

    /// <summary>The first thing of the list that enough families would buy, or null. Only one such wish comes to the screen at a time.</summary>
    /// <param name="world">The world.</param>
    /// <param name="before">The wish of the last look. It stays as long as one family has it, so the plate does not blink.</param>
    public static ComfortWish? Find(World world, ComfortWish? before)
    {
        if (!CoinRules.Sells(world))
        {
            return null;
        }
        return (before is null ? null : Of(world, before.Good, 1)) ?? Comforts.Of(world).Select(good => Of(world, good, Least)).FirstOrDefault(wish => wish is not null);
    }

    private static ComfortWish? Of(World world, Good good, int least)
    {
        int[] homes = [.. Comforts.Wanting(world, good).Select(family => world.Get<Resident>(family).Home).Distinct()];
        if (homes.Length < least)
        {
            return null;
        }
        var makers = Culture.PeopleOf(world).Makers(good);
        BuildingType? missing = makers.Where(maker => !world.Ours<Building>().Any(item => item.Component.Role == BuildingKinds.RoleOf(maker))).Select(maker => (BuildingType?)maker).FirstOrDefault();

        if (missing is null)
        {
            // A place near that sells is only empty for a moment. So this is about the homes that have none.
            homes = [.. homes.Where(home => !Shops.HasNear(world, new(home)))];
            if (homes.Length < least)
            {
                return null;
            }
        }

        // The city must learn something first, or it has none of it yet.
        var isPossible = missing is { } build ? KnowledgeRules.Check(world, build, Ownership.FirstCity) is not (Refusal.NotKnown or Refusal.LaterStage)
            : makers.Count > 0 && world.Ours<Building>().Any(item => Storage.IsStore(world, item.Entity) && Storage.Held(world, item.Entity, good) > 0);
        return isPossible ? new(good, homes, world.Ours<Household>().Count, missing) : null;
    }
}
