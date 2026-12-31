using Terra.Sim.Actions;

namespace Terra.Game.Play;

internal sealed partial class PeopleView
{
    // A person keeps the own place until the work there ends. Between two acts, a person can have none for one tick, so
    // no act keeps the place.
    private void LeavePlaces(int person, Deed? deed)
    {
        if (deed is not (null or Deed.Build or Deed.Demolish))
        {
            _strokes.Leave(person);
        }
        if (deed is not (null or Deed.Take or Deed.Put or Deed.Wait))
        {
            _spots.Leave(person);
        }
    }
}
