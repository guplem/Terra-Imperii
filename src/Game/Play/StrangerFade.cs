using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>Nobody jumps into the picture where our people begin to look, or out of it. The carts of strangers do the same.</summary>
internal sealed class StrangerFade(SimWorld start)
{
    // The rules keep a stranger for two seconds after the last look. See `Veil.Linger`.
    private const float Seconds = 1.2f;

    private readonly bool _isVeiled = !Vision.Of(start).IsAbsolute;
    private bool _isFirst = true;

    /// <summary>How much of a thing shows in this picture, from 0 to 1.</summary>
    /// <param name="before">How much of it the last picture had. A new one has 0.</param>
    public float Of(SimWorld world, Entity thing, float before, float step)
    {
        if (!_isVeiled || !world.IsForeign(thing.Id))
        {
            return 1;
        }
        var goal = Sights.Of(world, Ownership.FirstCity, thing) == View.Seen || MessengerWords.IsWaiting(world, thing.Id) ? 1 : 0;
        return _isFirst ? goal : Mathf.MoveToward(before, goal, step / Seconds);
    }

    /// <summary>Call it after all things of a picture. What the first picture has does not fade in.</summary>
    public void EndPicture() => _isFirst = false;
}
