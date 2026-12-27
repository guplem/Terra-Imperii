using Godot;
using Terra.Game.Goods;

namespace Terra.Game.Transport;

/// <summary>A place for goods on a carrier, in metres: the floor of a cart, or one of the two baskets of a donkey.</summary>
/// <param name="Long">Along the way.</param>
/// <param name="Wide">Between the boards.</param>
/// <param name="Floor">The top of its floor, over the ground.</param>
/// <param name="Middle">Its middle, before the middle of the carrier.</param>
/// <param name="Size">The goods of a pile are large, so that people see them from above. Here they are smaller.</param>
/// <param name="Logs">How the logs lie. They are longer than a basket, so they need their own form.</param>
/// <param name="Aside">Its middle, to the left of the carrier.</param>
internal sealed record Bed(float Long, float Wide, float Floor, float Middle, float Size, Form Logs, float Aside = 0)
{
    /// <summary>From the space of a stack to the one of the carrier. The logs lie along the way.</summary>
    public Transform3D Place { get; } = new(new Basis(Vector3.Up, -Mathf.Pi / 2).Scaled(Vector3.One * Size), new(Aside, Floor, Middle));
}

/// <summary>How the goods lie on a carrier. A good that has no room in two layers gets pieces with more units.</summary>
internal static class CartLoad
{
    /// <summary>The bed of the hand cart. Its middle is a little behind the wheels, so the poles are light in the hands.</summary>
    public static readonly Bed Hand = new(1.36f, 1.0f, 0.62f, -0.06f, 0.8f, new(4, 1, 3));

    /// <param name="look">The form of the good.</param>
    /// <param name="most">The units of the good that must fit.</param>
    /// <param name="bed">Where they lie.</param>
    public static Form FormOf(GoodLook look, int most, Bed bed)
    {
        var size = look.Size * bed.Size;
        var form = look.Heap == Heap.Logs ? bed.Logs
            : new Form(Math.Max(1, (int)(bed.Long / size.X)), Math.Max(1, (int)(bed.Wide / size.Z)), size.Y < 0.1f ? 6 : 2);
        var room = Stacks.Most(look, form);
        return room >= most ? form : form with { Units = Stacks.PieceUnits(look, form) * (int)Math.Ceiling((double)most / room) };
    }

    /// <summary>The place of each piece. With two baskets, both sides have about the same weight.</summary>
    public static Transform3D[] Places(GoodLook look, int amount, int seed, int most, params IReadOnlyList<Bed> beds) =>
        [.. beds.SelectMany((bed, i) => Stacks.Of(look, (amount + beds.Count - 1 - i) / beds.Count, seed + i, FormOf(look, (most + beds.Count - 1) / beds.Count, bed)).Select(unit => bed.Place * unit.Place))];
}
