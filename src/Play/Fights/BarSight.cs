using System.Numerics;

namespace Terra.Play.Fights;

/// <summary>What stands between the camera and the bar over a hurt person. The bar is flat on the screen, so it cannot know it.</summary>
public static class BarSight
{
    /// <summary>In metres: half the width of a body with its arms.</summary>
    private const float Wide = 0.35f;

    /// <summary>A person stands nearer to the camera and covers the bar. Heights are in Y.</summary>
    /// <param name="eye">The camera.</param>
    /// <param name="bar">The place of the bar, over the head of the hurt person.</param>
    /// <param name="feet">The place of the other person.</param>
    /// <param name="tall">The height of the other person.</param>
    public static bool IsBehind(Vector3 eye, Vector3 bar, Vector3 feet, float tall)
    {
        var way = new Vector2(bar.X - eye.X, bar.Z - eye.Z);
        var to = new Vector2(feet.X - eye.X, feet.Z - eye.Z);
        var far = way.Length();
        if (far < Wide)
        {
            return false;
        }
        way /= far;
        var along = Vector2.Dot(to, way);
        var high = eye.Y + ((bar.Y - eye.Y) * along / far) - feet.Y;
        return along > 0 && along < far - Wide && Math.Abs((to.X * way.Y) - (to.Y * way.X)) < Wide && high > 0 && high < tall;
    }
}
