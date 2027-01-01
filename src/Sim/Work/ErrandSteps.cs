using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>Turns an errand into small actions, one after another.</summary>
internal static class ErrandSteps
{
    /// <summary>The next action, or null when the errand is done or no longer possible.</summary>
    public static Act? Next(World world, Ways ways, Pastures pastures, Entity person, Errand errand)
    {
        if (errand.By != 0)
        {
            return CartSteps.Next(world, ways, person, errand);
        }
        var hands = world.Get<Hands>(person);
        if (errand.Kind == ErrandKind.MakeTool && hands.Tool == errand.Good)
        {
            return null;
        }
        if (PutAway(world, ways, person, errand, hands) is { } first)
        {
            return first;
        }
        if (errand.Kind == ErrandKind.Haul)
        {
            return Haul(world, ways, person, errand, hands);
        }
        if (errand.Kind == ErrandKind.MakeTool)
        {
            return MakeTool(world, ways, person, errand, hands);
        }
        if (errand.Kind == ErrandKind.Fetch)
        {
            return Fetch(world, ways, person, errand);
        }
        if (errand.Kind == ErrandKind.Sell)
        {
            return Money.SellWork.Next(world, ways, person, errand);
        }
        if (errand.Kind == ErrandKind.Hunt)
        {
            return HuntSteps.Collect(world, ways, person) ?? (HasOwnShare(errand, hands) ? null : Tool(world, ways, person, errand, hands) ?? HuntSteps.Next(world, ways, person, errand, hands));
        }
        var target = new Entity(errand.To);
        if (!world.Has<Position>(target) || (errand.Kind == ErrandKind.Gather && HasOwnShare(errand, hands)))
        {
            return null;
        }
        if (errand.Kind == ErrandKind.Mourn)
        {
            return Graves.Next(world, ways, person, target);
        }
        if (errand.Kind == ErrandKind.Chop && !world.Has<Tree>(target))
        {
            // Nobody walks under a tree that falls. Its logs are the next work. A person who comes too late has no work here.
            return world.Has<Falling>(target) && Reach.At(world, world.Get<Position>(person), target)
                ? Act.Wait(Math.Max(FirstLoad.IsPromised(errand) ? 1 : 0, (int)(world.Get<Stump>(target).Since + Falling.Ticks - world.Now)))
                : null;
        }
        if (Tool(world, ways, person, errand, hands) is { } tool)
        {
            return tool;
        }
        if (errand.Kind == ErrandKind.Train && Drills.Arm(world, ways, person, target) is { } arm)
        {
            return arm;
        }
        if (errand.Kind == ErrandKind.Herd)
        {
            return pastures.Next(world, ways, person, target);
        }
        var isInside = errand.Kind is not (ErrandKind.Build or ErrandKind.Demolish or ErrandKind.Craft or ErrandKind.Learn or ErrandKind.Train)
            || Reach.Inside(world, world.Get<Position>(person), target);
        return GoTo(world, ways, person, target)
            ?? (isInside ? Act.Work(DeedOf(world, errand), target) : Act.Enter(target));
    }

    /// <summary>The hands hold all that the own home takes, so the work for it is done.</summary>
    internal static bool HasOwnShare(Errand errand, Hands hands) => errand.ForHome != 0 && hands.Holds(errand.Good) >= errand.Amount;

    private static Act? MakeTool(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        var material = GoodKinds.Of(errand.Good).Tool!.From;
        if (hands.Load == material)
        {
            if (errand.From != 0)
            {
                world.Set(person, errand with { From = 0 });
            }
            return GoTo(world, ways, person, new(errand.To)) ?? Act.MakeTool(errand.Good);
        }
        var source = new Entity(errand.From);
        return errand.From == 0 ? null
            : GoTo(world, ways, person, source) ?? (world.Has<Wild>(source) ? Act.Work(Deed.Gather, source) : Act.Take(source, material, 1));
    }

    private static Act? Haul(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        var held = hands.Holds(errand.Good);
        if (held > 0)
        {
            if (errand.From != 0)
            {
                // From now on, the goods are only in the hands.
                world.Set(person, errand with { From = 0, Amount = held });
            }
            return errand.To == 0
                ? Act.Drop(errand.Good, held)
                : GoTo(world, ways, person, new(errand.To)) ?? Act.Put(new(errand.To), errand.Good, held);
        }
        return errand.From == 0
            ? null
            : GoTo(world, ways, person, new(errand.From)) ?? Act.Take(new(errand.From), errand.Good, errand.Amount);
    }

    /// <summary>Everything that the place still had is in the basket, and the person stands there.</summary>
    internal static bool IsPacked(World world, Entity person, Errand errand)
    {
        var basket = Basket.Of(world, person);
        if (errand.Kind != ErrandKind.Fetch || errand.From == 0 || basket.Total == 0)
        {
            return false;
        }
        foreach (var good in GoodKinds.All)
        {
            if (Left(world, person, errand, basket, good) > 0)
            {
                return false;
            }
        }
        return true;
    }

    private static int Left(World world, Entity person, Errand errand, Amounts basket, Good good) =>
        Math.Min(errand.List![good] - basket[good], Math.Min(Storage.Held(world, new(errand.From), good), Basket.Room(world, person, basket, good)));

    // All goods of the list go into the basket, one after another, and then all of them into the shelves of the home.
    private static Act? Fetch(World world, Ways ways, Entity person, Errand errand)
    {
        var basket = Basket.Of(world, person);
        if (errand.From != 0)
        {
            var from = new Entity(errand.From);
            foreach (var good in GoodKinds.All)
            {
                var more = Left(world, person, errand, basket, good);
                if (more <= 0)
                {
                    continue;
                }
                if (GoTo(world, ways, person, from) is { } walk)
                {
                    return walk;
                }
                if (Money.Sales.AtShelf(world, person, from, good, more) is var pays && pays < more)
                {
                    // The rest stays on the shelf, and the list forgets it.
                    world.Set(person, errand = errand with { List = errand.List!.With(good, basket[good] + pays - errand.List[good]) });
                }
                if (pays > 0)
                {
                    return Act.Take(from, good, pays);
                }
            }
            if (basket.Total == 0)
            {
                return null;
            }
            // From now on, the goods are only in the basket.
            world.Set(person, errand with { From = 0, List = basket });
        }
        var into = new Entity(errand.To);
        foreach (var good in GoodKinds.All)
        {
            if (basket[good] > 0 && (errand.To == 0 || Storage.Room(world, into, good) > 0))
            {
                return errand.To == 0 ? Act.Drop(good, basket[good])
                    : (world.Has<Household>(into) ? NeedSteps.GoIn(world, ways, person, into) : GoTo(world, ways, person, into)) ?? Act.Put(into, good, basket[good]);
            }
        }
        return null;
    }

    // An order can come to a person whose hands are not free. The old load goes to the ground, and the tool goes home.
    internal static Act? PutAway(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        var isHaul = errand.Kind == ErrandKind.Haul;
        if (errand.Kind != ErrandKind.Fetch && FromBasket(world, person) is { } first)
        {
            return first;
        }
        if ((isHaul && errand.From == 0 && errand.By == 0) || (errand.Kind == ErrandKind.Fetch && world.Has<Basket>(person)))
        {
            return null;
        }
        // Whoever takes a cart needs both hands for its poles.
        var isByCart = errand.By != 0;
        var fits = isByCart ? false : isHaul ? hands.Load == errand.Good : errand.Kind == ErrandKind.Gather ? world.TryGet<Wild>(new(errand.To), out var wild) && wild.Kind.Good == hands.Load
            : errand.Kind == ErrandKind.Hunt ? hands.Load == Good.Meat
            : errand.Kind == ErrandKind.Train ? Drills.IsFor(world, hands.Weapon, new(errand.To))
            : errand.Kind == ErrandKind.MakeTool ? GoodKinds.Of(errand.Good).Tool?.From == hands.Load
            : errand.Kind == ErrandKind.Harvest && IsCrop(world, hands.Load, errand.To);
        if (hands.Load != Good.None && !fits)
        {
            return Act.Drop(hands.Load, hands.Amount);
        }
        var keepsTool = Orders.Chains.KeepsTool(world, person, errand, hands) || (!isByCart && (isHaul
            ? (GoodKinds.IsTool(errand.Good) && hands.ToolHome == errand.From)
                || (hands.HasTool && hands.ToolHome == errand.To && errand.To != 0 && !GoodKinds.IsTool(errand.Good))
                || (hands.ToolHome == 0 && (errand.Good == hands.Tool || (!GoodKinds.IsTool(errand.Good) && !GoodKinds.IsShield(errand.Good) && (GoodKinds.Of(errand.Good).Hands < 2 || hands.Load == errand.Good))))
            : ActionRules.HasToolFor(world, person, new(DeedOf(world, errand), errand.To))));
        return keepsTool ? null : ToolHome(world, ways, person, hands);
    }

    /// <summary>The first step of who must come with free hands. It is null when they are free.</summary>
    internal static Act? EmptyHands(World world, Ways ways, Entity person)
    {
        var hands = world.Get<Hands>(person);
        return FromBasket(world, person) is { } first ? first : hands.Load != Good.None ? Act.Drop(hands.Load, hands.Amount) : ToolHome(world, ways, person, hands);
    }

    private static Act? FromBasket(World world, Entity person)
    {
        if (world.TryGet<Basket>(person, out var basket))
        {
            foreach (var good in GoodKinds.All)
            {
                if (basket.Held[good] > 0)
                {
                    return Act.Drop(good, basket.Held[good]);
                }
            }
        }
        return null;
    }

    private static Act? ToolHome(World world, Ways ways, Entity person, Hands hands)
    {
        if (hands.Tool == Good.None)
        {
            return null;
        }
        var home = new Entity(hands.ToolHome);
        return world.Has<Building>(home) && Storage.Room(world, home, hands.Tool) > 0
            ? GoTo(world, ways, person, home) ?? Act.Put(home, hands.Tool, 1)
            : Act.Drop(hands.Tool, 1);
    }

    // The farm can go away during the work. Then the farmer keeps the crop, and carries it to a store.
    private static bool IsCrop(World world, Good load, int plot) =>
        GoodKinds.Of(load).Crop != null && (!world.TryGet<Plot>(new(plot), out var its) || its.Crop(world) == load);

    // The best tool of the workplace, if the work needs one and it is there. For a canal, it is the spade of the plan.
    private static Act? Tool(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        if (hands.Tool != Good.None || hands.Free == 0)
        {
            return null;
        }
        if (errand.Kind is ErrandKind.Build or ErrandKind.Demolish || (errand.Kind == ErrandKind.Hunt && errand.From != 0))
        {
            var store = new Entity(errand.From);
            return errand.From != 0 && Storage.Held(world, store, errand.Good) > 0 ? GoTo(world, ways, person, store) ?? Act.Take(store, errand.Good, 1) : null;
        }
        if (!world.TryGet<Job>(person, out var job))
        {
            return null;
        }
        var workplace = new Entity(job.Workplace);
        return world.TryGet<Building>(workplace, out var building) && building.Kind.NeedsTool
            && building.Kind.Tool == ToolRules.UseOf(world, new(DeedOf(world, errand), errand.To))
            && BestHeld(world, workplace, building.Kind.Tool) is not Good.None and var best
                ? GoTo(world, ways, person, workplace) ?? Act.Take(workplace, best, 1)
                : null;
    }

    private static Good BestHeld(World world, Entity place, ToolUse use)
    {
        foreach (var tool in GoodKinds.ToolsFor(use))
        {
            if (Storage.Held(world, place, tool) > 0)
            {
                return tool;
            }
        }
        return Good.None;
    }

    // A walk, or null when the person is already there. A walk with no way ends the errand.
    internal static Act? GoTo(World world, Ways ways, Entity person, Entity target)
    {
        var at = world.Get<Position>(person);
        if (Reach.At(world, at, target))
        {
            return null;
        }
        return world.Has<Position>(target) && ways.CanReach(world, Cell.Of(at), Reach.Goal(world, target))
            ? Act.WalkTo(target)
            : new Act(Deed.Walk);
    }

    // A place with no recipe gets a deed that the rules refuse there, and this ends the errand.
    private static Deed DeedOf(World world, Errand errand) => errand.Kind switch
    {
        ErrandKind.Build => Deed.Build,
        ErrandKind.Chop => Deed.Chop,
        ErrandKind.Sow => Deed.Sow,
        ErrandKind.Harvest => Deed.Harvest,
        ErrandKind.Gather => Deed.Gather,
        ErrandKind.Hunt => Deed.Throw,
        ErrandKind.Demolish => Deed.Demolish,
        ErrandKind.Learn => Deed.Learn,
        ErrandKind.Train => Deed.Train,
        ErrandKind.Mourn => Deed.Mourn,
        ErrandKind.Herd => Deed.Herd,
        _ => AskRules.Now(world, new(errand.To))?.Deed ?? Deed.Dig,
    };
}
