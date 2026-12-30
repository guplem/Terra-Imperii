using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>How a soldier gets arms from the places to train and from the armories. A city with none fights with what it has.</summary>
internal static class Armory
{
    /// <summary>The next step to a weapon or a shield, or null for a soldier who needs none.</summary>
    public static Act? Next(World world, Ways ways, Entity person)
    {
        var hands = world.Get<Hands>(person);
        if (hands.Load != Good.None && hands.Weapon == Good.None)
        {
            return Act.Drop(hands.Load, hands.Amount);
        }
        if (hands.Weapon != Good.None && Change(world, ways, person, hands.Weapon) is { } change)
        {
            return change;
        }
        // First the weapon and then the shield. With only a tool, the shield would take its hand, and a fist is worse.
        var isAway = Raids.StageOf(world, person) is not null;
        if (hands.Weapon == Good.None && Best(world, ways, person, GoodKinds.Weapons, isAway) is var (rack, weapon))
        {
            return ErrandSteps.GoTo(world, ways, person, rack) ?? Act.Take(rack, weapon, 1);
        }
        if (hands.HasShield || (hands.Weapon == Good.None && hands.HasTool) || Best(world, ways, person, GoodKinds.Shields, isAway) is not var (wall, shield))
        {
            return null;
        }
        // The tool leaves the hand for the shield, and the workers find it on the ground.
        return hands.HasTool ? Act.Drop(hands.Tool, 1) : ErrandSteps.GoTo(world, ways, person, wall) ?? Act.Take(wall, shield, 1);
    }

    // The best arm that is free, and of two equal ones the nearest. Who goes to another city takes only what a place makes for
    // that. The rest protects the homes.
    private static (Entity Place, Good Arm)? Best(World world, Ways ways, Entity person, IReadOnlyList<Good> arms, bool isAway, Good than = Good.None)
    {
        (Entity Place, Good Arm)? best = null;
        var least = (Rank: int.MaxValue, Way: int.MaxValue);
        foreach (var (place, drill) in Places(world, person))
        {
            // A place that makes the weapon in the hand has nothing much better.
            if (drill is not null && ((isAway && !drill.SendsSoldiers) || (than != Good.None && drill.Made[than] > 0)))
            {
                continue;
            }
            for (var rank = 0; rank < arms.Count; rank++)
            {
                if (world.Get<Stock>(place).Held[arms[rank]] <= 0 || ((isAway || than != Good.None) && !(drill is null ? Racks.IsForWar(world, Ownership.Of(world, person), arms[rank]) : drill.Made[arms[rank]] > 0)))
                {
                    continue;
                }
                var way = Way(world, ways, person, place);
                if (way < int.MaxValue && (rank, way).CompareTo(least) < 0)
                {
                    (best, least) = ((place, arms[rank]), (rank, way));
                }
                break;
            }
        }
        return best;
    }

    // Who has only the spear of a clearing brings it back when the town has a better weapon, or before the way to another city.
    // In a fight, nobody lays a weapon down.
    private static Act? Change(World world, Ways ways, Entity person, Good weapon)
    {
        if (Raids.StageOf(world, person) == RaidStage.March || world.All<War>().Count > 0 || world.All<Aggressor>().Count > 0
            || Places(world, person).Any(item => item.Drill is { SendsSoldiers: true } drill && drill.Made[weapon] > 0)
            || (Raids.StageOf(world, person) is null && Best(world, ways, person, GoodKinds.Weapons, false, weapon) is null))
        {
            return null;
        }
        var racks = Places(world, person).Where(item => Storage.Room(world, item.Place, weapon) > 0)
            .Select(item => (item.Place, IsOther: item.Drill?.With != weapon, Way: Way(world, ways, person, item.Place)))
            .Where(item => item.Way < int.MaxValue).OrderBy(item => (item.IsOther, item.Way)).ToArray();
        return racks is [var rack, ..] ? ErrandSteps.GoTo(world, ways, person, rack.Place) ?? Act.Put(rack.Place, weapon, 1) : null;
    }

    // An armory has no drill, and it keeps the arms of all places.
    private static IEnumerable<(Entity Place, DrillKind? Drill)> Places(World world, Entity person) =>
        Ownership.All<Stock>(world, Ownership.Of(world, person)).Where(item => Storage.IsReady(world, item.Entity))
            .Select(item => (item.Entity, world.Get<Building>(item.Entity).Kind.Drill)).Where(item => item.Drill is not null || GoodKinds.Weapons.Any(arm => Racks.Keeps(world, item.Entity, arm)));

    private static int Way(World world, Ways ways, Entity person, Entity place) =>
        ways.Distance(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, place));
}
