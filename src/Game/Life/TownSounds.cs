using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Play.Hearing;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Life;

/// <summary>
/// The sound of the places where people live and work: the mill, the oven, the fires, the families, the school and the market. Each
/// kind has one voice, at the place of that kind that is nearest to the ear. So a large town is not louder than a small one.
/// </summary>
internal sealed partial class TownSounds(SimWorld world, LandView land, Surroundings around) : Node3D
{
    private const float LookSeconds = 0.6f;
    private const float OverGround = 1.2f;

    // Near a street, each sound has its own place. From far, they melt into one.
    private const float NearTown = 45;
    private const float FarTown = 130;

    // A voice stays where it is until another place is clearly nearer. Else it would fade out and in between two of them.
    private const float Clearly = 0.75f;
    private const float SameTown = 60;

    private readonly Dictionary<TownSound, (RovingVoice Voice, float Strength)> _voices = [];
    private long _tick;
    private bool _stands;
    private float _look;
    private float _baby = 6;

    public TownSounds()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        // A saved game can start in a pause, and then the town is quiet from the first moment.
        _tick = world.Now;
        foreach (var (kind, sound) in WorkSounds.Places)
        {
            var voice = new RovingVoice(sound, at => land.HeightAt(at.X, at.Y) + OverGround);
            AddChild(voice);
            _voices[kind] = (voice, 0);
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _baby -= step;
        _look -= step;
        if (_look < 0)
        {
            _look = LookSeconds;
            Listen();
        }
        foreach (var (kind, (voice, strength)) in _voices)
        {
            // In a pause nobody moves, so nobody talks and no stone turns. The fires and the wind go on, as the river does.
            var rests = _stands && kind is (TownSound.Mill or TownSound.Murmur or TownSound.Market or TownSound.School or TownSound.Town);
            var melts = kind != TownSound.Town ? 1 : Mathf.SmoothStep(NearTown, FarTown, around.Eye.DistanceTo(voice.Position));
            voice.Move(rests ? 0 : strength * melts, step);
        }
    }

    private void Listen()
    {
        (_stands, _tick) = (world.Now == _tick, world.Now);
        var eye = Surroundings.Flat(around.Eye);
        var places = TownEar.Listen(world)
            .Select(place => (place.Sound, place.Strength, At: new Vector2(place.Place.X / 1000f, place.Place.Z / 1000f)))
            .ToLookup(place => place.Sound);
        foreach (var kind in WorkSounds.Places.Keys)
        {
            var voice = _voices[kind].Voice;
            if (!places[kind].Any())
            {
                (voice.Goal, _voices[kind]) = (null, (voice, 0));
                continue;
            }
            var next = places[kind].MinBy(place => place.At.DistanceSquaredTo(eye));
            if (voice.Goal is { } here)
            {
                var old = places[kind].FirstOrDefault(place => place.At == here, next);
                var stays = kind == TownSound.Town
                    ? here.DistanceTo(next.At) < SameTown
                    : next.At.DistanceTo(eye) > old.At.DistanceTo(eye) * Clearly;
                next = !stays ? next : kind == TownSound.Town ? next with { At = here } : old;
            }
            (voice.Goal, _voices[kind]) = (next.At, (voice, next.Strength));
        }
        if (_baby < 0 && !_stands && places[TownSound.Baby].Any())
        {
            _baby = around.Any(18f, 50f);
            var home = places[TownSound.Baby].MinBy(place => place.At.DistanceSquaredTo(eye)).At;
            Sounds.PlayAt(Sound.Baby, around.OnGround(home) + (Vector3.Up * OverGround));
        }
    }
}
