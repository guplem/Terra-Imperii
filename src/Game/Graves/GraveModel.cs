using Godot;
using Terra.Play.Civilizations;
using Terra.Sim.Civilizations;

namespace Terra.Game.Graves;

/// <summary>The meshes of the graves of one people.</summary>
internal sealed class GraveModel
{
    private static readonly Dictionary<Civilization, GraveModel> Known = [];

    private GraveModel(Civilization builders)
    {
        var scene = GD.Load<PackedScene>($"res://Buildings/Models/{CivilizationKinds.Filled(builders).Grave}.glb").Instantiate<Node3D>();
        Mesh Part(string name) => scene.GetNode<MeshInstance3D>(name).Mesh;
        (Mound, Stone, Far) = (Part("Mound"), Part("Stone"), Part("Far"));
        scene.Free();
    }

    public Mesh Mound { get; }

    public Mesh Stone { get; }

    /// <summary>The mound and the stone in a few triangles.</summary>
    public Mesh Far { get; }

    public static GraveModel Of(Civilization builders) =>
        Known.TryGetValue(builders, out var model) ? model : Known[builders] = new(builders);
}
