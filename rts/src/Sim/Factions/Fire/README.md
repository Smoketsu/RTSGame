<!-- rts/src/Sim/Factions/Fire/README.md: the Fire faction's mechanic folder (Scorching and Burnout); F2 and F3 built. -->
# Fire faction (mechanic ID `scorching`)

Spec: `rts/docs/specs/fire_faction.md` (revision 2). Names: `rts/docs/proposals/P-008-fire-roster-and-burnout.md`.

- `ScorchingMechanic.cs`: the `IFactionMechanic` plug-in, registered in `Factions/BuiltInMechanics.cs`. It is also the shot-fired hook, the speed modifier and the damage modifier (all with Id `scorching`).
- Scorching (F2): a shot from a unit in `scorch_units` (or a burning unit) at a ground target buffers a `ScorchRequest` (`ScorchRequest.cs`); step 8 scorches the tiles (`ScorchedTile.cs`), boils water on them, fades them, burns enemy units standing on them (never to death) and slows enemy ground and water units there. Events in `ScorchingEvents.cs`.
- Burnout (F3): `BurnoutCommand.cs` (script and log name `burnout`, codec `BurnoutCodec.cs`, script reader `BurnoutScriptParser.cs`) pays a share of the unit's health and opens a burst (`BurnoutState.cs`): faster, harder hitting, and the unit's shots scorch. Events in `BurnoutEvents.cs`.
- Tuning: `rts/data/tuning/fire.json`, typed by `Data/Tuning/FireTuning.cs`.
- Tests: `rts/tests/Sim.Tests/Fire/` (`ScorchingTests.cs`, `BurnoutTests.cs`, `FireDataTests.cs`).
