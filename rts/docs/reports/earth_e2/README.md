<!-- rts/docs/reports/earth_e2/README.md -->
<!-- Report of build package E2 (Attunement) of rts/docs/specs/earth_faction.md revision 2.1: what was built, the one re-pin, deviations and gaps, what was not checked. Part of rts/docs/reports/earth_e2; the test log is suite_chunks.md. -->
# Earth E2 report

Branch `review/earth-e2-build` from `origin/main` at `e120506`. Scope: spec 2.2, the Attunement part of 2.6, hook registration, `TryGetAttunement`, tests A-1 to A-10.

## Built

- `TailoringMechanic` is now also the `IIncomingHitHook` (Id `tailoring`), registered in `OnMatchStart`. `IncomingDamageMultiplier` is read-only (`1 - resistance` for an eligible target with that type). `OnHitLanded` only counts the hit in the mechanic's own `_hitBuffer`. `OnTick` (step 8) applies the buffer (8.1), fades (8.2), cleans up (8.3) and empties the buffer.
- `AttunementState` (new): resistance per type (ordinal `SortedDictionary`) and `LastHitTick`.
- Eligibility uses `CombatSystem.IsStructureTarget` and the owner's faction `mechanic_id`; `attunement_applies_to_structures` from `earth.json`. All numbers come from `EarthTuning`; no tuning value, key or file changed.
- Hash (2.6): entry count, per entry ID, last-hit tick, type count, per type name and resistance, hit-buffer count, then two zero counts (raised tiles, raise cooldowns) until E5.
- Queries: `TryGetAttunement(EntityId, out IReadOnlyDictionary<string, Fix64>)` (live view; callers must not change it), `TryGetLastHitTick`, `AttunementCount`.

## Pin table

| Pin | Old | New | Cause |
| --- | --- | --- | --- |
| earth_smoke (`EarthDataTests.E18_...`, `HANDOFF_UNITY.md`) | `cf7aeb5ef06276a0` | `1b85193f94a7d805` (undecided, tick 2399) | The Tailoring hook now registers, so the hook count and Id join the hash of every match with an Earth player. Not isolated from the mechanic's new hash layout: I did not run the two changes apart. |

Not moved: smoke, economy_smoke, `aggressive_s5` (end 10557), `aggressive_s3` (end 7660), `V2ReferenceHash`, blind trace, `S3SelfTraceHash`, ablation and `tutorial_01` pins: the mechanic is created only when a player's faction names it, so Skai and Water matches never see it. No existing test assertion changed except the earth_smoke hash.

## Test edits outside the new file

- `CombatRig` constructor: new optional last parameter `victimMechanicId` (second player's faction mechanic). Existing callers unaffected.
- `specs/README.md` hash-order paragraph and `Earth/README.md` status updated.

## Spec gaps filled

1. "Live" (8.1, 8.3) means in the unit registry with health above 0. A unit killed by the hit is not buffered into an entry.
2. `LastHitTick` is set only when the victim holds an entry after 8.1; with gain 0 no entry exists (resistance 0 is never stored).
3. The mechanic writes the real hit-buffer count (0 at hash time) rather than a literal 0.
4. `OnHitLanded` throws outside a step (as Momentum's `OnTick` does).
5. The fade interval is clamped to at least 1 tick (derived, not hashed).
6. A-6 rounding: 0.30 minus six 0.05 steps leaves a negative `Fix64` value, clamped to 0, so the entry is gone at t + 1200 as the spec says.
7. Test set-up: an HQ spawned away from resources starts Uprooted (`HqSystem`), so the Titan tests root it explicitly on tick 0.
8. **Deviation, resolved after review (S1):** the spec asks to update `HashCoverageTests`. Its `World` has no Tailoring player, so its case list cannot hold Attunement fields. The first build skipped it and A-10 checked one unit only, which is not enough. Resolution: `AttunementTests.A10_EachAttunementFieldChangesTheHash` is the coverage test for these fields. It has a hand-built layout with two units, two damage types and `LastHitTick` 20, plus per-field flips (one resistance value, one `LastHitTick`, one type count, the entry count). Each flip changes the state hash and restores it when undone, and the flips add no entity. It uses the internal `TailoringMechanic.Entries` (test assembly only).
9. **S2 (review):** `TryGetAttunement` now returns a `ReadOnlyDictionary` view, so a caller cannot cast back to the hashed `SortedDictionary` (test `TryGetAttunement_ReturnsAReadOnlyView`).
10. **N1 (review):** comments with meaning, unit and range added to the locals and loop variables of `OnTick` and `OnMatchStart`, and `<param>` tags on `IsLive` and `IsEligible`.

## Not checked

- No measurement, no balance run with Attunement on (E-M); Q-11 stays open.
- The `sim-reviewer` pass is still to do.
- NUnit 4.2.2 (CI): ran on the local version only; the tests use plain `[Test]`/`[TestCase]` and `Assert.That`.
- Unity hash check on the PC (`HANDOFF_UNITY.md` line for earth_smoke was updated).
