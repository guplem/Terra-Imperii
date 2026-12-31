namespace Terra.Play.Inspect;

/// <summary>What F3 shows. The shapes in the world come later, as one more step after the text.</summary>
public enum InspectStep : byte
{
    Off,
    Text,
}

public static class InspectSteps
{
    public static InspectStep Next(InspectStep step) => (InspectStep)(((int)step + 1) % Enum.GetValues<InspectStep>().Length);

    /// <summary>The step of `--f3=1`. A step that does not exist is off.</summary>
    public static InspectStep Of(string? option) =>
        byte.TryParse(option, out var number) && Enum.IsDefined((InspectStep)number) ? (InspectStep)number : InspectStep.Off;
}
