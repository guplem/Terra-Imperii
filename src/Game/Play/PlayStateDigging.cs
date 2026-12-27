using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Game.Play;

/// <summary>Where the player can dig.</summary>
internal sealed partial class PlayState
{
    // The search for places takes a moment, so the one of the quarry begins with the game.
    private readonly DigGround _quarries = DigGround.Of(world, Culture.PeopleOf(world).First(Role.Stone));

    /// <summary>The places for the building in the hand, or for a quarry when it does not dig.</summary>
    public DigGround Ground => Digs ? DigGround.Of(world, Type) : _quarries;

    /// <summary>The building in the hand takes something out of the ground.</summary>
    public bool Digs => DigGround.Needs(world, Type);

    /// <summary>Moves the camera to the nearest place for a quarry.</summary>
    public void GoToStone()
    {
        if (Ground.Nearest is { } place)
        {
            camera.GoTo(new(place.Middle.X / 1000f, place.Middle.Z / 1000f));
            Turned?.Invoke(place.Degrees);
        }
    }
}
