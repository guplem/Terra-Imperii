using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Civilizations;

/// <summary>The table of the civilizations.</summary>
public static class CivilizationKinds
{
    // It waits for the first question, so it can read each other table of this class, in any order.
    private static readonly Lazy<IReadOnlyList<Civilization>> Ready = new(() => [.. Enum.GetValues<Civilization>().Where(civilization => Gaps(civilization).Count == 0)]);

    /// <summary>The civilizations that a player can choose. One with a gap waits, so a player never meets a gap.</summary>
    public static IReadOnlyList<Civilization> Offered => Ready.Value;

    /// <summary>
    /// The civilization of the next neighbor: one that this land has the least, so a player meets as many as possible. The
    /// number of the land decides, so the same land always has the same neighbors.
    /// </summary>
    /// <param name="there">The own civilization, and the ones of the neighbors before this one.</param>
    /// <param name="offered">The civilizations that a player can meet.</param>
    /// <param name="number">The number of the land.</param>
    public static Civilization NeighborOf(IReadOnlyList<Civilization> there, IReadOnlyList<Civilization> offered, ulong number)
    {
        var least = offered.Min(each => there.Count(other => other == each));
        Civilization[] rare = [.. offered.Where(each => there.Count(other => other == each) == least)];
        return rare[number % (ulong)rare.Length];
    }

    /// <summary>The sentences that name grain, although each people has its own crop. The mill and its words are only for grain.</summary>
    public static IReadOnlyList<string> CropWords { get; } =
    [
        "about.Farm", "about.FieldChest", "goes.Harvest", "does.Harvest", "hand.Harvest", "hand.grows", "state.farm-ripe", "state.farm-grows",
        "gain.Barn", "home.pantry.help", "top.food.help", "life.why.no-farm", "statistic.SacksHarvested", "statistic.SacksHarvested.help",
    ];

    /// <summary>The definition as it is, with its gaps.</summary>
    public static CivilizationKind Of(Civilization civilization) => civilization switch
    {
        Civilization.Rome => Rome.Kind,
        Civilization.Egypt => Egypt.Kind,
        _ => throw new ArgumentOutOfRangeException(nameof(civilization), civilization, "It has no definition."),
    };

    /// <summary>The definition for the screen. The Roman thing stands in each gap, so an unfinished one can already run.</summary>
    public static CivilizationKind Filled(Civilization civilization)
    {
        var (own, rome) = (Of(civilization), Rome.Kind);
        return own with
        {
            Models = new Dictionary<BuildingType, string>([.. own.Models, .. own.Borrowed, .. rome.Models.Where(item => !own.Models.ContainsKey(item.Key) && !own.Borrowed.ContainsKey(item.Key))]),
            Music = own.Music ?? rome.Music,
            Grave = own.Grave ?? rome.Grave,
            Cities = own.Cities ?? rome.Cities,
            Clothes = own.Clothes ?? rome.Clothes,
            Palette = own.Palette ?? rome.Palette,
            Frame = own.Frame ?? rome.Frame,
            Map = own.Map ?? rome.Map,
            Horn = own.Horn ?? rome.Horn,
        };
    }

    /// <summary>What it still lacks, such as "model.Mill". A road needs no model: the ground shows it.</summary>
    public static IReadOnlyList<string> Gaps(Civilization civilization) =>
        [.. Gaps(Of(civilization), PeopleKinds.Of(civilization)), .. WordGaps(civilization, GoodKinds.CropOf(civilization))];

    /// <summary>The words that a people still needs in some language, when its fields give another crop than grain.</summary>
    public static IReadOnlyList<string> WordGaps(Civilization civilization, Good crop) => crop == Good.Grain ? []
        : [.. CropWords.Select(key => $"{key}@{civilization}").Where(key => Texts.Languages.Any(language => !Texts.Load(language).Has(key))).Select(key => $"word.{key}")];

    public static IReadOnlyList<string> Gaps(CivilizationKind kind, PeopleKind people)
    {
        (string Name, object? Part)[] parts =
            [("music", kind.Music), ("grave", kind.Grave), ("cities", kind.Cities), ("clothes", kind.Clothes), ("palette", kind.Palette), ("frame", kind.Frame), ("map", kind.Map), ("horn", kind.Horn)];
        return
        [
            .. people.Buildings.Where(type => !BuildingKinds.IsOpen(type) && !kind.Models.ContainsKey(type)).Select(type => $"model.{type}"),
            .. parts.Where(part => part.Part is null).Select(part => part.Name),
            .. kind.SpecialGoods.Where(good => !Enum.GetNames<Good>().Contains(good)).Select(good => $"good.{good}"),
            .. kind.SpecialKnowledge.Where(piece => !Enum.GetNames<Piece>().Contains(piece)).Select(knowledge => $"knowledge.{knowledge}"),
        ];
    }
}
