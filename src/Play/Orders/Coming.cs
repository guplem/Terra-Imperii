using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>Who brings what to one place. A click takes the old errand of each person out and puts the new one in.</summary>
internal sealed class Coming
{
    private readonly World _world;
    private readonly Entity _into;
    private readonly Dictionary<int, Errand> _errands = [];

    public Coming(World world, Entity into)
    {
        (_world, _into) = (world, into);
        foreach (var (person, errand) in world.All<Errand>())
        {
            if (errand.Kind == ErrandKind.Haul && errand.To == into.Id && Real(person, errand) is { } real)
            {
                _errands[person.Id] = real;
            }
        }
    }

    public Errand? Of(int person) => _errands.GetValueOrDefault(person);

    public void Set(int person, Errand errand) => _errands[person] = errand;

    /// <summary>What this person brings now. A new order replaces it, so it does not count any more.</summary>
    public Errand? Take(int person)
    {
        _errands.Remove(person, out var errand);
        return errand;
    }

    /// <summary>The units that the place still needs from somebody else.</summary>
    public int Missing(Good good) =>
        Storage.Room(_world, _into, good) - _errands.Values.Where(errand => errand.Good == good).Sum(errand => errand.Amount);

    /// <summary>The units at a source that nobody takes to this place.</summary>
    public int Left(Entity from, Good good) =>
        Storage.Held(_world, from, good)
        - _errands.Values.Where(errand => errand.From == from.Id && errand.Good == good).Sum(errand => errand.Amount - OnCart(errand));

    // The errand with the goods that are really there. It is null when the source is empty and the person carries nothing yet.
    private Errand? Real(Entity person, Errand errand)
    {
        if (errand.From == 0)
        {
            return errand;
        }
        var carried = errand.By != 0 ? OnCart(errand) : _world.Get<Hands>(person).Holds(errand.Good);

        // The hands take all in one movement. A cart gets its load in several ones.
        var more = errand.By == 0 && carried > 0 ? 0 : Math.Min(errand.Amount - carried, Left(new(errand.From), errand.Good));
        return more > 0 ? errand with { Amount = carried + more }
            : carried > 0 ? errand with { From = 0, Amount = carried }
            : null;
    }

    private int OnCart(Errand errand) => errand.By == 0 ? 0 : Storage.Held(_world, new(errand.By), errand.Good);
}
