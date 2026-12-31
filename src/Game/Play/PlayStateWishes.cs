using Godot;
using Terra.Play.Wishes;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>What the people wish for. Each wish is a row of the notices.</summary>
internal sealed partial class PlayState
{
    /// <summary>The wishes of the people. A save gives those that were told.</summary>
    public WishList Wishes { get; set; } = new();

    /// <summary>A good place for the building at the pointer, or null. The player can choose another one.</summary>
    public Building? Suggested { get; private set; }

    /// <summary>The people got what they asked for, at this place in metres.</summary>
    public event Action<Vector2>? Granted;

    public void Grant(PeopleWish wish) => Granted?.Invoke(Metres(wish.Gift(world) ?? wish.Place));

    // The golden ground shows the good place, and the camera goes there.
    private void Suggest(Building place)
    {
        Suggested = place;
        camera.GoTo(Metres(place));
        Turned?.Invoke(place.Degrees);
    }

    private static Vector2 Metres(Building building) => new(building.Middle.X / 1000f, building.Middle.Z / 1000f);
}
