using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class FollowingTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();
    private readonly Following _following = new();

    [Fact]
    public void The_camera_follows_what_can_walk()
    {
        var (person, child, hut) = (_town.Person(5, 5).Id, _town.Person(6, 5, 7).Id, _town.Building(BuildingType.Hut, 20, 20).Id);
        Assert.False(_following.Begin(_town.World, []));
        Assert.False(_following.Begin(_town.World, [hut]));
        Assert.False(_following.IsOn);
        Assert.True(_following.Begin(_town.World, [child]));
        Assert.True(_following.Begin(_town.World, [person, hut]));
        Assert.True(_following.Is([hut, person]));
        Assert.False(_following.Is([person]));
        _following.Stop();
        Assert.False(_following.Is([]));
    }

    [Fact]
    public void Who_dies_leaves_the_group_and_the_last_one_ends_it()
    {
        var (first, second) = (_town.Person(5, 5), _town.Person(6, 5));
        _following.Begin(_town.World, [first.Id, second.Id]);
        Assert.False(_following.DropGone(_town.World));
        _town.World.Destroy(first);
        Assert.True(_following.DropGone(_town.World));
        Assert.True(_following.Is([second.Id]));
        _town.World.Destroy(second);
        Assert.True(_following.DropGone(_town.World));
        Assert.False(_following.IsOn);
    }

    [Fact]
    public void A_house_beside_the_last_person_does_not_keep_it_on()
    {
        var (person, hut) = (_town.Person(5, 5), _town.Building(BuildingType.Hut, 20, 20).Id);
        _following.Begin(_town.World, [person.Id, hut]);
        Assert.Equal(PersonWords.Name(_town.World, English, person.Id), _following.Name(_town.World, English));
        _town.World.Destroy(person);
        Assert.True(_following.DropGone(_town.World));
        Assert.False(_following.IsOn);
    }

    [Fact]
    public void The_buttons_offer_the_way_out_also_with_nothing_selected()
    {
        var (person, hut) = (_town.Person(5, 5).Id, _town.Building(BuildingType.Hut, 20, 20).Id);
        Assert.Empty(_following.Commands(_town.World, []));
        _following.Begin(_town.World, [person]);
        Assert.Equal([Command.Center], _following.Commands(_town.World, []));
        Assert.Equal(Commands.Shared(_town.World, [hut]), _following.Commands(_town.World, [hut]));
    }

    [Fact]
    public void The_words_name_who_is_followed()
    {
        var (person, other, hut) = (_town.Person(5, 5).Id, _town.Person(6, 5).Id, _town.Building(BuildingType.Hut, 20, 20).Id);
        var name = PersonWords.Name(_town.World, English, person);
        Assert.Equal(("Follow", English["command.Follow.help"]), _following.Words(_town.World, English, [person]));
        Assert.Equal("Go there", _following.Words(_town.World, English, [hut]).Title);
        _following.Begin(_town.World, [person]);
        Assert.Equal(("Follow", English["command.Follow.on", name]), _following.Words(_town.World, English, [person]));
        Assert.Equal(_following.Words(_town.World, English, [person]), _following.Words(_town.World, English, []));
        Assert.EndsWith(English["command.Follow.now", name], _following.Words(_town.World, English, [hut]).Body, StringComparison.Ordinal);
        _following.Begin(_town.World, [person, other]);
        Assert.Contains("2 people", _following.Words(_town.World, English, []).Body, StringComparison.Ordinal);
    }
}
