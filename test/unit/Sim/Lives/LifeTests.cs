using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Lives;

// Each line comes from the rule that does the thing, and never from a call of the test.
public sealed class LifeTests
{
    private static LifeEvent[] EventsOf(SmallTown town, Entity person) => [.. Life.Of(town.World, person).Lines.Select(line => line.Event)];

    [Fact]
    public void The_first_people_of_a_city_are_there_from_the_start()
    {
        var world = NewGame.Create(GameChoices.Land(3), []);
        Assert.All(world.All<Citizen>(), item => Assert.Equal([new LifeLine(LifeEvent.Came, 0)], Life.Of(world, item.Entity).Lines));
    }

    [Fact]
    public void A_wedding_and_a_birth_are_in_the_lives_of_all_who_were_part_of_it()
    {
        var (town, store) = Hamlet(3, 0);
        var (woman, man) = (town.Settler(20, 35), town.Settler(22, 35, sex: Sex.Male));
        town.Until(() => Family.Of(town.World, woman).Partner != 0, 600);
        var wedding = town.World.Now - 1;
        Assert.Equal([new LifeLine(LifeEvent.Married, wedding, new(man.Id, Sex.Male, 0))], Life.Of(town.World, woman).Lines);
        Assert.Equal([new LifeLine(LifeEvent.Married, wedding, new(woman.Id, Sex.Female, 0))], Life.Of(town.World, man).Lines);
        var news = town.World.All<Notice>().Single(item => item.Component.Kind == NoticeKind.Wedding).Component;
        Assert.Equal((woman.Id, 1), (news.Place, news.Count));

        // Nobody comes to this city, so the child is theirs. The chance is one in six each day.
        var world = town.World.Copy([.. GameRules.Systems().Where(system => system is not MigrationSystem)]);
        for (var i = 0; !Life.Of(world, woman).Lines.Any(line => line.Event == LifeEvent.HadChild); i++)
        {
            Assert.True(i < 60 * Day);
            if (i % 600 == 0)
            {
                world.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 40))));
            }
            world.Set(woman, new Mood(10, MoodReasons.None));
            world.Set(man, new Mood(10, MoodReasons.None));
            world.Tick();
        }
        var child = new Entity(Life.Of(world, woman).Lines[^1].Who!.Id);
        var born = Assert.Single(Life.Of(world, child).Lines);
        Assert.Equal(new(LifeEvent.Born, world.Now - 1, new(man.Id, Sex.Male, 0), new(woman.Id, Sex.Female, 0)), born);
        var name = Named.Of(world, child.Id);
        Assert.All([woman, man], parent => Assert.Contains(new LifeLine(LifeEvent.HadChild, born.At, name), Life.Of(world, parent).Lines));
    }

    [Fact]
    public void A_death_is_in_the_lives_of_the_partner_the_parents_and_the_children_and_nobody_else()
    {
        var town = new SmallTown();
        var (mother, father) = town.Couple(20, 28, age: 44);
        var son = town.Child(22, 28, 22, (mother, father));
        var stranger = town.Settler(24, 28);
        Deaths.Die(town.World, father, DeathCause.OldAge);
        var name = new Named(father.Id, Sex.Male, 0);
        Assert.Equal([new LifeLine(LifeEvent.LostPartner, 0, name)], Life.Of(town.World, mother).Lines);
        Assert.Equal([new LifeLine(LifeEvent.LostParent, 0, name)], Life.Of(town.World, son).Lines);
        Assert.Empty(EventsOf(town, stranger));
        Deaths.Die(town.World, son, DeathCause.Hunger);
        Assert.Equal([LifeEvent.LostPartner, LifeEvent.LostChild], EventsOf(town, mother));
    }

    [Fact]
    public void Work_counts_each_day_once()
    {
        var town = new SmallTown();
        var cutter = town.Puppet(20, 20);
        for (var day = 0; day < 3; day++)
        {
            town.WaitUntil(day * Day);
            for (var i = 0; i < 2; i++)
            {
                var tree = town.Tree(20, 20);
                town.Do(cutter, Act.Work(Deed.Chop, tree));
            }
        }
        var line = Assert.Single(Life.Of(town.World, cutter).Lines);
        Assert.Equal((LifeEvent.Worked, Skill.Woodcutting, 3, 2), (line.Event, line.Skill, line.Days, line.Last));
        Assert.InRange(line.At, 0, 2_000);
        Assert.Null(line.Who);
        Assert.Equal(line, Life.Of(town.World, cutter).MainWork);
    }

    [Theory]
    [InlineData(20_000, 0, true)]
    [InlineData(1_000, 0, false)] // The other one knows too little
    [InlineData(20_000, 5_000, false)] // The person already knows the work
    public void A_beginner_learns_from_a_better_worker_at_the_same_place(int theirs, int own, bool learns)
    {
        var town = new SmallTown();
        var (master, beginner) = (town.Puppet(20, 20), town.Puppet(20, 20));
        town.World.Set(master, Skills.None.After(Skill.Woodcutting, theirs));
        town.World.Set(beginner, Skills.None.After(Skill.Woodcutting, own));
        var tree = town.Tree(20, 20);
        foreach (var person in (Entity[])[master, beginner])
        {
            Assert.Equal(Refusal.None, ActionRules.Start(town.World, person, Act.Work(Deed.Chop, tree)));
        }
        town.Run(20);
        ActionSystem.Stop(town.World, beginner, town.World.Get<Doing>(beginner));
        Assert.Equal(learns ? Named.Of(town.World, master.Id) : null, Assert.Single(Life.Of(town.World, beginner).Lines).Who);
    }

    [Fact]
    public void A_long_life_keeps_its_start_and_its_real_work_and_forgets_the_small_things()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20, 40);
        LifeBook.Came(town.World, person);
        town.World.Set(person, new Life(new(
        [
            .. Life.Of(town.World, person).Lines,
            new(LifeEvent.Worked, 0, null, null, Skill.Baking, 24, 23),
            new(LifeEvent.Worked, 0, null, null, Skill.Building, 1, 0),
        ])));
        for (var i = 0; i < 20; i++)
        {
            var child = town.Settler(22, 20, 6);
            town.World.Set(child, new Family(0, person.Id, 0));
            LifeBook.Born(town.World, child, person, 0);
            Deaths.Die(town.World, child, DeathCause.Cold);
        }
        var lines = Life.Of(town.World, person).Lines;
        Assert.Equal(Life.MostLines, lines.Count);
        Assert.Equal(LifeEvent.Came, lines[0].Event);
        Assert.Contains(lines, line => line.Skill == Skill.Baking);
        Assert.DoesNotContain(lines, line => line.Skill == Skill.Building);
        Assert.Equal(lines.OrderBy(line => line.At), lines);
    }

    [Fact]
    public void A_full_life_never_counts_too_few_days_of_a_work()
    {
        var town = new SmallTown();
        var person = town.Puppet(20, 20);
        var who = new Named(99, Sex.Male, 0);
        town.World.Set(person, new Life(new(
        [
            new(LifeEvent.Came, 0), new(LifeEvent.Married, 0, who), .. Enumerable.Range(0, 4).Select(_ => new LifeLine(LifeEvent.HadChild, 0, who)),
            new(LifeEvent.LostParent, 0, who), new(LifeEvent.LostParent, 0, who),
        ])));
        for (var day = 1; day <= 20; day++)
        {
            town.WaitUntil(day * Day);
            foreach (var skill in (Skill[])[Skill.Woodcutting, Skill.Building, Skill.Farming])
            {
                LifeBook.Worked(town.World, person, skill, Act.Wait(1));
            }
            var lines = Life.Of(town.World, person).Lines;
            Assert.True(lines.Count <= Life.MostLines);
            Assert.All(lines.Where(line => line.Event == LifeEvent.Worked), line => Assert.Equal((day, Day), (line.Days, line.At)));
            Assert.Equal(lines.OrderBy(line => line.At), lines);
        }

        // All three are real trades now, so the oldest loss made room.
        Assert.Equal(3, Life.Of(town.World, person).Lines.Count(line => line.Event == LifeEvent.Worked));
        Assert.Single(Life.Of(town.World, person).Lines, line => line.Event == LifeEvent.LostParent);
    }

    // The issue asks for it: a city of a thousand people stays small and fast to save.
    [Fact]
    public void A_full_life_needs_few_bytes()
    {
        var world = new World(1, []);
        var random = new SimRandom(5);
        int Bytes() => SaveFile.Payload(world).Length;
        for (var i = 0; i < 1_000; i++)
        {
            world.Create();
        }
        var before = Bytes();
        for (var id = 1; id <= 1_000; id++)
        {
            Named Somebody() => new(random.Next(3_000), (Sex)random.Next(2), random.Next(3_000));
            world.Set(new(id), new Life(new(Enumerable.Range(0, Life.MostLines).Select(i => new LifeLine(
                (LifeEvent)random.Next(8), random.Next(1_000_000), Somebody(), Somebody(), (Skill)random.Next(7), random.Next(100), random.Next(200))))));
        }
        Assert.InRange(Bytes() - before, 1, 250_000);
    }

    [Fact]
    public void The_player_marks_a_person_and_takes_the_mark_away_and_a_save_keeps_it()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20);
        town.Order(new Remember(person.Id, true));
        town.Run(1);
        Assert.True(town.World.Has<Remembered>(person));
        var loaded = SaveFile.Read(SaveFile.Write(town.World, new(), []), GameRules.Systems());
        Assert.True(loaded.Has<Remembered>(person));
        town.Order(new Remember(person.Id, false));
        town.Run(1);
        Assert.False(town.World.Has<Remembered>(person));
    }
}
