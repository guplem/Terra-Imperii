using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The start and the end of direct control, with the clock of the game.
public sealed class LeadTests
{
    private const float Picture = 1 / 60f;
    private static readonly Texts English = Texts.Load("en");

    // The death of a person will be a rule of its own. Here it comes at a fixed tick.
    private sealed class Death(int person, long tick) : ISystem
    {
        public void Tick(World world)
        {
            if (world.Now == tick)
            {
                world.Destroy(new(person));
            }
        }
    }

    private static void Play(GameClock clock, Lead? lead, float seconds, Vector2 way = default)
    {
        for (var i = 0; i < seconds / Picture; i++)
        {
            clock.Update(Picture);
            if (lead is null || lead.IsOver)
            {
                continue;
            }
            var at = clock.Shown.Get<Position>(new(lead.Puppet.Person))!;
            foreach (var act in lead.Puppet.Update(way, Picture, new(at.X / 1000f, at.Z / 1000f)))
            {
                clock.Give(new Perform(lead.Puppet.Person, act));
            }
        }
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(2, true)]
    public void The_time_runs_normally_and_then_as_before(int speed, bool isPaused)
    {
        var town = new SmallTown();
        var me = town.Person(20, 20);
        using var clock = new GameClock(town.World, GameRules.Systems(), false) { Speed = speed, IsPaused = isPaused };
        var lead = new Lead(clock, English, me.Id);
        Assert.Equal((1, false), (clock.Speed, clock.IsPaused));
        Play(clock, lead, 1, new(1, 0));
        Assert.True(clock.Shown.Has<Controlled>(me));
        Assert.Equal($"{lead.Name} goes on alone", lead.End());
        Assert.Equal((speed, isPaused), (clock.Speed, clock.IsPaused));
        clock.IsPaused = false;
        Play(clock, null, 1);
        Assert.False(clock.Shown.Has<Controlled>(me));
        Assert.Empty(clock.Shown.All<RefusedOrder>());
    }

    [Fact]
    public void The_death_of_the_person_gives_the_city_back_with_a_calm_message()
    {
        var town = new SmallTown();
        var me = town.Person(20, 20);
        var log = Piles.Drop(town.World, SmallTown.At(40, 40), Good.Wood, 1);
        var store = town.Building(BuildingType.Store, 30, 30);
        var other = town.Carrier(store, 36, 40);
        using var clock = new GameClock(town.World, [.. GameRules.Systems(), new Death(me.Id, 15)], false) { Speed = 4 };
        var lead = new Lead(clock, English, me.Id);
        Play(clock, lead, 1, new(1, 0));
        Assert.False(lead.IsOver);
        Play(clock, lead, 1.5f, new(1, 0));
        Assert.True(lead.IsOver);
        Assert.Equal($"{lead.Name} is not here any more. You see everything from above again.", lead.End());
        Assert.Equal(4, clock.Speed);

        // The city lives on, and the last steps of the body harm nobody.
        Play(clock, null, 20);
        Assert.Null(clock.Failure);
        Assert.True(clock.Shown.Has<Position>(other));
        Assert.False(clock.Shown.Has<Pile>(log));
        Assert.Equal(1, clock.Shown.Get<Stock>(store)!.Held[Good.Wood]);
    }

    [Theory]
    [InlineData(DeathCause.Thirst, "died of thirst")]
    [InlineData(DeathCause.Hunger, "died of hunger")]
    [InlineData(DeathCause.Cold, "died of cold")]
    [InlineData(DeathCause.OldAge, "died of old age")]
    [InlineData(DeathCause.Combat, "died in a fight")]
    public void The_message_says_why_the_person_is_gone(DeathCause cause, string words)
    {
        var town = new SmallTown();
        var me = town.Person(20, 20, 31);
        using var clock = new GameClock(town.World, GameRules.Systems(), false);
        var lead = new Lead(clock, English, me.Id);
        Deaths.Die(clock.Shown, me, cause);
        Assert.Equal($"{lead.Name} {words} after 31 years of life. You see everything from above again.", lead.End());
    }
}
