using Godot;
using Terra.Game.Audio;
using Terra.Game.Life;
using Terra.Game.Pets;
using Terra.Play.Direct;
using Terra.Play.Pets;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;

namespace Terra.Game.Play;

/// <summary>
/// The player strokes a dog or a cat. The body goes down on one knee, and the animal comes to the hand. It is only in the
/// picture of this player, so the rules get no order.
/// </summary>
internal sealed partial class DirectControl
{
    private const float NearPet = 1.7f;
    private const float MostHigh = 0.6f;
    private const float StrokeSeconds = 4.8f; // two times the motion of the hand

    // A dog of the height of a knee gets the hand of `Stroke`, and a smaller animal the lower one.
    private const float LowPet = 0.7f;

    private const float Aside = 1.0f; // radians

    private Stroking? _stroked;

    /// <summary>The name of the pet under the hand, or null.</summary>
    public string? PetName => _stroked?.Pet.Pet.Name;

    private Hand WithPet(Hand hand, Vector2 front)
    {
        if (_stroked is not null || !IsFree())
        {
            return hand;
        }
        var near = play.Pets.Shown.Where(pet => pet.Mind.IsNear && Math.Abs(pet.Place.Y - _feet.Y) < MostHigh)
            .Select(pet => (Pet: pet, Way: new Vector2(pet.Place.X, pet.Place.Z) - Place))
            .Where(item => item.Way.Length() < NearPet && item.Way.Dot(front) > item.Way.Length() * 0.4f)
            .OrderBy(item => item.Way.Length()).Select(item => item.Pet).FirstOrDefault();
        return near is null ? hand : hand.With(new(new Act(Deed.Wait), play.Texts["hand.pet", near.Pet.Name], near.Pet.Id));
    }

    // A load in the arms stays there, nobody lets a cart go for a dog, and a fight or a raised shield comes first.
    private bool IsFree() => !IsInFight && !Stands && _lead?.Puppet is { Wheels: null } puppet
        && play.World.TryGet<Hands>(new(puppet.Person), out var hands) && hands.Load == Good.None;

    private void BeginStroke(int id)
    {
        if (play.Pets.Find(id) is { } pet)
        {
            pet.Mind.Answer(new(Place.X, Place.Y), StrokeSeconds);
            _stroked = new(pet);
            if (PetKinds.Of(pet.Pet.Kind).IsCat)
            {
                Surroundings.PlayAt(Sound.Meow, pet.Place);
            }
            (_rest, _wanted) = (Rest, "");
            var way = new Vector2(pet.Place.X, pet.Place.Z) - Place;

            // From behind, the back of the person would hide the animal.
            _camera.Face(_camera.IsFirstPerson ? way : way.Rotated(Aside), _camera.IsFirstPerson ? (IsLow(pet) ? 0.9f : 0.55f) : 0.35f);
        }
    }

    // It ends with its time, or when the player goes.
    private void StrokePet(float seconds)
    {
        _camera.IsDown = false;
        if (_stroked is not { } stroked || people.Led is not { } led)
        {
            return;
        }
        if (led.Speed.LengthSquared() > 0.01f || !stroked.Pet.Mind.IsAnswering || !IsFree())
        {
            LetPetGo();
            return;
        }
        var pet = stroked.Pet;
        var way = new Vector2(pet.Place.X, pet.Place.Z) - led.Place;

        // Before it comes, the hand would stroke the air.
        _camera.IsDown = pet.Mind.IsAtHand;
        stroked.Seconds += _camera.IsDown ? seconds : 0;
        people.Led = led with { Direction = Mathf.Atan2(way.X, way.Y), Does = !_camera.IsDown ? null : IsLow(pet) ? People.Move.StrokeLow : People.Move.Stroke };
    }

    private static bool IsLow(LivingPet pet) => PetKinds.Of(pet.Pet.Kind).Hand < LowPet;

    private void LetPetGo()
    {
        _stroked?.Pet.Mind.LetGo();
        _stroked = null;
    }

    private sealed class Stroking(LivingPet pet)
    {
        public LivingPet Pet => pet;

        public float Seconds { get; set; }

        public float Share => Mathf.Clamp(Seconds / StrokeSeconds, 0, 1);
    }
}
