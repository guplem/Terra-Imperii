using Godot;
using Terra.Game.Curtains;
using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>
/// The mouse over the world. Left selects and builds, right gives the sensible order. The panels get each click first,
/// so a click on a button never reaches the world.
/// </summary>
internal sealed partial class Controls(PlayState play, Pointer pointer, Placer placer, Marks marks) : Node
{
    // A shorter move of the mouse is a click with a hand that is not still.
    private const float LeastDrag = 7;
    private const float EdgeOfScreen = 3;

    /// <summary>Who holds the right button for this time, in seconds, sees all actions of the place.</summary>
    private const double Hold = 0.25;

    private Vector2 _mouse;
    private Vector2? _leftFrom;
    private Vector2? _rightFrom;
    private double _held;

    // The list opened below this press, so its end can already choose a row.
    private bool _isChoosing;
    private bool _isOverWorld;
    private bool _hasMouse;

    /// <summary>The box that the player draws now, or null.</summary>
    public Rect2? Box => _leftFrom is { } from && play.Mode == Mode.Normal && from.DistanceTo(_mouse) >= LeastDrag
        ? new Rect2(from, _mouse - from).Abs()
        : null;

    public Aim Aim { get; private set; }

    /// <summary>The row of the open list at a place of the screen, or -1.</summary>
    public Func<Vector2, int> RowAt { get; set; } = _ => -1;

    /// <summary>The open list is at this place of the screen.</summary>
    public Func<Vector2, bool> IsOverList { get; set; } = _ => false;

    /// <summary>The place of the pointer on the screen.</summary>
    public Vector2 Mouse => _mouse;

    public bool IsOverWorld => _isOverWorld;

    private Vector2 Ground => new(Aim.Ground.X, Aim.Ground.Z);

    // Every move, also over a panel. The place of the system mouse is not enough, because a test moves only events.
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
        {
            _hasMouse = true;
            _mouse = mouse.Position;
        }
        if (play.Deeds.IsOpen && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } && !IsOverList(_mouse))
        {
            // A click beside the list only closes it. A click on a panel also does its work.
            play.Deeds.Close();
            if (IsWorldAtMouse())
            {
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right } && !_isChoosing && !IsWorldAtMouse())
        {
            // The player let go over a panel, and the world does not hear that.
            _rightFrom = null;
        }
        if (_isChoosing && @event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right })
        {
            // The press began over the world, so the list does not hear its end.
            (_isChoosing, _rightFrom) = (false, null);
            play.ChooseDeed(RowAt(_mouse));
            GetViewport().SetInputAsHandled();
        }
        if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } && !IsWorldAtMouse())
        {
            // The player let go over a panel. A box still counts.
            Release(Input.IsKeyPressed(Key.Shift));
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        Look();
        switch (click)
        {
            case { ButtonIndex: MouseButton.Left, Pressed: true }:
                Press(click);
                break;
            case { ButtonIndex: MouseButton.Left }:
                Release(click.ShiftPressed);
                break;
            case { ButtonIndex: MouseButton.Right, Pressed: true }:
                (_rightFrom, _held) = (click.Position, 0);
                break;
            case { ButtonIndex: MouseButton.Right } when _rightFrom is { } from:
                _rightFrom = null;
                if (from.DistanceTo(click.Position) < LeastDrag * 2)
                {
                    play.IsAdding = click.ShiftPressed;
                    Order();
                }
                break;
            case { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true, CtrlPressed: true } when play.Mode == Mode.Placing:
                placer.Turn(click.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    public override void _Notification(int what)
    {
        if (what == (int)NotificationApplicationFocusOut)
        {
            // Another window gets the end of this press.
            (_rightFrom, _isChoosing) = (null, false);
        }
    }

    public override void _Process(double delta)
    {
        if (play.Mode == Mode.Leading)
        {
            marks.Hover = play.City.Hovered = 0;
            marks.Touched = [];
            play.Foresee(null, delta);
            return;
        }
        _isOverWorld = _hasMouse && IsWorldAtMouse();
        play.IsAdding = Input.IsKeyPressed(Key.Shift);
        Look();
        var isAiming = _isOverWorld && Box is null && play.Mode is Mode.Normal or Mode.GivingWork or Mode.Attacking or Mode.Bringing && !play.Deeds.IsOpen;
        play.Foresee(_isOverWorld && Box is null && !Passage.IsBusy ? Aim : null, delta);
        marks.Touched = play.Foreseen?.Deed.Touched ?? [];
        Wait(delta);
        marks.Hover = isAiming && !IsRoad(Aim.Target) ? Aim.Target : 0;
        play.City.Hovered = marks.Hover;
        if (_isOverWorld)
        {
            placer.MoveTo(Ground);
        }
        Push((float)delta);
        Input.SetDefaultCursorShape(play.Mode switch
        {
            Mode.GivingWork or Mode.Attacking or Mode.Bringing => Input.CursorShape.PointingHand,
            Mode.Placing => Input.CursorShape.Cross,
            _ => Input.CursorShape.Arrow,
        });
    }

    /// <summary>Stops the box or the drag of this moment. It is true when there was one.</summary>
    public bool Cancel()
    {
        if (play.Deeds.IsOpen)
        {
            play.Deeds.Back();
            return true;
        }
        var had = placer.IsDragging || Box is not null;
        _leftFrom = null;
        placer.End();
        return had;
    }

    private void Press(InputEventMouseButton click)
    {
        if (click.DoubleClick && play.Mode == Mode.Normal && Aim.Target != 0)
        {
            var screen = GetViewport().GetVisibleRect();
            play.Selection.SameKind(play.World, Aim.Target, pointer.In(Camera, screen), click.ShiftPressed);
            _leftFrom = null;
            return;
        }
        _leftFrom = click.Position;
        if (play.Mode == Mode.Placing && Placer.HasDrag(play.Type))
        {
            placer.Begin(Ground);
        }
    }

    private void Release(bool isShift)
    {
        if (_leftFrom is null)
        {
            return;
        }
        var box = Box;
        _leftFrom = null;
        switch (play.Mode)
        {
            case Mode.Placing:
                Build(isShift);
                break;
            case Mode.GivingWork or Mode.Attacking or Mode.Bringing:
                play.IsAdding = isShift;
                play.Order(Aim);
                break;
            default:
                if (box is { } area)
                {
                    play.Selection.Box(play.World, pointer.In(Camera, area), isShift);
                }
                else
                {
                    play.Selection.Click(IsRoad(Aim.Target) && isShift ? 0 : Aim.Target, isShift, Aim.Below);
                }
                break;
        }
    }

    private void Build(bool keeps)
    {
        // The last move can be newer than the picture of the building.
        placer.MoveTo(Ground);
        placer._Process(0);
        if (placer.Draft is not { } draft)
        {
            return;
        }
        var fits = draft.Fits;
        play.Build(draft, placer.Middle);
        placer.End();
        if (fits && !keeps)
        {
            play.SetMode(Mode.Normal);
        }
    }

    private void Order()
    {
        // Where people choose a place, the words say what a click does, and that is true for both
        // buttons. In "Attack" the right button still leaves the mode, so nobody begins a fight by mistake.
        if (play.Mode is not (Mode.Normal or Mode.Menu or Mode.GivingWork or Mode.Bringing))
        {
            if (!Cancel())
            {
                play.SetMode(Mode.Normal);
            }
            return;
        }
        play.Order(Aim);
    }

    // A long press opens the list of all actions. A hand that moves wants something else.
    private void Wait(double delta)
    {
        if (!Input.IsMouseButtonPressed(MouseButton.Right))
        {
            // Something took the end of the press away. The end that comes to the world is before this picture.
            (_rightFrom, _isChoosing) = (null, false);
        }
        if (_rightFrom is not { } from || _isChoosing || play.Mode is not (Mode.Normal or Mode.Menu))
        {
            return;
        }
        _held += delta;
        if (_held >= Hold && from.DistanceTo(_mouse) < LeastDrag * 2)
        {
            _isChoosing = play.OpenDeeds(Aim);
            _held = _isChoosing ? 0 : double.NegativeInfinity;
        }
    }

    private void Look() => Aim = pointer.At(Camera, _mouse);

    private bool IsRoad(int target) => Kind.Of(play.World, target) is { IsBuilt: true, Role: Role.Road or Role.Canal };

    private Camera3D Camera => GetViewport().GetCamera3D();

    // Nothing of the interface is below the mouse.
    private bool IsWorldAtMouse() => GetViewport().GuiGetHoveredControl() is null;

    // As in other strategy games, the edge of the screen moves the camera.
    private void Push(float seconds)
    {
        var size = GetViewport().GetVisibleRect().Size;
        if (Passage.IsBusy || !_hasMouse || !DisplayServer.WindowIsFocused() || DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed)
        {
            return;
        }
        var way = new Vector2(
            (_mouse.X >= size.X - EdgeOfScreen ? 1 : 0) - (_mouse.X <= EdgeOfScreen ? 1 : 0),
            (_mouse.Y >= size.Y - EdgeOfScreen ? 1 : 0) - (_mouse.Y <= EdgeOfScreen ? 1 : 0));
        if (way != Vector2.Zero)
        {
            play.Camera.Push(way, seconds);
        }
    }
}
