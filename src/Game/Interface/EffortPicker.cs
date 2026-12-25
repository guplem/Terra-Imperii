using Godot;
using Terra.Game.Play;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>A kind of work: less, normal or more.</summary>
internal sealed partial class EffortPicker : MarginContainer
{
    private readonly PlayState _play;
    private readonly BuildingType _type;
    private readonly Steps _steps = new();
    private Effort? _shown;

    public EffortPicker(PlayState play, BuildingType type)
    {
        (_play, _type) = (play, type);
        Style.Quiet(this);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddChild(_steps);
        Refresh();
    }

    public EffortPicker()
        : this(null!, default)
    {
    }

    public void Refresh()
    {
        if (_play is null || _play.EffortOf(_type) is var now && now == _shown)
        {
            return;
        }
        _shown = _play.EffortOf(_type);
        _steps.Set([.. EffortWords.All.Select(StepOf)], EffortWords.All.TakeWhile(effort => effort != _shown).Count());
    }

    private Step StepOf(Effort effort)
    {
        var texts = _play.Texts;
        return new(texts[$"effort.{effort}"], () => _play.Choose(_type, effort), $"Effort{_type}{effort}", () => new(
            $"{texts[$"building.{_type}"]}: {texts[$"effort.{effort}"]}",
            $"{EffortWords.Help(texts, _type, effort)} {texts["effort.everywhere"]}"));
    }
}
