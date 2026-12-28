using System.Numerics;
using Terra.Play.Pets;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Pets;

public sealed class PetGroundTests
{
    [Fact]
    public void A_dog_goes_around_the_fire_of_a_feast()
    {
        var town = new SmallTown();
        var ground = new PetGround((_, _) => false);
        var home = Culture.Home(town.World, Ownership.FirstCity)!.Value;
        var fire = SmallTown.At(26, 32);
        bool IsFree()
        {
            ground.Follow(town.World);
            return ground.IsFree(new Vector2(fire.X, fire.Z) / 1000);
        }
        Assert.True(IsFree());
        town.World.Set(home, new StageReached(1, 0, 0, fire, LitAt: 0));
        Assert.False(IsFree());
        town.World.Set(home, new StageReached(1, 0));
        Assert.True(IsFree());
    }
}
