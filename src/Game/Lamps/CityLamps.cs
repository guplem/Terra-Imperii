using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Time;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Lamps;

/// <summary>
/// Gives the lamps of the real city to the light: the windows and the lamps of each building whose people are awake, and
/// the fires that burn under the open sky. A window goes dark slowly, as an oil lamp does.
/// </summary>
internal sealed class CityLamps(SimWorld world, CityView city, LandView land, LampLight light)
{
    // A new list of lamps paints a new picture of the land, so a change goes in some steps and not in each tick.
    private const int TicksOfStep = 6;
    private const float Step = 0.1f;

    private readonly Dictionary<int, float> _shown = [];
    private readonly Dictionary<int, float> _burning = [];
    private Lamp[] _feasts = [];
    private long _lookedAt = -TicksOfStep;
    private bool _isFirst = true;
    private bool _isNew;

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        if (world.Now - _lookedAt < TicksOfStep)
        {
            return;
        }
        _lookedAt = world.Now;
        _isNew |= Follow(_shown, HouseLights.Lit(world)) | Follow(_burning, city.Burning);

        // The light goes down in the same steps as the lamps of a house.
        Lamp[] feasts = [.. Moments.StageFires.Seen(world).Select(fire => Lamp.OfFeast(new(fire.Place.X, land.SurfaceAt(fire.Place.X, fire.Place.Y), fire.Place.Y), Mathf.Snapped(fire.Power, Step))).Where(lamp => lamp.Strength > 0)];
        _isNew |= !feasts.SequenceEqual(_feasts);
        _feasts = feasts;

        // By day no lamp shows, and people come and go all the time. So the list waits for the evening.
        if (_isNew && (_isFirst || light.On > 0))
        {
            _isNew = false;
            light.Show(_shown.Keys.Union(_burning.Keys).Order().SelectMany(Of).Concat(_feasts), _shown);
        }
        _isFirst = false;
    }

    private IEnumerable<Lamp> Of(int id)
    {
        var (view, lit, burning) = (city.Views[id], _shown.GetValueOrDefault(id), _burning.GetValueOrDefault(id));
        return Lamp.OfBuilding(view.Model.Places.All, view.Transform, burning)
            .Select(lamp => lamp with { Strength = lamp.Strength * (lamp.Kind is LampKind.Fire or LampKind.Hearth ? 1 : lit) }).Where(lamp => lamp.Strength > 0);
    }

    private bool Follow(Dictionary<int, float> shown, IReadOnlySet<int> lit)
    {
        var hasChanged = false;
        foreach (var id in lit.Concat(shown.Keys).Distinct().ToArray())
        {
            var before = shown.GetValueOrDefault(id);
            var goal = lit.Contains(id) && city.Views.ContainsKey(id) ? 1 : 0;
            var now = _isFirst || !city.Views.ContainsKey(id) ? goal : Mathf.MoveToward(before, goal, Step);
            hasChanged |= now != before;
            if (now > 0)
            {
                shown[id] = now;
            }
            else
            {
                shown.Remove(id);
            }
        }
        return hasChanged;
    }
}
