using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Saves;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>One save of the list: the picture, the name of the imperium, the date, the people, and a button to export it.</summary>
internal sealed partial class SaveRow : HBoxContainer
{
    public const float Height = 92;
    private const float PictureWidth = 142;

    public SaveRow()
        : this(new("", SaveKind.Own, null, [], null), () => { }, () => { }, () => { })
    {
    }

    public SaveRow(SavedGame save, Action open, Action export, Action delete)
    {
        var texts = Language.Texts;
        AddThemeConstantOverride("separation", 8);
        var row = new StoneButton("menu.save-row", "", open, Style.Lead, ButtonKind.Row) { Disabled = save.Problem is not null, CustomMinimumSize = new(0, Height), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        AddChild(row);
        var title = save.Header is { } header ? SaveWords.Name(header) : Path.GetFileName(save.Path);
        var words = Style.Column(3, Style.Text(title, Style.Part, Style.Ink, true));
        if (save.Header is { } about)
        {
            var when = SaveWords.When(about);
            words.AddChild(Style.Text(save.Problem is null ? $"{when} · {SaveWords.About(texts, about)}" : when, Style.Body));
        }
        if (save.Problem is { } problem)
        {
            words.AddChild(Style.Paragraph(SaveWords.Problem(texts, problem), 300, Style.Body, Style.Bad));
        }
        else
        {
            string[] more = [save.Header is { } game ? SaveWords.Game(texts, game) : "", save.Kind == SaveKind.Auto ? texts["saves.auto"] : ""];
            words.AddChild(Style.Text(string.Join(" · ", more.Where(part => part.Length > 0)), Style.Body, Style.SoftInk));
        }
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var inside = Style.Row(14, Picture(save.Picture, new(PictureWidth, Height - 12)), words);
        inside.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        inside.OffsetLeft = 6;
        row.AddChild(inside);
        if (save.Problem is null)
        {
            var send = new StoneButton("menu.export-row", texts["menu.export"], export, Style.Name, ButtonKind.Quiet) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            AddChild(send);
        }
        AddChild(new StoneButton("menu.delete-row", texts["menu.delete"], delete, Style.Name, ButtonKind.Quiet) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
    }

    /// <summary>The small picture of a save, or an empty plate.</summary>
    public static Control Picture(IReadOnlyList<byte> picture, Vector2 size)
    {
        var image = new Image();
        var isGood = picture.Count > 0 && image.LoadJpgFromBuffer([.. picture]) == Error.Ok;
        return Style.Quiet(new TextureRect
        {
            Texture = isGood ? ImageTexture.CreateFromImage(image) : null,
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        });
    }
}
