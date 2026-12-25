using Godot;
using Terra.Game.People;
using Terra.Play.Work;

namespace Terra.Game.Play;

/// <summary>What the picture remembers of a person from one frame to the next one.</summary>
internal sealed class ShownBody
{
    public Nap Nap { get; } = new();

    /// <summary>The seconds until a person who slept stands. The body does not turn or slide before.</summary>
    public float Rise { get; set; }

    public Vector2 Shift { get; set; }

    // The place in the last picture.
    public Vector2? At { get; set; }

    /// <summary>The place of the last picture on a calm walk behind a menu.</summary>
    public Vector2? Calm { get; set; }

    public float? High { get; set; }

    public float Direction { get; set; }

    /// <summary>How much of a stranger is there, from 0 to 1. Fog of war takes a stranger away softly.</summary>
    public float Shown { get; set; }

    public Move Motion { get; set; }

    public Look? Look { get; set; }

    public (int Age, bool? IsWarm) Seen { get; set; }

    public float Progress { get; set; }

    /// <summary>The water over the ground at this body, in metres.</summary>
    public float Depth { get; set; }

    /// <summary>The body swims now.</summary>
    public bool Swims { get; set; }

    /// <summary>The height of the wet part of the clothes, and how wet it is: see <see cref="PersonView.WetTo"/>.</summary>
    public (float To, float Share) Wet { get; set; }
}
