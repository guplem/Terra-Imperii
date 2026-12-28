using Terra.Sim.Core;

namespace Terra.Sim.Civilizations;

/// <summary>
/// The last stage that a city opened. It is beside the <see cref="Culture"/> of the city, so no entity gets another number. It
/// never goes down, also when people die.
/// </summary>
/// <param name="Stage">The place in <see cref="PeopleKind.Stages"/>.</param>
/// <param name="At">The tick of the step.</param>
/// <param name="FeastAt">The evening when the people celebrate it, or -1 with no feast.</param>
/// <param name="Feast">Where they stand around, or null with no feast. The city chooses it on the day of the step, so the news can show it.</param>
/// <param name="LitAt">The tick when somebody lit the fire there, or -1.</param>
public sealed record StageReached(int Stage, long At, long FeastAt = -1, Position? Feast = null, long LitAt = -1);
