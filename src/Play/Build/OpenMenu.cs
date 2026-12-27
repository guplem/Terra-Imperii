using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Play.Build;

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
        Better = BuildMenu.BetterThan(world, type) is { } better && StageRules.IsOpen(world, StageRules.Of(world, better)) ? better : null;
        if (Better is { } next)
        {
            Show(next);
            return;
        }
        Type = BuildMenu.CellOf(type)?.Type ?? default;
        Stage = BuildMenu.IsEmpty(world, Type, Stage) ? BuildMenu.FirstStage(world, Type) ?? Stage : Stage;
    }

    private void Show(Design design)
    {
        Type = BuildMenu.CellOf(design)?.Type ?? default;
        Stage = BuildMenu.Shown(world, Type, _own).Any(entry => entry.Design == design) ? _own : StageRules.Of(world, design);
    }

    private static int Around(int number, int count) => ((number % count) + count) % count;
}
