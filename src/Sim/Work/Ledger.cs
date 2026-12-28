using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>
/// Who promised what. Each tick builds it again from the errands, so a promise can never stay behind when a person
/// dies, gets an order or goes under direct control.
/// </summary>
internal sealed class Ledger
{
    private readonly World _world;
    private readonly Dictionary<(int, Good), int> _coming = [];
    private readonly Dictionary<(int, Good), int> _leaving = [];
    private readonly Dictionary<int, int> _claims = [];
    private readonly Dictionary<(int, Good), int> _toolsOut = [];
    private Dictionary<int, int>? _workers;

    /// <param name="world">The world.</param>
    /// <param name="ordered">These people get a new order, so what they promised before does not count.</param>
    public Ledger(World world, IReadOnlyCollection<int>? ordered = null)
    {
        _world = world;
        foreach (var (person, errand) in world.All<Errand>())
        {
            if (ordered?.Contains(person.Id) != true)
            {
                Add(errand, world.Get<Hands>(person), Basket.Of(world, person));
            }
        }
        foreach (var (person, visit) in world.All<Pastimes.Visit>())
        {
            Leave(Pastimes.StageFeast.Source(world, person, visit), Good.Wood, Pastimes.StageFeast.Logs);
        }
        foreach (var (person, hands) in world.All<Hands>())
        {
            // A person who brings the tool back is already in the list of coming goods.
            if (hands.HasTool && hands.ToolHome != 0
                && !(world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Haul && GoodKinds.IsTool(errand.Good)))
            {
                _toolsOut[(hands.ToolHome, hands.Tool)] = _toolsOut.GetValueOrDefault((hands.ToolHome, hands.Tool)) + 1;
            }
        }
        foreach (var (pile, spear) in world.All<FlyingSpear>())
        {
            // Its hunter fetches it from the grass, so the camp lacks no spear.
            if (spear.Home != 0 && Shots.IsKept(world, pile))
            {
                var tool = (spear.Home, world.Get<Pile>(pile).Good);
                _toolsOut[tool] = _toolsOut.GetValueOrDefault(tool) + 1;
            }
        }
    }

    public void Add(Errand errand, Hands hands, Amounts? basket = null)
    {
        if (errand.List is { } list)
        {
            AddList(errand, list, basket ?? Amounts.Empty);
            return;
        }
        if (errand.By != 0)
        {
            _claims[errand.By] = Claims(errand.By) + 1;
        }
        if (errand.Kind == ErrandKind.Park)
        {
            return;
        }
        if (errand.Kind == ErrandKind.MakeTool)
        {
            // The new tool comes, and one unit of its material goes.
            _coming[(errand.To, errand.Good)] = _coming.GetValueOrDefault((errand.To, errand.Good)) + 1;
            Leave(errand.From, GoodKinds.Of(errand.Good).Tool!.From, 1);
            if (_world.Has<Wild>(new(errand.From)))
            {
                _claims[errand.From] = Claims(errand.From) + 1;
            }
            return;
        }
        if (errand.Kind is ErrandKind.Build or ErrandKind.Demolish or ErrandKind.Hunt && hands.Tool != errand.Good)
        {
            Leave(errand.From, errand.Good, 1);
        }
        if (errand.ForHome != 0 && errand.Kind != ErrandKind.Haul)
        {
            // What the family cuts or gathers for itself is on the way to its home.
            _coming[(errand.ForHome, errand.Good)] = Coming(new(errand.ForHome), errand.Good) + errand.Amount;
        }
        if (errand.Kind is not (ErrandKind.Haul or ErrandKind.Eat or ErrandKind.Dress))
        {
            _claims[errand.To] = Claims(errand.To) + 1;
            return;
        }
        // The hands take all in one movement. A cart gets its load in several ones, and the rest still lies there.
        var byCart = errand.By != 0;
        var carried = byCart ? Storage.Held(_world, new(errand.By), errand.Good) : hands.Holds(errand.Good);
        var isLoading = errand.From != 0 && (byCart || carried == 0);
        var coming = (errand.To, errand.Good);
        _coming[coming] = _coming.GetValueOrDefault(coming) + (carried > 0 && !isLoading ? carried : errand.Amount);
        if (isLoading)
        {
            Leave(errand.From, errand.Good, Math.Max(0, errand.Amount - (byCart ? carried : 0)));
        }
    }

    private void Leave(int from, Good good, int amount)
    {
        if (from != 0)
        {
            _leaving[(from, good)] = _leaving.GetValueOrDefault((from, good)) + amount;
        }
    }

    private void AddList(Errand errand, Amounts list, Amounts basket)
    {
        foreach (var good in GoodKinds.All)
        {
            if (list[good] == 0)
            {
                continue;
            }
            _coming[(errand.To, good)] = Coming(new(errand.To), good) + list[good];
            if (errand.From != 0)
            {
                _leaving[(errand.From, good)] = _leaving.GetValueOrDefault((errand.From, good)) + Math.Max(0, list[good] - basket[good]);
            }
        }
    }

    /// <summary>The number of people who go to work on this thing, or already do.</summary>
    public int Claims(int entity) => _claims.GetValueOrDefault(entity);

    /// <summary>Somebody works on this site or brings something to it.</summary>
    public bool HasHelp(Entity site)
    {
        if (Claims(site.Id) > 0)
        {
            return true;
        }
        foreach (var good in GoodKinds.All)
        {
            if (Coming(site, good) > 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The units on the way to this place.</summary>
    public int Coming(Entity into, Good good) => _coming.GetValueOrDefault((into.Id, good));

    /// <summary>The units that nobody else takes.</summary>
    public int Available(Entity from, Good good)
    {
        if (_world.TryGet<Carrier>(from, out var carrier) && (carrier.Leader != 0 || Claims(from.Id) > 0))
        {
            return 0;
        }
        return Shots.IsKept(_world, from) || OwnLogs.IsKept(_world, from) || Pastimes.StageFeast.IsKept(_world, from) ? 0 : Left(from, good);
    }

    /// <summary>The same for the family that these logs wait for.</summary>
    public int Left(Entity from, Good good) =>
        Storage.Held(_world, from, good) - _leaving.GetValueOrDefault((from.Id, good));

    /// <summary>The room that nobody else fills. The tools of the workers at work keep their place.</summary>
    public int Room(Entity into, Good good)
    {
        var room = Storage.Room(_world, into, good) - Coming(into, good);
        return !GoodKinds.IsTool(good) ? room
            : Math.Min(room - _toolsOut.GetValueOrDefault((into.Id, good)), IsRack(into) ? Workers(into) - Tools(into, GoodKinds.Of(good).Tool!.Speed) : int.MaxValue);
    }

    /// <summary>The workers of the place for whom no tool is there or on the way.</summary>
    public int LacksTools(Entity place) => Workers(place) - Tools(place, 0);

    /// <summary>The tools on the rack that nobody needs: the slow ones after better ones came, and those of another work. A free job keeps its tool.</summary>
    public (Good Tool, int Amount) OldTools(Entity place)
    {
        var kind = _world.Get<Building>(place).Kind;
        var held = _world.Get<Stock>(place).Held;
        foreach (var other in GoodKinds.Tools)
        {
            // An old save has axes at a farm, and nobody there needs one.
            if (held[other] > 0 && ToolRules.UseOf(other) != kind.Tool && Available(place, other) is > 0 and var wrong)
            {
                return (other, wrong);
            }
        }
        var many = Tools(place, 0) - kind.Jobs;
        for (var i = GoodKinds.ToolsFor(kind.Tool).Length - 1; i >= 0 && many > 0; i--)
        {
            var tool = GoodKinds.ToolsFor(kind.Tool)[i];
            if (Available(place, tool) is > 0 and var here)
            {
                return (tool, Math.Min(here, many));
            }
        }
        return (Good.None, 0);
    }

    private bool IsRack(Entity place) => _world.TryGet<Building>(place, out var building) && building.Kind.NeedsTool && Storage.IsReady(_world, place);

    private int Tools(Entity place, int leastSpeed)
    {
        var all = 0;
        foreach (var tool in GoodKinds.ToolsFor(_world.Get<Building>(place).Kind.Tool))
        {
            all += GoodKinds.Of(tool).Tool!.Speed < leastSpeed ? 0
                : Available(place, tool) + Coming(place, tool) + _toolsOut.GetValueOrDefault((place.Id, tool));
        }
        return all;
    }

    private int Workers(Entity place)
    {
        if (_workers == null)
        {
            _workers = [];
            foreach (var (_, job) in _world.All<Job>())
            {
                _workers[job.Workplace] = _workers.GetValueOrDefault(job.Workplace) + 1;
            }
        }
        return _workers.GetValueOrDefault(place.Id);
    }
}
