using Terra.Play.Life;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Play.Pets;

/// <summary>What the panel says of a pet.</summary>
public static class PetWords
{
    /// <summary>Its kind, such as "Watch dog".</summary>
    public static string Kind(Texts texts, Pet pet) => texts[$"pet.{pet.Kind}"];

    /// <summary>Its name and its kind, for the card of a home and of a person.</summary>
    public static string Title(Texts texts, Pet pet) => texts["pet.title", pet.Name, Kind(texts, pet)];

    /// <summary>Whose pet it is. The oldest one of the family has the name.</summary>
    public static string Family(World world, Texts texts, Pet pet) => pet.Owners.Where(world.Has<Citizen>).ToArray() is [var first, .. var others]
        ? others.Length == 0 ? texts["pet.of", PersonWords.Name(world, texts, first.Id)] : texts["pet.family", PersonWords.Name(world, texts, first.Id)]
        : "";

    /// <summary>What it does now.</summary>
    /// <param name="world">The world of the picture.</param>
    /// <param name="texts">The language.</param>
    /// <param name="act">The movement of its body.</param>
    /// <param name="friend">The person that it goes with, or 0.</param>
    /// <param name="isHigh">It is on a wall or a roof.</param>
    /// <param name="isAtHand">The player strokes it.</param>
    public static string Doing(World world, Texts texts, Act act, int friend, bool isHigh, bool isAtHand = false)
    {
        var name = friend != 0 && world.Has<Citizen>(new(friend)) ? PersonWords.Name(world, texts, friend) : null;
        return act switch
        {
            Act.Walk or Act.Trot or Act.Gallop or Act.Jump => name is null ? texts["pet.doing.goes"] : texts["pet.doing.follows", name],
            Act.Creep => texts["pet.doing.hunts"],
            Act.Wash => texts["pet.doing.washes"],
            Act.Bark => texts["pet.doing.barks"],
            Act.Greet => texts[isAtHand ? "pet.doing.greets" : "pet.doing.welcomes"],
            _ when name is not null => texts["pet.doing.waits", name],
            _ when isHigh => texts["pet.doing.sun"],
            Act.Rest => texts["pet.doing.rests"],
            _ => texts["pet.doing.sits"],
        };
    }
}
