using Godot;
using Terra.Game.Play;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>How important a kind of work is: low, normal or high.</summary>
internal sealed partial class ImportancePicker : MarginContainer
{
    private readonly PlayState _play;
    private readonly BuildingType _type;
    private readonly Steps _steps = new();
    private Importance? _shown;

    public ImportancePicker(PlayState play, BuildingType type)
    {
        (_play, _type) = (play, type);
        Style.Quiet(this);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddChild(_steps);
        Refresh();
    }

    public ImportancePicker()
        : this(null!, default)
    {
    }

    public void Refresh()
    {
        if (_play is null || _play.ImportanceOf(_type) is var now && now == _shown)
        {
            return;
        }
        _shown = _play.ImportanceOf(_type);
        _steps.Set([.. ImportanceWords.All.Select(StepOf)], ImportanceWords.All.TakeWhile(importance => importance != _shown).Count());
    }

    private Step StepOf(Importance importance)
    {
        var texts = _play.Texts;
        return new(texts[$"importance.{importance}"], () => _play.Choose(_type, importance), $"Importance{_type}{importance}", () => new(
            $"{texts[$"building.{_type}"]}: {texts[$"importance.{importance}"]}",
            $"{ImportanceWords.Help(_play.World, texts, _type, importance)} {texts["importance.everywhere"]}"));
    }
}
