# Play together

Several computers play in one city. Each one runs all the rules. The network carries only the orders.

- **The host decides the tick of each order.** When it runs tick N, it closes the turn of tick N + 2 and sends it, also when it is empty. A computer runs a tick only when it has its turn (`ITurns.Take`).
- **`Host` and `Guest` have no thread and no clock of their own.** `Pump` does the work of the network, and the clock of the rules calls `Take` and `Ran`. So a test runs both sides in one thread with its own time. In the game, `Party.Start` pumps.
- **Never trust the other side.** Each number, list and text that a message has needs a limit in `MessageFormat`. A damaged message throws `DamagedException`, and that ends one connection. `DamageTests` sends random bytes.
- **`Hello` and `Closed` can never change.** An old game must still understand why a new one refuses it. After a change of another message, raise `MessageFormat.Version`.
- **A new order needs its line in `OrderFormat`.** A test finds each order that has none.
- **The bytes go through `IWire`.** Internet play needs only another `IWire` and `IDoor`.
- **A test and a robot listen only on `IPAddress.Loopback`.** Else Windows asks the person about its firewall, once for each copy of the repository.
- **Each city has a number.** After a difference the guest gets the city again, and late messages about the old one do not count.
- **A copy of the world is cheap** (`World.Copy`), but a hash or a save is not. Make those outside the lock and outside the thread of the rules. Start them with `DoBeside`, never with `Task.Run`. Then a test takes the result at a fixed second, also on a busy computer.
- **One guest can never harm the others.** Each player has an own row in `OrderQueue` and leads one body at most. A guest that is late for too long must go (`Peer.IsTooSlow`). A kind of an order needs a name, because a save writes it.
