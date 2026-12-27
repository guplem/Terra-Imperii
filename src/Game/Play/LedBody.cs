using Godot;
using Terra.Game.People;

namespace Terra.Game.Play;

/// <summary>A body that the player leads.</summary>
/// <param name="Person">The number of the person.</param>
/// <param name="Place">In metres. Y is south.</param>
/// <param name="Speed">In metres of a second.</param>
/// <param name="Direction">The side of the face, or null to look where the body goes.</param>
/// <param name="IsAtEyes">The camera is at the eyes.</param>
/// <param name="Wheels">The cart that the body pulls, or null.</param>
/// <param name="Does">A motion that no rule knows, or null.</param>
internal readonly record struct LedBody(int Person, Vector2 Place, Vector2 Speed, float? Direction, bool IsAtEyes, Vector2? Wheels = null, Move? Does = null);
