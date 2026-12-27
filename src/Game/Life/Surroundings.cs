using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Sim.Sight;

namespace Terra.Game.Life;

/// <summary>What the animals know: where the player looks, the land, and the time. `Hurry` makes every event come soon, for pictures.</summary>
internal sealed class Surroundings(LandView land, DayLight day, bool hurry, int? start)
{
    private readonly Random _random = (start ?? (hurry ? 7 : null)) is { } fixedStart ? new(fixedStart) : new();

    public LandView Land => land;

    public DayLight Day => day;

    /// <summary>Where the people are and build.</summary>
    public Settlement Town { get; } = new();

    public bool Hurry => hurry;

    /// <summary>The place of the camera.</summary>
    public Vector3 Eye { get; private set; }

    /// <summary>The place on the ground in the middle of the screen. From far, it is not farther than some hundred metres.</summary>
    public Vector2 Focus { get; private set; }

    /// <summary>The direction of the camera over the ground.</summary>
    public Vector2 Ahead { get; private set; } = Vector2.Up;

    public void Look(Camera3D? camera)
    {
        if (camera is null)
        {
            return;
        }
        Eye = camera.GlobalPosition;
        var way = -camera.GlobalBasis.Z;
        var high = Mathf.Max(Eye.Y - land.SurfaceAt(Eye.X, Eye.Z), 1);
        var far = way.Y < -0.02f ? Mathf.Min(high / -way.Y, 260) : 60;
        var flat = new Vector2(way.X, way.Z);
        Focus = new Vector2(Eye.X, Eye.Z) + (flat * far);
        Ahead = flat.LengthSquared() > 0.0001f ? flat.Normalized() : Ahead;
    }

    /// <summary>A random number between two numbers.</summary>
    public float Any(float low, float high) => low + (_random.NextSingle() * (high - low));

    public int Any(int count) => _random.Next(count);

    /// <summary>The seconds to the next event.</summary>
    public float Wait(float low, float high) => hurry ? Any(0.4f, 1.6f) : Any(low, high);

    /// <summary>A random place around another one.</summary>
    public Vector2 Around(Vector2 middle, float near, float far)
    {
        var turn = Any(0, Mathf.Tau);
        return middle + (new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * Mathf.Sqrt(Any(near * near, far * far)));
    }

    /// <summary>Tries some random places until one is good.</summary>
    public Vector2? Find(Vector2 middle, float near, float far, int tries, Func<Vector2, bool> isGood)
    {
        for (var i = 0; i < tries; i++)
        {
            var place = Around(middle, near, far);
            if (isGood(place))
            {
                return place;
            }
        }
        return null;
    }

    /// <summary>An animal makes a sound. With fog of war, the player hears it only where our people are.</summary>
    public static void PlayAt(Sound sound, Vector3 place)
    {
        if (SightView.At(Flat(place)) == View.Seen)
        {
            Sounds.PlayAt(sound, place);
        }
    }

    public bool IsSea(Vector2 at, float depth) => land.DepthAt(at.X, at.Y) > depth && land.SurfaceAt(at.X, at.Y) < 0.05f;

    public bool IsRiver(Vector2 at) => land.DepthAt(at.X, at.Y) > 0.5f && land.SurfaceAt(at.X, at.Y) > 0.12f;

    public Vector3 OnGround(Vector2 at) => new(at.X, land.FloorAt(at.X, at.Y), at.Y);

    public static Vector2 Flat(Vector3 place) => new(place.X, place.Z);
}
