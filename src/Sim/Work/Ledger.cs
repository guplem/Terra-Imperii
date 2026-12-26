using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Transport;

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
    private readonly Dictionary<int, int> _toolsOut = [];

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
        foreach (var (person, hands) in world.All<Hands>())
        {
            // A person who brings the tool back is already in the list of coming goods.
            if (hands.HasTool && hands.ToolHome != 0
                && !(world.TryGet<Errand>(person, out var errand) && errand is { Kind: ErrandKind.Haul, Good: Good.Tool }))
            {
                _toolsOut[hands.ToolHome] = _toolsOut.GetValueOrDefault(hands.ToolHome) + 1;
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
            var leaving = (errand.From, errand.Good);
            _leaving[leaving] = _leaving.GetValueOrDefault(leaving) + Math.Max(0, errand.Amount - (byCart ? carried : 0));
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

    /// <summary>The units on the way to this place.</summary>
    public int Coming(Entity into, Good good) => _coming.GetValueOrDefault((into.Id, good));

    /// <summary>The units that nobody else takes.</summary>
    public int Available(Entity from, Good good)
    {
        if (_world.TryGet<Carrier>(from, out var carrier) && (carrier.Leader != 0 || Claims(from.Id) > 0))
        {
            return 0;
        }
        return Storage.Held(_world, from, good) - _leaving.GetValueOrDefault((from.Id, good));
    }

    /// <summary>The room that nobody else fills. The tools of the workers at work keep their place.</summary>
    public int Room(Entity into, Good good) =>
        Storage.Room(_world, into, good)
        - _coming.GetValueOrDefault((into.Id, good))
        - (good == Good.Tool ? _toolsOut.GetValueOrDefault(into.Id) : 0);
}
