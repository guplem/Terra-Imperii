using Terra.Play.Orders;
using Terra.Play.Panels;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The pin: who stays because the player said so.
public sealed class JobWordTests
{
    private readonly SmallTown _town = new();
    private readonly Texts _english = Texts.Load("en");

    [Fact]
    public void The_screen_says_who_was_sent_and_a_click_counts_at_once()
    {
        var (me, camp) = (_town.Person(20, 20), _town.Building(BuildingType.WoodCamp, 30, 30));
        JobHold Now(params Order[] waiting) => JobWords.Of(_town.World, waiting, me.Id);
        Assert.Equal(JobHold.None, Now(new FixJob(me.Id, true)));
        _town.World.Set(me, new Job(camp.Id));
        Assert.Equal(JobHold.Alone, Now());
        Assert.Equal(JobHold.Fixed, Now(new FixJob(me.Id, true)));
        Assert.Equal(JobHold.Alone, Now(new FixJob(me.Id, true), new FixJob(me.Id, false)));
        Assert.Equal((JobHold.Day, JobHold.Fixed), (Now(new AssignJob(me.Id, camp.Id, true)), Now(new AssignJob(me.Id, camp.Id))));
        _town.World.Set(me, new Job(camp.Id, true));
        Assert.Equal((JobHold.Fixed, JobHold.Alone), (Now(), Now(new FixJob(me.Id, false))));
        Assert.Equal("Pinned here", JobWords.Say(_town.World, _english, JobHold.Fixed, me.Id));
    }

    [Fact]
    public void The_panel_of_a_mill_with_no_grain_says_why_a_pinned_person_waits()
    {
        var (me, mill) = (_town.Person(20, 20), _town.Building(BuildingType.Mill, 30, 30));
        _town.World.Set(me, new Job(mill.Id, true));
        Assert.Contains("grain", BuildingNow.Of(_town.World, _english, mill.Id).Words, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void One_click_releases_all_and_the_next_one_takes_it_back_also_in_a_pause()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 30, 30);
        int[] people = [.. Enumerable.Range(0, 3).Select(i => _town.Person(20 + i, 20).Id)];
        _town.World.Set(new(people[0]), new Job(camp.Id));
        _town.World.Set(new(people[1]), new Job(camp.Id, true));
        Assert.Equal([people[1]], Holds.All(_town.World, []));

        // A mixed group releases first. Who has no work stays free.
        var release = Holds.Turn(_town.World, [], people);
        Assert.Equal([new FixJob(people[1], false)], release);
        Assert.Equal([new FixJob(people[0], true), new FixJob(people[1], true)], Holds.Turn(_town.World, release, people));

        Assert.Empty(Holds.All(_town.World, release));
        Assert.Equal([people[2]], Holds.All(_town.World, [.. release, new AssignJob(people[2], camp.Id)]));

        // The building does the same for its people.
        Assert.Equal(release, Holds.Turn(_town.World, [], [camp.Id]));
        Assert.Contains(Command.FixWorkers, Commands.Shared(_town.World, [camp.Id]));
    }

    // Nobody goes from a pin alone, so the player must hear of it when food is short.
    [Fact]
    public void The_notices_count_the_pinned_people_who_do_not_help()
    {
        var (camp, farm) = (_town.Building(BuildingType.WoodCamp, 30, 30), _town.Farm(20, 40, 10));
        _town.World.Set(_town.Person(20, 20), new Job(camp.Id, true));
        var farmer = _town.Person(21, 20);
        _town.World.Set(farmer, new Job(farm.Id, true));
        _town.World.Set(_town.Person(22, 20), new Job(camp.Id));
        string Say(NoticeKind kind) => RuleNotices.Say(_town.World, _english, new Sim.Notices.Notice(kind, Severity.Warning, new(0, 0), 0, 0, 0, 0), "notice").Text;
        Assert.Contains("1 pinned person is busy elsewhere. Release them, and they can help", Say(NoticeKind.LittleFood), StringComparison.Ordinal);
        Assert.Contains("1 pinned person", Say(NoticeKind.LittleFuel), StringComparison.Ordinal);

        // Who builds a place for the woodcutters helps already.
        _town.World.Set(farmer, new Job(_town.Site(BuildingType.ChoppingPlace, 50, 50).Id, true));
        Assert.DoesNotContain("pinned", Say(NoticeKind.LittleFuel), StringComparison.Ordinal);
        _town.World.Set(farmer, new Job(farm.Id, true));

        // Who has nothing to do on the farm does not help either.
        _town.World.Set(farmer, new Waits(farm.Id, 0));
        Assert.Contains("2 pinned people", Say(NoticeKind.LittleFood), StringComparison.Ordinal);
    }
}
