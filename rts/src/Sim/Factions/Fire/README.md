<!-- rts/src/Sim/Factions/Fire/README.md: the Fire faction's mechanic folder (Scorching and Burnout); F1 shell only. -->
# Fire faction (mechanic ID `scorching`)

Spec: `rts/docs/specs/fire_faction.md` (revision 2). Names: `rts/docs/proposals/P-008-fire-roster-and-burnout.md`.

- `ScorchingMechanic.cs`: the `IFactionMechanic` plug-in, registered in `Factions/BuiltInMechanics.cs`. Package F1 built the shell only: an empty `OnTick`, and a hash that writes three zero counts (scorched tiles, buffered scorch requests, Burnout entries).
- Not built yet: Scorching behaviour (F2), Burnout behaviour, command, codec and script parser (F3).
- Tuning: `rts/data/tuning/fire.json`, typed by `Data/Tuning/FireTuning.cs`; every key of Scorching and Burnout is already there.
