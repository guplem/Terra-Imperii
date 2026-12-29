using Terra.Sim.Asks;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.History;
using Terra.Sim.Hunting;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Actions;

/// <summary>
/// Moves each action forward by one tick. It does not know who chose the action.
/// An action that is no longer possible ends with no effect, and the person is free again.
/// </summary>
public sealed class ActionSystem(Ways ways) : ISystem
{
    private readonly Territory _territory = new();

    // Long enough to see that the person obeys, and short enough that nobody is lost for the work.
    internal const int StayTicks = 60 * World.TicksPerSecond;

    public void Tick(World world)
    {
        foreach (var (person, doing) in world.All<Doing>())
        {
            var act = doing.Act;
            if (act is { Deed: Deed.Play, Place: { } middle })
            {
                Game.Run(world, person, middle, doing.Until - world.Now);
            }
            var goesOn = act.Deed switch
            {
                Deed.Walk => Walk(world, person, act),
                Deed.Stride => Stride.Go(world, Carriers.WaysOf(world, ways, person), person, act.Place!, world.Has<Controlled>(person)),
                Deed.Enter => Enter(world, person, act),
                _ when doing.Until > 0 => world.Now < doing.Until || Finish(world, person, act),
                _ => Labor(world, person, act),
            };
            if (!goesOn)
            {
                Stop(world, person, doing);
                Remain(world, person);
            }
        }
    }

    /// <summary>Ends the action. The person keeps the practice.</summary>
    internal static void Stop(World world, Entity person, Doing doing)
    {
        world.Remove<Doing>(person);
        Practice(world, person, doing);
        ToolRules.Wear(world, person, doing);
    }

    private static void Remain(World world, Entity person)
    {
        if (!world.TryGet<Stay>(person, out var stay))
        {
            return;
        }
        world.Remove<Stay>(person);
        if (stay.Until == 0 && ActionRules.Start(world, person, Act.Wait(StayTicks)) == Refusal.None)
        {
            world.Set(person, new Stay(world.Now + StayTicks));
        }
    }

    private static void Practice(World world, Entity person, Doing doing)
    {
        var skill = ActionRules.SkillOf(world, doing.Act);
        if (skill != Skill.None)
        {
            var ticks = (int)(world.Now - doing.Since);
            world.Set(person, world.Get<Skills>(person).After(skill, ticks));
            Discovery.Practice(world, person, skill, ticks);
            LifeBook.Worked(world, person, skill, doing.Act);
        }
    }

    // The end of an action with a fixed time. It checks again: another person can have been faster.
    private bool Finish(World world, Entity person, Act act)
    {
        if (act.Deed == Deed.Wait || ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var target = new Entity(act.Target);
        switch (act.Deed)
        {
            case Deed.Throw:
                HuntRules.Throw(world, person, act);
                break;
            case Deed.Take:
                Taking.Finish(world, person, act);
                break;
            case Deed.TakePoles:
                world.Set(target, world.Get<Carrier>(target) with { Leader = person.Id });
                world.Set(person, world.Get<Carrier>(target).Poles);
                break;
            case Deed.LetGo:
                Carriers.Release(world, person);
                break;
            case Deed.Put:
                var put = ActionRules.Units(world, person, act);
                if (act.Target == 0)
                {
                    var heir = JourneySteps.OwnerOfDrop(world, person);
                    var pile = Piles.Drop(world, Reach.Ground(world, world.Get<Position>(person)), act.Good, put, heir);
                    Money.LoadPasts.Move(world, Money.LoadPasts.HolderOf(world, person), pile, put);
                    GoodsLog.Pass(world, Ownership.Of(world, person), heir, act.Good, put);
                }
                else
                {
                    if (world.TryGet<Carrier>(target, out var into))
                    {
                        Money.LoadPasts.Move(world, person, target, put);
                        world.Set(target, into.With(act.Good, put));
                    }
                    else
                    {
                        Money.Sales.Deliver(world, person, target, act.Good, put);
                        Money.Wages.Put(world, person, target, act.Good, put);
                        Storage.Change(world, target, act.Good, put);
                        AskRules.Arrived(world, person, target, act.Good, put);
                    }
                    GoodsLog.Put(world, Ownership.Of(world, person), target, act.Good, put);
                }
                Carriers.Change(world, person, act.Good, -put);
                break;
            case Deed.Sow:
                world.Set(target, world.Get<Plot>(target).Sow(world.Now));
                Money.Wages.Sow(world, person, new(world.Get<Plot>(target).Farm));
                break;
            case Deed.Harvest:
                var plot = world.Get<Plot>(target);
                var crop = plot.Crop(world);
                world.Set(target, plot.Clear());
                world.Set(person, world.Get<Hands>(person).With(crop, 1));
                GoodsLog.Make(world, Ownership.Of(world, person), crop, 1);
                break;
            case Deed.Gather:
                WildRules.Take(world, person, target);
                break;
            case Deed.MakeTool:
                var (from, maker) = (GoodKinds.Of(act.Good).Tool!.From, Ownership.Of(world, person));
                world.Set(person, world.Get<Hands>(person).With(from, -1).With(act.Good, 1) with { ToolHome = ToolRules.HomeOfNew(world, person, act.Good) });
                GoodsLog.Use(world, maker, from, 1);
                GoodsLog.Make(world, maker, act.Good, 1);
                Money.Wages.MakeTool(world, person);
                break;
            case Deed.Learn or Deed.Train:
                // One lesson or one drill, and then the person looks for other work.
                world.Remove<Errand>(person);
                world.Remove<Orders.Sent>(person);
                break;
            case Deed.Mourn:
                Graves.Leave(world, person, act.Target);
                break;
            case Deed.Sleep when world.Has<Controlled>(person) && world.Get<Needs>(person).Sleep < Needs.Full:
                // The player lies down once and not for each turn. A step ends it.
                world.Set(person, world.Get<Doing>(person) with { Until = world.Now + NeedRules.Ticks(act) });
                return true;
            case >= Deed.Browse:
                PastimeRules.Finish(world, ways, person, act);
                break;
            case >= Deed.Eat:
                NeedRules.Finish(world, person, act);
                break;
        }
        return false;
    }

    // Work whose end depends on the thing: a tree, a site or a batch.
    private bool Labor(World world, Entity person, Act act)
    {
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var target = new Entity(act.Target);
        var work = ActionRules.Work(world, person, act);
        if (act.Deed == Deed.Build)
        {
            Money.Wages.Build(world, person, target, Math.Min(work, Construction.WorkNow(world, target)));
            Construction.Build(world, target, work);
            return Construction.CanBuild(world, target);
        }
        if (act.Deed == Deed.Demolish)
        {
            if (world.Get<Building>(target).Kind.Deck is null || world.Has<Barred>(target))
            {
                Money.Wages.Build(world, person, target, Math.Min(work, Demolishing.Left(world, target)));
            }
            return !Demolishing.Work(world, target, work);
        }
        WorkFire.Feed(world, target);
        var done = work + (world.TryGet<WorkDone>(target, out var before) ? before.Amount : 0);
        var needed = world.TryGet<Tree>(target, out var tree) ? Timber.Work(tree) : AskRules.Now(world, target)!.Work;
        PayFor(world, person, target, tree is null, Math.Min(work, work - done + needed), needed);
        if (done < needed)
        {
            world.Set(target, new WorkDone(done));
            return true;
        }
        if (tree != null)
        {
            var place = world.Get<Position>(target);
            var city = Ownership.Of(world, person);
            if (_territory.At(world, Cell.Of(place)) is { } host && host != city && !world.Has<Felling>(target))
            {
                Grievances.CutTree(world, host, city, place);
            }
            Fells.Start(world, target, world.Get<Position>(person), city);
            return false;
        }
        world.Remove<WorkDone>(target);
        var recipe = AskRules.Now(world, target)!;
        var made = act.Deed == Deed.Shear ? Flocks.Shear(world, target) : Gains.Batch(world, Ownership.Of(world, target), recipe);
        made = act.Deed == Deed.Dig ? Digging.Take(world, world.Get<Building>(target), made) : made;
        world.Set(target, new Stock(world.Get<Stock>(target).Held.Minus(recipe.In).With(recipe.Out, made)));
        GoodsLog.Use(world, Ownership.Of(world, target), recipe.In);
        GoodsLog.Make(world, Ownership.Of(world, target), recipe.Out, made);
        AskRules.Made(world, target, recipe.Out, made);
        Money.Till.Make(world, target, made);
        if (act.Deed == Deed.Teach)
        {
            Schools.EndLesson(world, target, person);
        }
        return false;
    }

    // The part of a tree for a site, or of a batch, counts at once. So nobody loses it who leaves in the middle.
    private static void PayFor(World world, Entity person, Entity target, bool isBatch, int work, int needed)
    {
        if (!Money.CoinRules.Pays(world, Ownership.Of(world, person)))
        {
            return;
        }
        if (isBatch)
        {
            var recipe = AskRules.Now(world, target)!;
            Money.Wages.Make(world, person, target, Math.Max(1, Gains.Batch(world, Ownership.Of(world, target), recipe)), work, needed);
        }
        else if (world.TryGet<Felling>(target, out var felling))
        {
            Money.Wages.Build(world, person, new(felling.Site), work);
        }
    }

    private static bool Enter(World world, Entity person, Act act)
    {
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var building = world.Get<Building>(new(act.Target));
        if (building.Holds(world.Get<Position>(person)))
        {
            var hall = Doorway.Within(building, world.Get<Position>(person));
            return !Step(world, person, hall ?? Reach.Spot(building, person), CostMap.Flat) || hall != null;
        }
        // Through the door, not through the wall.
        Step(world, person, Doorway.In(building, world.Get<Position>(person)), CostMap.Flat);
        return true;
    }

    private bool Walk(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        if (ActionRules.Check(world, person, act) != Refusal.None)
        {
            return false;
        }
        var from = world.Get<Position>(person);
        var place = act.Target == 0 ? act.Place! : world.Has<Building>(target) ? null : world.Get<Position>(target);
        if (act.Target != 0 && place != null && Reach.Near(from, place, Reach.Arm - 400))
        {
            return false;
        }
        // An order can end the work with the cart in this tick. The feet go where no wheels can go, so the hands let go first.
        if (Carriers.Led(world, person) is { } old && !Carriers.MayLead(world, person, old))
        {
            Carriers.Release(world, person);
        }
        var led = Carriers.Led(world, person);
        var roads = Carriers.WaysOf(world, ways, person);
        var cost = Math.Max(CostMap.Flat / 2, SwimRules.CostAt(world, roads, person, Cell.Of(from)));
        var here = roads.StartOf(from);
        var goal = act.Target == 0 ? Cell.Of(act.Place!) : Reach.Goal(world, target);
        if (led == null && roads.OutOfSlant(from) is { } outside)
        {
            Step(world, person, outside, cost);
            return true;
        }
        if (led == null && SwimRules.On(world, roads, person, here, goal) is { } swim)
        {
            Swim(world, person, here, swim, cost);
            return true;
        }
        if (!roads.CanReach(world, here, goal) && (goal = roads.EndOf(goal)) is var end && !roads.CanReach(world, here, end))
        {
            return false;
        }
        if (here == goal)
        {
            return !Pull(world, roads, person, led, place != null && goal == Cell.Of(place) ? place : Spot(goal, person, led), cost);
        }
        Pace(world, roads, person, led, here, goal, cost);
        return true;
    }

    // To the bank, then straight through the water. The way to the bank is a walk like any other one.
    private void Swim(World world, Entity person, Cell here, Swim swim, int cost)
    {
        if (!swim.IsOnTheWay)
        {
            if (here != swim.From)
            {
                Pace(world, ways, person, null, here, swim.From, cost);
                return;
            }
            if (!Step(world, person, Reach.Spot(here, person), cost))
            {
                return;
            }
            world.Set(person, swim with { IsOnTheWay = true });
            return;
        }
        if (Step(world, person, Reach.Spot(swim.To, person), cost))
        {
            world.Remove<Swim>(person);
        }
    }

    private static void Pace(World world, Ways roads, Entity person, Entity? led, Cell here, Cell goal, int cost)
    {
        var from = world.Get<Position>(person);
        var next = roads.Next(world, person, here, goal);
        var spot = roads.Cost(world, next) == 0 || led != null ? next.Center
            : roads.IsAlongFloor(world, here, next) ? Reach.Lane(here, next, person)
            : Reach.Spot(next, person);
        Pull(world, roads, person, led, spot, cost);
        if (world.Has<Flight>(person))
        {
            // Nobody runs through the enemy.
            world.Set(person, Elbows.Past(
                world, person, from, world.Get<Position>(person), goal.Center, at => roads.IsOpen(world, here, Cell.Of(at)) && Stride.HasRoom(world, roads, at)));
        }
    }

    // A cart needs the middle of a cell, because beside it can be a wall.
    private static Position Spot(Cell cell, Entity person, Entity? led) => led == null ? Reach.Spot(cell, person) : cell.Center;

    private static bool Pull(World world, Ways roads, Entity person, Entity? led, Position to, int cost)
    {
        if (led is { } cart && Turn(world, roads, person, cart, to, cost) is { } side)
        {
            world.Set(person, side);
            return false;
        }
        var from = world.Get<Position>(person);
        if (!roads.HasWalls(from))
        {
            return Step(world, person, to, cost);
        }
        var isThere = Step(world, person, roads.Beside(world, to, Stride.Shoulder), cost);
        Stride.KeepOff(world, roads, person, from, cost);
        return isThere;
    }

    // Somebody who turns back with a cart first goes around it. It stays apart, because its question about the ground is
    // new memory, and most walkers have no cart.
    private static Position? Turn(World world, Ways roads, Entity person, Entity cart, Position to, int cost) =>
        Hitch.Around(world.Get<Position>(cart), world.Get<Position>(person), to, Carriers.Pace(world, person, cost), world.Get<Carrier>(cart).Kind.Apart, at => roads.Cost(world, Cell.Of(at)) > 0);

    /// <summary>One step in a straight line. It is true at the end of the line.</summary>
    private static bool Step(World world, Entity person, Position to, int cost)
    {
        var from = world.Get<Position>(person);
        var pace = Carriers.Pace(world, person, cost);
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        if (length <= pace)
        {
            world.Set(person, to);
            return true;
        }
        world.Set(person, new Position(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length)));
        return false;
    }
}
