using Terra.Play.Civilizations;
using Terra.Play.Pets;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Pets;

/// <summary>Which family has which pet. The rules do not know it, so it must follow from the world alone.</summary>
public sealed class PetsTests
{
    private static World Game(ulong land = 12, Civilization people = Civilization.Rome) =>
        NewGame.Create(GameChoices.Land(land) with { People = people }, GameRules.Systems());

    // Many families, each with one home. The numbers of the homes are high, so they are never the ones of the people.
    private static World Town(int families)
    {
        var world = new World(1, []);
        for (var i = 0; i < families; i++)
        {
            Family(world, 100_000 + i);
        }
        return world;
    }

    // Mother, father and child, with numbers one after the other.
    private static Entity[] Family(World world, int home, int number = 0)
    {
        Entity[] family = [Person(world, Sex.Female, home, number), Person(world, Sex.Male, home, number + 1), Person(world, Sex.Male, home, number + 2)];
        world.Set(family[0], new Family(family[1].Id, 0, 0));
        world.Set(family[1], new Family(family[0].Id, 0, 0));
        world.Set(family[2], new Family(0, family[0].Id, family[1].Id));
        return family;
    }

    private static Entity Person(World world, Sex sex, int home, int number = 0)
    {
        var person = number < 10 ? world.Create() : new(number);
        world.Set(person, new Citizen(sex, 0, 50, 50, 50));
        world.Set(person, new Position(0, 0));
        world.Set(person, new Resident(home));
        return person;
    }

    // As the rules do it: the grave knows the partner.
    private static void Bury(World world, Entity person)
    {
        var family = Terra.Sim.Families.Family.Of(world, person);
        world.Set(new Entity(800_000 + person.Id), new Grave(Named.Of(world, person.Id)!, 0, 0, DeathCause.OldAge, family.Partner, family.Mother, Civilization.Rome, false));
        world.Destroy(person);
    }

    private static PetBook Hunters(int inHundred) => new(inHundred, [(PetKind.SlenderDog, 3), (PetKind.HouseDog, 1)])
    {
        Names = new Dictionary<PetKind, IReadOnlyList<string>> { [PetKind.SlenderDog] = ["Bran", "Sceolan"], [PetKind.HouseDog] = ["Aed"] },
    };

    private static (int, PetKind, string, int, int)? Facts(Pet? pet) => pet is null ? null : (pet.Id, pet.Kind, pet.Name, pet.Look, pet.Home);

    [Theory]
    [InlineData(Civilization.Rome, PetKind.WatchDog)]
    [InlineData(Civilization.Egypt, PetKind.Cat)]
    public void The_first_family_of_a_new_city_has_the_pet_of_its_people(Civilization people, PetKind kind)
    {
        foreach (var land in (ulong[])[1, 2, 12])
        {
            var world = Game(land, people);
            for (var i = 0; i < 200; i++)
            {
                world.Tick();
            }
            var pets = PetList.Of(world);
            Assert.Contains(pets, pet => pet.Kind == kind && pet.Home != 0 && pet.Owners.Count > 2);
        }
    }

    [Fact]
    public void Two_computers_see_the_same_pets()
    {
        var (one, other) = (Game(), Game());
        for (var i = 0; i < 200; i++)
        {
            one.Tick();
            other.Tick();
        }
        Assert.Equal(PetList.Of(one).Select(pet => Facts(pet)), PetList.Of(other).Select(pet => Facts(pet)));
    }

    [Fact]
    public void About_one_family_in_three_has_a_pet()
    {
        var pets = PetList.Of(Town(300));
        Assert.InRange(pets.Count, 70, 130);
        Assert.Equal(pets.Count, pets.Select(pet => pet.Id).Distinct().Count());
    }

    [Fact]
    public void The_number_of_a_pet_is_never_the_number_of_a_thing() => Assert.All(PetList.Of(Town(30)), pet => Assert.True(pet.Id < 0));

    [Fact]
    public void A_pet_stays_the_same_after_a_move_a_birth_and_a_death()
    {
        var world = new World(1, []);
        var family = Family(world, 500);
        var (mother, father, child) = (family[0], family[1], family[2]);
        var before = PetList.Of(world).Single();
        var baby = Person(world, Sex.Female, 501);
        world.Set(baby, new Family(0, mother.Id, father.Id));
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Set(person, new Resident(501));
        }
        Same(PetList.Of(world).Single());
        world.Destroy(mother);
        Same(PetList.Of(world).Single());
        world.Destroy(father);
        Same(PetList.Of(world).Single());

        void Same(Pet now) => Assert.Equal((before.Id, before.Kind, before.Name, before.Look, 501), (now.Id, now.Kind, now.Name, now.Look, now.Home));
    }

    [Fact]
    public void A_pet_goes_away_with_its_family()
    {
        var world = new World(1, []);
        var family = Family(world, 500);
        var (mother, father, child) = (family[0], family[1], family[2]);
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Remove<Resident>(person);
            world.Set(person, new Leaving(new(9000, 0), 0));
        }
        var pet = PetList.Of(world).Single();
        Assert.Equal((0, 3), (pet.Home, pet.Owners.Count));
        foreach (var person in (Entity[])[mother, father, child])
        {
            world.Destroy(person);
        }
        Assert.Empty(PetList.Of(world));
    }

    [Fact]
    public void A_traveller_brings_no_pet()
    {
        var world = new World(1, []);
        var person = Person(world, Sex.Male, 1);
        world.Remove<Resident>(person);
        Assert.Empty(PetList.Of(world));
    }

    // The messenger of a neighbor comes out of the fog alone. The city sees no family and no home of them.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_messenger_from_the_fog_brings_no_pet(bool isMarried)
    {
        for (var i = 1; i < 60; i++)
        {
            var world = Town(1);
            var city = new Entity(900_000);
            var messenger = Person(world, Sex.Male, 0, 1000 + i);
            world.Remove<Resident>(messenger);
            world.Set(messenger, new Owner(city.Id));
            world.Set(messenger, Needs.Fresh);
            if (isMarried)
            {
                world.Set(messenger, new Family(2000 + i, 0, 0));
            }
            Assert.All(PetList.Of(world), pet => Assert.Equal(Ownership.FirstCity, pet.City));
        }
    }

    // What the city sees of its neighbors changes from hour to hour.
    [Fact]
    public void A_pet_of_a_neighbor_does_not_depend_on_who_else_is_in_sight()
    {
        List<Pet> all = [.. PetList.Of(Neighbors(0, 40), _ => Hunters(50))];
        Assert.InRange(all.Count, 8, 32);
        for (var i = 0; i < 40; i++)
        {
            var alone = PetList.Of(Neighbors(i, 1), _ => Hunters(50)).SingleOrDefault();
            Assert.Equal(Facts(all.SingleOrDefault(pet => pet.Home == 100_000 + i)), Facts(alone));
        }

        static World Neighbors(int first, int count)
        {
            var world = new World(1, []);
            for (var i = first; i < first + count; i++)
            {
                foreach (var person in Family(world, 100_000 + i, 1000 + (3 * i)))
                {
                    world.Set(person, new Owner(900_000));
                }
            }
            return world;
        }
    }

    [Fact]
    public void The_other_pets_stay_the_same_when_the_first_family_dies_out()
    {
        for (var other = 0; other < 60; other++)
        {
            var world = new World(1, []);
            var first = Family(world, 500, 100);
            Family(world, 501, 200 + (3 * other));
            var before = PetList.Of(world).SingleOrDefault(pet => pet.Home == 501);
            Assert.Contains(PetList.Of(world), pet => pet.Home == 500);
            foreach (var person in first)
            {
                Bury(world, person);
            }
            Assert.Equal(Facts(before), Facts(PetList.Of(world).SingleOrDefault()));
        }
    }

    [Fact]
    public void Two_families_in_one_house_each_keep_their_pet()
    {
        var world = new World(1, []);
        Family(world, 500, 100);
        Family(world, 500, 200);
        Assert.Equal(2, PetList.Of(world, _ => Hunters(100)).Count);
        Assert.Equal(2, PetList.AtHome(world, 500, _ => Hunters(100)).Count);
    }

    [Theory]
    [InlineData(Sex.Female)]
    [InlineData(Sex.Male)]
    public void A_pet_stays_the_same_when_a_widow_or_a_widower_marries(Sex who)
    {
        for (var other = 0; other < 40; other++)
        {
            var world = new World(1, []);
            Family(world, 499, 50);
            var family = Family(world, 500, 300);
            var before = Theirs(world).Single(pet => pet.Id == -300);
            var (stays, dies) = who == Sex.Female ? (family[0], family[1]) : (family[1], family[0]);
            Bury(world, family[2]);
            Bury(world, dies);
            Assert.Equal(Facts(before), Facts(Theirs(world).Single()));
            var partner = Person(world, 1 - who, 500, 100 + (other * 10));
            world.Set(stays, new Family(partner.Id, 0, 0));
            world.Set(partner, new Family(stays.Id, 0, 0));
            Assert.Contains(Theirs(world), pet => Facts(pet) == Facts(before));
        }

        static IEnumerable<Pet> Theirs(World world) => PetList.Of(world, _ => Hunters(100)).Where(pet => pet.Home == 500);
    }

    [Fact]
    public void The_pet_of_the_parents_goes_with_the_last_child_also_after_the_wedding()
    {
        var world = new World(1, []);
        var family = Family(world, 500, 300);
        var before = PetList.Of(world, _ => Hunters(100)).Single();
        Bury(world, family[0]);
        Bury(world, family[1]);
        var wife = Person(world, Sex.Female, 501, 400);
        world.Set(family[2], new Family(wife.Id, 300, 301));
        world.Set(family[2], new Resident(501));
        world.Set(wife, new Family(family[2].Id, 0, 0));
        Assert.Contains(PetList.Of(world, _ => Hunters(100)), pet => (pet.Id, pet.Kind, pet.Name, pet.Home) == (before.Id, before.Kind, before.Name, 501));
    }

    // A grown child who marries has a new family. The pet stays with the parents.
    [Fact]
    public void A_pet_stays_with_the_parents_when_a_child_marries()
    {
        var world = new World(1, []);
        var family = Family(world, 500, 300);
        var before = PetList.Of(world).Single();
        var wife = Person(world, Sex.Female, 501, 400);
        world.Set(family[2], new Family(wife.Id, 300, 301));
        world.Set(wife, new Family(family[2].Id, 0, 0));
        var now = PetList.Of(world).Single(pet => pet.Id == before.Id);
        Assert.Equal(Facts(before), Facts(now));
        Assert.DoesNotContain(family[2], now.Owners);
    }

    // The only thing that a new people needs is its row.
    [Fact]
    public void Another_people_gets_other_pets_by_its_data_only()
    {
        var world = Town(200);
        var hunters = Hunters(100);
        var pets = PetList.Of(world, _ => hunters);
        Assert.Equal(200, pets.Count);
        Assert.InRange(pets.Count(pet => pet.Kind == PetKind.SlenderDog), 125, 175);
        Assert.All(pets, pet => Assert.Contains(pet.Name, hunters.Names[pet.Kind]));
        Assert.Empty(PetList.Of(world, _ => PetBook.None));
    }

    [Fact]
    public void Each_people_has_pets_and_a_name_for_each_kind()
    {
        foreach (var people in Enum.GetValues<Civilization>())
        {
            var book = CivilizationKinds.Of(people).Pets;
            Assert.InRange(book.InHundred, 1, 100);
            Assert.All(book.Kinds, item => Assert.NotEmpty(book.Names[item.Kind]));
        }
    }
}
