using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;

namespace Terra.Play.Stories;

/// <summary>
/// The people with the star, and who is the family of one of them. The favorites are few, so each question looks only at them
/// and never walks through the city.
/// </summary>
internal sealed class Favorites
{
    private readonly World _world;
    private readonly Texts _texts;

    public Favorites(World world, Texts texts)
    {
        (_world, _texts) = (world, texts);
        People = [.. world.Ours<Remembered>().Select(item => item.Entity.Id)];
    }

    public IReadOnlyList<int> People { get; }

    public bool Has(int person) => People.Contains(person);

    /// <summary>The person is a favorite or the family of one, also as a grave.</summary>
    public bool Knows(int person) => Has(person) || KinOf(person) is not null;

    /// <summary>
    /// The name of a person or a grave. The family of a favorite also says who it is, such as "Marcus, son of Livia".
    /// </summary>
    public string Name(int thing) =>
        _world.TryGet<Grave>(new(thing), out var grave) ? With(StoryWords.NameOn(_world, _texts, thing), KinOf(grave.Name.Id))
            : With(PersonWords.Name(_world, _texts, thing), KinOf(thing));

    /// <summary>The same name before the verb of a sentence, where the words about the family need a second comma.</summary>
    public string Subject(int thing) => Name(thing) is var name && name.Contains(',', StringComparison.Ordinal) ? $"{name}," : name;

    private string With(string name, (string Kin, int Favorite)? kin) =>
        kin is var (word, favorite) ? _texts[$"story.kin.{word}", name, PersonWords.Name(_world, _texts, favorite)] : name;

    // A favorite has the own name only.
    private (string Kin, int Favorite)? KinOf(int person)
    {
        if (Has(person) || People.Count == 0 || Of(person) is not var (sex, mother, father, partner))
        {
            return null;
        }
        foreach (var favorite in People)
        {
            var own = Family.Of(_world, new(favorite));
            var word = mother == favorite || father == favorite ? sex == Sex.Male ? "Son" : "Daughter"
                : partner == favorite || own.Partner == person ? sex == Sex.Male ? "Husband" : "Wife"
                : own.Mother == person || own.Father == person ? sex == Sex.Male ? "Father" : "Mother"
                : (mother != 0 && mother == own.Mother) || (father != 0 && father == own.Father) ? sex == Sex.Male ? "Brother" : "Sister"
                : null;
            if (word is not null)
            {
                return (word, favorite);
            }
        }
        return null;
    }

    // A dead person is only a grave, and the grave has another number.
    private (Sex Sex, int Mother, int Father, int Partner)? Of(int person)
    {
        if (_world.TryGet<Citizen>(new(person), out var citizen))
        {
            var family = Family.Of(_world, new(person));
            return (citizen.Sex, family.Mother, family.Father, family.Partner);
        }
        foreach (var (_, grave) in _world.All<Grave>())
        {
            if (grave.Name.Id == person)
            {
                return (grave.Name.Sex, grave.Mother, grave.Name.Father, grave.Partner);
            }
        }
        return null;
    }
}
