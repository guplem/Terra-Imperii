using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Net.Tests;

public sealed class PartyTests
{
    private static int Adult(World world) => world.All<Citizen>().First(item => Body.IsAdult(item.Component, world.Now)).Entity.Id;

    private static List<News> All(Party party)
    {
        List<News> all = [];
        while (party.TakeNews() is { } news)
        {
            all.Add(news);
        }
        return all;
    }

    [Fact]
    public void Four_players_fit_and_each_one_knows_the_others()
    {
        using var table = new Table();
        foreach (var name in (string[])["Marcus", "Marcus", "Gaius"])
        {
            table.Sit(name);
        }
        string[] names = ["Livia", "Marcus", "Marcus 2", "Gaius"];
        Assert.Equal(names, table.Host.Players.Select(player => player.Name));
        Assert.Equal(names, table.Guests[0].Party.Players.Select(player => player.Name));
        Assert.Equal([new(NewsKind.Joined, "Marcus 2"), new(NewsKind.Joined, "Gaius")], All(table.Guests[0].Party));

        // The number gives the city its name, also in the achievements of a guest.
        Assert.All(table.Guests, guest => Assert.Equal((Table.City, Table.Imperium), (guest.Header!.City, guest.Header.Imperium)));
        var fifth = table.Join("Nero");
        table.Run(1);
        Assert.Equal(Reason.Full, fifth.Ended);
        Assert.Equal(4, table.Host.Players.Count);
    }

    [Fact]
    public void Each_end_and_each_news_has_words()
    {
        var texts = Play.Words.Texts.Load("en");
        Assert.All(Enum.GetValues<Reason>(), reason => Assert.True(texts.Has($"together.end.{reason}")));
        Assert.All(Enum.GetValues<NewsKind>(), kind => Assert.True(texts.Has($"together.{kind}")));
    }

    [Fact]
    public void Another_version_hears_which_one_the_host_has()
    {
        using var table = new Table();
        var guest = table.Join(version: "1.3.0");
        table.Run(1);
        Assert.Equal((Reason.OtherVersion, Table.Version), (guest.Ended, guest.OtherVersion));
        Assert.Empty(All(table.Host));
    }

    [Fact]
    public void The_host_goes_on_when_a_guest_leaves_and_its_body_is_free_again()
    {
        using var table = new Table();
        var guest = table.Sit();
        var person = Adult(guest.World);
        guest.Clock!.Give(new TakeControl(person));
        table.Until(() => table.HostComputer.World.Has<Controlled>(new(person)));
        guest.Dispose();
        var before = table.HostComputer.World.Now;
        table.Run(3);
        Assert.InRange(table.HostComputer.World.Now, before + 25, before + 32);
        Assert.False(table.HostComputer.World.Has<Controlled>(new(person)));
        Assert.Null(table.Host.LedBy(person));
        Assert.Equal([new(NewsKind.Joined, "Marcus"), new(NewsKind.Left, "Marcus")], All(table.Host));
    }

    [Fact]
    public void A_guest_hears_that_the_host_is_gone()
    {
        using var table = new Table();
        var guest = table.Sit();
        table.HostComputer.Dispose();
        guest.Party.Pump();
        Assert.Equal(Reason.Left, guest.Party.Ended);
    }

    [Fact]
    public void A_silent_connection_ends_on_both_sides()
    {
        using var table = new Table();
        var guest = table.Sit();
        (table.Wires.Guest.Delay, table.Wires.Host.Delay) = (() => 1_000, () => 1_000);
        table.Run(20);
        Assert.Equal(Reason.Lost, guest.Party.Ended);
        Assert.Single(table.Host.Players);
        Assert.Equal(new(NewsKind.Lost, "Marcus"), All(table.Host)[^1]);
    }

    [Fact]
    public void Only_the_first_player_leads_a_body()
    {
        using var table = new Table();
        var guest = table.Sit();
        var person = Adult(guest.World);
        var to = guest.World.Get<Position>(new(person));
        table.HostComputer.Clock!.Give(new TakeControl(person));
        guest.Clock!.Give(new TakeControl(person));
        table.Until(() => guest.Party.LedBy(person) == "Livia");
        Assert.Null(table.Host.LedBy(person));

        // The late one cannot move the body, and cannot make it free.
        guest.Clock.Give(new Perform(person, Act.WalkTo(new Position(to.X + 9_000, to.Z))));
        guest.Clock.Give(new Perform(person, Act.StrideTo(new(to.X + 9_000, to.Z))));
        guest.Clock.Give(new ReleaseControl(person));
        table.Run(2);
        Assert.True(guest.World.Has<Controlled>(new(person)));
        Assert.Equal([new(NewsKind.IsLed, "Livia")], All(guest.Party));

        // Somebody who comes later also knows it.
        Assert.Equal("Livia", table.Sit("Gaius").Party.LedBy(person));
        table.HostComputer.Clock.Give(new ReleaseControl(person));
        table.Until(() => guest.Party.LedBy(person) is null);
    }

    [Fact]
    public void The_city_arrives_with_its_progress()
    {
        using var table = new Table();
        var guest = table.Join();
        Assert.False(guest.IsWelcome);
        table.Until(() => guest.Progress > 0);
        Assert.True(guest.IsWelcome);
        table.Until(() => guest.Progress >= 1);
    }

    [Theory]
    [InlineData("  Livia  Drusa ", "Livia Drusa")]
    [InlineData("José_2", "José_2")]
    [InlineData("\u202Eevil\n[b]", "evil b")]
    [InlineData("", "?")]
    [InlineData("A name that is much too long for a plate", "A name that is much")]
    public void A_name_has_only_normal_letters(string name, string clean) => Assert.Equal(clean, PlayerNames.Clean(name));
}
