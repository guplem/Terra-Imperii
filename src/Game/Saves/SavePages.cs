using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Saves;
using Terra.Play.Words;
using Terra.Sim.Saves;

namespace Terra.Game.Saves;

/// <summary>The list of the saves, the question before one goes away, and the files that a player exports or imports.</summary>
internal abstract partial class MenuLayer
{
    private const float SavesWidth = 840;
    private const int SavesInView = 5;

    protected void ShowLoad()
    {
        var saves = Session.Folder.List();
        var room = PageRoom;
        var rows = Style.Column(2);
        foreach (var save in saves)
        {
            rows.AddChild(new SaveRow(save, () => Open(save.Path), () => AskExport(target => Export(save.Path, target)), () => Go(() => AskDelete(save))));
        }
        var high = Mathf.Min(room.Y - TitleHeight - FooterHeight, Mathf.Min(saves.Count, SavesInView) * (SaveRow.Height + 8));
        var list = new ScrollPart(rows) { CustomMinimumSize = new(Mathf.Min(room.X, SavesWidth), high) };
        Page(
            Texts["menu.load"],
            saves.Count > 0 ? list : Style.Sentence(Texts["saves.none"], PageWidth, Style.Lead, Style.SoftInk),
            Footer(Choice("saves.import", AskImport, Style.Name)));
    }

    private void AskDelete(SavedGame save)
    {
        List<Control> parts =
        [
            Style.Paragraph(save.Header is { } header ? $"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}" : Path.GetFileName(save.Path), PageWidth, Style.Lead),
            Style.Sentence(Texts["menu.delete.help"], PageWidth, Style.Body, Style.SoftInk),

            // The first button has the focus, so Enter by mistake keeps the save.
            Choice("menu.keep", () => Go(ShowLoad), Style.Part),
            new StoneButton("menu.delete-now", Texts["menu.delete-now"], () =>
            {
                var isGone = Session.Delete(save.Path);
                Go(ShowLoad);
                Say(isGone ? "" : Texts["saves.delete-failed"]);
            }, Style.Part, ButtonKind.Danger),
        ];
        if (save.Picture.Count > 0)
        {
            parts.Insert(0, SaveRow.Picture(save.Picture, new(PageWidth, 200)));
        }
        Page(Texts["menu.delete.ask"], [.. parts]);
    }

    /// <summary>The window of the system asks for a place.</summary>
    protected void AskExport(Action<string> chosen) =>
        Ask(FileDialog.FileModeEnum.SaveFile, SaveFolder.Extension, file => chosen(file.EndsWith(SaveFolder.Extension, StringComparison.OrdinalIgnoreCase) ? file : file + SaveFolder.Extension));

    private void AskImport() => Ask(FileDialog.FileModeEnum.OpenFile, SaveFolder.Extension, file =>
    {
        try
        {
            Session.Folder.Import(file);
            Go(ShowLoad);
        }
        catch (SaveException error)
        {
            Say(SaveWords.Problem(Texts, error.Problem));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The import failed: {error}");
            Say(Texts["saves.failed"]);
        }
    });

    private void Export(string save, string target)
    {
        try
        {
            SaveFolder.Export(save, target);
            Say(Texts["saves.exported"]);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The export failed: {error}");
            Say(Texts["saves.export-failed"]);
        }
    }

    private void Ask(FileDialog.FileModeEnum mode, string extension, Action<string> chosen, string words = "saves.file", string name = "terra-imperii")
    {
        var dialog = new FileDialog
        {
            Access = FileDialog.AccessEnum.Filesystem,
            FileMode = mode,

            // A robot cannot reach a window of the system.
            UseNativeDialog = Arguments.Value("robot") is null,
            Filters = [$"*{extension};{Texts[words]}"],
            CurrentDir = OS.GetSystemDir(OS.SystemDir.Documents),
            CurrentFile = mode == FileDialog.FileModeEnum.SaveFile ? $"{name}-{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{extension}" : "",
        };
        dialog.FileSelected += file =>
        {
            dialog.QueueFree();
            chosen(file);
        };
        dialog.Canceled += dialog.QueueFree;
        AddChild(dialog);
        dialog.PopupCentered(new(900, 600));
    }
}
