using System.Numerics;
using Terra.Play.Cities;
using Terra.Play.Direct;
using Terra.Play.Fights;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Combat;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Fights;

// The clicks, the buttons and the hands of the player in a fight.
public sealed class FightOrderTests
{
    private readonly Arena _arena = new();
    private readonly Texts _texts = Texts.Load("en");

    private World World => _arena.World;

    private Response? Click(int[] people, int target, int x = 80_000, int z = 60_000) => new SmartClick(World).At(people, target, new(x, z));

    private void Give(IEnumerable<Order> orders)
    {
        foreach (var order in orders)
        {
            OrderSystem.Give(World, order);
        }
        World.Tick();
        Assert.Empty(World.All<RefusedOrder>());
    }

    [Fact]
    public void The_right_button_attacks_an_open_enemy_and_leads_soldiers()
    {
        var (me, friend, foe) = (_arena.Person(60_000, 60_000), _arena.Person(62_000, 60_000), _arena.Person(70_000, 60_000, _arena.Them));
        var attack = Click([me.Id], foe.Id)!;
        Assert.Equal((Answer.Fight, "order.attack"), (attack.Answer, attack.Text));
        Give(attack.Orders);
        Assert.Equal(DutyKind.Attack, World.Get<Duty>(me).Kind);
        Assert.Equal(foe.Id, Foes.TargetOf(World, me.Id));

        Give(Click([me.Id], 0)!.Orders);
        Assert.Equal((DutyKind.Advance, new Sim.Terrain.Cell(40, 30)), (World.Get<Duty>(me).Kind, World.Get<Duty>(me).Route[0]));
        Give(Click([me.Id], friend.Id)!.Orders);
        Assert.Equal((DutyKind.Escort, friend.Id), (World.Get<Duty>(me).Kind, World.Get<Duty>(me).Target));

        // Without a job as a soldier, a click on the ground is only a walk.
        Assert.IsType<Perform>(Assert.Single(Click([friend.Id], 0)!.Orders));
        Assert.All(Click([me.Id, friend.Id], 0)!.Orders, order => Assert.IsType<Perform>(order));
    }

    // A soldier would swim over and have no food there. So the pointer says why, and nobody starts.
    [Theory]
    [InlineData(999, Answer.No)]
    [InlineData(150, Answer.Guard)]
    public void No_soldier_is_sent_over_a_river_with_no_way_on_foot(int ford, Answer lead)
    {
        var arena = new Arena(true, 180, (c, r) => c is >= 30 and <= 33 && (r < ford || r > ford + 4) ? Ground.River : Ground.Grass);
        var me = arena.Person(44_000, 41_000, 0, Good.Spear);
        var (foe, friend) = (arena.Puppet(80_000, 41_000, arena.Them), arena.Puppet(80_000, 45_000));
        arena.Duty(me, DutyKind.Defend, 0, Arena.Point(22, 20));
        var click = new SmartClick(arena.World);
        Position ground = new(80_000, 49_000);
        var fight = lead == Answer.No ? lead : Answer.Fight;
        Assert.Equal((lead, fight, lead), (click.At([me.Id], 0, ground)!.Answer, click.At([me.Id], foe.Id, ground)!.Answer, click.At([me.Id], friend.Id, ground)!.Answer));
        Assert.Equal((lead, fight), (click.Attack([me.Id], 0, ground)!.Answer, click.Attack([me.Id], foe.Id, ground)!.Answer));
        if (lead == Answer.No)
        {
            Assert.Equal("refusal.NoWay", click.Attack([me.Id], foe.Id, ground)!.Text);
            Assert.StartsWith("A soldier needs a way on foot", _texts["refusal.NoWay"]);
        }
    }

    [Fact]
    public void Only_the_button_attack_begins_a_fight_in_peace()
    {
        Wars.End(World, 0, _arena.Them);
        var (me, stranger) = (_arena.Person(60_000, 60_000), _arena.Person(70_000, 60_000, _arena.Them));
        Assert.DoesNotContain(Click([me.Id], stranger.Id)!.Orders, order => order is StartDuty);
        var click = new SmartClick(World);
        Response? Attack(int target) => click.Attack([me.Id], target, new(80_000, 60_000));
        Assert.Equal("order.attack-in-peace", Attack(stranger.Id)!.Text);
        Assert.Equal(DutyKind.Advance, Assert.IsType<StartDuty>(Assert.Single(Attack(0)!.Orders)).Kind);
        Assert.Equal("order.no-friend", Attack(me.Id)!.Text);
        var child = _arena.Person(72_000, 60_000, _arena.Them, age: 8);
        Assert.Equal("order.no-child", Attack(child.Id)!.Text);
        Assert.Null(click.Attack([], stranger.Id, new(80_000, 60_000)));
        Assert.Equal(Answer.No, click.Attack([_arena.Person(60_000, 62_000, age: 8).Id], 0, new(80_000, 60_000))!.Answer);
    }

    [Fact]
    public void Hold_makes_soldiers_and_release_sends_them_home()
    {
        var me = _arena.Person(60_000, 60_000);
        Assert.Contains(Command.Hold, Commands.Shared(World, [me.Id]));
        Assert.DoesNotContain(Command.Fix, Commands.Shared(World, [me.Id]));
        Give(CommandOrders.Of(World, Command.Hold, [me.Id]));
        Assert.Equal(DutyKind.Defend, World.Get<Duty>(me).Kind);
        Assert.Contains(Command.Fix, Commands.Shared(World, [me.Id]));
        Assert.True(Holds.IsOn(World, [], [me.Id]));
        Give(Holds.Turn(World, [], [me.Id]));
        Assert.False(World.Has<Duty>(me));
    }

    [Fact]
    public void The_words_say_who_fights_whom_and_why_somebody_runs()
    {
        var (me, foe) = (_arena.Person(60_000, 60_000, 0, Good.Sword, Good.Shield), _arena.Person(70_000, 60_000, _arena.Them));
        string Says() => PersonWords.Doing(World, _texts, me.Id);
        World.Set(me, new Duty(DutyKind.Defend, 0, Arena.Point(30, 30), 0, 0, 0));
        Assert.Equal("Holds this place", Says());
        World.Set(me, new Fighter(900, 0, 0));
        Assert.Equal("Is in a fight", Says());
        World.Set(me, new Duty(DutyKind.Attack, foe.Id, new([]), 0, 0, 0));
        Assert.Equal($"Fights against {PersonWords.Name(World, _texts, foe.Id)}", Says());
        World.Set(me, new Flight(0));
        Assert.Contains("danger", Says());
        World.Set(me, World.Get<Sim.Living.Needs>(me) with { Health = 300 });
        World.Set(me, new Wound(0));
        Assert.Contains("badly hurt", Says());
        Assert.StartsWith("Badly hurt: 30%", FightWords.Wound(World, _texts, me.Id));
        Assert.Null(FightWords.Wound(World, _texts, foe.Id));
        World.Remove<Flight>(me);
        World.Remove<Fighter>(me);
        World.Set(me, new Doing(Act.Take(_arena.Ground((Good.Spear, 1)), Good.Spear, 1), 0, 0));
        Assert.Equal("Fetches weapons", Says());
    }

    [Theory]
    [InlineData(Good.Sword, 1_500)]
    [InlineData(Good.Spear, 1_900)]
    [InlineData(Good.None, 900)]
    public void A_blow_of_the_player_steps_to_the_distance_where_the_weapon_meets_the_enemy(Good weapon, int apart)
    {
        var (me, foe) = (_arena.Puppet(60_000, 60_000, 0, weapon), _arena.Puppet(60_000 + apart, 60_000, _arena.Them));
        var hand = new FightHand(World, me.Id);
        Assert.True(hand.IsReady(new(60, 60)));
        var blow = hand.Strike(new(60, 60), new(1, 0)).Blow!;
        Assert.Equal(foe.Id, blow.Act.Target);
        var stand = blow.From ?? new(60, 60);
        var mine = Weapons.Of(World.Get<Hands>(me));
        Assert.InRange(AttackTimes.Miss(mine, (Attack)blow.Act.Amount, (int)(((60 + (apart / 1000f)) - stand.X) * 1000)), 0, 110);
        Assert.Equal(0, hand.Strike(new(60, 60), new(-1, 0)).Blow!.Act.Target);
    }

    [Fact]
    public void The_shield_turns_with_the_eyes_and_a_dodge_goes_where_the_feet_go()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword, Good.Shield);
        var hand = new FightHand(World, me.Id);
        var at = new Vector2(60, 60);
        Assert.Equal(Refusal.None, _arena.Start(me, hand.Guard(at, new(1, 0))!));
        World.Tick();
        Assert.True(hand.IsGuarding && hand.IsFighting);
        Assert.Null(hand.Guard(at, new(1, 0)));
        Assert.NotNull(hand.Guard(at, new(0, 1)));
        Assert.Equal(new(60_000, 55_000), hand.Dodge(at, new(0, -1), new(1, 0)).Act!.Place);
        var back = hand.Dodge(at, Vector2.Zero, new(1, 0)).Act!;
        Assert.Equal(new(55_000, 60_000), back.Place);
        _arena.Start(me, back);
        World.Tick();
        Assert.True(hand.IsBusy);
        Assert.Null(hand.Guard(at, new(1, 0)));
        Assert.Null(hand.Dodge(at, Vector2.Zero, new(1, 0)).Act);
        Assert.InRange(hand.Breath, 0.7f, 0.95f);
    }

    [Fact]
    public void A_worker_in_peace_works_with_the_left_button()
    {
        Wars.End(World, 0, _arena.Them);
        _arena.Person(61_000, 60_000, _arena.Them);
        var hand = new FightHand(World, _arena.Puppet(60_000, 60_000).Id);
        Assert.False(hand.IsReady(new(60, 60)));
        Assert.False(hand.HasShield);
        Assert.False(hand.HasSling);
        Assert.True(World.IsForeign(World.All<Sim.Cities.Owner>()[0].Entity.Id));
    }

    // The sword is still in the hand after a raid. The same click must not begin a new quarrel.
    [Theory]
    [InlineData(Good.Sword, 1_200)]
    [InlineData(Good.Sling, 12_000)]
    public void A_body_cannot_strike_a_stranger_in_peace(Good weapon, int apart)
    {
        Wars.End(World, 0, _arena.Them);
        var stranger = _arena.Puppet(60_000 + apart, 60_000, _arena.Them);
        var hand = new FightHand(World, _arena.Puppet(60_000, 60_000, 0, weapon).Id);
        var (blow, reason) = hand.Strike(new(60, 60), new(1, 0));
        Assert.Null(blow);
        Assert.Equal("order.no-enemy", reason);
        Assert.NotNull(hand.Strike(new(60, 60), new(-1, 0)).Blow);

        // A messenger is no enemy in a war. An enemy beside a stranger is a good target.
        Wars.Begin(World, 0, _arena.Them);
        World.Set(stranger, new Journey(0, Purpose.Visit, 0, Stage.Go, 0, Load.None, Load.None));
        Assert.Null(hand.Strike(new(60, 60), new(1, 0)).Blow);
        var foe = _arena.Puppet(60_000 + apart, 60_300, _arena.Them);
        Assert.Equal(foe.Id, hand.Strike(new(60, 60), new(1, 0)).Blow!.Act.Target);
    }

    // A shield pulls the body down, so nobody comes near. With free hands a person could swim, but not live there as a soldier.
    [Theory]
    [InlineData(Good.None, "refusal.NoWay")]
    [InlineData(Good.Shield, "order.no-way")]
    public void An_attack_on_a_place_over_a_river_says_no(Good shield, string text)
    {
        var arena = new Arena(ground: (c, _) => c is 34 or 35 ? Ground.River : Ground.Grass);
        var me = arena.Person(60_000, 60_000, 0, Good.Spear, shield);
        Assert.Equal(text, new SmartClick(arena.World).Attack([me.Id], 0, new(73_000, 61_000))!.Text);
    }

    // The guard needs a moment in the rules, so a short tap ends before it begins.
    [Fact]
    public void A_shield_that_nobody_holds_up_goes_down_one_time()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword, Good.Shield);
        var hand = new FightHand(World, me.Id);
        Assert.Null(hand.Lower());
        _arena.Start(me, hand.Guard(new(60, 60), new(1, 0))!);
        Assert.Equal(Deed.Wait, hand.Lower()!.Deed);
        Assert.Null(hand.Lower());
        _arena.Town.Run(4);
        Assert.NotNull(hand.Lower());
    }

    [Fact]
    public void A_stranger_behind_a_house_does_not_stop_a_throw()
    {
        Wars.End(World, 0, _arena.Them);
        _arena.Town.Building(BuildingType.Hut, 30, 28);
        _arena.Puppet(75_000, 60_000, _arena.Them);
        Assert.NotNull(new FightHand(World, _arena.Puppet(50_000, 60_000, 0, Good.Sling).Id).Strike(new(50, 60), new(1, 0)).Blow);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_order_of_a_button_has_an_answer(string language)
    {
        var texts = Texts.Load(language);
        Assert.All(
            (Command[])[Command.Fix, Command.PutDown, Command.Demolish, Command.KeepBuilding, Command.CancelSite, Command.Hold],
            command => Assert.NotEqual($"done.{command}", texts[$"done.{command}"]));
        Assert.NotEqual(texts["work.help"], texts["attack.help"]);
    }

    // A traveller has no city that could answer, and only passes by.
    [Fact]
    public void Nobody_attacks_a_traveller()
    {
        var (me, traveller) = (_arena.Person(60_000, 60_000, weapon: Good.Sword), _arena.Person(61_200, 60_000, _arena.Them));
        World.Set(traveller, new Traveller(GrowthPart.Beds, new(0, 0), 0));
        var answer = new SmartClick(World).Attack([me.Id], traveller.Id, new(61_200, 60_000))!;
        Assert.Equal((Answer.No, "order.no-traveller"), (answer.Answer, answer.Text));
        Assert.Equal(0, new FightHand(World, me.Id).Strike(new(60, 60), new(1, 0)).Blow!.Act.Target);
    }
}
