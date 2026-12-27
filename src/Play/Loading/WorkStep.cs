namespace Terra.Play.Loading;

/// <summary>
/// A place where a long work can give the thread back. The work before it belongs to its part. So the screen can draw a
/// picture between two steps.
/// </summary>
/// <param name="Part">The part of the work, for the bar and for the measure.</param>
/// <param name="Wait">Work on another thread that must end before the next step, or null.</param>
/// <param name="What">The name of a long step, for the measure.</param>
public readonly record struct WorkStep(string Part, Task? Wait = null, string What = "")
{
    public static implicit operator WorkStep(string part) => new(part);
}
