using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// Soldiers of a neighbor come only behind closed doors, for a wrong that nobody makes good, and after an ultimatum.
public sealed class RaidTests : RaidTown
{
    [Fact]
    public void After_a_refused_ultimatum_soldiers_gather_with_a_warning_and_come_and_go_home_again()
    {
        Refuse();
        Assert.False(Wars.IsOn(World, 0, _city));
        _town.Until(() => Has(NoticeKind.SoldiersGather), 4 * Day);
        var warned = World.Now;
        Assert.InRange(Soldiers.Length, 2, 5);
        Assert.False(Wars.IsOn(World, 0, _city));
        _town.Until(() => Has(NoticeKind.SoldiersCome), 4 * Day);
        // The player has some minutes, also before the soldiers begin to walk.
        Assert.True(World.Now - warned >= 1_200);
        Assert.True(Wars.IsOn(World, 0, _city));
        Assert.All(Soldiers, person => Assert.NotEqual(Good.None, World.Get<Hands>(person).Weapon));
        var store = SmallTown.At(16, 53);
        _town.Until(() => Soldiers.Any(person => Reach.Near(World.Get<Position>(person), store, 14_000)), 3_000);
        _town.Until(() => Raid == null, Day);
        Assert.False(Wars.IsOn(World, 0, _city));
        Assert.Empty(Soldiers);
        Assert.True(Has(NoticeKind.SoldiersLeft));
        // Nobody died: people with no weapon ran home, and nobody goes after them.
        Assert.Equal(0, CityLog.Of(World).DiedInCombat);
        // The next one does not come soon.
        _town.Run(3 * Day);
        Assert.Null(Raid);
    }

    // A new game begins with fog. The soldiers know the way from the messengers.
    [Fact, Trait("Time", "Long")]
    public void With_fog_the_soldiers_also_find_the_store()
    {
        Sights.Begin(World, new(IsMapKnown: true, HasFog: true));
        _town.Until(() => Outlook.Knows(World, _city, 0), 6 * Day);
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 6 * Day);
        var store = Ownership.All<Stock>(World, 0).Select(item => World.Get<Building>(item.Entity)).First(item => item.Type == BuildingType.Store);
        _town.Until(() => Soldiers.Any(person => Aim.Apart(World.Get<Position>(person), store.Entrance.Center) < 12_000), Day);
    }

    // A click on the notice moves the camera, so its place must be one that the player knows.
    [Fact]
    public void With_fog_the_notice_shows_no_soldier_that_nobody_sees()
    {
        Sights.Begin(World, new(IsMapKnown: true, HasFog: true));
        _town.Until(() => Outlook.Knows(World, _city, 0), 6 * Day);
        Refuse();
        foreach (var kind in (NoticeKind[])[NoticeKind.SoldiersGather, NoticeKind.SoldiersCome])
        {
            _town.Until(() => Has(kind), 6 * Day);
            Assert.DoesNotContain(Soldiers, person => Sights.Of(World, 0, person) == View.Seen);
            var notice = World.All<Notice>().Single(item => item.Component.Kind == kind).Component;
            Assert.DoesNotContain(Soldiers, person => person.Id == notice.Place);
            Assert.DoesNotContain(Soldiers, person => World.Get<Position>(person) == notice.At);
        }
        // Somebody sees a soldier for a moment, and he goes on into the fog. So the test waits for a longer look.
        _town.Until(() => World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.SoldiersCome
            && Soldiers.Any(person => person.Id == item.Component.Place && Sights.Of(World, 0, person) == View.Seen)), Day);
    }

    [Fact]
    public void An_ultimatum_with_no_answer_is_a_refusal()
    {
        Close();
        Ground();
        _town.Until(() => World.All<Journey>().Any(item => item.Component.Purpose == Purpose.ThreatenForHarm), 4 * Day);
        _town.Until(() => Raid != null, 4 * Day);
        Assert.Equal(_wrong.Id, Raid!.Subject);
    }

    [Fact, Trait("Time", "Long")]
    public void People_who_defend_their_home_are_not_sent_away_with_a_raid()
    {
        Refuse();
        World.Set(World.Create(), new Militia(_city));
        var me = _town.Settler(80, 60);
        World.Set(me, new Controlled());
        for (var i = 0; i < Day; i += 20)
        {
            World.Set(me, new Aggressor(_city, World.Now));
            for (var tick = 0; tick < 20; tick++)
            {
                World.Set(me, Needs.Fresh);
                _town.Run(1);
            }
            Assert.Equal(RaidStage.Plan, Raid!.Stage);
        }
    }

    // The longest way that a review measured is 347 m, with 2,047 ticks.
    [Theory]
    [InlineData(160_000)]
    [InlineData(260_000)]
    [InlineData(347_000)]
    public void Soldiers_have_time_to_arrive_before_they_go_home(int apart)
    {
        var (last, gather) = RaidSystem.Times(apart);
        var way = apart / 1_000 * 59 / 10;
        Assert.True(last >= 100);
        Assert.True(last + gather + way + 600 <= Clock.NightStart - 200);
        Assert.True(gather + way >= 2_400);
    }

    [Fact]
    public void The_first_word_about_a_new_wrong_is_a_complaint_and_not_an_ultimatum()
    {
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Talks = Talks.None, Asked = 0 });
        Close();
        Ground();
        _town.Until(() => World.All<Journey>().Any(item => item.Component.Host == 0), 6 * Day);
        Assert.Contains(World.All<Journey>().Single(item => item.Component.Host == 0).Component.Purpose, new[] { Purpose.ComplainOfTrees, Purpose.WarnOfTrees });
    }

    // Else the player reads that soldiers come, and some seconds later that the fight is over.
    [Fact]
    public void A_raid_does_not_stop_because_old_anger_fades()
    {
        Refuse();
        _town.Until(() => Raid?.Stage == RaidStage.Gather, 4 * Day);
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Points = 5 });
        _town.Until(() => Raid?.Stage == RaidStage.March, 1_600);
        Assert.True(Wars.IsOn(World, 0, _city));
    }

    [Fact, Trait("Time", "Long")]
    public void Soldiers_eat_and_drink_before_they_leave_and_go_home_before_the_night()
    {
        Refuse();
        _town.Until(() => Raid?.Stage == RaidStage.Gather, 4 * Day);
        foreach (var person in Soldiers)
        {
            World.Set(person, World.Get<Needs>(person) with { Food = 500, Water = 700 });
        }
        _town.Until(() => Raid?.Stage == RaidStage.March, 1_600);
        Assert.All(Soldiers, person => Assert.True(World.Get<Needs>(person) is { Food: >= 600, Water: >= 800 }));
        while (Raid != null)
        {
            Assert.DoesNotContain(Soldiers, person => World.TryGet<Errand>(person, out var errand) && errand.Kind is ErrandKind.Eat or ErrandKind.Drink);
            _town.Run(10);
        }
        Assert.InRange(Clock.TimeOfDay(World.Now), 3_500, Clock.NightStart);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(false, 0, false)] // No training ground
    [InlineData(true, 60, false)] // They are afraid of us
    [InlineData(true, 0, true)]
    public void A_city_threatens_only_when_it_can_and_dares(bool hasGround, int fear, bool threatens)
    {
        Close();
        if (hasGround)
        {
            Ground();
        }
        Relations.Remember(World, _city, 0, RelationPart.Fear, RelationCause.Threat, fear, 60);
        _town.Until(() => World.All<Journey>().Any(item => item.Component.Host == 0), 4 * Day);
        Assert.Equal(threatens, World.All<Journey>().Any(item => item.Component.Purpose == Purpose.ThreatenForHarm));
    }

    [Fact]
    public void Soldiers_who_defend_the_city_beat_the_raid_and_the_neighbor_is_afraid()
    {
        Refuse();
        // At night they lay the weapons down, so they need a place to fetch them again.
        _town.Building(BuildingType.TrainingGround, 24, 60, 0, (Good.Spear, 8), (Good.Shield, 8));
        for (var i = 0; i < 8; i++)
        {
            var person = _town.Settler(24, 50 + i);
            World.Set(person, Skills.None.After(Skill.Fighting, 20_000));
            _town.Order(new StartDuty(person.Id, DutyKind.Defend, 0, new([new(24, 53)])));
        }
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        // This small town cannot feed everybody for so long, and hungry soldiers would lose.
        foreach (var (person, _) in Ownership.All<Duty>(World, Ownership.FirstCity))
        {
            World.Set(person, Needs.Fresh);
        }
        var fear = _town.Feels(_city).Fear;
        _town.Until(() => Raid == null, Day);
        Assert.True(_town.Feels(_city).Fear >= fear + 25);
        Assert.False(Wars.IsOn(World, 0, _city));
    }

    [Fact]
    public void A_save_in_the_middle_of_a_raid_goes_on_in_the_same_way()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        _town.Run(900);
        var again = SaveFile.Read(SaveFile.Write(World, new SaveHeader { City = 1 }, []), GameRules.Systems());
        for (var i = 0; i < 1_500; i++)
        {
            again.Tick();
        }
        _town.Run(1_500);
        Assert.Equal(World.StateHash(), again.StateHash());
    }

    [Fact]
    public void An_attacked_neighbor_defends_itself_until_the_attack_is_over()
    {
        _town.Meet(_city);
        World.Destroy(_wrong);
        var me = _town.Settler(80, 60);
        World.Set(me, new Controlled());
        World.Set(me, new Aggressor(_city, World.Now));
        _town.Run(60);
        Assert.InRange(Soldiers.Length, 2, 4);
        Assert.False(World.Has<Leaving>(me));
        _town.Run(800);
        Assert.Empty(Soldiers);
    }

    [Fact]
    public void A_city_with_closed_doors_builds_a_training_ground_and_a_friendly_one_does_not()
    {
        Assert.False(Raids.WantsGround(World, _city));
        Close();
        Assert.True(Raids.WantsGround(World, _city));
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Talks = Talks.Settled });
        Assert.False(Raids.WantsGround(World, _city));
    }

    // The player makes a mistake each year: a new hut on the land of a hot neighbor with weapons.
    [Fact, Trait("Time", "Long")]
    public void Who_answers_the_complaints_lives_ten_years_with_no_war()
    {
        World.Destroy(_wrong);
        Ground();
        var stores = World.All<Stock>().Where(item => Storage.IsStore(World, item.Entity)).ToArray();
        var complaints = 0;
        for (var i = 0; i < 40 * Day; i++)
        {
            if (i % (4 * Day) == 100)
            {
                _town.Building(BuildingType.Hut, 78, 60);
                foreach (var (store, stock) in stores)
                {
                    World.Set(store, stock);
                }
            }
            foreach (var (person, journey) in World.All<Journey>())
            {
                if (journey is { Host: 0, Stage: Stage.Wait, Answer: Choice.None } && World.Now % 20 == 0)
                {
                    complaints += Journey.IsAboutLand(journey.Purpose) ? 1 : 0;
                    _town.Order(new AnswerMessenger(person.Id, journey.Choices[0]));
                }
            }
            World.Tick();
            Assert.True(World.All<War>().Count == 0 && World.All<Raid>().Count == 0);
        }
        Assert.InRange(complaints, 5, 40);
    }
}
