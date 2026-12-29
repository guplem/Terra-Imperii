using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// What happens at home after a fight.
public sealed class CareTests
{
    private static int HealthAfterADay(bool hasFamily)
    {
        var (town, _) = Settlers.Hamlet(1, 0, (Good.Bread, 60), (Good.Wood, 40));
        var home = town.World.All<Building>().First(item => item.Component.Type == BuildingType.Hut).Entity;
        var me = town.Settler(20, 28);
        town.World.Set(me, new Resident(home.Id));
        if (hasFamily)
        {
            town.World.Set(town.Settler(21, 28), new Resident(home.Id));
        }
        town.World.Set(me, Needs.Fresh with { Health = 300, Food = 1_000, Water = 1_000 });
        town.World.Set(me, new Wound(0));
        town.Until(() => town.World.TryGet<Doing>(me, out var doing) && doing.Act.Deed == Deed.Sleep, 1_500);
        Assert.False(Clock.IsNight(town.World.Now));
        town.Run(1_500);
        return town.World.Get<Needs>(me).Health;
    }

    [Fact]
    public void A_badly_hurt_person_stays_in_bed_by_day_and_heals_faster_with_the_family()
    {
        var (alone, cared) = (HealthAfterADay(false), HealthAfterADay(true));
        Assert.True(alone > 300);
        Assert.True(cared > alone + 20, $"{alone} {cared}");
    }

    [Fact]
    public void The_builders_of_a_training_ground_also_make_its_arms()
    {
        var town = new SmallTown();
        var ground = town.Site(BuildingType.TrainingGround, 20, 20);
        var kind = town.World.Get<Building>(ground).Kind;
        town.World.Set(ground, new Stock(kind.Cost));
        Construction.Build(town.World, ground, kind.Work);
        Assert.All((Good[])[Good.Spear, Good.Sword, Good.Sling, Good.Shield], good => Assert.Equal(4, town.Stored(ground, good)));
    }

    // Else the city makes weapons with no end: build it, take it down, and again.
    [Fact]
    public void A_new_training_ground_makes_only_the_arms_that_the_city_lacks()
    {
        var town = new SmallTown();
        town.Building(BuildingType.TrainingGround, 40, 40, 0, (Good.Spear, 1));
        Piles.Drop(town.World, SmallTown.At(10, 10), Good.Spear, 3, 0);
        town.World.Set(town.Person(5, 5), new Hands(Good.Spear, 1, Good.Shield));
        var ground = town.Site(BuildingType.TrainingGround, 20, 20);
        var kind = town.World.Get<Building>(ground).Kind;
        town.World.Set(ground, new Stock(kind.Cost));
        Construction.Build(town.World, ground, kind.Work);
        Assert.Equal(3, town.Stored(ground, Good.Spear));
        Assert.Equal(4, town.Stored(ground, Good.Sword));
        Assert.Equal(4, town.Stored(ground, Good.Shield));
    }

    [Theory]
    [InlineData(Good.Sword, 1_000, Attack.CutRight, Attack.Thrust)]
    [InlineData(Good.Sword, 1_500, Attack.Thrust, Attack.CutRight)]
    [InlineData(Good.Spear, 2_100, Attack.ThrustSpear, Attack.CutDownSpear)]
    public void An_attack_fits_the_distance_to_the_other_body(Good weapon, int apart, Attack fits, Attack misses)
    {
        var attacks = AttackTimes.Fitting(Weapons.Of(new Hands(weapon, 1, Good.None)), apart);
        Assert.Contains(fits, attacks);
        Assert.DoesNotContain(misses, attacks);
    }
}
