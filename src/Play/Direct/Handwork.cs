using System.Numerics;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Direct;

/// <summary>
/// Looks at the things around a body under direct control. The thing in front comes first. The rules say what is
/// possible, so the key never offers more than they allow.
/// </summary>
public sealed partial class Handwork(World world, Texts texts, int person)
{
    // In millimetres, from the foot of a tree that falls.
    private const int Fall = 4_000;

    // In millimetres, from the body to the deep water that stops it.
    private const int AtBank = 1_200;

    // Metres. The rules have the exact reach. Farther things only get the words "come closer".
    private const float Seen = 3.5f;
    private const float Beside = 0.7f;
    private const float AtDoor = 1.2f;

    private const float Hold = 0.08f;

    private const int All = 1_000;

    private readonly Entity _me = new(person);
    private readonly List<Choice> _choices = [];
    private readonly BodyWork _body = new(world, texts, new(person));
    private readonly Company _company = new(world, texts, new(person));
    private string _why = "";
    private bool _isFull;
    private string _tip = "";

    // The work that lacked its tool. In the store, this tool comes first.
    private ToolUse _lacks;
    private Position _at = new(0, 0);
    private Entity _thing;

    private Hands Hands => world.Get<Hands>(_me);

    /// <param name="at">The place of the body on the screen.</param>
    /// <param name="front">The side where the player looks. X is east and Y is south.</param>
    public Hand Look(Position at, Vector2 front)
    {
        if (SwimRules.IsInDeepWater(world, at))
        {
            return new([], texts["hand.deep"], false);
        }
        (_at, _why, _isFull, _tip) = (at, IsStoppedByWater(at, front) ? texts["refusal.TooHeavyToSwim"] : "", false, "");
        _lacks = Hands.HasTool ? ToolUse.None : _lacks;
        _choices.Clear();
        _led = Carriers.Led(world, _me);
        var around = Around(front).ToArray();
        _body.Look(at, around);
        _thing = Choose(at, around);
        _choices.InsertRange(0, _body.Urgent.Where(IsOfThing));
        if (_why.Length == 0 && _choices.Count == 0)
        {
            _why = world.All<Falling>().Any(tree => Reach.Near(at, world.Get<Position>(tree.Entity), Fall)) ? texts["hand.falls"] : ToDoor();
        }
        if (_choices.Count == 0)
        {
            Hunt(front);
        }
        _choices.AddRange(_body.Later.Where(IsOfThing));
        if (_choices.Count == 0 && _company.Near(at, front) is { } talk)
        {
            _choices.Add(talk);
        }
        _tip = _tip.Length == 0 ? _body.Tip : _tip;
        var hands = Hands;
        var isSure = _choices.Count > 0 || hands.Load != Good.None || _isFull;
        if (hands.Load != Good.None)
        {
            _choices.Add(new(Act.Drop(hands.Load, hands.Amount), texts["hand.drop", Units(hands.Load, hands.Amount)]));
        }
        if (hands.Tool != Good.None)
        {
            _choices.Add(new(Act.Drop(hands.Tool, 1), texts["hand.drop", MyTool()]));
        }
        if (_led != null)
        {
            _choices.Add(new(Act.LetGo(), texts[CartWords.Key(world, texts, "hand.let-go", _led)]));
        }
        MakeTools(at);
        if (_body.Ground is { } ground)
        {
            _choices.Add(ground);
        }
        var name = _thing == default ? "" : NameOf(_thing);
        return new([.. _choices], _why, isSure, _tip, name, _thing.Id);
    }

    // Deep water is before the feet, and this body cannot swim.
    private bool IsStoppedByWater(Position at, Vector2 front) => SwimRules.Check(world, _me) != Refusal.None
        && SwimRules.IsInDeepWater(world, new(at.X + (int)(front.X * AtBank), at.Z + (int)(front.Y * AtBank)));

    /// <summary>How far the work of this moment is, from 0 to 1, or null when the hands rest.</summary>
    public float? Progress()
    {
        if (!world.TryGet<Doing>(_me, out var doing) || doing.Act.Deed is Deed.Walk or Deed.Stride or Deed.Enter or Deed.Wait)
        {
            return null;
        }
        var target = new Entity(doing.Act.Target);
        if (BodyWork.Rest(world, _me, doing.Act) is { } rest)
        {
            return rest;
        }
        if (doing.Until > 0)
        {
            return Math.Clamp((float)(world.Now - doing.Since) / (doing.Until - doing.Since), 0, 1);
        }
        var done = world.TryGet<WorkDone>(target, out var work) ? work.Amount : 0;
        return doing.Act.Deed switch
        {
            Deed.Build when world.Has<Site>(target) => Construction.Progress(world, target) / 1000f,
            Deed.Demolish when world.Has<Demolition>(target) => Demolishing.Progress(world, target) / 1000f,
            Deed.Chop when world.TryGet<Tree>(target, out var tree) => (float)done / Timber.Work(tree),
            _ when AskRules.Now(world, target) is { } recipe => (float)done / recipe.Work,
            _ => null,
        };
    }

    // Only one thing counts: the first one in view that this person can do something with, or that says whose it is.
    // When none does, the nearest one with a reason gives it.
    private Entity Choose(Position at, Entity[] around)
    {
        var (mute, muteWhy, closer) = (default(Entity), "", false);
        foreach (var thing in around)
        {
            if (!Reach.At(world, at, thing) && !IsAtPoles(thing))
            {
                closer = true;
                continue;
            }
            var (count, before) = (_choices.Count, _why);
            _why = "";
            See(thing);
            var others = OthersHome(thing);
            if (_choices.Count > count || others.Length > 0 || _body.Urgent.Concat(_body.Later).Any(choice => choice.Act.Target == thing.Id))
            {
                _why = others.Length > 0 ? others : _why.Length > 0 ? _why : before;
                return thing;
            }
            if (muteWhy.Length == 0 && _why.Length > 0)
            {
                (mute, muteWhy) = (thing, _why);
            }
            _why = before;
        }
        _why = muteWhy.Length > 0 ? muteWhy : closer && _why.Length == 0 ? texts["hand.closer"] : _why;
        return mute;
    }

    private bool IsOfThing(Choice choice) => choice.Act.Target == 0 || choice.Act.Target == _thing.Id;

    // The things near the body, with the one in the middle of the picture first.
    private IEnumerable<Entity> Around(Vector2 front)
    {
        List<(float Score, Entity Thing)> near = [];
        void Add(Entity thing, float later = 0)
        {
            var place = world.Get<Position>(thing);
            var way = new Vector2(place.X - _at.X, place.Z - _at.Z) / 1000;
            var apart = way.Length();
            var ahead = apart < 0.01f ? 1 : Vector2.Dot(way / apart, front);
            if (apart < Beside || (apart < Seen && ahead > 0.3f))
            {
                // The thing of the last look stays, until another one is clearly nearer to the middle.
                near.Add(((apart * (2 - ahead)) + later - (thing == _thing ? Hold : 0), thing));
            }
        }
        foreach (var (entity, _) in world.All<Tree>())
        {
            Add(entity);
        }
        foreach (var (entity, _) in world.All<Wild>())
        {
            Add(entity);
        }
        foreach (var (entity, pile) in world.Ours<Pile>())
        {
            // Who lays the axe down wants the log, not the axe again.
            Add(entity, GoodKinds.IsTool(pile.Good) ? Seen : 0);
        }
        foreach (var cart in FreeCarts)
        {
            Add(cart);
        }
        foreach (var (entity, _) in world.Ours<Plot>())
        {
            Add(entity);
        }

        // At a door or in a house, the house itself is what the player means. A log on the floor is nearer.
        foreach (var (entity, building) in world.Ours<Building>())
        {
            if (Reach.At(world, _at, entity) && (!building.Kind.Open || world.Has<Site>(entity)))
            {
                near.Add((AtDoor - (entity == _thing ? Hold : 0), entity));
            }
        }
        return near.OrderBy(item => item.Score).ThenBy(item => item.Thing.Id).Select(item => item.Thing);
    }

    private void See(Entity thing)
    {
        if (_led is { } cart)
        {
            Move(cart, thing);
        }
        else if (world.TryGet<Carrier>(thing, out var carrier))
        {
            See(thing, carrier);
        }
        else if (world.TryGet<Tree>(thing, out _))
        {
            Offer(Act.Work(Deed.Chop, thing), WithTool("hand.Chop", ToolUse.Axe));
        }
        else if (world.TryGet<Wild>(thing, out var wild))
        {
            Offer(Act.Work(Deed.Gather, thing), texts[$"hand.Gather.{wild.Type}"], WildRules.Left(wild, world.Now) > 0 ? null : WildWords.State(world, texts, thing.Id));
        }
        else if (world.TryGet<Pile>(thing, out var pile))
        {
            Take(thing, pile.Good);
        }
        else if (world.TryGet<Plot>(thing, out var plot))
        {
            var isRipe = plot.Stage(world) == PlotStage.Ripe;
            var deed = isRipe ? Deed.Harvest : Deed.Sow;
            Offer(Act.Work(deed, thing), WithTool($"hand.{deed}", ToolUse.Field), isRipe || plot.IsBare ? null : texts["hand.grows"]);
        }
        else if (world.TryGet<Building>(thing, out var building))
        {
            See(thing, building);
        }
    }

    private void See(Entity thing, Building building)
    {
        var hands = Hands;
        var kind = building.Kind;
        var isReady = Storage.IsReady(world, thing);
        var isArmed = Drills.IsFor(world, hands.Weapon, thing);
        if (isArmed && isReady)
        {
            // Who has the spear of the exercise wants to practice. To bring it back comes after it.
            Practice(thing, kind);
        }
        if (hands.Load != Good.None)
        {
            Put(thing, building, hands.Load, hands.Amount);
        }
        if (isReady && kind.NeedsTool && !hands.HasTool && GoodKinds.ToolsFor(kind.Tool).FirstOrDefault(tool => Storage.Held(world, thing, tool) > 0) is not Good.None and var best)
        {
            Offer(Act.Take(thing, best, 1), texts["hand.take", ToolWords.One(texts, best)]);
        }
        if (world.Has<Site>(thing))
        {
            Work(thing, Deed.Build, WithTool("hand.Build", ToolRules.UseOf(world, Act.Work(Deed.Build, thing)), Percent(Construction.Progress(world, thing))), Construction.CanBuild(world, thing));
        }
        else if (world.Has<Demolition>(thing))
        {
            Work(thing, Deed.Demolish, texts["hand.Demolish", Percent(Demolishing.Progress(world, thing))], true);
        }
        else if (AskRules.Now(world, thing) is { } recipe)
        {
            var words = kind.NeedsTool ? WithTool($"hand.{recipe.Deed}", kind.Tool) : texts[$"hand.{recipe.Deed}", texts[$"good.{recipe.Out}"]];
            Work(thing, recipe.Deed, words, Storage.CanCraft(world, thing));
            if (building.Role == Role.School)
            {
                Work(thing, Deed.Learn, texts["hand.Learn"], Schools.HasSeat(world, thing, new(_me.Id)));
            }
            else if (building.Role == Role.Training && !isArmed)
            {
                Practice(thing, kind);
            }
        }
        else if (building.Role == Role.Training)
        {
            if (!isArmed)
            {
                Practice(thing, kind);
            }
        }
        else if (Company.In(world, _me, thing) is { } visit)
        {
            Offer(Reach.Inside(world, _at, thing) ? visit : Act.Enter(thing), InWords(thing, texts[$"hand.{visit.Deed}"]));
        }
        if (isReady && hands.Tool != Good.None)
        {
            Offer(Act.Put(thing, hands.Tool, 1), texts["hand.back", MyTool()], isQuiet: true);
        }
        // The shield goes in the other hand, so a weapon does not matter.
        if (hands.Load == Good.None || hands.Weapon != Good.None)
        {
            foreach (var good in Goods(thing))
            {
                if (kind.Drill?.With != good)
                {
                    Take(thing, good);
                }
            }
        }
    }

    // A city needs some goods more than others, so these come first.
    private IEnumerable<Good> Goods(Entity thing)
    {
        if (!world.TryGet<Stock>(thing, out var stock))
        {
            return [];
        }
        var wanted = world.Ours<Building>().Select(item => item.Entity).Where(place => place != thing).ToArray();
        return GoodKinds.All.Where(good => stock.Held[good] > 0 && (Storage.Offers(world, thing, good) || IsForSoldier(thing, good)) && (Hands.Load == Good.None || GoodKinds.IsShield(good)))
            .OrderByDescending(good => _body.IsHungry && IsFood(good))
            .ThenByDescending(good => ToolRules.UseOf(good) != ToolUse.None && ToolRules.UseOf(good) == _lacks)
            .ThenByDescending(good => !GoodKinds.IsTool(good) && wanted.Any(place => Storage.Wants(world, place, good) && Storage.Room(world, place, good) > 0))
            .ThenByDescending(good => stock.Held[good]);
    }

    // Carriers leave the arms there. Only who wants to fight takes them.
    private bool IsForSoldier(Entity thing, Good good) =>
        GoodKinds.IsArm(good) && Storage.IsReady(world, thing) && Storage.Limit(world, thing, good) > 0;

    private void Put(Entity thing, Building building, Good good, int amount)
    {
        var fits = Math.Min(amount, Storage.Room(world, thing, good));
        var load = texts[$"good.{good}"];
        var why = fits > 0 ? null : Storage.Limit(world, thing, good) > 0
            ? texts["hand.no-room", BuildingWords.Name(world, texts, building), load]
            : texts["hand.no-use", BuildingWords.Name(world, texts, building), load];
        var words = Storage.IsStore(world, thing)
            ? texts["hand.store", Units(good, fits)]
            : texts["hand.put", Units(good, fits), texts.In(building.Builders)[$"to.{building.Type}"]];
        Offer(Act.Put(thing, good, All), words, why);
    }

    private void Take(Entity from, Good good)
    {
        // A hungry person takes one meal, not the food of the city.
        var act = Act.Take(from, good, _body.IsHungry && IsFood(good) ? Math.Max(1, world.Get<Needs>(_me).Appetite(good)) : All);
        var words = GoodKinds.IsTool(good) ? ToolWords.One(texts, good) : Units(good, Math.Max(1, ActionRules.Units(world, _me, act)));
        Offer(act, texts["hand.take", words]);
    }

    private string InWords(Entity thing, string words) => Reach.Inside(world, _at, thing) ? words : texts["hand.enter", words];

    // The work of a building is inside. At its door, the key leads in.
    private void Work(Entity thing, Deed deed, string words, bool isPossible)
    {
        if (!isPossible)
        {
            Explain(BuildingWords.Waits(world, texts, thing));
        }
        else if ((Hands.Load != Good.None && deed != Deed.Train) || Reach.Inside(world, _at, thing) || world.Get<Building>(thing).Kind.Open)
        {
            Offer(Act.Work(deed, thing), words);
        }
        else
        {
            // A well has no room and no roof.
            var isWell = world.Get<Building>(thing).Role == Role.Water;
            Offer(Act.Enter(thing), isWell ? texts["hand.to-well"] : texts["hand.enter", words]);
        }
    }

    private void Offer(Act act, string words, string? why = null, bool isQuiet = false)
    {
        var refusal = why is null ? ActionRules.Check(world, _me, act, _at) : Refusal.NotReady;
        if (refusal == Refusal.None)
        {
            _choices.Add(new(act, words));
            return;
        }
        if (isQuiet)
        {
            return;
        }
        _isFull |= refusal == Refusal.HandsFull && _choices.Count == 0 && _why.Length == 0;
        Explain(why ?? (refusal != Refusal.HandsFull ? texts[$"refusal.{refusal}"]
            : _led is { } cart ? CartFull(cart) : texts["hand.full", PersonWords.Hands(world, texts, person)]));
    }

    // Only the first reason counts: it is about the thing in front.
    private void Explain(string why) => _why = _why.Length == 0 && _choices.Count == 0 ? why : _why;

    private static bool IsFood(Good good) => Needs.FoodIn(good) > 0;

    private string MyTool() => Hands.HasShield ? Units(Hands.Tool, 1) : ToolWords.One(texts, Hands.Tool);
}
