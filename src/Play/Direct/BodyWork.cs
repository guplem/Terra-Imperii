using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Play.Direct;

/// <summary>
/// What a body under direct control can do for itself: eat, drink, dress, sleep and light the fire. Nobody does it for the
/// player, and nobody forces the player.
/// </summary>
internal sealed class BodyWork(World world, Texts texts, Entity me)
{
    // Above this value the body does not ask, so the key has no useless choice.
    private const int Satisfied = 900;

    private readonly List<Choice> _urgent = [];
    private readonly List<Choice> _later = [];

    /// <summary>These come before the work.</summary>
    public IReadOnlyList<Choice> Urgent => _urgent;

    /// <summary>These come after the work.</summary>
    public IReadOnlyList<Choice> Later => _later;

    /// <summary>A bed on the ground. It is never the first choice of the key, so nobody lies down by accident.</summary>
    public Choice? Ground { get; private set; }

    /// <summary>What a cold body misses at home, or an empty text.</summary>
    public string Tip { get; private set; } = "";

    public bool IsHungry => world.TryGet<Needs>(me, out var needs) && needs.Food < Needs.Low;

    public void Look(Position at, IEnumerable<Entity> near)
    {
        _urgent.Clear();
        _later.Clear();
        (Ground, Tip) = (null, "");
        if (!world.TryGet<Needs>(me, out var needs))
        {
            return;
        }
        var load = world.Get<Hands>(me).Load;
        if (needs.Appetite(load) > 0)
        {
            var amount = Math.Min(needs.Appetite(load), world.Get<Hands>(me).Amount);
            Offer(new(Deed.Eat, 0, load, amount), texts["hand.Eat", texts[$"units.{load}", amount]], at, needs.Food);
        }
        if (needs.Water < Satisfied)
        {
            var well = near.FirstOrDefault(thing => world.TryGet<Building>(thing, out var building) && building.Role == Role.Water);
            _ = (well != default && Offer(new(Deed.Drink, well.Id), texts["hand.Drink"], at, needs.Water))
                || Offer(new(Deed.Drink), texts["hand.Drink"], at, needs.Water);
        }
        FillJar(near, at);
        if (GoodKinds.Of(load).IsWorn)
        {
            Offer(new(Deed.Dress), texts["hand.Dress"], at, needs.Warmth);
        }
        var home = near.FirstOrDefault(IsMine);
        if (home != default && Storage.IsReady(world, home))
        {
            AtHome(home, at, needs);
        }
        else if (needs.Sleep < Needs.Low)
        {
            // A night outside in winter takes the warmth, so the row says it before the choice.
            var isCold = Clock.IsWinter(world.Now) && !Garment.IsWarm(world, me);
            Ground = new(new(Deed.Sleep), texts[isCold ? "hand.Sleep.ground.cold" : "hand.Sleep.ground"]);
        }
    }

    public bool IsMine(Entity home) => world.TryGet<Resident>(me, out var resident) && resident.Home == home.Id;

    /// <summary>How far the rest of this moment is. The body sleeps until it is fresh, so one turn says little.</summary>
    public static float? Rest(World world, Entity me, Act act) =>
        act.Deed == Deed.Sleep && world.TryGet<Needs>(me, out var needs) ? needs.Sleep / (float)Needs.Full : null;

    // A jar for the supper, when the own home has none.
    private void FillJar(IEnumerable<Entity> near, Position at)
    {
        if (!world.TryGet<Resident>(me, out var resident) || Storage.Room(world, new(resident.Home), Good.Water) <= 0 || Suppers.IsDone(world, new(resident.Home)))
        {
            return;
        }
        var well = near.FirstOrDefault(thing => world.TryGet<Building>(thing, out var building) && building.Role == Role.Water);
        _ = (well != default && Offer(new(Deed.Fill, well.Id), texts["hand.Fill"], at, Needs.Full)) || Offer(new(Deed.Fill), texts["hand.Fill"], at, Needs.Full);
    }

    private void AtHome(Entity home, Position at, Needs needs)
    {
        if (Clock.IsWinter(world.Now) && !Hearth.IsLit(world, home))
        {
            if (Hearth.HasFuel(world, home))
            {
                Inside(home, Deed.Kindle, at, needs.Warmth);
            }
            else
            {
                Tip = texts["hand.no-fuel"];
            }
        }
        if (needs.Sleep < Satisfied)
        {
            Inside(home, Deed.Sleep, at, needs.Sleep);
        }

        if (Suppers.CanCook(world, me, home))
        {
            Inside(home, Deed.Cook, at, Satisfied);
        }

        // One meal of the food that the family keeps here, and the best one first.
        foreach (var good in GoodKinds.Foods)
        {
            var meal = ActionRules.Units(world, me, Act.Take(home, good, needs.Appetite(good)));
            if (meal > 0 && Offer(Act.Take(home, good, meal), texts["hand.take", texts[$"units.{good}", meal]], at, needs.Food))
            {
                break;
            }
        }
        // The place at the fire asks for nothing, so it comes after all that the body needs. In winter, the fire needs a log.
        if (!Clock.IsWinter(world.Now) || Hearth.IsLit(world, home))
        {
            Offer(Act.Visit(Deed.Rest, home, Company.Ticks), texts["hand.Rest"], at, Needs.Full);
        }
    }

    // At the door, the key leads in.
    private void Inside(Entity home, Deed deed, Position at, int need)
    {
        var words = texts[$"hand.{deed}"];
        if (Reach.Inside(world, at, home))
        {
            Offer(new(deed, home.Id), words, at, need);
        }
        else
        {
            Offer(Act.Enter(home), texts["hand.enter", words], at, need);
        }
    }

    private bool Offer(Act act, string words, Position at, int need)
    {
        var list = need < Needs.Low ? _urgent : _later;
        if (ActionRules.Check(world, me, act, at) != Refusal.None || _urgent.Concat(_later).Any(choice => choice.Act == act))
        {
            return false;
        }
        list.Add(new(act, words));
        return true;
    }
}
