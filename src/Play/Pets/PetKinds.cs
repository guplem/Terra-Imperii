namespace Terra.Play.Pets;

/// <summary>What the game knows of a kind of pet. The model has the same name as the kind.</summary>
/// <param name="IsCat">It lives as a cat and not as a dog.</param>
/// <param name="Walk">Up to this speed it walks, in metres of a second.</param>
/// <param name="Trot">Up to this speed it trots. Faster, it runs.</param>
/// <param name="Room">Half of its length in metres, for the place that it needs.</param>
/// <param name="Hand">From its middle to the feet of a person on one knee, whose hand is on its head. In metres.</param>
public sealed record PetKindRow(bool IsCat, float Walk, float Trot, float Room, float Hand);

/// <summary>One row for each kind of pet.</summary>
public static class PetKinds
{
    private static readonly Dictionary<PetKind, PetKindRow> Rows = new()
    {
        [PetKind.WatchDog] = new(false, 1.2f, 3.0f, 0.45f, 0.82f),
        [PetKind.HouseDog] = new(false, 0.7f, 2.6f, 0.22f, 0.60f),
        [PetKind.SlenderDog] = new(false, 1.4f, 3.6f, 0.45f, 0.80f),
        [PetKind.Cat] = new(true, 0.8f, 1.8f, 0.22f, 0.60f),
    };

    public static PetKindRow Of(PetKind kind) => Rows[kind];
}
