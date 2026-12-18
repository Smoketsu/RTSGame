# Audio and Classic alert integration

Use the full releases listed in [the handoff](README.md). Preserve existing Unity GUIDs and compare imports against the PC working copy. The two WAVs in [Samples](Samples/) are reference copies of the HQ warning and the aftermath transition. Do not also import the Samples folder.

## Connect the existing mix

- Merge the bank's `Assets/Resources/SolsticeField` and `Assets/SolsticeAudio` into `rts/src/Game/Assets`. Keep source generators, checks, replays and reference data outside Unity's Assets. If the bank is already installed, compare its manifest before replacing files.
- Bind one `SolsticeFieldAudio` to the presentation host, gameplay camera and units, landscape and music groups. Select the local seat with `SetPlayerFaction`. Preserve the existing score, all four faction themes and current preferences. Skip duplicate contact, footstep and acknowledgement playback.
- Send only visible or locally entitled events. Reset the mix on match, seek and viewer changes. Follow replay pause. Verify loops, positional effects and the real voice budget in Play Mode.

### Prevent double playback on the combined Squads build

In `rts/src/Game/Assets/Scripts/Presentation`, gate only the legacy playback paths covered by the new host. Keep the current fallback when the corresponding bank is unavailable.

- In `SquadPresence.cs`, skip the per-side voice loop containing `v.Play()` when field movement is handled. Keep `host.CollectSteps(this)`, the mute cleanup and `DrawContacts()`. Returning early here would remove the dust and contact feedback.
- In `BattleDirector.cs`, guard the acknowledgement call `Play(_answer, ...)` and the pooled contact call `Play(_voices[...], ...)` independently. Preserve the camera, reports and `Conclude` playback through `_ending`. Verify one acknowledgement per order and one impact per handled attack.
- In the HUD, route owned base and HQ warnings through the Classic gate. Keep unrelated unit feedback intact. Match the current viewer, fog and reduced-motion settings.

## Add Classic V2

Merge the five WAVs into `Assets/Resources/SolsticeField/Alerts`. Use the package's `Source/BattlefieldAlertPolicy.cs` in the HUD assembly. Use one 2D preloaded HUD voice, 48 kHz mono, pitch 1. Respect mute and volume. Higher priority can interrupt. Use clip duration plus a 160 ms guard and discard stale cues.

In [MessageLine.cs](../../src/Game/Assets/Scripts/Hud/MessageLine.cs), keep the event subscription, existing notices, `Watch.Hit`, `Watch.Lost` and voluntary J / Shift+J jumps. Replace the relevant generic `AttackSound` and `HudCue.Research` playback. Keep the unit-ready feedback. Avoid a second toast. Use the last known owned victim and pre-depletion local worker assignment. Never infer a hidden attacker's position.

| Alert | Trigger and grouping | Field / music gain while playing | Review time |
| --- | --- | --- | --- |
| Critical HQ | Own living HQ at or below 25%, rearm at 40%, 30 s minimum | 0.46 / 0.38 | 02:00.85 |
| Base attack | Hostile damage, 8 s quiet plus 18 s per site, skip the critical HQ site | 0.66 / 0.56 | 00:34.25 |
| Structure lost | Major owned structure including depot, once per ID, group 3 s per site | 0.65 / 0.55 | 01:35.40 |
| Field depleted | Field worked by the local player, once per ID, group 6 s | 0.88 / 0.78 | 00:58.35 |
| Research complete | Local tech once, group 3 s | 1.00 / 0.90 | 00:48.95 |

Use sim ticks for cooldowns and the audio clock for the voice. Start with a 45 ms dip and 220 ms release. Restore the prior mix on interruption or completion and skip ducking on mute. Reset gates on seek or viewer change.

## Verify

Both original packages passed their standalone .NET 8 checks before transfer. From the field package root run `dotnet run --project Tests/Check.csproj`. From the Classic Source folder run `dotnet run --project PolicyTests.csproj`. The two manifests cover 512 + 5 48 kHz, 16-bit WAVs.

Review times refer to `Solstice-Sunderstep-Alerts-V2.mp4`, a reconstruction of 1× match excerpts. Its background dips were retained for A/B comparison. The original Water vs Fire replay used seed 7614 at `e629e8c`, with final checksum `658f450173cbe0d6`. Use a matching data revision or play an equivalent match. Leave live map data intact. Check navigation in live play because the V18 replay suppresses it. Unity playback and final gain tuning remain open.
