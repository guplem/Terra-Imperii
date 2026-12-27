using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Goods;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// What the player does with a cart and reads about it.
public sealed class CartPlayTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();
    private readonly Entity _store;
    private readonly Entity _cart;

    public CartPlayTests()
    {
        _store = _town.Building(BuildingType.Store, 6, 28);
        _town.Run(1);
        _cart = _town.World.All<Carrier>()[0].Entity;
    }

    private Carrier Cart => _town.World.Get<Carrier>(_cart);

    private void Leave(int c, int r, Good load = Good.None, int amount = 0)
    {
        var (wheels, poles) = (new Cell(c, r).Center, new Cell(c, r).Center with { X = new Cell(c, r).Center.X + 1_400 });
        _town.World.Set(_cart, wheels);
        _town.World.Set(_cart, Cart with { Load = load, Amount = amount, Poles = poles });
    }

    private Response Click(Entity target, params Entity[] people) =>
        new SmartClick(_town.World).At([.. people.Select(person => person.Id)], target.Id, _town.World.Get<Position>(target))!;

    private Hand Look(Entity me, Vector2 front) => new Handwork(_town.World, English, me.Id).Look(_town.World.Get<Position>(me), front);

    private void Press(Entity me, string text, Vector2 front)
    {
        var hand = Look(me, front);
        _town.Do(me, Assert.Single(hand.Choices, choice => choice.Text == text).Act);
    }

    [Fact]
    public void A_click_on_a_full_cart_brings_it_to_the_store()
    {
        Leave(30, 30, Good.Stone, 6);
        var me = _town.Person(34, 30);
        var response = Click(_cart, me, _town.Person(40, 30));
        Assert.Equal((Answer.Carry, "order.carry"), (response.Answer, response.Text));
        var order = Assert.IsType<Send>(Assert.Single(response.Orders));
        Assert.Equal((me.Id, new Errand(ErrandKind.Haul, _store.Id, 0, Good.Stone, 6, _cart.Id)), (order.Person, order.Errand));
        _town.Order(order);
        _town.Run(2);
        Assert.Equal("Goes to fetch stone with the cart", PersonWords.Doing(_town.World, English, me.Id));
        _town.Until(() => Cart.Leader == me.Id, 2_000);
        _town.Run(20);
        Assert.Equal("Brings 6 stones to the store with the cart", PersonWords.Doing(_town.World, English, me.Id));
        Assert.Equal("the poles of a cart", PersonWords.Hands(_town.World, English, me.Id));
        Assert.EndsWith("leads it. Brings 6 stones to the store with the cart", CartWords.Doing(_town.World, English, _cart.Id));
        Assert.Equal("order.cart-led", Click(_cart, _town.Person(20, 40)).Text);
        Assert.Equal(_cart.Id, Assert.IsType<Send>(Assert.Single(Click(_cart, me).Orders)).Errand.By);
        _town.Until(() => _town.Stored(_store, Good.Stone) == 6, 4_000);
    }

    [Fact]
    public void A_click_on_an_empty_cart_brings_it_home()
    {
        var me = _town.Person(34, 30);
        Assert.Equal(Answer.Go, Click(_cart, me).Answer);
        Leave(30, 30);
        var response = Click(_cart, me);
        Assert.Equal("order.cart-home", response.Text);
        _town.Order(response.Orders[0]);
        _town.Run(2);
        Assert.Equal("Brings the cart home", PersonWords.Doing(_town.World, English, me.Id));
        _town.Until(() => Rests.IsHome(_town.World, _cart, Cart) && Cart.Leader == 0, 4_000);
        Assert.Equal("refusal.TooYoung", Click(_cart, _town.Person(20, 40, 8)).Text);
    }

    [Fact]
    public void A_full_cart_with_no_store_stays_there()
    {
        Leave(30, 30, Good.Stone, 6);
        _town.World.Set(_store, _town.World.Get<Stock>(_store) with { Held = Amounts.Empty.With(Good.Stone, 100_000) });
        Assert.Equal("order.no-store", Click(_cart, _town.Person(34, 30)).Text);
    }

    [Fact]
    public void People_who_get_the_order_for_a_large_pile_share_one_cart()
    {
        var pile = Piles.Drop(_town.World, SmallTown.At(55, 32), Good.Stone, 9);
        var response = Click(pile, _town.Person(12, 36), _town.Person(13, 36), _town.Person(14, 36));
        var errands = response.Orders.Select(order => ((Send)order).Errand).ToArray();
        Assert.Equal([_cart.Id], errands.Select(errand => errand.By).Where(by => by != 0));
        Assert.Equal(9, errands.Sum(errand => errand.Amount));
    }

    [Fact]
    public void The_player_loads_a_cart_pulls_it_and_unloads_it_with_one_key()
    {
        var me = _town.Puppet(30, 30);
        var (east, west) = (new Vector2(1, 0), new Vector2(-1, 0));
        var pile = Piles.Drop(_town.World, new(SmallTown.At(30, 30).X + 1_500, SmallTown.At(30, 30).Z), Good.Stone, 6);
        Leave(29, 30);
        _town.World.Set(_cart, Cart with { Poles = SmallTown.At(30, 30) });
        Press(me, "Pull the cart", west);
        Assert.Equal(me.Id, Cart.Leader);
        Press(me, "Take 2 stones", east);
        Press(me, "Take 2 stones", east);
        Assert.Equal((Good.Stone, 4), (Cart.Load, Cart.Amount));
        Assert.Equal("Let the cart go", Look(me, west).Choices[^1].Text);

        var door = _town.World.Get<Building>(_store).Entrance.Center;
        _town.World.Set(me, door);
        _town.Run(1);
        Press(me, "Put 2 stones in the store", new(0, -1));
        Press(me, "Put 2 stones in the store", new(0, -1));
        Assert.Equal(4, _town.Stored(_store, Good.Stone));
        Press(me, "Let the cart go", new(0, -1));
        Assert.Equal(0, Cart.Leader);
        Assert.Equal(2, _town.World.Get<Pile>(pile).Amount);
    }

    [Fact]
    public void Goods_go_from_the_hands_to_a_cart_and_back()
    {
        var me = _town.Puppet(30, 30);
        _town.World.Set(me, new Hands(Good.Wood, 2, Good.None, 0));
        Leave(30, 30);
        Press(me, "Put 2 logs on the cart", new(1, 0));
        Assert.Equal(2, Cart.Amount);
        Press(me, "Take 2 logs", new(1, 0));
        Assert.Equal(2, _town.World.Get<Hands>(me).Amount);

        // Another good never fits, and the player reads why.
        Leave(30, 30, Good.Stone, 6);
        Assert.Equal("The cart has no room for it: 6 stones", Look(me, new(1, 0)).Why);
        _town.World.Set(me, Hands.Empty);
        _town.World.Set(me, new Position(SmallTown.At(30, 30).X - 1_000, SmallTown.At(30, 30).Z));
        Assert.Equal("Go to the poles to pull the cart", Look(me, new(1, 0)).Why);
    }

    [Fact]
    public void The_wheels_on_the_screen_follow_the_body_of_the_screen()
    {
        var me = _town.Puppet(30, 30);
        var puppet = new Puppet(_town.World, me.Id);
        puppet.Update(Vector2.Zero, 0.1f, puppet.Place);
        Assert.Null(puppet.Wheels);
        Leave(29, 30);
        _town.World.Set(_cart, Cart with { Leader = me.Id, Poles = SmallTown.At(30, 30) });
        var rules = puppet.Place;
        for (var i = 0; i < 30; i++)
        {
            puppet.Update(new(1, 0), 0.02f, rules);
        }
        Assert.True(puppet.Place.X > rules.X + 0.3f);
        Assert.InRange(puppet.Exact.X - puppet.Wheels!.X, 1_390, 1_410);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Who_turns_back_walks_around_the_cart_and_does_not_push_it(bool hasWall)
    {
        if (hasWall)
        {
            // It stands on the side that is a little shorter.
            _town.Building(BuildingType.Hut, 28, 26);
        }
        var me = _town.Puppet(30, 30);
        Leave(29, 30);
        var wheels = _town.World.Get<Position>(_cart);
        _town.World.Set(_cart, Cart with { Leader = me.Id, Poles = new(wheels.X + 1_400, wheels.Z) });
        _town.World.Set(me, Cart.Poles);
        var puppet = new Puppet(_town.World, me.Id);
        for (var i = 0; i < 400; i++)
        {
            var rules = _town.World.Get<Position>(me);
            foreach (var act in puppet.Update(new(-1, 0), 0.02f, new(rules.X / 1000f, rules.Z / 1000f)))
            {
                OrderSystem.Give(_town.World, new Perform(me.Id, act));
            }
            if (i % 5 == 0)
            {
                _town.Run(1);
            }
            Assert.True(puppet.Exact.X < puppet.Wheels!.X || Math.Abs(puppet.Wheels.X - wheels.X) < 100, "The cart goes backward.");
        }
        Assert.True(puppet.Exact.X < wheels.X - 3_000);
        Assert.InRange(puppet.Wheels!.X - puppet.Exact.X, 1_390, 1_410);
        Assert.True(_town.World.Get<Position>(_cart).X > _town.World.Get<Position>(me).X);
    }

    [Fact]
    public void The_player_reads_what_is_on_a_cart_and_the_city_counts_it()
    {
        string[] Read() => [CartWords.Name(_town.World, English, _cart.Id), CartWords.Load(_town.World, English, _cart.Id), CartWords.Doing(_town.World, English, _cart.Id)];
        Assert.Equal(["Hand cart", "Empty", "Waits beside its store"], Read());
        Leave(30, 30);
        Assert.Equal("Somebody will bring it home", Read()[2]);
        Leave(30, 30, Good.Wood, 5);
        Assert.Equal(["Hand cart", "On it: 5 logs", "Somebody will bring it to a store"], Read());
        Assert.Equal(5, CityGoods.Count(_town.World)[(int)Good.Wood].Total);
        Assert.Equal(5, CityGoods.Free(_town.World)[Good.Wood]);
        Assert.Equal(Thing.Cart, Kind.Of(_town.World, _cart.Id).Thing);
        Assert.Equal([Command.Center], Commands.Shared(_town.World, [_cart.Id]));
        _town.World.Set(_cart, Cart with { Leader = _town.Puppet(30, 30).Id });
        Assert.EndsWith("leads it", Read()[2]);
        Assert.Equal(0, CityGoods.Free(_town.World)[Good.Wood]);
    }
}
