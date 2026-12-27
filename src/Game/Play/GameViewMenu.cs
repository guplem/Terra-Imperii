using Godot;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Loading;
using Terra.Play.Time;
using Terra.Sim;

namespace Terra.Game.Play;

/// <summary>
/// The city behind the start menu. Its rules stand still, and only the picture lives. The menu adds the play in small steps
/// while the player reads. "Continue" then only shows it.
/// </summary>
public sealed partial class GameView
{
    private readonly List<(Node Part, ProcessModeEnum Mode, bool IsShown)> _asleep = [];
    private readonly long _firstTick = start.World.Now;
    private Task<CalmWalk>? _walks;

    /// <summary>The player has the panels and the controls.</summary>
    internal bool IsPlayed => _isPlayed;

    private bool _isPlayed;

    /// <summary>The city is on the screen. A city that waits for "Continue" only finds its calm walks.</summary>
    internal void Open()
    {
        if (!start.Waits)
        {
            _clock.Release();
            return;
        }
        _walks = Closing.Work(() => new CalmWalk(_clock.Whole, GameRules.Systems()));
    }

    /// <summary>The city waits for "Continue".</summary>
    internal bool Waits => start.Waits;

    /// <summary>"Continue" with this save needs no other scene. A newer or a changed file needs one.</summary>
    internal bool IsCityOf(string save) => start is { Waits: true, File: { } file } && file.Path == save && file.IsThere;

    /// <summary>Adds the play behind the menu. It takes no click and no key, and nobody sees it.</summary>
    internal IEnumerable<WorkStep> Prepare()
    {
        var before = GetChildCount();
        using var steps = AddPlay().GetEnumerator();
        while (true)
        {
            // Each step finds the parts as in a normal game. No picture comes between the two.
            WakeAll();
            bool goesOn;
            try
            {
                goesOn = steps.MoveNext();
            }
            finally
            {
                Sleep(before);
            }
            if (!goesOn)
            {
                yield break;
            }
            yield return steps.Current;
        }
    }

    /// <summary>The player goes on with the city. All of <see cref="Prepare"/> is done.</summary>
    internal void Begin()
    {
        WakeAll();
        GetChildren().OfType<PlayInterface>().Single().ComeIn();
        _isPlayed = true;
        _people.EndCalm();
        if (start.Header.Speed == 0)
        {
            _clock.IsPaused = true;
        }
        else
        {
            _clock.Speed = start.Header.Speed;
        }
        _clock.Release();
    }

    private void PassCalm(double delta)
    {
        if (_walks is not { IsCompletedSuccessfully: true } walks)
        {
            return;
        }
        if (_isPlayed)
        {
            // A quick player begins before the walks are there.
            walks.Result.End();
        }
        walks.Result.Pass(delta);
        _people.Walks = (walks.Result, Ticks - _firstTick);
    }

    private void WakeAll()
    {
        foreach (var (part, mode, isShown) in _asleep)
        {
            part.ProcessMode = mode;
            Show(part, isShown);
        }
        _asleep.Clear();
    }

    private void Sleep(int before)
    {
        foreach (var part in GetChildren().Skip(before))
        {
            _asleep.Add((part, part.ProcessMode, part is Node3D { Visible: true } or CanvasLayer { Visible: true }));
            part.ProcessMode = ProcessModeEnum.Disabled;
            Show(part, false);
        }
    }

    private static void Show(Node part, bool isShown)
    {
        if (part is Node3D thing)
        {
            thing.Visible = isShown;
        }
        else if (part is CanvasLayer layer)
        {
            layer.Visible = isShown;
        }
    }
}
