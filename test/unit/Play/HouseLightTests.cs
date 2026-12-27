using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class HouseLightTests
{
    [Fact]
    public void A_home_is_dark_when_it_is_empty_or_when_all_its_people_sleep_late_at_night()
    {
        var town = new SmallTown();
        var homes = Enumerable.Range(0, 7).Select(i => town.Building(BuildingType.Hut, 5 + (i * 8), 20)).ToArray();
        var empty = town.Building(BuildingType.Hut, 5, 40);
        var people = homes.Select((home, i) => (Home: home, Person: town.Person(5 + (i * 2), 50))).ToArray();
        foreach (var (home, person) in people)
        {
            town.World.Set(person, new Resident(home.Id));
        }
        Assert.Equal(homes.Select(home => home.Id), HouseLights.Lit(town.World).Order());

        // People with no needs never sleep, so the test puts them to bed.
        Sleep(Clock.NightStart + 100);
        Assert.Equal(7, HouseLights.Lit(town.World).Count);
        Sleep(Clock.NightStart + (Calendar.TicksPerDay / 4));
        var last = Assert.Single(HouseLights.Lit(town.World));
        Assert.DoesNotContain(empty.Id, HouseLights.Lit(town.World));
        var (dark, guest) = people.First(item => item.Home.Id != last);
        town.World.Set(guest, new Doing(Act.Wait(10), 0, 1));
        Assert.Contains(dark.Id, HouseLights.Lit(town.World));

        void Sleep(int tick)
        {
            while (town.World.Now < tick)
            {
                town.World.Tick();
            }
            foreach (var (home, person) in people)
            {
                town.World.Set(person, new Doing(new(Deed.Sleep, home.Id), 0, long.MaxValue));
            }
        }
    }
}
