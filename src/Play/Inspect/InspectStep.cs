namespace Terra.Play.Inspect;

/// <summary>What F3 shows.</summary>
public enum InspectStep : byte
{
    Off,
    Text,

    /// <summary>The text, and the shapes of the rules in the world: see <see cref="InspectShapes"/>.</summary>
    Shapes,
}

public static class InspectSteps
{
    public static InspectStep Next(InspectStep step) => (InspectStep)(((int)step + 1) % Enum.GetValues<InspectStep>().Length);

    /// <summary>The step of `--f3=1` or `--f3=2`. A step that does not exist is off.</summary>
    public static InspectStep Of(string? option) =>
        byte.TryParse(option, out var number) && Enum.IsDefined((InspectStep)number) ? (InspectStep)number : InspectStep.Off;
}
