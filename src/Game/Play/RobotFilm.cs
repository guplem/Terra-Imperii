using Godot;
using Terra.Game.Achievements;
using Terra.Game.Interface;
using Terra.Play.Tutorial;

namespace Terra.Game.Play;

/// <summary>What the robot does for the films and pictures of the web page.</summary>
internal sealed partial class Robot
{
    private async Task<bool> DoFilm(string[] words)
    {
        switch (words[0])
        {
            case "glide":
                await Glide(Ground(words[1]), Number(words[2]), Number(words[3]), Number(words[4]), Number(words[5]));
                return true;
            case "roofs":
                // `roofs closed` keeps every roof for a film from near, as the trip of the benchmark does. `roofs open` ends it.
                play.City.OnlyOpen = words[1] == "closed" ? 0 : null;
                return true;
            case "notices":
                // `notices closed` draws no news and no achievement for a picture. The game itself goes on with them.
                RenderingServer.CanvasItemSetVisible(Of<NoticeStack>().Single().GetCanvasItem(), words[1] != "closed");
                Of<RewardView>().Single().Visible = words[1] != "closed";
                return true;
            case "lessons":
                // `lessons known` begins as a player who can play already. A click on the "x" puts away all of them only at the first one.
                play.Tutor.Memory.Know(LessonRows.All.Select(row => row.Name));
                return true;
            default:
                return false;
        }
    }

    // `glide family 5 110 48 6`: the camera goes to a view slowly, in 6 seconds, for a film.
    private async Task Glide(Vector2 to, float zoom, float turn, float tilt, float seconds)
    {
        var from = play.Camera.View;
        var (nearFrom, nearTo) = (Mathf.Log(from.Zoom), Mathf.Log(zoom));
        for (var began = _passed; _passed < began + seconds;)
        {
            var part = (float)((_passed - began) / seconds);
            play.Camera.Show(new(
                Mathf.Lerp(from.X, to.X, part), Mathf.Lerp(from.Z, to.Y, part), Mathf.Exp(Mathf.Lerp(nearFrom, nearTo, part)),
                Mathf.LerpAngle(from.Turn, Mathf.DegToRad(turn), part), Mathf.Lerp(from.Tilt, Mathf.DegToRad(tilt), part)));
            await Frames(1);
        }
    }
}
