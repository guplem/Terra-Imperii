using Godot;
using Terra.Play.Pets;
using Terra.Sim.Citizens;

namespace Terra.Game.Interface;

/// <summary>The panel of a dog or a cat, and its line on the card of a home.</summary>
internal sealed partial class SelectionPanel
{
    // It has a name, a family and something to do. It has no needs, because it is only a picture.
    private VBoxContainer Pet(int id)
    {
        var first = PetList.Find(World, id)!;
        Pet Now() => PetList.Find(World, id) ?? first;
        var faces = Style.Row(5);
        foreach (var owner in first.Owners.Where(World.Has<Citizen>).Take(MostRelatives))
        {
            faces.AddChild(Face(owner.Id, Tile.Side, isAtWork: false));
        }
        return Card(
            id, _studio.Of(first.Kind), () => first.Name,
            () => new(_play.Pets.Find(id) is { } pet ? PetWords.Doing(World, Texts, pet.Body.Habit.Act, (pet.Mind as DogMind)?.Friend ?? 0, pet.Mind.IsHigh, pet.Mind.IsAnswering) : "", More: $"{PetWords.Kind(Texts, first)}. {PetWords.Family(World, Texts, Now())}"),
            null, null, faces);
    }
}
