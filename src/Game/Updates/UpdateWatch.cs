using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Panels;
using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// The part of a page that follows a new version: the bar of the download, and its numbers. It asks for the page again when
/// something else changed.
/// </summary>
internal sealed partial class UpdateWatch : VBoxContainer
{
    private const long Megabyte = 1_000_000;
    private const int Parts = 1000;
    private readonly UpdateDesk? _desk;
    private readonly Action _again;
    private readonly (UpdateStep, bool, bool, bool) _seen;
    private readonly Meter _bar = new(null, hasNumber: false);
    private readonly Label _number = Style.Text("", Style.Body, Style.SoftInk);

    /// <param name="desk">What it follows.</param>
    /// <param name="hasBar">It shows the download.</param>
    /// <param name="again">Shows the page again.</param>
    public UpdateWatch(UpdateDesk? desk, bool hasBar, Action again)
    {
        (_desk, _again) = (desk, again);
        _seen = Now;
        Visible = hasBar;
        AddChild(_bar);
        AddChild(_number);
        Fill();
    }

    public UpdateWatch()
        : this(null, false, () => { })
    {
    }

    private (UpdateStep, bool, bool, bool) Now => _desk is null ? default : (_desk.State.Step, _desk.HasFailed, _desk.IsWanted, _desk.IsChecking);

    public override void _Process(double delta)
    {
        if (Now != _seen)
        {
            SetProcess(false);
            _again();
            return;
        }
        Fill();
    }

    private void Fill()
    {
        if (_desk?.State is not { } state)
        {
            return;
        }
        _bar.Set(new(state.Whole > 0 ? (int)(state.Done * Parts / state.Whole) : 0, Parts));
        _number.Text = state.Step == UpdateStep.Unpacks ? Language.Texts["update.unpacks"]
            : state.Whole > 0 ? Language.Texts["update.loads", state.Done / Megabyte, state.Whole / Megabyte]
            : Language.Texts["update.begins"];
    }
}
