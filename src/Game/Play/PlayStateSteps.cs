using Godot;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

/// <summary>The orders with Shift, and what the selected person does one after another.</summary>
internal sealed partial class PlayState
{
    private (int Person, PersonNow Now)? _doing;

    /// <summary>The player holds Shift, so a right click adds an order after the others.</summary>
    public bool IsAdding
    {
        get => SmartClick.IsAdding;
        set => SmartClick.IsAdding = value;
    }

    /// <summary>The rows for the one person of ours who is selected. It is empty for everything else.</summary>
    public IReadOnlyList<StepRow> Steps { get; private set; } = [];

    /// <summary>Asks the rules again. The list and the numbers on the ground then show the same.</summary>
    public void LookAtSteps()
    {
        if (Selection.Items is not [var id] || Kind.Of(world, id) is not { IsPerson: true, IsForeign: false } || !world.Has<Needs>(new(id)))
        {
            (Steps, _doing) = ([], null);
            return;
        }
        if (_doing?.Person != id || world.Has<Sim.Actions.Doing>(new(id)))
        {
            // Between two actions there is a moment with none. The words of the last one stay then, so they do not blink.
            _doing = (id, PersonNow.Of(world, texts, id));
        }
        Steps = PersonSteps.Of(world, texts, clock.Waiting, id, _doing!.Value.Now);
    }

    public void DropStep(int step)
    {
        if (Selection.Items is [var id])
        {
            Give([new DropStep(id, step)]);
        }
    }

    // What the player clicked, at once or after the other orders.
    private void Obey(Response response, Vector2 place)
    {
        if (!IsAdding || !SmartClick.TakesTime(response))
        {
            Answer(response, place);
            return;
        }
        foreach (var order in SmartClick.AsSteps(response).Orders)
        {
            clock.Give(order);
        }
        Tutor.Gave(world, response.Orders);
        Tell(response.Answer, "step.later", place);
    }

    // The person goes on with the other orders, so the words name the person and the reason.
    private bool TellsStep(RefusedOrder refused)
    {
        if (refused.Order is not AddStep { Order: var step } || PersonOrders.Who(step) is not { } person || !world.Has<Citizen>(person))
        {
            return false;
        }
        var reason = texts[Response.KeyOf(refused.Reason)];
        Say(texts["step.left-out", PersonWords.Name(world, texts, person.Id), $"{char.ToLowerInvariant(reason[0])}{reason[1..]}"]);
        return true;
    }
}
