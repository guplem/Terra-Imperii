using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;

namespace Terra.Play.Wishes;

/// <summary>Some families have the savings for a comfort, and no store near them sells it.</summary>
/// <param name="Good">What they would buy.</param>
/// <param name="Homes">Their homes.</param>
/// <param name="Asker">The person who speaks for them.</param>
/// <param name="Needs">The building that is missing: one that makes it, or a market near them. It is null when a store near them only has to sell.</param>
/// <param name="Store">The store near them that only has to sell, or 0.</param>
public sealed record ComfortWish(Good Good, IReadOnlyList<int> Homes, int Asker, BuildingType? Needs, int Store = 0) : Wish
{
    /// <summary>One or two families alone are no wish of the people.</summary>
    private const int Least = 3;

    private const string Start = "comfort:";

    public override string Key => $"{Start}{Good}";

    public override BuildingType? Needs { get; } = Needs;

    public override int Speaker(World world) => Lives(world, Homes, Asker) ? Asker : 0;

    /// <summary>The wish of a save, with nothing but its good, or null. The next look finds the rest.</summary>
    public static ComfortWish? Read(string state) =>
        state.StartsWith(Start, StringComparison.Ordinal) && Enum.TryParse<Good>(state[Start.Length..], out var good) && Enum.IsDefined(good) ? new(good, [], 0, null) : null;

    /// <summary>The first thing of the list that enough families would buy, or null. Only one such wish comes at a time.</summary>
    /// <param name="world">The world.</param>
    /// <param name="before">The wish of the last look. It stays as long as one family has it, so its row does not blink.</param>
    public static ComfortWish? Find(World world, ComfortWish? before)
    {
        if (!CoinRules.Sells(world))
        {
            return null;
        }
        return (before is null ? null : Of(world, before.Good, 1, before.Asker)) ?? Comforts.Of(world).Select(good => Of(world, good, Least)).FirstOrDefault(wish => wish is not null);
    }

    private static ComfortWish? Of(World world, Good good, int least, int asker = 0)
    {
        int[] homes = [.. Comforts.Wanting(world, good).Select(family => world.Get<Resident>(family).Home).Distinct()];
        var makers = Culture.PeopleOf(world).Makers(good);
        BuildingType? missing = makers.Where(maker => !Has(world, BuildingKinds.RoleOf(maker))).Select(maker => (BuildingType?)maker).FirstOrDefault();
        var store = 0;
        if (missing is null)
        {
            // A place near that sells is only empty for a moment. So this is about the homes that have none.
            homes = [.. homes.Where(home => !Shops.HasNear(world, new(home)))];
            store = StoreNear(world, good, homes);

            // A market that the player already builds is the answer.
            if (makers.Count == 0 || !HasGood(world, good) || (store == 0 && IsBuilding(world, Role.Market)))
            {
                return null;
            }
            missing = store != 0 ? null : Culture.PeopleOf(world).First(Role.Market);
        }
        if (homes.Length < least || homes.Length == 0
            || (missing is { } build && KnowledgeRules.Check(world, build, Ownership.FirstCity) is Refusal.NotKnown or Refusal.LaterStage))
        {
            return null;
        }
        if (!Lives(world, homes, asker))
        {
            asker = world.Ours<Resident>().Where(item => Lives(world, homes, item.Entity.Id)).Select(item => item.Entity.Id).FirstOrDefault();
        }
        return asker == 0 ? null : new(good, homes, asker, missing, store);
    }

    private static bool Lives(World world, IReadOnlyList<int> homes, int person) => person != 0
        && world.TryGet<Resident>(new(person), out var resident) && homes.Contains(resident.Home) && !world.Has<Leaving>(new(person))
        && world.TryGet<Citizen>(new(person), out var citizen) && Body.IsAdult(citizen, world.Now);

    private static bool Has(World world, Role role) => world.Ours<Building>().Any(item => item.Component.Role == role);

    private static bool IsBuilding(World world, Role role) => world.Ours<Building>().Any(item => item.Component.Role == role && world.Has<Site>(item.Entity));

    private static bool HasGood(World world, Good good) => world.Ours<Building>().Any(item => Storage.IsStore(world, item.Entity) && Storage.Held(world, item.Entity, good) > 0);

    // The store with this good that the player can open for the most of them, or 0.
    private static int StoreNear(World world, Good good, IReadOnlyList<int> homes) => world.Ours<Building>()
        .Where(item => Shops.CanChoose(world, item.Entity) && !Shops.Sells(world, item.Entity) && Storage.Held(world, item.Entity, good) > 0)
        .Select(item => (item.Entity.Id, Near: homes.Count(home => IsNear(item.Component, world.Get<Building>(new(home))))))
        .Where(item => item.Near > 0).OrderByDescending(item => item.Near).Select(item => item.Id).FirstOrDefault();

    // The straight way. The walk is a little longer, so some room stays for it.
    private static bool IsNear(Building store, Building home) =>
        Math.Pow(store.Middle.X - (double)home.Middle.X, 2) + Math.Pow(store.Middle.Z - (double)home.Middle.Z, 2) < Math.Pow(Shops.Near * 800.0, 2);
}
