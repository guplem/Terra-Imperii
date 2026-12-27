using System.Globalization;
using Godot;
using Terra.Game.Pets;
using Terra.Play.Pets;

namespace Terra.Game.Play;

/// <summary>The dogs and the cats that the robot sees.</summary>
internal sealed partial class Robot
{
    // `pet`, `pet:Cat`, `pet:high` for one on a wall, `pet:low` for one that rests on the land, `pet:friend` for a dog with its person, `pet:open` for one that is not
    // in its home, `pet:home` for one at its fire, or `pet:Wash` for what it does. Several words after each other must all be true.
    private LivingPet? PetOf(string[] parts) => play.Pets.All.FirstOrDefault(pet => parts.Skip(1).All(word => word switch
    {
        "high" => pet.Mind.IsHigh,
        "low" => pet.Mind.IsNear && !pet.Mind.IsInside && !pet.Body.Goes,
        "friend" => (pet.Mind as DogMind)?.Friend > 0,
        "goes" => pet.Body.Goes,
        "open" => !pet.Mind.IsInside,
        "home" => pet.Mind.IsInside,
        _ => $"{pet.Pet.Kind}" == word || $"{pet.Body.Habit.Act}" == word,
    }));

    private Vector2 PlaceOfPet(string[] parts)
    {
        var place = (PetOf(parts) ?? throw new InvalidOperationException($"No pet is \"{string.Join(':', parts)}\".")).Place;
        _floor = place.Y;
        return new(place.X, place.Z);
    }

    // The body on the screen can stand beside the place of the rules, so the click goes there.
    private Vector2 FriendOfDog()
    {
        var feet = play.Pets.All.Select(pet => shown((pet.Mind as DogMind)?.Friend ?? 0)).First(place => place is not null)!.Value;
        _floor = feet.Y;
        return new(feet.X, feet.Z);
    }

    private void TellPets()
    {
        foreach (var pet in play.Pets.All)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROBOT   {pet.Pet.Kind} {pet.Pet.Name} at {pet.Place}, {pet.Body.Habit.Act}, friend {(pet.Mind as DogMind)?.Friend ?? 0}, high {pet.Mind.IsHigh}, inside {pet.Mind.IsInside}, shown {pet.Shown:F1}, slot {pet.Slot}"));
        }
    }
}
