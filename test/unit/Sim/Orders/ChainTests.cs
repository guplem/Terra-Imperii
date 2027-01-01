using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Orders;

// The player holds Shift, and one person does several orders one after another.
public sealed class ChainTests
{
    private SmallTown _town = new();

    private World World => _town.World;

    private void Then(params Order[] orders)
    {
        foreach (var order in orders)
        {
            _town.Order(new AddStep(order));
        }
    }

    private static Perform Go(Entity person, int c, int r) => new(person.Id, Act.WalkTo(SmallTown.At(c, r)));

    private static Send Cut(Entity person, Entity tree) => new(person.Id, FirstLoad.Cut(tree.Id));

    private void Until(Func<bool> isSo, int most = 12_000)
    {
        for (var i = 0; i < most && !isSo(); i++)
        {
            World.Tick();
        }
        Assert.True(isSo());
    }

    private int Steps(Entity person) => World.TryGet<Chain>(person, out var chain) ? chain.Steps.Count : 0;

    private bool IsNear(Entity person, int c, int r) => Reach.Near(World.Get<Position>(person), SmallTown.At(c, r), 1_500);

    private RefusedOrder? Told() => World.All<RefusedOrder>().Select(item => item.Component).LastOrDefault();

    [Fact]
    public void A_person_goes_to_each_place_in_order_and_then_works()
    {
        var (person, store) = (_town.Person(20, 20), _town.Building(BuildingType.Store, 40, 40));
        _town.Order(Go(person, 26, 20));
        Then(Go(person, 26, 28), new AssignJob(person.Id, store.Id));
        _town.Run(1);
        Assert.Equal(3, Steps(person));
        Until(() => Steps(person) == 2);
        Assert.True(IsNear(person, 26, 20));
        Until(() => Steps(person) == 1 || !World.Has<Chain>(person));
        Assert.True(IsNear(person, 26, 28));
        _town.Run(5);
        Assert.Equal(new Job(store.Id, true), World.Get<Job>(person));
        Assert.False(World.Has<Chain>(person));
    }

    // The example of the player: an axe from the store, a tree, and its logs home.
    [Fact]
    public void A_person_takes_an_axe_cuts_a_tree_and_brings_its_logs_to_the_named_place()
    {
        var (person, tree) = (_town.Person(20, 20), _town.Tree(30, 30));
        var store = _town.Building(BuildingType.Store, 24, 24, 0, (Good.StoneAxe, 1));
        var far = _town.Building(BuildingType.Store, 44, 24);
        Then(
            new Perform(person.Id, Act.Take(store, Good.StoneAxe, 1)), Cut(person, tree),
            new Send(person.Id, new(ErrandKind.Haul, far.Id, tree.Id, Good.Wood, 2)));
        Until(() => World.Get<Hands>(person).Tool == Good.StoneAxe);
        Until(() => World.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Chop);
        Assert.Equal(Good.StoneAxe, World.Get<Hands>(person).Tool);
        Until(() => !World.Has<Chain>(person));
        Assert.Equal(2, World.Get<Stock>(far).Held[Good.Wood]);
        Assert.Null(Told());

        // The axe was in the belt all the time, and it goes back to its store.
        Until(() => World.Get<Stock>(store).Held[Good.StoneAxe] == 1);
        Assert.Equal(Good.None, World.Get<Hands>(person).Tool);
    }

    [Fact]
    public void The_axe_of_the_chain_cuts_each_tree_also_after_a_night()
    {
        var (person, first, second) = (_town.Person(20, 20), _town.Tree(30, 30), _town.Tree(34, 30));
        var store = _town.Building(BuildingType.Store, 24, 24, 0, (Good.StoneAxe, 1));
        var far = _town.Building(BuildingType.Store, 44, 24);
        Send Bring(Entity tree) => new(person.Id, new(ErrandKind.Haul, far.Id, tree.Id, Good.Wood, 2));
        bool Cuts() => World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Chop;
        Then(new Perform(person.Id, Act.Take(store, Good.StoneAxe, 1)), Cut(person, first), Bring(first), Cut(person, second), Bring(second));
        Until(() => World.Get<Hands>(person).Load == Good.Wood);
        Assert.Equal(new Hands(Good.Wood, 2, Good.StoneAxe, store.Id), World.Get<Hands>(person));
        Until(() => Steps(person) == 2 && Cuts());
        Assert.Equal(Good.StoneAxe, World.Get<Hands>(person).Tool);

        // A need can bring the axe home. Then the person takes it again.
        OrderSystem.Stop(World, person);
        World.Set(person, Hands.Empty);
        Storage.Change(World, store, Good.StoneAxe, 1);
        Until(() => Steps(person) == 3);
        Until(() => Steps(person) == 2 && Cuts());
        Assert.Equal(Good.StoneAxe, World.Get<Hands>(person).Tool);
        Until(() => !World.Has<Chain>(person) && World.Get<Stock>(store).Held[Good.StoneAxe] == 1);
        Assert.Equal(4, World.Get<Stock>(far).Held[Good.Wood]);
        Assert.Null(Told());
    }

    [Fact]
    public void The_second_of_two_people_hears_that_the_last_axe_is_gone()
    {
        var people = new[] { _town.Person(20, 20), _town.Person(20, 20) };
        var store = _town.Building(BuildingType.Store, 24, 24, 0, (Good.StoneAxe, 1));
        Then([.. people.SelectMany(person => new Order[] { new Perform(person.Id, Act.Take(store, Good.StoneAxe, 1)), Go(person, 40, 40) })]);
        Until(() => people.All(person => Steps(person) == 1));
        Assert.Equal(1, people.Count(person => World.Get<Hands>(person).Tool == Good.StoneAxe));
        var told = Assert.Single(World.All<RefusedOrder>().ToArray()).Component;
        Assert.Equal(Refusal.NothingThere, told.Reason);
        Assert.True(Chains.IsTaking(((AddStep)told.Order).Order));
    }

    [Fact]
    public void A_way_that_closes_during_the_walk_gives_its_reason()
    {
        // A cliff with one gap, and then a store stands in the gap.
        _town = new(height: (c, r) => c is 30 or 31 && r is < 20 or > 21 ? 20_000 : 5_000);
        var person = _town.Person(20, 20);
        Then(Go(person, 40, 20), Go(person, 20, 30));
        _town.Run(20);
        Assert.Equal(2, Steps(person));
        _town.Building(BuildingType.Store, 30, 20);
        Assert.False(IsNear(person, 30, 20));
        Until(() => Steps(person) == 1);
        Assert.False(IsNear(person, 40, 20));
        Assert.Equal(Refusal.NoWayThere, Told()!.Reason);
        Until(() => !World.Has<Chain>(person));
        Assert.True(IsNear(person, 20, 30));
    }

    [Fact]
    public void A_visit_that_is_too_late_gives_its_reason()
    {
        var (person, market) = (_town.Person(20, 20), _town.Building(BuildingType.Market, 40, 40));
        _town.Until(() => Clock.TimeOfDay(World.Now) == Clock.NightStart + (Calendar.TicksPerDay / 4), Calendar.TicksPerDay);
        _town.Order(new GoOut(person.Id, market.Id));
        Then(Go(person, 24, 20));
        Until(() => Told() != null);
        Assert.Equal(Refusal.TooLate, Told()!.Reason);
    }

    [Fact]
    public void Who_takes_a_tool_as_the_last_step_waits_with_it_for_the_next_order()
    {
        var person = _town.Person(20, 20);
        var store = _town.Building(BuildingType.Store, 24, 24, 0, (Good.StoneAxe, 1));
        Then(new Perform(person.Id, Act.Take(store, Good.StoneAxe, 1)));
        Until(() => World.Get<Hands>(person).Tool == Good.StoneAxe);
        _town.Run(50);
        Assert.Equal(Good.StoneAxe, World.Get<Hands>(person).Tool);
        Assert.True(World.Has<Stay>(person));
    }

    [Fact]
    public void A_meal_comes_first_and_the_same_step_goes_on_after_it()
    {
        var (person, tree) = (_town.Person(20, 20), _town.Tree(30, 20));
        _town.Building(BuildingType.Well, 14, 14);
        World.Set(person, new Needs(1000, Needs.Urgent + 5, 1000, 1000, 1000, Good.None));
        Then(Cut(person, tree), Go(person, 40, 40));
        Until(() => World.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Drink);
        Assert.Equal(2, Steps(person));
        Assert.False(Chains.IsOnStep(World, person));
        Until(() => !World.Has<Tree>(tree));
        Until(() => !World.Has<Chain>(person));
        Assert.True(IsNear(person, 40, 40));
        Assert.Null(Told());
    }

    [Fact]
    public void A_step_that_is_not_possible_any_more_is_left_out_with_its_reason()
    {
        var (person, tree) = (_town.Person(20, 20), _town.Tree(40, 20));
        Then(Go(person, 24, 20), Cut(person, tree), Go(person, 24, 30));
        _town.Run(3);
        World.Destroy(tree);
        Until(() => Steps(person) == 1);
        Assert.Equal(Refusal.Gone, Told()!.Reason);
        Assert.Equal(new AddStep(Cut(person, tree)), Told()!.Order);
        Until(() => !World.Has<Chain>(person));
        Assert.True(IsNear(person, 24, 30));
    }

    [Fact]
    public void A_tree_that_somebody_else_cut_during_the_walk_is_left_out_too()
    {
        var (person, tree) = (_town.Person(20, 20), _town.Tree(40, 20));
        Then(Cut(person, tree), Go(person, 24, 30));
        _town.Run(20);
        World.Destroy(tree);
        Until(() => Steps(person) == 1);
        Assert.Equal(Refusal.Gone, Told()!.Reason);
    }

    [Fact]
    public void An_order_with_no_Shift_and_direct_control_end_the_chain()
    {
        var people = new[] { _town.Person(20, 20), _town.Person(22, 20), _town.Person(24, 20) };
        foreach (var person in people)
        {
            Then(Go(person, 40, 20), Go(person, 40, 30));
        }
        _town.Run(3);
        _town.Order(Go(people[0], 10, 10));
        _town.Order(new TakeControl(people[1].Id));
        _town.Run(1);
        Assert.Equal([0, 0, 2], people.Select(Steps));
        Then(Go(people[1], 10, 10));
        _town.Run(1);
        Assert.Equal(Refusal.UnderControl, Told()!.Reason);
    }

    [Fact]
    public void A_dead_person_leaves_no_chain()
    {
        var person = _town.Person(20, 20);
        Then(Go(person, 40, 20), Go(person, 40, 30));
        _town.Run(3);
        Deaths.Die(World, person, DeathCause.OldAge);
        _town.Run(3);
        Assert.Empty(World.All<Chain>());
    }

    [Fact]
    public void A_job_is_always_the_last_step_and_a_second_job_takes_its_place()
    {
        var (person, store, other) = (_town.Person(20, 20), _town.Building(BuildingType.Store, 30, 30), _town.Building(BuildingType.Store, 40, 30));
        Then(Go(person, 24, 20), new AssignJob(person.Id, store.Id), Go(person, 28, 20), new AssignJob(person.Id, other.Id));
        _town.Run(1);
        var chain = World.Get<Chain>(person);
        Assert.Equal([Go(person, 24, 20), Go(person, 28, 20), new AssignJob(person.Id, other.Id)], chain.Steps.Select(step => step.Order));
    }

    [Fact]
    public void Only_the_step_of_now_keeps_goods()
    {
        var person = _town.Person(20, 20);
        var store = _town.Building(BuildingType.Store, 24, 24, 0, (Good.Wood, 2));
        var other = _town.Building(BuildingType.Store, 40, 24);
        var haul = new Send(person.Id, new(ErrandKind.Haul, other.Id, store.Id, Good.Wood, 2));
        Then(Go(person, 20, 40), haul);
        _town.Run(2);
        Assert.Equal(2, new Ledger(World).Available(store, Good.Wood));
        Until(() => Steps(person) == 1 && World.Has<Errand>(person));
        Assert.Equal(0, new Ledger(World).Available(store, Good.Wood));
    }

    [Fact]
    public void The_ninth_step_is_refused()
    {
        var person = _town.Person(20, 20);
        Then([.. Enumerable.Range(0, 9).Select(i => Go(person, 20 + i, 30))]);
        _town.Run(1);
        Assert.Equal(Chain.MostSteps, Steps(person));
        Assert.Equal(Refusal.ListFull, Told()!.Reason);
    }

    [Fact]
    public void One_step_goes_away_and_the_others_stay()
    {
        var person = _town.Person(20, 20);
        Then(Go(person, 40, 20), Go(person, 30, 30), Go(person, 20, 40));
        _town.Run(3);
        var chain = World.Get<Chain>(person);
        _town.Order(new DropStep(person.Id, chain.Steps[1].Number));
        _town.Order(new DropStep(person.Id, chain.Steps[0].Number));
        _town.Run(2);
        Assert.Equal(chain.Steps[2], Assert.Single(World.Get<Chain>(person).Steps));
        Until(() => !World.Has<Chain>(person));
        Assert.True(IsNear(person, 20, 40));
    }

    [Fact]
    public void An_order_alone_can_be_taken_back_too()
    {
        var (person, tree) = (_town.Person(20, 20), _town.Tree(40, 20));
        _town.Order(Cut(person, tree));
        _town.Run(3);
        Assert.Equal(Cut(person, tree), Chains.Now(World, person));
        _town.Order(new DropStep(person.Id, 0));
        _town.Run(1);
        Assert.Null(Chains.Now(World, person));
        Assert.False(World.Has<Sent>(person));
    }

    [Fact]
    public void Goods_in_the_hands_go_to_a_store_before_the_next_tree()
    {
        var (person, bush, tree) = (_town.Person(20, 20), _town.Wild(WildType.LooseStones, 24, 20), _town.Tree(30, 30));
        var store = _town.Building(BuildingType.Store, 36, 20);
        Then(new Send(person.Id, new(ErrandKind.Gather, bush.Id)), Cut(person, tree));
        Until(() => !World.Has<Tree>(tree));
        Assert.True(World.Get<Stock>(store).Held[Good.Stone] > 0);
        Assert.DoesNotContain(World.All<Pile>(), item => item.Component.Good == Good.Stone);
    }

    [Fact]
    public void A_saved_chain_goes_on_as_in_the_first_game()
    {
        var (person, tree, store) = (_town.Person(20, 20), _town.Tree(30, 20), _town.Building(BuildingType.Store, 34, 34, 0, (Good.StoneAxe, 1)));
        Then(Go(person, 24, 20), new Perform(person.Id, Act.Take(store, Good.StoneAxe, 1)), Cut(person, tree), new Send(person.Id, new(ErrandKind.Haul, store.Id, tree.Id, Good.Wood, 2)), new AssignJob(person.Id, store.Id));
        _town.Run(60);
        var loaded = World.Copy(GameRules.Systems());
        Assert.Equal(World.Get<Chain>(person), loaded.Get<Chain>(person));
        for (var i = 0; i < 4_000; i++)
        {
            World.Tick();
            loaded.Tick();
        }
        Assert.Equal(World.StateHash(), loaded.StateHash());
        Assert.True(World.Get<Job>(person).IsFixed);
    }

    [Fact]
    public void Somebody_of_another_city_takes_no_step()
    {
        var (person, ours) = (_town.Person(20, 20), _town.Person(22, 20));
        World.Set(person, new Owner(1));
        Then(Go(person, 30, 30));
        _town.Run(1);
        Assert.Equal(Refusal.NotOurs, Told()!.Reason);
        Assert.False(World.Has<Chain>(person));

        // Who moves to another city forgets the orders of the first one.
        Then(Go(ours, 24, 20), Go(ours, 30, 30));
        _town.Run(2);
        World.Set(ours, new Owner(1));
        Until(() => !World.Has<Chain>(ours));
        Assert.True(IsNear(ours, 24, 20));
    }
}
