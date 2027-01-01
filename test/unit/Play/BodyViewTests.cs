using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// What the player who leads a person sees: the body, and the one thing in front with its deeds.
public sealed class BodyViewTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();

    private Handwork Work(Entity me) => new(_town.World, English, me.Id);

    private Hand Look(Handwork work, Entity me, float degrees) => work.Look(
        _town.World.Get<Position>(me), Vector2.Transform(new(0, 1), Matrix3x2.CreateRotation(degrees * MathF.PI / 180)));

    // A tree and a log, both one metre away, 20 degrees to each side of the south.
    private (Entity Me, Entity Tree, Entity Log) TreeAndLog()
    {
        var me = _town.Puppet(22, 22);
        var at = _town.World.Get<Position>(me);
        var tree = _town.Tree(22, 22);
        var log = Piles.Drop(_town.World, new(at.X, at.Z), Good.Wood, 2);
        _town.World.Set(tree, new Position(at.X + 342, at.Z + 940));
        _town.World.Set(log, new Position(at.X - 342, at.Z + 940));
        return (me, tree, log);
    }

    [Fact]
    public void Only_the_deeds_of_the_thing_in_the_middle_are_offered()
    {
        var (me, tree, log) = TreeAndLog();
        var toTree = Look(Work(me), me, -20);
        Assert.Equal(("Tree", tree.Id), (toTree.Thing, toTree.Target));
        Assert.All(toTree.Choices.Where(choice => !choice.IsOwn), choice => Assert.Equal(Deed.Chop, choice.Act.Deed));
        var toLog = Look(Work(me), me, 20);
        Assert.Equal(log.Id, toLog.Target);
        Assert.DoesNotContain(toLog.Choices, choice => choice.Act.Deed == Deed.Chop);
    }

    [Fact]
    public void A_small_turn_keeps_the_thing_and_a_clear_turn_changes_it()
    {
        var (me, tree, log) = TreeAndLog();
        var work = Work(me);
        Assert.Equal(tree.Id, Look(work, me, -3).Target);
        foreach (var degrees in (float[])[2, -2, 3, 0])
        {
            Assert.Equal(tree.Id, Look(work, me, degrees).Target);
        }
        Assert.Equal(log.Id, Look(work, me, 15).Target);
        Assert.Equal(log.Id, Look(work, me, -2).Target);
    }

    // A tool comes after a load, but who looks straight at the axe means the axe.
    [Fact]
    public void An_axe_in_the_middle_can_be_taken_beside_a_log()
    {
        var me = _town.Puppet(22, 22);
        var at = _town.World.Get<Position>(me);
        var axe = Piles.Drop(_town.World, new(at.X, at.Z + 1_000), Good.StoneAxe, 1);
        var log = Piles.Drop(_town.World, new(at.X - 700, at.Z + 700), Good.Wood, 2);
        var work = Work(me);
        Assert.Equal(axe.Id, Look(work, me, 0).Target);
        Assert.Equal(axe.Id, Look(work, me, 20).Target);
        Assert.Equal(log.Id, Look(work, me, 45).Target);
    }

    [Fact]
    public void In_another_home_the_player_reads_whose_it_is_and_where_the_own_bed_is()
    {
        var mine = _town.Building(BuildingType.Hut, 30, 20);
        var theirs = _town.Building(BuildingType.Hut, 20, 20);
        var owner = _town.Puppet(40, 40);
        _town.World.Set(owner, new Resident(theirs.Id));
        var me = _town.Puppet(22, 22);
        _town.World.Set(me, new Resident(mine.Id));
        _town.World.Set(me, _town.World.Get<Building>(theirs).Entrance.Center);
        var hand = Look(Work(me), me, 0);
        var name = PersonWords.Name(_town.World, English, owner.Id);
        Assert.Equal(theirs.Id, hand.Target);
        Assert.StartsWith($"The family of {name} lives here. Your bed is at the hut, ", hand.Why);
        Assert.DoesNotContain(hand.Choices, choice => choice.Act.Deed == Deed.Sleep && !choice.IsOwn);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_home_has_words_for_the_way_to_its_bed(string language)
    {
        var texts = Texts.Load(language);
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => BuildingKinds.Of(type, Civilization.Rome).Home != null))
        {
            Assert.True(texts.Has($"at.{type}"), $"at.{type}");
        }
    }

    [Fact]
    public void The_body_shows_name_needs_and_the_weight_in_the_hands()
    {
        var me = _town.Puppet(22, 22);
        Assert.Equal("Empty hands", BodySheet.Of(_town.World, English, me.Id).Hands);
        _town.World.Set(me, new Hands(Good.Wood, 2, Good.None));
        var sheet = BodySheet.Of(_town.World, English, me.Id);
        Assert.Equal(PersonWords.Name(_town.World, English, me.Id), sheet.Name);
        Assert.Equal(NeedWords.Bars(_town.World, me.Id), sheet.Needs);
        Assert.Matches(@"^.*2 logs.*, \d+ of \d+ kg$", sheet.Hands);
    }
}
