using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>The questions that the other rules and the screen ask. What a city learned once, it knows for ever, also with no people.</summary>
public static class KnowledgeRules
{
    /// <summary>The knowledge of the city, or null before its first tick.</summary>
    public static CityKnowledge? Of(World world, int city = Ownership.FirstCity) => Find(world, city)?.Knowledge;

    public static bool Knows(World world, Piece piece, int city = Ownership.FirstCity) => Of(world, city)?.Knows(piece) == true;

    /// <summary>A teacher can explain it now: it is new, and all that it needs is known. See <see cref="CanLearn"/> for a city alone.</summary>
    public static bool IsNear(CityKnowledge known, BookRow row) => !known.Knows(row.Piece) && row.Needs.All(known.Knows);

    /// <summary>The pieces that the city can find alone and learn now.</summary>
    public static IEnumerable<BookRow> Near(World world, CityKnowledge known) =>
        Culture.PeopleOf(world, known.City).Book.Where(row => CanLearn(world, known, row));

    /// <summary>The same for a city with no teacher from outside: the stage of the piece must be open too.</summary>
    public static bool CanLearn(World world, CityKnowledge known, BookRow row) => IsNear(known, row) && !Sleepers.IsHidden(world, known.City, row.Piece);

    /// <summary>Says if the people of the city make this building, if its stage is open, and if they know how. A building of others needs its piece.</summary>
    public static Refusal Check(World world, Design design, int city)
    {
        var (type, people) = (design.Type, Culture.Of(world, city));
        var isOwn = design.People is null || design.People == people;
        if (isOwn && !PeopleKinds.Of(people).Builds(type))
        {
            return Refusal.NotOfThisPeople;
        }
        if (isOwn && !StageRules.IsOpen(world, design, city))
        {
            return Refusal.LaterStage;
        }

        if (Of(world, city) is not { } known)
        {
            // Before the first tick, nobody learned from others.
            return isOwn ? Refusal.None : Refusal.NotOfThisPeople;
        }
        var openers = Books.Openers(people, type, design.People ?? people);
        if (openers.Count == 0)
        {
            return isOwn ? Refusal.None : Refusal.NotOfThisPeople;
        }

        // Many ask this, so it takes no memory: a lambda would.
        for (var i = 0; i < openers.Count; i++)
        {
            if (known.Knows(openers[i].Piece))
            {
                return isOwn || StageRules.IsOpen(world, design, city) ? Refusal.None : Refusal.LaterStage;
            }
        }
        return Refusal.NotKnown;
    }

    /// <summary>
    /// The piece that the city still needs for this building, or null when it can build it. One piece is enough, so it is
    /// the one that comes first.
    /// </summary>
    public static PieceKind? Lacks(World world, Design design, int city = Ownership.FirstCity)
    {
        var people = Culture.Of(world, city);
        return Of(world, city) is not { } known || Check(world, design, city) != Refusal.NotKnown ? null
            : Books.Openers(people, design.Type, design.People ?? people).MaxBy(kind => Culture.PeopleOf(world, city).Row(kind.Piece) is { } row ? Headway.Of(world, known, row).Done * 100L / row.Number : -1);
    }

    /// <summary>Gives a city some pieces and all that they need. Only a prepared scene and a test do this, never the rules.</summary>
    public static void Teach(World world, IEnumerable<Piece> pieces, int city = Ownership.FirstCity)
    {
        if (Of(world, city) is not { } known)
        {
            return;
        }
        foreach (var piece in Books.WithNeeds(Culture.Of(world, city), pieces).Where(piece => !known.Knows(piece)))
        {
            Change(world, city, now => now.With(new(piece, Way.Old, world.Now, null)));
        }
    }

    internal static void Change(World world, int city, Func<CityKnowledge, CityKnowledge> change)
    {
        if (Find(world, city) is var (entity, known))
        {
            world.Set(entity, change(known));
        }
    }

    /// <summary>The order of the player: the school practices this, or it chooses alone with null.</summary>
    internal static Refusal Choose(World world, int city, Statistic? study)
    {
        if (Of(world, city) is not { } known || (study is { } statistic && !Practice.Open(world, known).Contains(statistic)))
        {
            return Refusal.WrongPlace;
        }
        Change(world, city, knowledge => knowledge with { Study = study });
        return Refusal.None;
    }

    // There is one for each city, so a list of two is faster than a table.
    private static (Entity Entity, CityKnowledge Knowledge)? Find(World world, int city)
    {
        var all = world.All<CityKnowledge>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.City == city)
            {
                return all[i];
            }
        }
        return null;
    }
}
