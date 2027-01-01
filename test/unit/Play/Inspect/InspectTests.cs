using System.Text.RegularExpressions;
using Terra.Play.Inspect;
using Terra.Play.Keys;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The text of F3 goes into public issues, so it says what helps an agent and nothing about the person.
public sealed class InspectTests
{
    private readonly SmallTown _town = new();

    private static readonly InspectFacts Facts = new()
    {
        Version = "0.9.1",
        View = "40.00,40.00,30.00,0.00,45.00",
        Card = "llvmpipe (LLVM 20.1.2, 256 bits)",
        Processor = "Intel(R) Core(TM) Ultra 7 155H",
        Players = 2,
        IsHost = true,
    };

    [Fact]
    public void It_says_the_view_in_the_form_of_capture()
    {
        var text = string.Join('\n', InspectLines.Of(_town.World, Facts, 0));
        Assert.Contains("--view=40.00,40.00,30.00,0.00,45.00", text, StringComparison.Ordinal);
        Assert.Contains("network host, 2 players", text, StringComparison.Ordinal);
        Assert.Contains("llvmpipe (LLVM 20.1.2, 256 bits)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_person_says_the_errand_the_hands_and_the_needs()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        var me = _town.Person(10, 10);
        _town.World.Set(me, Needs.Fresh);
        _town.World.Set(me, new Errand(ErrandKind.Haul, store.Id, 0, Good.Wood, 3));
        _town.World.Set(me, new Hands(Good.Wood, 3, Good.None));
        var text = string.Join('\n', InspectLines.Of(_town.World, Facts, me.Id));
        Assert.Contains($"errand Haul to #{store.Id} · Wood 3", text, StringComparison.Ordinal);
        Assert.Contains("hands: Wood 3", text, StringComparison.Ordinal);
        Assert.Contains("food 800", text, StringComparison.Ordinal);

        // The store hears of the logs that come.
        Assert.Contains("on the way: Wood 3", string.Join('\n', ThingLines.Of(_town.World, store.Id, 1.5)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_thing_of_another_city_keeps_its_secrets()
    {
        var them = _town.Person(10, 10);
        _town.World.Set(them, new Owner(2));
        _town.World.Set(them, Needs.Fresh);
        Assert.Contains("of another city", Assert.Single(ThingLines.Of(_town.World, them.Id)), StringComparison.Ordinal);
    }

    [Fact]
    public void It_never_shows_a_name_a_path_or_an_address()
    {
        var me = _town.Person(10, 10);
        var hostile = Facts with { Card = @"Card C:\Users\ana\driver.dll", Processor = "Chip /home/ana/x 192.168.1.20 fe80:0:0:0:1" };
        var text = string.Join('\n', InspectLines.Of(_town.World, hostile, me.Id));
        Assert.DoesNotMatch(new Regex(@"ana|Users|/home|192\.168|fe80"), text);
        Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void F3_is_fixed_and_who_had_it_gets_another_key()
    {
        Assert.False(KeyNames.IsFree(KeyNames.Inspect));
        var choice = KeyChoice.Read(name => name == KeyActions.Pause.Name ? "F3" : "");
        Assert.Equal(KeyActions.Pause.Key, choice[KeyActions.Pause]);
        Assert.Equal([KeyActions.Pause.Words], choice.Lost);
    }

    [Fact]
    public void The_speed_is_of_the_last_seconds()
    {
        var log = new FrameLog();
        for (var i = 0; i < 100; i++)
        {
            log.Add(1.0);
        }
        for (var i = 0; i < 299; i++)
        {
            log.Add(0.02);
        }
        log.Add(0.1);
        var (fps, slowest, longest) = log.Read();
        Assert.InRange(fps, 49, 50);
        Assert.InRange(slowest, 15, 17.5);
        Assert.Equal(100, longest, 3);
    }

    [Fact]
    public void F3_goes_round()
    {
        Assert.Equal(InspectStep.Text, InspectSteps.Next(InspectStep.Off));
        Assert.Equal(InspectStep.Shapes, InspectSteps.Next(InspectStep.Text));
        Assert.Equal(InspectStep.Off, InspectSteps.Next(InspectStep.Shapes));
        Assert.Equal(InspectStep.Shapes, InspectSteps.Of("2"));
        Assert.Equal(InspectStep.Text, InspectSteps.Of("1"));
        Assert.Equal(InspectStep.Off, InspectSteps.Of("7"));
    }
}
