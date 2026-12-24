using Godot;

namespace Terra.Game.Saves;

/// <summary>
/// The small picture of a save: the city as the player sees it, with no panels. A second small eye looks from the place of
/// the camera for one frame, because the picture on the screen has all panels in it. To read the pixels at once would
/// stop the game until the card is ready. So the card sends them some frames later, and another thread makes the picture.
/// </summary>
internal static class SmallPicture
{
    private const int Width = 400;
    private const int Height = 225;

    // The eye draws more pixels than the picture has, so thin things keep a smooth edge.
    private const int Finer = 2;

    // The screen shows the city from far. A small picture needs a nearer look.
    private const float Middle = 0.75f;

    /// <summary>The city of this moment. Its bytes come a little later.</summary>
    public static async Task<byte[]> Take(Viewport viewport)
    {
        if (Eye(viewport) is not { } eye)
        {
            return [];
        }
        await eye.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var device = RenderingServer.GetRenderingDevice();
        var texture = device is null ? default : RenderingServer.TextureGetRdTexture(eye.GetTexture().GetRid());
        if (device is null || !texture.IsValid || device.TextureGetFormat(texture) is not { Format: RenderingDevice.DataFormat.R8G8B8A8Unorm } format)
        {
            return Close(eye);
        }
        var done = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (device.TextureGetDataAsync(texture, 0, Callable.From((byte[] pixels) => done.SetResult(pixels))) != Error.Ok)
        {
            return Close(eye);
        }
        var (width, height) = ((int)format.Width, (int)format.Height);

        // The card copies the pixels before the eye goes away.
        _ = done.Task.ContinueWith(_ => eye.CallDeferred(Node.MethodName.QueueFree), TaskScheduler.Default);
        return await done.Task.ContinueWith(task => Small(Image.CreateFromData(width, height, false, Image.Format.Rgba8, task.Result)), TaskScheduler.Default).ConfigureAwait(false);
    }

    /// <summary>
    /// The same, but the game waits for it. There is no later frame when the game closes, and a new eye sees nothing in its
    /// first moment. So the whole screen is drawn once more, with no panels. Nobody sees that frame.
    /// </summary>
    public static byte[] TakeNow(Viewport viewport)
    {
        CanvasLayer[] panels = [.. viewport.FindChildren("*", nameof(CanvasLayer), owned: false).OfType<CanvasLayer>().Where(layer => layer.Visible)];
        Array.ForEach(panels, layer => layer.Hide());
        RenderingServer.ForceDraw(false);
        var picture = OfScreen(viewport);
        Array.ForEach(panels, layer => layer.Show());
        return picture;
    }

    /// <summary>The middle of the screen, with all that is on it.</summary>
    public static byte[] OfScreen(Viewport viewport) => viewport.GetTexture().GetImage() is { } image ? Small(image, 0.66f) : [];

    private static byte[] Close(SubViewport eye)
    {
        var picture = eye.GetTexture().GetImage() is { } image ? Small(image) : [];
        eye.QueueFree();
        return picture;
    }

    private static SubViewport? Eye(Viewport viewport)
    {
        if (viewport.GetCamera3D() is not { } camera || RenderingServer.GetRenderingDevice() is null)
        {
            return null;
        }
        var eye = new SubViewport
        {
            Size = new(Width * Finer, Height * Finer),
            World3D = viewport.FindWorld3D(),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
            Msaa3D = Viewport.Msaa.Msaa2X,
        };
        eye.AddChild(new Camera3D
        {
            Transform = camera.GlobalTransform,
            Fov = Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2) * Middle)),
            Near = camera.Near,
            Far = camera.Far,
            KeepAspect = camera.KeepAspect,
            CullMask = camera.CullMask,
            Attributes = camera.Attributes,
            Environment = camera.Environment,
            Current = true,
        });
        viewport.AddChild(eye);
        return eye;
    }

    private static byte[] Small(Image image, float middle = 1)
    {
        var size = image.GetSize();
        var height = Mathf.RoundToInt(Mathf.Min(size.Y, size.X * Height / (float)Width) * middle);
        var width = height * Width / Height;
        var part = image.GetRegion(new((size.X - width) / 2, (size.Y - height) / 2, width, height));
        part.Convert(Image.Format.Rgb8);
        part.Resize(Width, Height, Image.Interpolation.Trilinear);
        return part.SaveJpgToBuffer(0.8f);
    }
}
