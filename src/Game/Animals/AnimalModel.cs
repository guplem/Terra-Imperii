using System.Text.Json;
using Godot;
using Terra.Game.People;
using Terra.Play.Life;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.Animals;

/// <summary>One movement: for each frame, the turn of each bone from its parent and the place of the hips.</summary>
internal sealed record AnimalClip(float Seconds, bool Loops, float Stride, int Frames, Quaternion[] Turns, Vector3[] Hips);

/// <summary>One kind of animal with four legs, from its model file: the meshes, the skeleton and the movements.</summary>
internal sealed class AnimalModel
{
    /// <summary>The levels of detail. The last two also make the shadows.</summary>
    public const int Levels = 4;

    /// <summary>The front legs come first, and the left one of each pair.</summary>
    public static readonly string[] Legs = ["FL", "FR", "HL", "HR"];

    private static readonly Dictionary<string, AnimalModel> Known = [];
    private readonly Dictionary<Act, AnimalClip> _clips = [];
    private readonly string[] _names;

    private AnimalModel(string name)
    {
        Name = name;
        var scene = GD.Load<PackedScene>($"res://Animals/Models/{name.ToLowerInvariant()}.glb").Instantiate();
        var skeleton = ModelReader.Find<Skeleton3D>(scene);
        var bones = Enumerable.Range(0, skeleton.GetBoneCount()).ToArray();
        _names = [.. bones.Select(bone => skeleton.GetBoneName(bone))];
        Parents = [.. bones.Select(skeleton.GetBoneParent)];
        Rests = [.. bones.Select(bone => Plain(skeleton.GetBoneGlobalRest(bone).Origin))];
        Meshes = [.. Enumerable.Range(0, Levels).Select(level => ModelReader.Find<MeshInstance3D>(scene, $"{name}{level}")).Select(node => ModelReader.ForShader(node.Mesh, ModelReader.BindsOf(node.Skin, skeleton, bones)))];

        var facts = ModelReader.Facts(scene, "feet");
        Tall = facts["tall"].AsSingle();
        var feet = JsonSerializer.Deserialize<Dictionary<string, float[]>>(facts["feet"].AsString())!;
        Feet = [.. Legs.Select(leg => new Vector3(feet[leg][0], feet[leg][1], feet[leg][2]))];
        var (player, frames) = (ModelReader.Find<AnimationPlayer>(scene), new BoneFrames(skeleton, bones, bones.Length, [0]));
        using var clips = JsonDocument.Parse(facts["clips"].AsString());
        foreach (var act in Enum.GetValues<Act>())
        {
            if (!clips.RootElement.TryGetProperty(act.ToString(), out var fact))
            {
                continue; // a dog does not eat grass, and a deer does not bark
            }
            var animation = player.GetAnimation(act.ToString());
            var count = BoneFrames.CountOf(animation);
            var clip = new AnimalClip((float)animation.Length, fact.GetProperty("loop").GetBoolean(), fact.GetProperty("stride").GetSingle(), count, new Quaternion[count * bones.Length], new Vector3[count]);
            frames.Read(animation, clip.Turns, clip.Hips);
            _clips[act] = clip;
        }
        scene.Free();
    }

    public string Name { get; }

    /// <summary>The height at the withers in metres.</summary>
    public float Tall { get; }

    /// <summary>The point of each foot on the ground in the rest pose.</summary>
    public Vector3[] Feet { get; }

    public int[] Parents { get; }

    public Vector3[] Rests { get; }

    public Mesh[] Meshes { get; }

    /// <summary>Each file is read once.</summary>
    public static AnimalModel Of(string name) => Known.TryGetValue(name, out var known) ? known : Known[name] = new(name);

    public int Bone(string name) => Array.IndexOf(_names, name) is var bone and >= 0 ? bone : throw new InvalidDataException($"The {Name} has no bone {name}. Run `bun run animals`.");

    public AnimalClip Clip(Act act) => _clips[act];

    public bool Has(Act act) => _clips.ContainsKey(act);

    /// <summary>The length of an act, for its <see cref="Habit"/>.</summary>
    public Turn TurnOf(Act act) => new(_clips[act].Seconds, _clips[act].Stride);

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
