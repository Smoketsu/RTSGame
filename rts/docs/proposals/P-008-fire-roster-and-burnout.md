<!-- rts/docs/proposals/P-008-fire-roster-and-burnout.md: proposal (3 Dec 2026) that names the Fire roster one-for-one on the measured frames of specs/fire_faction.md revision 1 and defines Burnout as an active, player-issued unit ability. Adopted by the coordinator under the developer's 3 Dec delegation; open to change at the playtest. The build detail is in specs/fire_faction.md revision 2. -->
# P-008: The Fire roster and Burnout

**Status: adopted by the coordinator under the developer's 3 Dec delegation; open to change at the playtest.**

**Why this proposal exists.** The developer's standing rule: a unit the design doc does not name needs a proposal. The design doc's Fire text is not in the repository and not in the developer's Drive (checked by the coordinator, 3 Dec), so the Fire spec (revision 1) was blocked on three questions: Q-1 (the text), Q-2 (the roster) and Q-3 (what Burnout is). On 3 Dec 2026 the developer told the coordinator to work autonomously to get Fire implemented, to give the AI use of every Fire and Earth ability, and to end in a playable build the developer will test. This proposal answers Q-2 and Q-3 under that delegation. Nothing here changes a measured number: every stat line is revision 1's measured frame (`reports/fire_spec/tables.md`), so no new measurement was needed.

## 1. The roster

Names follow the existing rosters (plain compound English nouns in the faction's element: Windrunner, Roc Rider, Reef Runner, Shellback, Quarrier, Siege Beast) and the concept brief's Fire look (FD5: "plasma and magma forges", "obsidian black, ember orange", "magma channels, vents, heat shimmer", "jagged, top-heavy"). IDs are `fire.<snake_case name>`, as in the other three factions. Frame = the revision 1 frame whose numbers the unit takes unchanged (`specs/fire_faction.md` 3.1 and 3.2).

| ID | Name | Frame | Identity (one line) |
| --- | --- | --- | --- |
| `fire.stoker` | Stoker | `f_worker` | Hauls ore to the forges and keeps them fed; armed with a short poker. |
| `fire.ember_slinger` | Ember Slinger | `f_core` | Light skirmisher that flings glowing embers at ground and air. |
| `fire.slagfist` | Slagfist | `f_brawler` | Molten-fisted brute whose blows splash slag, walk through domes and scorch the ground. |
| `fire.skyburner` | Skyburner | `f_flak` | Blast cannon on a vent stack; hits flyers harder and cracks armour. |
| `fire.magma_mortar` | Magma Mortar | `f_artillery` | Lobs magma over long range; the splash scorches where it lands. |
| `fire.pyroclast` | Pyroclast | `f_capstone` | Jagged, top-heavy obsidian walker that spews magma in a wide splash. |
| `fire.caldera` | Caldera | `f_hq` | The walking volcano-forge that roots over ore; shoots ground and air. |
| `fire.slag_pit` | Slag Pit | drop-off | Where Stokers tip their ore. |
| `fire.vent_stack` | Vent Stack | supply | A chimney of vents that feeds the army. |
| `fire.plasma_forge` | Plasma Forge | production | Forges every Fire combat unit (FD5's "plasma forges"). |
| `fire.magma_crucible` | Magma Crucible | tech | Researches the Magma Mortar and the Pyroclast. |
| `fire.brazier` | Brazier | static defence | A fire bowl on a plinth that shoots ground and air. |
| `fire.obsidian_wall` | Obsidian Wall | wall | A slab of black glass. |
| `fire.obsidian_gate` | Obsidian Gate | gate | An obsidian wall that opens for its own team. |

Research (`rts/data/research/fire/`, the `<unit>_plans` pattern of the other trees): `fire.magma_mortar_plans` "Magma Mortar Plans" (gates the Magma Mortar) and `fire.pyroclast_plans` "Pyroclast Plans" (gates the Pyroclast), both at the Magma Crucible, numbers as revision 1's 3.3.

Faction: `id` `fire`, `display_name` "Fire" (FD1), `mechanic_id` `scorching`, `hq_unit` `fire.caldera`. Fourteen units, as revision 1 counted.

## 2. Burnout

### 2.1 Definition

**Burnout is an active unit ability.** A player selects Fire combat units and presses Burnout; each one burns part of its own health to run hot for a few seconds: it moves faster, hits harder, and every shot it fires scorches the target's tile, as the Slagfist's blows always do. Then it goes on a long cooldown. Fire has no healing, so the health is gone for good.

| Property | Value (every number a placeholder, in `tuning/fire.json`) |
| --- | --- |
| Who | units listed in `burnout_units`: the five combat units (Ember Slinger, Slagfist, Skyburner, Magma Mortar, Pyroclast); not the Stoker, the Caldera or buildings |
| Command | `burnout`, one unit per command, no target |
| Cost | `burnout_health_cost_fraction` 0.25 of the unit's maximum health, taken at once; refused if the unit's health is not above that amount, so Burnout never kills its own unit |
| Burst | `burnout_duration_seconds` 6: speed x `burnout_speed_multiplier` 1.3, damage x `burnout_damage_multiplier` 1.5, and its shots scorch the struck tile (Scorching's rules: slow, burn, boil) |
| Cooldown | `burnout_cooldown_seconds` 30, counted from the cast (never shorter than the burst) |
| State | per unit ID: end tick of the burst and ready tick; dropped when the unit leaves the world |

**Consistent with the name and with Scorching.** The unit burns itself out for a burst; the burst spreads scorch (FD2 "damages and slows", FD3 "fire scorches it"), so Burnout is how Fire's non-splash units take part in Scorching.

**Simple to build.** Two existing hooks carry the whole effect: `ISpeedModifier` (Momentum and Tailoring use it) and `IDamageModifier` (Momentum uses it). Scorch on strikes reuses Scorching's shot hook (FC-1). No core change.

**Deterministic.** Integer ticks, `Fix64` multipliers, state in a sorted dictionary keyed by entity ID, no random draw; the cast is a command applied in (issuer, sequence) order.

**Clear cost.** A quarter of the unit's maximum health, permanently, plus 30 s without the ability.

**Replacement cannot reset it for free (Earth lesson 4).** Earth's recast lost a Guardian's cooldown because the recast unit got a new ID. Fire has no replacement path (recasting needs a Tailoring unit), so the only way to get a "fresh" Burnout is to train a new unit at full price: the cost of a reset is a whole unit. The spec states the rule for any future replacement path (carry the entry to the new ID).

**The AI uses it.** Rule BU (spec F4): an own listed unit casts when enough visible enemy army is inside its weapon reach and its health after paying stays above a profile fraction. Every threshold is in the AI profile.

### 2.2 Why this and not the steer as written (three lines)

1. Damage x1.5 instead of a faster attack rate: the same damage per second through the existing `IDamageModifier`, where attack rate would need a new core hook in the cooldown code.
2. Scorch on strikes, not on every tile walked: it reuses the Scorching shot hook; a trail needs per-unit last-tile state and would boil water on every tile a burning unit crosses.
3. Health only, no extra self-debuff after the burst: there is no healing, so the health cost is already permanent and easy to read; one cost is simpler to explain and to balance.

### 2.3 Alternatives considered

- **Heat (passive):** units heat up while firing and overheat into a slow. Rejected: nothing to press, so no playtest button and no AI rule; per-shot state on every Fire unit.
- **Sacrifice:** the unit dies in an explosion. Rejected: needs a rule for self-kills and kill credit, and an AI that spends whole units is hard to keep from wasting them.

## 3. What the developer reviews at the playtest

The names (section 1), Burnout as defined (2.1) and its feel: whether a quarter of maximum health is the right price, whether 6 s and 30 s read well, and whether the AI's use of it looks sensible. Every number is a placeholder in `rts/data/tuning/fire.json` or the AI profile, so a change is a data edit.

Art is not part of this proposal: nothing is generated without the developer. Unity shows cubes until the developer gives a brief.
