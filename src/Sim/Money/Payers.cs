using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Sim.Money;

/// <summary>
/// How many families could live with a price now. The screen asks before the player sets it. The purse and the pay of a day must be
/// enough for the food of a day, or for the firewood of a winter day, and the savings for one comfort. One meal alone would say too little: a family
/// can pay nearly each price one time.
/// </summary>
public sealed class Payers
{
    private readonly List<(long Coins, long Savings, int People, NearShops? Near)> _families = [];

    public Payers(World world, int city = Ownership.FirstCity)
    {
        var terms = new Terms(world);
        foreach (var (head, purse) in Ownership.All<Purse>(world, city))
        {
            if (!world.Has<Leaving>(head) && world.TryGet<Resident>(head, out var resident))
            {
                var people = terms.PeopleOf(head);
                _families.Add((purse.Coins + purse.Yesterday(world.Now).Earned, purse.Coins - terms.Kept(head, people), people, world.TryGet<NearShops>(new(resident.Home), out var near) ? near : null));
            }
        }
    }

    /// <summary>The families that can pay, and all of them.</summary>
    /// <param name="place">The families that have this store near their home, or 0 for the whole city.</param>
    /// <param name="good">What they buy.</param>
    /// <param name="coins">The price of one unit, in whole coins.</param>
    public (int Can, int All) Of(int place, Good good, int coins)
    {
        var (can, all, price) = (0, 0, (long)coins * CoinRules.Hundred);
        foreach (var family in _families)
        {
            if (place != 0 && (family.Near is not { } near || (near.First != place && near.Second != place && near.Third != place)))
            {
                continue;
            }
            all++;
            can += price == 0 || (PriceRules.GroupOf(good) switch
            {
                PriceGroup.Food => family.Coins * Needs.FoodIn(good) >= price * family.People * Needs.FoodPerDay,
                PriceGroup.Fuel => family.Coins >= price * Pantry.LogsPerWinterDay,
                _ => family.Savings >= price,
            }) ? 1 : 0;
        }
        return (can, all);
    }
}
