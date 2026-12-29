# Combat Encounter stays busy until presentation settles

After a move or **Ability**, the **Combat Encounter** stays busy until the view finishes the walk or resolve. Confirm, End Turn, and a second action are rejected while busy. When presentation settles, the **Encounter** continues the **Turn**, including enemy **Turns** when the **Initiative Group** is done. EditMode tests complete that continuation by settling the walk or resolve without a Unity coroutine. We chose this over letting the view own **Turn** continuation after it finishes, so play and tests share one **Encounter** owner for busy and continuation.

## Considered Options

- Keep **Turn** continuation in presentation after the walk or resolve coroutine finishes
- Let tests skip busy by applying the move or **Ability** and immediately continuing the **Turn**
