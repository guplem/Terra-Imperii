using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.History;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Hunting;

/// <summary>One throw at a wild animal. An order, the plan and direct control all use it.</summary>
public static class HuntRules
{
    /// <summary>The arm goes back, and the spear leaves the hand at the end.</summary>
    public const int ThrowTicks = 12;

    /// <summary>People of a camp go this far to a herd, in millimetres of a straight line.</summary>
    public const int Near = 160_000;

    /// <summary>The same distance, in the cost of a flat way.</summary>
    public const int FarthestWay = Near / Land.CellSize * CostMap.Flat;

    /// <summary>In millimetres of a tick.</summary>
    private const int SpearPace = 2_200;

    /// <summary>So many of a hundred stones hit a small animal.</summary>
    private const int StoneHits = 33;

    /// <summary>What the best hunter of the land adds to them.</summary>
    private const int MasterHits = 20;

    /// <summary>The practice that one throw gives. The way to the herd is a part of the hunt.</summary>
    private const int Practice = 250;

    /// <summary>What one throw wears off the head of a spear, in ticks of work.</summary>
    private const int Wear = 400;

    /// <summary>To take an animal up takes longer than a basket.</summary>
    public const int LiftTicks = 25;

    /// <summary>A throw that misses lands so near to the animal.</summary>
    private const int Miss = 1_900;

    public static bool HasSpear(Hands hands) => ToolRules.UseOf(hands.Tool) == ToolUse.Spear;

    internal static Refusal Check(World world, Entity person, Act act, Position from)
    {
        if (!world.TryGet<WildHerd>(new(act.Target), out var herd))
        {
            return Refusal.Gone;
        }
        var hands = world.Get<Hands>(person);
        return !Body.IsAdult(world.Get<Citizen>(person), world.Now) ? Refusal.TooYoung
            : hands.Load is not (Good.None or Good.Meat) || (hands.Tool != Good.None && !HasSpear(hands)) ? Refusal.HandsFull
            : !HasSpear(hands) && !herd.Life.IsSmall ? Refusal.NeedsSpear
            : Herds.Spare(herd) == 0 ? Refusal.Spared
            : Aim(world, herd, act, from) < 0 ? Refusal.TooFar
            : Herds.IsYoung(herd, Aim(world, herd, act, from)) ? Refusal.Spared
            : herd.IsRunning(world.Now) ? Refusal.NotReady : Refusal.None;
    }

    /// <summary>Somebody can send this person to a herd: some animals are free to take, and a spear is there when they need one.</summary>
    internal static bool CanSend(World world, Entity person, Errand errand)
    {
        if (!world.TryGet<WildHerd>(new(errand.To), out var herd) || Herds.Spare(herd) == 0 || !Body.IsAdult(world.Get<Citizen>(person), world.Now))
        {
            return false;
        }
        var hands = world.Get<Hands>(person);
        var spear = errand.From == 0 ? hands.Tool : errand.Good;

        // They put another load down before they go.
        var free = hands.Load == Good.Meat ? hands with { Tool = spear } : Hands.Empty with { Tool = spear };
        return HuntSteps.HasRoom(world, person, free, herd)
            && (errand.From == 0 ? herd.Life.IsSmall || HasSpear(hands)
                : ToolRules.UseOf(errand.Good) == ToolUse.Spear && world.Has<Stock>(new(errand.From)) && Storage.Held(world, new(errand.From), errand.Good) > 0
                    && Ownership.Of(world, new(errand.From)) == Ownership.Of(world, person));
    }

    /// <summary>The animal that this throw is for, or -1 when it is too far away.</summary>
    public static int Aim(World world, WildHerd herd, Act act, Position from)
    {
        var animal = act.Amount > 0 ? act.Amount - 1 : Herds.Nearest(herd, act.Place ?? from, world.Now, onlyGrown: true);
        return animal >= 0 && animal < herd.Kind.Most && Herds.Has(herd, animal) && Reach.Near(Herds.Spot(herd, animal, world.Now), from, herd.Life.Cast) ? animal : -1;
    }

    /// <summary>So many of a hundred throws of this person hit.</summary>
    public static int Hits(Good spear, Skills skills) =>
        (GoodKinds.Of(spear).Tool is { Use: ToolUse.Spear } kind ? kind.Hits : StoneHits) + (MasterHits * skills.Level(Skill.Hunting) / 1_000);

    /// <summary>The spear leaves the hand. It lands a moment later, and then the herd runs.</summary>
    internal static void Throw(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        var (herd, from, hands, skills) = (world.Get<WildHerd>(target), world.Get<Position>(person), world.Get<Hands>(person), world.Get<Skills>(person));
        var animal = Aim(world, herd, act, from);
        var isHit = world.Random.Next(100) < Hits(hands.Tool, skills);
        var way = WholeMath.Root(Herds.Apart(Herds.Spot(herd, animal, world.Now), from));
        var lands = world.Now + Math.Max(2, way / SpearPace);
        var spot = Herds.Spot(herd, animal, lands);
        var city = Ownership.Of(world, person);
        if (isHit)
        {
            var prey = Lay(world, Reach.Ground(world, spot), Good.Meat, herd.Life.Meat, city);
            world.Set(prey, new Prey(herd.Type, animal, Herds.IsYoung(herd, animal), target.Id, person.Id, lands));
            GoodsLog.Make(world, city, Good.Meat, herd.Life.Meat);
            WildHerds.Lose(world, target, animal);
        }
        if (HasSpear(hands))
        {
            var aside = new Position(spot.X + (isHit ? 700 : world.Random.Next(2) == 0 ? Miss : -Miss), spot.Z + (isHit ? 300 : Miss / 2));
            var spear = Lay(world, Reach.Ground(world, aside), hands.Tool, 1, city);
            world.Set(spear, new FlyingSpear(from, person.Id, hands.ToolHome, world.Now, lands, isHit));
            world.Set(person, hands.With(hands.Tool, -1));
        }
        else
        {
            var stone = world.Create();
            world.Set(stone, isHit ? spot : new Position(spot.X + 500, spot.Z + 300));
            world.Set(stone, new FlyingStone(from, person.Id, world.Now, lands, isHit));
            Ownership.Give(world, stone, city);
        }
        world.Set(person, skills.After(Skill.Hunting, Practice));
        if (world.Has<WildHerd>(target))
        {
            WildHerds.Scare(world, target, from, lands, OpenLand.Of(world));
        }
    }

    /// <summary>Somebody took the goods of a pile. A spear goes back to its rack, and it can break after many throws.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">Who took it.</param>
    /// <param name="good">What they took.</param>
    /// <param name="shot">What it was. Both are null for any other place.</param>
    /// <param name="pile">The pile, which can be gone.</param>
    internal static void Took(World world, Entity person, Good good, (FlyingSpear? Spear, Prey? Prey) shot, Entity pile)
    {
        var hands = world.Get<Hands>(person);
        if (shot.Prey is { } prey)
        {
            world.Set(person, new Carries(prey.Type));
        }
        else if (good == Good.Meat)
        {
            world.Remove<Carries>(person);
        }
        world.Remove<Prey>(pile);
        world.Remove<FlyingSpear>(pile);
        if (shot.Spear is not { } spear || !HasSpear(hands))
        {
            return;
        }
        world.Set(person, hands with { ToolHome = spear.Home });
        ToolRules.Wear(world, person, Wear);
    }

    // Each throw has its own pile. Another one in the same cell can belong to another hunter.
    private static Entity Lay(World world, Position at, Good good, int amount, int city)
    {
        var pile = world.Create();
        world.Set(pile, at);
        world.Set(pile, new Pile(good, amount, world.Now));
        Ownership.Give(world, pile, city);
        return pile;
    }
}
