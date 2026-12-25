using System.Runtime.CompilerServices;
using Terra.Play.Civilizations;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Play.Pets;

/// <summary>
/// Which family has which pet. No save has it, and two computers agree, because it follows only from one number: the one
/// of the mother who founded the family. Her children, her husband and her grave know that number for ever. So a pet stays
/// the same after a move, a birth, a death and a wedding, and it does not matter which other families the city sees.
/// </summary>
public static class PetList
{
    private static readonly ConditionalWeakTable<World, Last> Known = [];
    private static readonly Comparer<Entity> ById = Comparer<Entity>.Create((one, other) => one.Id.CompareTo(other.Id));

    /// <summary>The pets of the world at this moment. Many parts of a picture ask for them, so it counts only once in a tick.</summary>
    public static IReadOnlyList<Pet> Of(World world)
    {
        if (!Known.TryGetValue(world, out var last) || last.At != (world.Now, world.Revision<Citizen>(), world.Revision<Resident>(), world.Revision<Family>()))
        {
            Known.AddOrUpdate(world, last = new((world.Now, world.Revision<Citizen>(), world.Revision<Resident>(), world.Revision<Family>()), Find(world)));
        }
        return last.Pets;
    }

    private static IReadOnlyList<Pet> Find(World world) => Of(world, city => CivilizationKinds.Of(Culture.Of(world, city)).Pets);

    /// <param name="world">The world of the picture.</param>
    /// <param name="books">The pets of the people of a city.</param>
    public static IReadOnlyList<Pet> Of(World world, Func<int, PetBook> books)
    {
        var (families, first) = Families(world);
        List<Pet> pets = [];
        foreach (var (founder, family) in families)
        {
            var owners = family.Near.Count > 0 ? family.Near : family.Married;
            if (owners.Count == 0)
            {
                continue;
            }
            var city = Ownership.Of(world, owners.Min);
            var home = owners.Select(person => world.TryGet<Resident>(person, out var resident) ? resident.Home : 0).FirstOrDefault(home => home != 0);

            // The fog hides the home of a stranger. Such a person is far from the pet.
            var isHidden = city != Ownership.FirstCity && home == 0 && !owners.Any(world.Has<Leaving>);
            var book = books(city);
            if (book.Kinds.Count > 0 && !isHidden && (founder == first || Lot(founder, 1) % 100 < book.InHundred))
            {
                var kind = founder == first ? book.Kinds[0].Kind : KindOf(book, Lot(founder, 2));
                var names = book.Names[kind];
                pets.Add(new(-founder, kind, names[Lot(founder, 3) % names.Count], city, home, [.. owners], Lot(founder, 4)));
            }
        }
        return pets;
    }

    // Each family by the number of its founder, and the first founder of the city of the player. That family always has a
    // pet, so the player meets one in the first minutes. The numbers only rise and a grave stays, so it is always the same one.
    private static (SortedDictionary<int, Unit> Families, int First) Families(World world)
    {
        var families = new SortedDictionary<int, Unit>();
        var first = int.MaxValue;
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!world.Has<Resident>(person) && !world.Has<Leaving>(person) && !world.Has<Needs>(person))
            {
                // A traveller is no family of a city.
                continue;
            }
            var family = Family.Of(world, person);
            var isMarried = family.Partner != 0;
            if (isMarried)
            {
                UnitOf(citizen.Sex == Sex.Female ? person.Id : family.Partner, Ownership.Of(world, person)).Near.Add(person);
            }
            if ((family.Mother != 0 ? family.Mother : family.Father) is var parent and not 0)
            {
                // Who marries has a new family. The pet of the parents goes with this child only when nobody else is left.
                var unit = UnitOf(parent, Ownership.Of(world, person));
                (isMarried ? unit.Married : unit.Near).Add(person);
            }
        }
        foreach (var (grave, component) in world.All<Grave>())
        {
            if (component.Partner != 0 && component.Name.Sex == Sex.Female)
            {
                // The husband can have another wife now, and he still keeps the pet of the first one.
                var unit = UnitOf(component.Name.Id, Ownership.Of(world, grave));
                if (world.Has<Citizen>(new(component.Partner)))
                {
                    unit.Near.Add(new(component.Partner));
                }
            }
        }
        return (families, first);

        Unit UnitOf(int founder, int city)
        {
            first = city == Ownership.FirstCity ? Math.Min(first, founder) : first;
            if (!families.TryGetValue(founder, out var unit))
            {
                families[founder] = unit = new();
            }
            return unit;
        }
    }

    /// <summary>The pet with this number, or null when it is gone.</summary>
    public static Pet? Find(World world, int id) => id >= 0 ? null : Of(world).FirstOrDefault(pet => pet.Id == id);

    /// <summary>The pets of this home. Two families in one home can have two.</summary>
    public static IReadOnlyList<Pet> AtHome(World world, int home, Func<int, PetBook>? books = null) =>
        home == 0 ? [] : [.. (books is null ? Of(world) : Of(world, books)).Where(pet => pet.Home == home)];

    /// <summary>The pets of the family of this person. A widower who married again can have two.</summary>
    public static IReadOnlyList<Pet> With(World world, int person) => [.. Of(world).Where(pet => pet.Owners.Contains(new(person)))];

    private static PetKind KindOf(PetBook book, int lot)
    {
        var left = lot % book.Kinds.Sum(item => item.Share);
        foreach (var (kind, share) in book.Kinds)
        {
            left -= share;
            if (left < 0)
            {
                return kind;
            }
        }
        return book.Kinds[^1].Kind;
    }

    // The same number on each computer, and with no pattern from one family to the next one.
    internal static int Lot(int key, int salt)
    {
        var mixed = unchecked(((uint)key * 0x9E37_79B1) ^ ((uint)salt * 0x85EB_CA77));
        mixed = unchecked((mixed ^ (mixed >> 15)) * 0x2C1B_3C6D);
        mixed = unchecked((mixed ^ (mixed >> 12)) * 0x297A_2D39);
        return (int)((mixed ^ (mixed >> 15)) & 0x7FFF_FFFF);
    }

    private sealed record Last((long, long, long, long) At, IReadOnlyList<Pet> Pets);

    private sealed class Unit
    {
        /// <summary>The couple, and the children who are not married.</summary>
        public SortedSet<Entity> Near { get; } = new(ById);

        public SortedSet<Entity> Married { get; } = new(ById);
    }
}
