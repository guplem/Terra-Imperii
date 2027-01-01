using System.Runtime.CompilerServices;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>A place of a city that cannot work for want of a good, since this tick.</summary>
public sealed record Lack(int Place, Good Good, long Since, bool IsSite = false);

/// <summary>
/// Since when does which place wait, and for what. It only reads the city, so it keeps its times outside of the world: a loaded
/// game counts again. A site keeps its time in <see cref="Site"/> already.
/// </summary>
public sealed class LackWatch
{
    private static readonly ConditionalWeakTable<World, LackWatch> Watches = new();

    private Dictionary<(int Place, Good Good), long> _since = [];

    /// <summary>The one watch of this world, which the signs and the notices share.</summary>
    public static LackWatch Of(World world) => Watches.GetValue(world, _ => new());

    /// <summary>Gives the lacks of now, the oldest first. A chain has only its first cause.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="sites">The sites that the city cannot supply. Who calls knows what is free for them.</param>
    /// <param name="start">The time of a lack that the watch sees first, for a picture. Else it is now.</param>
    public IReadOnlyList<Lack> Look(World world, int city, IEnumerable<(Entity Site, Good Good)> sites, long? start = null)
    {
        var coming = new SortedSet<(int, Good)>(Ownership.All<Errand>(world, city).Select(item => (item.Component.To, item.Component.Good)));
        var workers = new SortedSet<int>(Ownership.All<Job>(world, city).Select(item => item.Component.Workplace));
        Dictionary<(int, Good), long> since = [];
        List<Lack> all = [];
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if (Missing(world, city, place, building, workers, coming) is var good and not Good.None)
            {
                var from = since[(place.Id, good)] = _since.TryGetValue((place.Id, good), out var known) ? known : start ?? world.Now;
                all.Add(new(place.Id, good, from));
            }
        }
        _since = since;
        foreach (var (site, good) in sites)
        {
            if (!coming.Contains((site.Id, good)))
            {
                all.Add(new(site.Id, good, world.Get<Site>(site).Since, true));
            }
        }
        var stopped = new SortedSet<int>(all.Select(lack => lack.Place));
        return [.. all.Where(lack => !IsBehind(world, city, lack, stopped)).OrderBy(lack => lack.Since).ThenBy(lack => lack.Place)];
    }

    // All places that make the good stand still for a lack of their own, so the cause is there.
    private static bool IsBehind(World world, int city, Lack lack, SortedSet<int> stopped)
    {
        var makers = Ownership.All<Building>(world, city)
            .Where(item => item.Entity.Id != lack.Place && Storage.IsReady(world, item.Entity) && item.Component.Kind.Makes(lack.Good)).ToArray();
        return makers.Length > 0 && makers.All(item => stopped.Contains(item.Entity.Id));
    }

    private static Good Missing(World world, int city, Entity place, Building building, SortedSet<int> workers, SortedSet<(int, Good)> coming)
    {
        var kind = building.Kind;
        if (!Storage.IsReady(world, place) || kind.Home is not null || (kind.Recipes.Count == 0 && !WorkFire.IsNeeded(kind)))
        {
            return Good.None;
        }
        var held = world.Get<Stock>(place).Held;
        var good = Good.None;
        if (kind.HasChoice)
        {
            // Only a tool bench says what it waits for as a whole. Other places say it at each line.
            if (building.Role == Role.Tools && !Asks.AskRules.HasWork(world, place) && world.TryGet<Asks.Making>(place, out var making))
            {
                good = GoodKinds.All.FirstOrDefault(each => making.Calls[each] > 0 && held[each] == 0);
            }
        }
        else if (kind.Recipe is { } recipe && building.Role is not (Role.School or Role.Herd))
        {
            if (Storage.Room(world, place, recipe.Out) < Knowledge.Gains.Batch(world, city, recipe))
            {
                return Good.None;
            }
            good = GoodKinds.All.FirstOrDefault(each => held[each] < recipe.In[each] && !coming.Contains((place.Id, each)));
            var isShort = GoodKinds.All.Any(each => held[each] < recipe.In[each]);

            // With logs in the stores, the homes come first, and "no wood" would be false.
            if (!isShort && WorkFire.LacksWood(world, place) && !(WorkFire.HomesComeFirst(world, city) && Pantry.Wood(world, city) > 0))
            {
                good = Good.Wood;
            }
        }
        if (good == Good.None || coming.Contains((place.Id, good)) || Supply.Of(world, city, building.Type) == SupplyLevel.Plenty
            || !Deposits.Digging.HasLeft(world, building))
        {
            return Good.None;
        }
        // With all goods there and still nobody, people are busy with something else.
        return !workers.Contains(place.Id) && WorkGoods.AreThere(world, place) ? Good.None : good;
    }
}
