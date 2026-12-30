using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Orders;

namespace Terra.Play.Words;

/// <summary>A person of the family.</summary>
/// <param name="Kin">Such as "Mother". The key of the text is <c>kin.Mother</c>.</param>
/// <param name="Id">The person.</param>
public sealed record Relative(string Kin, int Id);

/// <summary>The family and the home of a person.</summary>
public static class FamilyWords
{
    /// <summary>The living relatives: the partner, the parents, the children, and then the brothers and sisters.</summary>
    public static IReadOnlyList<Relative> Of(World world, int person)
    {
        var own = Family.Of(world, new(person));
        List<Relative> all = [];
        Add(own.Partner, "Husband", "Wife");
        Add(own.Mother, "Father", "Mother");
        Add(own.Father, "Father", "Mother");
        List<int> siblings = [];
        foreach (var (other, family) in world.All<Family>())
        {
            if (family.Mother == person || family.Father == person)
            {
                Add(other.Id, "Son", "Daughter");
            }
            else if (other.Id != person
                && ((own.Mother != 0 && family.Mother == own.Mother) || (own.Father != 0 && family.Father == own.Father)))
            {
                siblings.Add(other.Id);
            }
        }
        siblings.ForEach(id => Add(id, "Brother", "Sister"));
        return all;

        void Add(int id, string man, string woman)
        {
            if (id != 0 && world.TryGet<Citizen>(new(id), out var citizen))
            {
                all.Add(new(citizen.Sex == Sex.Male ? man : woman, id));
            }
        }
    }

    /// <summary>The building where the person lives, or 0.</summary>
    public static int HomeOf(World world, int person) => world.TryGet<Resident>(new(person), out var resident) ? resident.Home : 0;

    /// <summary>The player gave the family of this person its home, also with an order that still waits.</summary>
    public static bool IsHomeChosen(World world, IEnumerable<Order> waiting, int person) =>
        waiting.OfType<MoveHome>().LastOrDefault(order => order.Person == person) is { } last ? last.Home != 0 : Moves.ChosenFor(world, new(person)) != 0;
}
