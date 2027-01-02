using System.Globalization;
using Terra.Game.Inspect;
using Terra.Game.Shell;

namespace Terra.Game.Play;

public sealed partial class GameView
{
    // Add it after all panels, so its key comes to it first.
    private void AddInspect()
    {
        var probe = new InspectProbe(GetViewport(), _play, camera, land, _city, _people, _crowd, _carts, _herds, _pointer, _direct, () => Ticks);
        _play.Describe = probe.Read;
        AddChild(new InspectView(probe));
        if (Arguments.Value("select") is { } wanted)
        {
            // `--select=17` selects the thing with this number, for a picture.
            _play.Selection.Set([int.Parse(wanted, CultureInfo.InvariantCulture)]);
        }
    }
}
