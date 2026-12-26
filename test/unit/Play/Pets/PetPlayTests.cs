using Terra.Play.Direct;
using Terra.Play.Orders;
using Terra.Play.Pets;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using Act = Terra.Play.Life.Act;
using Choice = Terra.Play.Direct.Choice;
using Order = Terra.Sim.Actions.Act;

namespace Terra.Play.Tests.Pets;

/// <summary>What the player does with a pet and reads about it.</summary>
public sealed class PetPlayTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly World _world = NewGame.Create(GameChoices.Land(12), GameRules.Systems());
    private readonly Pet _pet;
    private readonly int _owner;

    public PetPlayTests()
    {
        for (var i = 0; i < 200; i++)
        {
            _world.Tick();
        }
        _pet = PetList.Of(_world)[0];
        _owner = _pet.Owners[0].Id;
    }

    private string Doing(Act act, int friend = 0, bool isHigh = false, bool isAtHand = false) => PetWords.Doing(_world, English, act, friend, isHigh, isAtHand);

    [Fact]
    public void The_panel_says_whose_pet_it_is_and_what_it_does()
    {
        var name = PersonWords.Name(_world, English, _owner);
        Assert.Equal($"{_pet.Name} · Watch dog", PetWords.Title(English, _pet));
        Assert.Equal($"Lives with the family of {name}", PetWords.Family(_world, English, _pet));
        Assert.Equal($"Lives with {name}", PetWords.Family(_world, English, _pet with { Owners = [_pet.Owners[0]] }));
        Assert.Equal("", PetWords.Family(_world, English, _pet with { Owners = [new(999_999)] }));

        Assert.Equal($"Goes with {name}", Doing(Act.Trot, _owner));
        Assert.Equal($"Waits for {name}", Doing(Act.Sit, _owner));
        Assert.Equal("Walks around", Doing(Act.Walk));
        Assert.Equal("Walks around", Doing(Act.Walk, 999_999));
        Assert.Equal("Lies high up, in the open air", Doing(Act.Rest, isHigh: true));
        Assert.Equal("Rests", Doing(Act.Rest));
        Assert.Equal("Sits and looks around", Doing(Act.Sit));
        Assert.Equal("Looks for mice", Doing(Act.Creep));
        Assert.Equal("Washes itself", Doing(Act.Wash));
        Assert.Equal("Barks at a stranger", Doing(Act.Bark));
    }

    [Fact]
    public void Only_a_pet_under_the_hand_is_happy_to_see_the_player()
    {
        Assert.Equal("Is happy to see you", Doing(Act.Greet, isAtHand: true));
        Assert.Equal("Greets its family", Doing(Act.Greet));
    }

    [Fact]
    public void Real_work_comes_before_a_pet_and_a_pet_before_a_tool_on_the_ground()
    {
        Choice work = new(new Order(Deed.Chop), "Chop"), lay = new(Order.Drop(Good.StoneAxe, 1), "Lay down"), pet = new(new Order(Deed.Wait), "Stroke", _pet.Id);
        Assert.Equal([work, pet], new Hand([work], "", true).With(pet).Choices);
        var free = new Hand([lay], "Too far", false, "A tip").With(pet);
        Assert.Equal([pet, lay], free.Choices);
        Assert.Equal((true, "", "A tip"), (free.IsSure, free.Why, free.Tip));
    }

    [Fact]
    public void A_pet_is_selected_alone_and_the_camera_follows_it()
    {
        var selection = new Selection();
        selection.Click(_pet.Id, false);
        Assert.Equal([_pet.Id], selection.Active(_world));
        Assert.Equal(Thing.Pet, Kind.Of(_world, _pet.Id).Thing);
        Assert.False(Kind.Of(_world, _pet.Id).IsPerson);
        Assert.Contains(Command.Center, Commands.Shared(_world, [_pet.Id]));

        var following = new Following();
        Assert.True(following.Begin(_world, [_pet.Id]));
        Assert.Equal(_pet.Name, following.Name(_world, English));
        Assert.False(following.DropGone(_world));

        foreach (var owner in _pet.Owners)
        {
            _world.Destroy(owner);
        }
        Assert.True(following.DropGone(_world));
        Assert.False(following.IsOn);
        selection.DropGone(_world);
        Assert.Empty(selection.Items);
    }

    // The rules do not know a pet, so the order goes to the ground below it.
    [Fact]
    public void A_right_click_on_a_pet_sends_the_people_there()
    {
        // The owner can stand at a door now, where nobody can be sent.
        var owner = _world.Get<Position>(new(_owner));
        var click = new SmartClick(_world);
        var ground = new[] { 0, 6_000, -6_000, 12_000 }.Select(far => owner with { Z = owner.Z + far }).First(at => click.At([_owner], 0, at)!.Orders.Count > 0);
        var response = click.At([_owner], _pet.Id, ground);
        Assert.Equal(click.At([_owner], 0, ground)!.Orders, response!.Orders);
        Assert.NotEmpty(response.Orders);
        Assert.Null(click.At([_pet.Id], 0, ground));
    }

    [Fact]
    public void The_words_over_a_pet_are_the_words_over_the_ground_below_it()
    {
        var ground = _world.Get<Position>(new(_owner));
        var click = new SmartClick(_world);
        var words = click.Words(English);
        var response = click.At([_owner], _pet.Id, ground)!;
        Assert.True(words.Of(response, _pet.Id).Says(words.Of(response, 0)));
        Assert.Equal(words.Of(response, 0).IsQuiet, words.Of(response, _pet.Id).IsQuiet);
        Assert.Equal(click.All([_owner], 0, ground).Select(choice => choice.Key), click.All([_owner], _pet.Id, ground).Select(choice => choice.Key));
        Assert.Equal(click.Attack([_owner], 0, ground)!.Text, click.Attack([_owner], _pet.Id, ground)!.Text);

        var portion = new Portion(0, Good.Wood, 1);
        Assert.Equal(words.Of(portion, null, 0).Result, words.Of(portion, Response.No("order.bring-where"), _pet.Id).Result);
    }
}
