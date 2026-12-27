using Godot;
using Terra.Play.Pets;

namespace Terra.Game.Pets;

/// <summary>One pet of the picture, with its body and its mind.</summary>
internal sealed class LivingPet(Pet pet, PetBody body, PetMind mind)
{
    public Pet Pet { get; set; } = pet;

    public PetBody Body => body;

    public PetMind Mind => mind;

    public Vector3 Place => new(body.At.X, body.At.Y, body.At.Z);

    /// <summary>How much of it shows, from 0 to 1.</summary>
    public float Shown { get; set; }

    /// <summary>The same for the distance to the camera.</summary>
    public float Near { get; set; }

    /// <summary>The number of its body in the drawing, or -1 when it is far away.</summary>
    public int Slot { get; set; } = -1;

    /// <summary>The turn of its head to the left, in radians.</summary>
    public float Look { get; set; }

    /// <summary>Nobody saw it yet.</summary>
    public bool IsNew { get; set; }

    /// <summary>Its family is gone, so it goes too.</summary>
    public bool IsGone { get; set; }

    /// <summary>It has no way to its place. It goes away softly and comes back there.</summary>
    public bool IsLost { get; set; }
}
