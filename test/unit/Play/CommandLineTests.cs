using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The row of commands in the panel: the same verb in the same order, and what takes away at the end.</summary>
public sealed class CommandLineTests
{
    private const int MostLetters = 9;
    private readonly SmallTown _town = new();

    [Fact]
    public void What_takes_something_away_stands_alone_at_the_end()
    {
        var line = Of(_town.Building(BuildingType.Hut, 20, 20).Id);
        Assert.Equal([Command.BuildAnother, Command.Replace, Command.Center], line.Commands);
        Assert.Equal(Command.Demolish, line.Last);
        Assert.True(CommandLine.IsLoss(Command.Demolish));
        Assert.True(CommandLine.IsLoss(Command.CancelSite));
        Assert.False(CommandLine.IsLoss(Command.Fix));
        Assert.False(CommandLine.IsLoss(Command.KeepBuilding));
    }

    [Fact]
    public void A_job_and_a_load_never_move_another_command()
    {
        var person = _town.Person(25, 25);
        var before = Of(person.Id);
        Assert.Equal([Command.GiveWork, Command.TakeControl, Command.Attack, Command.Hold, Command.Remember, Command.Center], before.Commands);
        Assert.Null(before.Last);

        _town.World.Set(person, new Hands(Good.Wood, 1, Good.None));
        _town.World.Set(person, new Job(_town.Building(BuildingType.WoodCamp, 40, 40).Id, true));
        var after = Of(person.Id);
        Assert.Equal([.. before.Commands, Command.PutDown], after.Commands);

        // One person has the row of the pin in the panel. Several people have the command, and a soldier too.
        Assert.Null(after.Last);
        var other = _town.Person(26, 25);
        Assert.Equal(Command.Fix, CommandLine.Of(_town.World, Commands.Shared(_town.World, [person.Id, other.Id]), [person.Id, other.Id]).Last);
        _town.World.Remove<Job>(person);
        _town.World.Set(person, new Sim.Combat.Duty(Sim.Combat.DutyKind.Defend, 0, new([]), 0, 0, 0));
        Assert.Equal(Command.Fix, Of(person.Id).Last);
    }

    [Fact]
    public void A_workplace_with_no_workers_keeps_the_place_of_the_button()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40).Id;
        var line = Of(camp);
        Assert.Equal(Command.ShowWorkers, line.Commands[0]);
        Assert.False(line.CanUse(Command.ShowWorkers));
        Assert.True(line.CanUse(Command.BuildAnother));

        _town.World.Set(_town.Person(25, 25), new Job(camp, true));
        Assert.Equal(line.Commands, Of(camp).Commands);
        Assert.True(Of(camp).CanUse(Command.ShowWorkers));
    }

    [Fact]
    public void The_steps_of_a_panel_take_the_place_of_the_command()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40).Id;
        var offered = Commands.Shared(_town.World, [camp]);
        Assert.DoesNotContain(Command.ChangeImportance, CommandLine.Of(_town.World, offered, [camp]).Commands);
        var other = _town.Building(BuildingType.WoodCamp, 60, 60).Id;
        Assert.Contains(Command.ChangeImportance, CommandLine.Of(_town.World, Commands.Shared(_town.World, [camp, other]), [camp, other]).Commands);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_command_has_one_short_verb(string language)
    {
        var texts = Texts.Load(language);
        foreach (var key in Enum.GetValues<Command>().Select(command => $"verb.{command}").Concat(["verb.Follow", "verb.Build"]))
        {
            Assert.True(texts.Has(key), $"{language} has no {key}");
            Assert.InRange(texts[key].Length, 1, MostLetters);
            Assert.DoesNotContain(' ', texts[key]);
        }
    }

    private CommandLine Of(int thing) => CommandLine.Of(_town.World, Commands.Shared(_town.World, [thing]), [thing]);
}
