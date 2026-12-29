using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Actions;

/// <summary>Says if a person can do an action now, and starts it.</summary>
public static class ActionRules
{
    private const int HandlingTicks = 10;
    internal const int SowTicks = 30;
    internal const int HarvestTicks = 40;

    /// <summary>Starts the action, or says why it is not possible. It ends the action of this moment.</summary>
    public static Refusal Start(World world, Entity person, Act act)
    {
        // Nobody can stop in the middle of a blow.
        var refusal = Fighting.IsBusy(world, person) ? Refusal.NotReady : Check(world, person, act);
        if (refusal == Refusal.None)
        {
            world.Remove<Waypoint>(person);
            world.Remove<Swim>(person);
            if (!Basket.Allows(act.Deed))
            {
                Basket.SetDown(world, person);
            }
            world.Set(person, new Doing(act, world.Now, End(world, person, act)));
            Fighting.Begin(world, person, act);
        }
        return refusal;
    }

    public static Refusal Check(World world, Entity person, Act act) => Check(world, person, act, world.Get<Position>(person));

    /// <summary>The same, for a person who will be at another place.</summary>
    public static Refusal Check(World world, Entity person, Act act, Position from)
    {
        var target = new Entity(act.Target);
        var led = Carriers.Led(world, person);
        if (act.Deed == Deed.LetGo)
        {
            return led != null ? Refusal.None : Refusal.HandsEmpty;
        }
        if (led != null && act.Deed is not (Deed.Wait or Deed.Walk or Deed.Stride or Deed.Take or Deed.Put))
        {
            // Both hands are on the poles.
            return Refusal.HandsFull;
        }
        if (act.Deed is not (Deed.Wait or Deed.Walk or Deed.Stride) && SwimRules.IsInDeepWater(world, from))
        {
            return Refusal.InDeepWater;
        }
        switch (act.Deed)
        {
            case Deed.Wait:
                return Refusal.None;
            case Deed.Walk:
                return act.Target == 0 && act.Place is { } place
                    ? OnTheMap(world, place)
                    // The stump keeps the entity of its tree, but nobody has work there.
                    : world.Has<Position>(target) && !world.Has<Forests.Stump>(target) ? Refusal.None : Refusal.Gone;
            case Deed.Stride:
                return world.Has<Controlled>(person) || world.Has<Duty>(person) ? OnTheMap(world, act.Place!) : Refusal.WrongPlace;
            case Deed.Strike or Deed.Guard or Deed.Dodge:
                return Fighting.Check(world, person, act, from);
            case Deed.Put when act.Target == 0:
                return Holds(world, person, act);
            case Deed.MakeTool:
                return CheckMakeTool(world, person, act.Good);
            case Deed.Throw:
                return HuntRules.Check(world, person, act, from);
            case Deed.Herd:
                return Flocks.CheckHerd(world, person, target, from);
            case >= Deed.Browse:
                return PastimeRules.Check(world, person, act, from);
            case >= Deed.Eat:
                return NeedRules.Check(world, person, act, from);
        }
        if (!world.Has<Position>(target))
        {
            return Refusal.Gone;
        }
        // The poles are at the front of the cart, and not in its middle.
        if (act.Deed == Deed.TakePoles && world.TryGet<Carrier>(target, out var cart) ? !Reach.Near(from, cart.Poles, Reach.Arm) : !Reach.At(world, from, target))
        {
            return Refusal.TooFar;
        }
        if (act.Deed != Deed.Enter && !IsAllowed(world, person, act, target))
        {
            return Refusal.NotOurs;
        }
        if (act.Deed is Deed.Chop or Deed.Build or Deed.Sow or >= Deed.Dig && world.Get<Hands>(person) is { Load: not Good.None } hands
            && !(act.Deed == Deed.Train && Drills.IsFor(world, hands.Weapon, target)))
        {
            return Refusal.HandsFull;
        }
        return act.Deed switch
        {
            Deed.Enter => world.TryGet<Building>(target, out var building) && !building.Kind.Open
                ? Refusal.None
                : Refusal.WrongPlace,
            Deed.Take => CheckTake(world, person, act, target),
            Deed.Put => CheckPut(world, person, act, target),
            Deed.TakePoles => CheckPoles(world, person, target),
            Deed.Chop => world.Has<Tree>(target) ? Refusal.None : Refusal.WrongPlace,
            Deed.Build => !world.Has<Site>(target) || !Reach.Inside(world, from, target)
                ? Refusal.WrongPlace
                : Construction.CanBuild(world, target) ? Refusal.None : Refusal.NotReady,
            Deed.Demolish => world.Has<Demolition>(target) && Reach.Inside(world, from, target) ? Refusal.None : Refusal.WrongPlace,
            Deed.Sow or Deed.Harvest => CheckPlot(world, person, act.Deed, target),
            Deed.Gather => WildRules.Check(world, person, target),
            Deed.Learn => Reach.Inside(world, from, target) && Schools.HasSeat(world, target, person) ? Refusal.None : Refusal.NotReady,
            Deed.Train => Reach.Inside(world, from, target) && Drills.HasPlace(world, target, person) && Drills.IsArmed(world, person, target) ? Refusal.None : Refusal.NotReady,
            Deed.Mourn => world.Has<Grave>(target) ? Refusal.None : Refusal.WrongPlace,
            _ => CheckCraft(world, from, act.Deed, target),
        };
    }

    /// <summary>The work of a person in one tick, with the skill and the tool.</summary>
    internal static int Work(World world, Entity person, Act act)
    {
        var skill = SkillOf(world, act);
        var work = Body.Work(world.Get<Citizen>(person), world.Get<Skills>(person), skill, world.Now)
            * Mood.Pace(world, person) / 100;
        work = work * Gains.Percent(world, Ownership.Of(world, person), Gains.OfWork(act.Deed)) / 100
            * (act.Deed == Deed.Teach ? Schools.Pupils(world, new(act.Target)).Count : 1);
        work = act.Deed is Deed.Dig or Deed.DrawWater ? work * LandGifts.Percent(world, world.Get<Building>(new(act.Target))) / 100 : work;
        return Math.Max(1, work * ToolRules.Speed(world.Get<Hands>(person).Tool, ToolRules.UseOf(world, act)) / 100);
    }

    /// <summary>The hands have a tool for this work. The tool of another trade does not help: an axe breaks no stone.</summary>
    internal static bool HasToolFor(World world, Entity person, Act act) =>
        ToolRules.UseOf(world, act) is not ToolUse.None and var use && ToolRules.UseOf(world.Get<Hands>(person).Tool) == use;

    internal static Skill SkillOf(World world, Act act) => act.Deed switch
    {
        Deed.Chop => Skill.Woodcutting,
        Deed.Build or Deed.Demolish or Deed.Carve or Deed.MakeTool => Skill.Building,
        Deed.Sow or Deed.Harvest => Skill.Farming,
        Deed.Throw => Skill.Hunting,
        Deed.Learn => Skill.None,
        >= Deed.Dig and < Deed.Eat when world.TryGet<Building>(new(act.Target), out var building) => building.Kind.Skill,
        _ => Skill.None,
    };

    /// <summary>The units that a take or a put moves, at most.</summary>
    public static int Units(World world, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        if (act.Deed == Deed.Put)
        {
            var held = Math.Min(act.Amount, Carriers.Out(world, person, act.Good));
            return act.Target == 0 ? held
                : Math.Min(held, world.Has<Journey>(person) && Storage.IsStore(world, target) ? Storage.Space(world, target, act.Good) : Storage.Room(world, target, act.Good));
        }
        return Math.Min(act.Amount, Math.Min(Storage.Held(world, target, act.Good), Carriers.Room(world, person, act.Good)));
    }

    private static long End(World world, Entity person, Act act)
    {
        var ticks = act.Deed switch
        {
            Deed.Wait => Math.Max(1, act.Amount),
            Deed.Take when world.Has<Prey>(new(act.Target)) => HuntRules.LiftTicks,
            Deed.Throw => HuntRules.ThrowTicks,
            Deed.Take or Deed.Put => HandlingTicks + (world.Has<Controlled>(person) || Carriers.Led(world, person) is not { } led ? 0 : world.Get<Carrier>(led).Kind.Carry),
            Deed.TakePoles => HandlingTicks + Beasts.Ticks(world, new(act.Target)),
            Deed.LetGo => 1,
            Deed.Sow => SowTicks * 100 / Work(world, person, act),
            Deed.Harvest => HarvestTicks * 100 / Work(world, person, act),
            Deed.Gather => WildRules.Ticks(world, new(act.Target)) * 100 / Work(world, person, act),
            Deed.MakeTool => ToolRules.HandWork / Work(world, person, act),
            Deed.Learn => Schools.SitTicks,
            Deed.Train => Drills.Ticks,
            Deed.Mourn => Graves.Ticks,
            Deed.Strike or Deed.Guard or Deed.Dodge => Fighting.Ticks(act),
            Deed.Herd => Flocks.WatchTicks,
            >= Deed.Browse => Math.Max(1, act.Amount),
            >= Deed.Eat => NeedRules.Ticks(act),
            _ => 0,
        };
        return ticks == 0 ? 0 : world.Now + ticks;
    }

    // Nobody takes from another city or works there, but a visitor can bring and take what the two cities agreed. A tree
    // and a wild bush belong to nobody.
    private static bool IsAllowed(World world, Entity person, Act act, Entity target)
    {
        var owner = Ownership.Of(world, target);
        return owner == Ownership.Of(world, person) || world.Has<Tree>(target) || world.Has<Wild>(target) || JourneySteps.MayTouch(world, person, act, owner);
    }

    private static Refusal OnTheMap(World world, Position place)
    {
        var land = Placement.TheLand(world);
        return place.X < 0 || place.Z < 0 || place.X >= land.Columns * Land.CellSize || place.Z >= land.Rows * Land.CellSize
            ? Refusal.OutsideTheMap
            : Refusal.None;
    }

    private static Refusal Holds(World world, Entity person, Act act) =>
        act.Amount > 0 && Carriers.Holds(world, person, act.Good) > 0 ? Refusal.None : Refusal.HandsEmpty;

    private static Refusal CheckMakeTool(World world, Entity person, Good tool)
    {
        var hands = world.Get<Hands>(person);
        return GoodKinds.Of(tool).Tool is not { IsByHand: true } kind ? Refusal.WrongPlace
            : !Body.IsAdult(world.Get<Citizen>(person), world.Now) ? Refusal.TooYoung
            : hands.Tool != Good.None ? Refusal.HandsFull
            : hands.Load != kind.From ? Refusal.HandsEmpty : Refusal.None;
    }

    private static Refusal CheckTake(World world, Entity person, Act act, Entity from)
    {
        if (act.Good == Good.None || (!world.Has<Pile>(from) && !world.Has<Stock>(from) && !world.Has<Carrier>(from)))
        {
            return Refusal.WrongPlace;
        }
        if (IsAway(world, from))
        {
            return Refusal.NotReady;
        }
        if (Carriers.Room(world, person, act.Good) == 0)
        {
            return Refusal.HandsFull;
        }
        return Units(world, person, act) > 0 ? Refusal.None : Refusal.NothingThere;
    }

    private static Refusal CheckPut(World world, Entity person, Act act, Entity into)
    {
        if (!world.Has<Stock>(into) && !world.Has<Carrier>(into))
        {
            return Refusal.WrongPlace;
        }
        if (IsAway(world, into))
        {
            return Refusal.NotReady;
        }
        var holds = Holds(world, person, act);
        return holds != Refusal.None ? holds : Units(world, person, act) > 0 ? Refusal.None : Refusal.NoRoom;
    }

    private static Refusal CheckPoles(World world, Entity person, Entity cart) =>
        !world.Has<Carrier>(cart) ? Refusal.WrongPlace
        : IsAway(world, cart) ? Refusal.NotReady
        : !Body.IsAdult(world.Get<Citizen>(person), world.Now) ? Refusal.TooYoung
        : world.Get<Hands>(person) != Hands.Empty ? Refusal.HandsFull : Refusal.None;

    // Nobody loads or takes a cart that somebody leads.
    private static bool IsAway(World world, Entity thing) => world.TryGet<Carrier>(thing, out var carrier) && carrier.Leader != 0;

    private static Refusal CheckPlot(World world, Entity person, Deed deed, Entity target)
    {
        if (!world.TryGet<Plot>(target, out var plot))
        {
            return Refusal.WrongPlace;
        }
        if (deed == Deed.Sow)
        {
            return plot.IsBare && !world.Has<Site>(new(plot.Farm)) && !Clock.IsWinter(world.Now) ? Refusal.None : Refusal.NotReady;
        }
        if (plot.Stage(world) != PlotStage.Ripe)
        {
            return Refusal.NotReady;
        }
        return world.Get<Hands>(person).Room(plot.Crop(world), Body.MostWeight(world.Get<Citizen>(person), world.Now)) > 0
            ? Refusal.None
            : Refusal.HandsFull;
    }

    private static Refusal CheckCraft(World world, Position from, Deed deed, Entity target)
    {
        if (!Reach.Inside(world, from, target) || AskRules.Now(world, target)?.Deed != deed)
        {
            return Refusal.WrongPlace;
        }
        return Storage.CanCraft(world, target) ? Refusal.None : Refusal.NotReady;
    }
}
