<!-- rts/src/Sim/Factions/Earth/README.md: the Earth faction's mechanic plug-in (Tailoring: Attunement, Recasting, raised ground); built in packages E1 to E5 of rts/docs/specs/earth_faction.md. -->
# Earth faction (Tailoring)

`TailoringMechanic` (ID `tailoring`) is the Earth faction's `IFactionMechanic`, registered in `Factions/BuiltInMechanics.cs`. The core never names Earth: the mechanic compares its own ID with the owner's faction `mechanic_id`.

Build status (spec: `rts/docs/specs/earth_faction.md`):

- **E1 (built):** the shell (`TailoringMechanic.cs`, behaviourless until E2), the faction-neutral core hooks it will use (production queue entries, `IIncomingHitHook`, weapon key `air_damage_multiplier`), all Earth data and every `rts/data/tuning/earth.json` key.
- **E2 (built):** Attunement, per damage type, through `IIncomingHitHook` (`TailoringMechanic.cs`, `AttunementState.cs`): +resistance per landed hit up to a cap, fade while not hit, off for structures and a Rooted HQ, state hashed in sorted order, `TryGetAttunement` for the UI.
- **E3 (built):** Recasting at the Shaping Structure: `RecastUnitCommand` (`recast_unit`), `RecastUnitCodec`, `RecastUnitScriptParser`, `UnitRecastEvent` (`TailoringEvents.cs`). The unit is removed (reason `recast`) and the station queues the new unit as a production entry that keeps the health fraction; price, length, range and stations are in `earth.json`. A recast unit starts with no Attunement (new ID).
- **E5 (built):** raised ground: `RaiseGroundCommand` (`raise_ground`, Guardian), `RaiseGroundCodec`, `RaiseGroundScriptParser`, `GroundRaisedEvent` and `GroundLoweredEvent`. `RaisedTile` state with expiry and team, per-caster cooldown (`TryGetRaiseReadyTick`), enemy slow through `ISpeedModifier`, lowering at step 8.4. The Water mechanic treats a Raised tile as a footprint (W1) so flood water is displaced off it.

Design values from the Game Design Proposal: Recasting takes 15 s, for 25% of cost; Attunement is +1% per hit, capped at 30%, fading by 5% every 10 s. All values are data in `rts/data/tuning/earth.json`, typed by `Data/Tuning/EarthTuning.cs`.
