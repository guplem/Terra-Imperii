using Godot;
using Terra.Game.People;
using Terra.Play.Work;
using Terra.Sim.Core;
using Terra.Sim.Swimming;

namespace Terra.Game.Play;

// People in deep water, and their wet clothes.
internal sealed partial class PeopleView
{
    // Metres, for a body of the size of the model. A swimmer goes on for some centimetres more, so nobody changes at each wave.
    private const float Deep = 0.62f;
    private const float Shallow = 0.52f;

    // The height of the clothes: a ford comes over the knees, and a swimmer is wet up to the hair.
    private const float Knees = 0.60f;
    private const float Hair = 2;

    // The water climbs so far in the clothes over its surface.
    private const float Spray = 0.12f;

    // In the last ticks, the clothes get their color back.
    private const float LastTicks = 700;

    /// <summary>The height of the feet of a body that the water carries, or null for a body that stands.</summary>
    private float? Afloat(Entity person, ShownBody body, Vector2 place, bool isLed, bool isOnDeck)
    {
        var size = HeightOf(person.Id) / Person.ModelHeight;
        var (surface, floor) = (land.WaterAround(place.X, place.Y), land.FloorAt(place.X, place.Y));
        body.Depth = surface - floor;
        body.Swims = surface - floor > (body.Swims ? Shallow : Deep) * size
            && Swimmer.Is(clock.Shown, person, isLed ? new((int)(place.X * 1000), (int)(place.Y * 1000)) : null, isOnDeck);
        return body.Swims ? Mathf.Max(floor, surface - (Swimmers.Surface * size)) : null;
    }

    // The rules say who is wet and for how long. The picture changes softly, and the clothes over the water stay dry until the
    // body swims.
    private void Soak(Entity person, ShownBody body, float seconds)
    {
        var (to, share) = clock.Shown.TryGet<Wet>(person, out var wet)
            ? (wet.IsWhole ? Hair : Knees, Mathf.Clamp((wet.Until - clock.Shown.Now) / LastTicks, 0, 1))
            : (body.Wet.To, 0);
        if (to == Hair && !body.Swims && body.Look is not null && body.Wet.To < Hair)
        {
            to = Mathf.Max(body.Wet.To, body.Depth + Spray);
        }
        body.Wet = body.Look is null ? (to, share)
            : (body.Wet.Share <= 0 ? Mathf.Min(to, Knees) : Mathf.MoveToward(body.Wet.To, to, 1.4f * seconds), Mathf.MoveToward(body.Wet.Share, share, 1.2f * seconds));
    }
}
