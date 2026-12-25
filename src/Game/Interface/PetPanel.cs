using Godot;
using Terra.Play.Pets;
using Terra.Sim.Citizens;

namespace Terra.Game.Interface;

/// <summary>The panel of a dog or a cat, and its line on the card of a home.</summary>
internal sealed partial class SelectionPanel
{
    private const float PetWide = 236;

    // It has a name, a family and something to do. It has no needs, because it is only a picture.
    private HBoxContainer Pet(int id)
    {
        var first = PetList.Find(World, id)!;
        Pet Now() => PetList.Find(World, id) ?? first;
        var faces = Style.Row(4);
        foreach (var owner in first.Owners.Where(World.Has<Citizen>).Take(MostRelatives))
        {
            faces.AddChild(Face(owner.Id, 38));
        }
        return Card(
            _studio.Of(first.Kind),
            () => first.Name,
            () => _play.Pets.Find(id) is { } pet ? PetWords.Doing(World, Texts, pet.Body.Habit.Act, (pet.Mind as DogMind)?.Friend ?? 0, pet.Mind.IsHigh, pet.Mind.IsAnswering) : "",
            PetWide,
            Live(Style.Paragraph("", PetWide, Style.Body, Style.SoftInk), () => PetWords.Kind(Texts, first)),
            Live(Style.Paragraph("", PetWide, Style.Body, Style.SoftInk), () => PetWords.Family(World, Texts, Now())),
            faces);
    }

    // The picture of each pet with its name. A click selects it. A family without a pet has no line.
    private VBoxContainer PetsOf(Func<IReadOnlyList<Pet>> find)
    {
        var rows = Style.Column(4);
        int[] before = [];
        _live.Add(() =>
        {
            var pets = find();
            rows.Visible = pets.Count > 0;
            if (pets.Select(pet => pet.Id).SequenceEqual(before))
            {
                return;
            }
            before = [.. pets.Select(pet => pet.Id)];
            Style.Clear(rows);
            foreach (var pet in pets)
            {
                rows.AddChild(Style.Row(6, Face(pet.Id, 38), Style.Text(PetWords.Title(Texts, pet), Style.Body, Style.SoftInk)));
            }
        });
        return rows;
    }
}
