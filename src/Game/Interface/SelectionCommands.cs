using Godot;
using Terra.Game.Play;
using Terra.Play.Keys;
using Terra.Play.Orders;
using Terra.Play.Selections;

namespace Terra.Game.Interface;

/// <summary>The last row of the panel: what the player can do with the selection.</summary>
internal sealed partial class SelectionPanel
{
    // A person has up to eight commands, and a building has at most six.
    private const float PersonWide = 56;
    private const float ThingWide = 66;

    private readonly Dictionary<Command, CommandButton> _commands = [];
    private CommandRow? _row;
    private string _line = "";

    // The same width for each selection, so nothing moves when another one comes.
    private VBoxContainer WithCommands(Control what)
    {
        _row = new CommandRow { CustomMinimumSize = new(CommandRow.Room, 0) };
        _line = "";
        ShowCommands();
        return Style.Column(5, what, new PartLine(), _row);
    }

    private void ShowCommands()
    {
        if (_row is null || !IsInstanceValid(_row))
        {
            return;
        }
        var selected = _play.Selection.Active(World);
        var line = CommandLine.Of(World, _play.Offered, selected);
        var walks = _play.Following.Words(World, Texts, selected).Title == Texts["command.Follow"];
        var shape = $"{string.Join(',', line.Commands)}|{line.Last}|{walks}";
        if (shape != _line)
        {
            _line = shape;
            _commands.Clear();
            var wide = selected.Any(id => Kind.Of(World, id).IsPerson) ? PersonWide : ThingWide;
            CommandButton Make(Command command)
            {
                // The same key leads to a place, or stays with somebody who walks.
                var name = command == Command.Center && walks ? "Follow" : $"{command}";
                return _commands[command] = new(Enum.Parse<Sign>(name), Texts[$"verb.{name}"], "", () => _play.Do(command), wide, CommandLine.IsLoss(command))
                {
                    Name = $"Command{command}",
                    Tip = () => TipOf(command),
                };
            }
            _row.Set([.. line.Commands.Select(Make)], line.Last is { } last ? Make(last) : null);
        }
        foreach (var (command, button) in _commands)
        {
            button.KeyName = KeyOf(command);
            button.IsOff = !line.CanUse(command);
            button.IsActive = command switch
            {
                Command.GiveWork => _play.Mode == Mode.GivingWork,
                Command.Attack => _play.Mode == Mode.Attacking,
                Command.Replace => _play.Mode == Mode.Replacing,
                Command.Center => _play.IsFollowOn,
                _ => CommandOrders.IsOn(World, command, selected),
            };
        }
    }

    // The menu of buildings has the letters while it is open.
    private string KeyOf(Command command) => _play.HasMenu ? "" : Texts.KeyOf(KeyActions.Of(command));

    private Tip TipOf(Command command)
    {
        if (command == Command.ShowWorkers && !_play.Offered.Contains(command))
        {
            return new(Texts["command.ShowWorkers"], Texts["command.ShowWorkers.none"], Key: KeyOf(command));
        }
        var (title, body) = command == Command.Center
            ? _play.Following.Words(World, Texts, _play.Selection.Active(World))
            : (Texts[$"command.{command}"], Texts[$"command.{command}.help"]);
        return new(title, body, Key: KeyOf(command));
    }

    // Nothing is selected, but the camera still goes with somebody.
    private Label Followed() => Live(Style.Paragraph("", CommandRow.Room, Style.Part, Style.TerracottaDark, true), () => _play.Following.Name(World, Texts));

    // The key of a command was pressed, so its button moves too.
    private void Flash(KeyAction action)
    {
        foreach (var (command, button) in _commands)
        {
            if (KeyActions.Of(command) == action && IsInstanceValid(button))
            {
                button.Flash();
            }
        }
    }
}
