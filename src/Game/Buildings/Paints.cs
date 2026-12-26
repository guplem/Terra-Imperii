using Godot;

namespace Terra.Game.Buildings;

/// <summary>
/// The materials of the painted things. All things share them, so the card draws many things together. They read the
/// same picture of the clouds as the land, so one shadow of a cloud goes over the houses and the ground.
/// </summary>
internal sealed class Paints
{
    private const string Clouds = "noise_map";
    private readonly Variant _clouds;

    public Paints(Node land)
    {
        _clouds = CloudsOf(land) ?? Variant.From<Texture2D>(new GradientTexture2D());
        Solid = Make("res://Buildings/painted.gdshader");
        Fading = Make("res://Buildings/fading.gdshader");
        Theirs = Make("res://Buildings/fading.gdshader");
        Theirs.SetShaderParameter("is_theirs", true);
        Fire = Make("res://Buildings/fire.gdshader");
        Banner = Make("res://Buildings/banner.gdshader");
        Ghost = Make("res://Buildings/ghost.gdshader");
        Yard = Make("res://Farms/soil.gdshader");
        Yard.SetShaderParameter("rows", 0f);
        Yard.SetShaderParameter("earth", new Color("8d6d43"));
        Yard.SetShaderParameter("crumbs", new Color("b08d58"));
    }

    public ShaderMaterial Solid { get; }

    /// <summary>Only for a thing that comes or goes, because it costs more.</summary>
    public ShaderMaterial Fading { get; }

    /// <summary>Goods of others, which go away where nobody looks.</summary>
    public ShaderMaterial Theirs { get; }

    /// <summary>The flames of a fire.</summary>
    public ShaderMaterial Fire { get; }

    /// <summary>A cloth on a wall, which moves a little in the wind.</summary>
    public ShaderMaterial Banner { get; }

    public ShaderMaterial Ghost { get; }

    /// <summary>The bare earth around a house.</summary>
    public ShaderMaterial Yard { get; }

    public ShaderMaterial Make(string shader)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shader) };
        material.SetShaderParameter(Clouds, _clouds);
        return material;
    }

    private static Variant? CloudsOf(Node node)
    {
        if (node is GeometryInstance3D { MaterialOverride: ShaderMaterial material }
            && material.GetShaderParameter(Clouds) is { VariantType: Variant.Type.Object } clouds)
        {
            return clouds;
        }
        return node.GetChildren().Select(CloudsOf).FirstOrDefault(found => found is not null);
    }
}
