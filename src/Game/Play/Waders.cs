using Godot;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.People;

namespace Terra.Game.Play;

/// <summary>
/// The waves around the legs of each person in the water, some drops at each step, and the drops that fall from wet clothes. It takes the people of the picture,
/// so it is the same for a family, a messenger and the body that the player leads.
/// </summary>
internal sealed partial class Waders : Node3D
{
    // The waves come and go with the depth, so nothing jumps at the bank.
    private const float FirstDepth = 0.02f;
    private const float FullDepth = 0.14f;
    private const float Legs = 0.17f;
    private const float Chest = 0.27f;

    // Full waves would hide the back of a swimmer.
    private const float Foam = 0.45f;

    // Farther away, the waves are smaller than some pixels.
    private const float Reach = 130;
    private const float DropsReach = 45;
    private const float Drops = 0.26f;

    private readonly LandView _land;
    private readonly WaterRings _rings = new(16);
    private readonly Splashes _splashes = new(96);
    private readonly Drips _drips = new();
    private readonly Dictionary<int, float> _paces = [];
    private readonly HashSet<int> _swimmers = [];

    public Waders(LandView land)
    {
        _land = land;
        AddChild(_rings);
        AddChild(_splashes);
        AddChild(_drips);
    }

    public Waders()
        : this(null!)
    {
    }

    /// <param name="people">The people of this picture.</param>
    /// <param name="atEyes">The person whose eyes are the camera, or 0. The own waves would hide the river.</param>
    /// <param name="seconds">The time of this picture in the city. It is 0 in a pause.</param>
    public void Show(IReadOnlyList<PersonView> people, int atEyes, float seconds)
    {
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? default;
        var count = 0;
        _swimmers.Clear();
        foreach (var person in people)
        {
            var place = person.Place;
            if (place.DistanceSquaredTo(eye) > Reach * Reach)
            {
                continue;
            }
            var surface = _land.WaterAround(place.X, place.Z);
            var isAfloat = person.Move is Move.Swim or Move.Tread;
            if (isAfloat)
            {
                _swimmers.Add(person.Id);
            }
            var strength = Mathf.SmoothStep(FirstDepth, FullDepth, surface - place.Y) * (1 - Mathf.SmoothStep(Reach * 0.6f, Reach, place.DistanceTo(eye)));
            if (strength <= 0)
            {
                _paces.Remove(person.Id);
                _drips.From(person, eye, seconds);
                continue;
            }
            if (isAfloat && person.Id == atEyes)
            {
                continue;
            }
            var wanted = person.Move is Move.Walk or Move.Run or Move.Swim ? 1 : 0;
            var pace = _paces[person.Id] = Mathf.MoveToward(_paces.GetValueOrDefault(person.Id, wanted), wanted, seconds * 1.6f);
            var tall = person.Look.Height / 1.7f;
            _rings.Put(count++, place with { Y = surface }, new(-Mathf.Sin(person.Turn), -Mathf.Cos(person.Turn)), (isAfloat ? Chest : Legs) * (0.4f + (tall * 0.6f)) * 1.25f, isAfloat ? strength * Foam : strength, pace, person.Id);
        }
        _rings.Send(count);
        _drips.Fall(seconds);
    }

    /// <summary>A foot of a person meets the ground.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="place">The place of the body.</param>
    public void Step(int person, Vector3 place)
    {
        // The hands of a swimmer part the water with no splash.
        if (_swimmers.Contains(person))
        {
            return;
        }
        var surface = _land.WaterAround(place.X, place.Z);
        if (surface - place.Y > FullDepth / 2 && GetViewport().GetCamera3D() is { } camera && camera.GlobalPosition.DistanceSquaredTo(place) < DropsReach * DropsReach)
        {
            _splashes.Add(place with { Y = surface }, Drops);
        }
    }
}
