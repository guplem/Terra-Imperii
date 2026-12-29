using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Build;

/// <summary>What the button of a building tells beside its picture.</summary>
/// <param name="IsLocked">The city lacks a piece of knowledge. Only then the button is gray.</param>
/// <param name="Lacks">A material that the city never had. The player can build anyway, and the site waits for it.</param>
/// <param name="IsBetter">The replace tool offers it first.</param>
public readonly record struct MenuMarks(bool IsLocked, Good? Lacks, bool IsBetter);

/// <summary>
/// The place of the player in the menu of buildings. It opens at the first type each time, so that the fingers learn it. The
/// stage stays as the player left it.
/// </summary>
public sealed class OpenMenu(World world)
{
    // The stage of the player. A building in the hand and the replace tool can show another one for that moment.
    private int _own;

    /// <summary>The open tab.</summary>
    public MenuType Type { get; private set; }

    /// <summary>The number of the open stage.</summary>
    public int Stage { get; private set; }

    /// <summary>The replace tool offers this building first: the next better one for the same job. Else it is null.</summary>
    public BuildingType? Better { get; private set; }

    /// <summary>The stage that a save keeps.</summary>
    public int Saved
    {
        get => _own;
        set => Stage = _own = StageRules.IsOpen(world, value) ? value : 0;
    }

    public IReadOnlyList<CityStage> Stages => Culture.PeopleOf(world).Stages;

    /// <summary>The buildings of the open page.</summary>
    public IReadOnlyList<(char Key, Design Design)> Shown => BuildMenu.Shown(world, Type, Stage);

    /// <summary>What the button of this building tells beside its picture.</summary>
    public MenuMarks MarksOf(Design design) => new(
        KnowledgeRules.Check(world, design, Ownership.FirstCity) == Refusal.NotKnown, BuildMenu.LacksMaterial(world, design), Better == design.Type && design.People is null);

    /// <summary>The menu begins again at the first type.</summary>
    public void Open() => (Type, Stage, Better) = (default, _own, null);

    /// <summary>A click on a tab. A type with nothing in this stage does not open.</summary>
    public void TakeType(MenuType type) => Type = BuildMenu.IsEmpty(world, type, Stage) ? Type : type;

    /// <summary>A click on a stage. When it has nothing of the open type, the first type comes.</summary>
    public void TakeStage(int stage)
    {
        if (StageRules.IsOpen(world, stage))
        {
            Stage = _own = stage;
            Type = BuildMenu.IsEmpty(world, Type, stage) ? default : Type;
        }
    }

    /// <summary>The next tab with a building, or the one before with -1. After the last one comes the first one.</summary>
    public void NextType(int step)
    {
        var count = Enum.GetValues<MenuType>().Length;
        Type = Enumerable.Range(1, count).Select(more => (MenuType)Around((int)Type + (more * step), count)).First(type => type == Type || !BuildMenu.IsEmpty(world, type, Stage));
    }

    /// <summary>The next open stage, or the one before with -1.</summary>
    public void NextStage(int step) =>
        TakeStage(Enumerable.Range(1, Stages.Count).Select(more => Around(Stage + (more * step), Stages.Count)).First(stage => stage == Stage || StageRules.IsOpen(world, stage)));

    /// <summary>The page of a building in the hand. A goal or a notice can give one of another stage.</summary>
    public void Hold(Design design)
    {
        Better = null;
        Show(design);
    }

    /// <summary>The page with the next better version of a building that stands. The best one shows its own type.</summary>
    public void Replace(BuildingType type)
    {
        Stage = _own;
        Better = BuildMenu.BetterThan(world, type) is { } better && Replacing.CanBecome(type, better) && StageRules.IsOpen(world, StageRules.Of(world, better)) ? better : null;
        if (Better is { } next)
        {
            Show(next);
            return;
        }
        Type = BuildMenu.CellOf(type)?.Type ?? default;
        if (BuildMenu.IsEmpty(world, Type, Stage))
        {
            // An old building can stand in a city whose menu does not have its type yet.
            var first = BuildMenu.FirstStage(world, Type) is { } stage && StageRules.IsOpen(world, stage) ? stage : (int?)null;
            (Type, Stage) = first is { } open ? (Type, open) : (default, Stage);
        }
    }

    private void Show(Design design)
    {
        Type = BuildMenu.CellOf(design)?.Type ?? default;

        // A goal can have opened another stage. The page must not turn below the mouse.
        bool IsOn(int stage) => BuildMenu.Shown(world, Type, stage).Any(entry => entry.Design == design);
        Stage = IsOn(Stage) ? Stage : IsOn(_own) ? _own : Math.Min(StageRules.Of(world, design), StageRules.Last(world));
    }

    private static int Around(int number, int count) => ((number % count) + count) % count;
}
