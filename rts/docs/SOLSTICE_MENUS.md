<!-- rts/docs/SOLSTICE_MENUS.md -->
# Solstice menus · Unity implementation plan

The runtime uGUI changes, textures, font files, licence and Unity metadata are committed together. The existing PC worktree should take the **V18** version. The two branches contain equivalent menu work for different tutorial loaders. Pick one.

| Target | Menu branch | Tested parent | Tutorial file source |
| --- | --- | --- | --- |
| Existing pc/solstice-v18 worktree | [review/solstice-menus-v18](https://github.com/Smoketsu/RTSGame/tree/review/solstice-menus-v18) | e0d063e on review/art-v18 | Local campaign directory |
| Mainline desktop or WebGL | [review/solstice-menus](https://github.com/Smoketsu/RTSGame/tree/review/solstice-menus) | 239c897 on main | GameFiles, including packed content |

[Title and skirmish preview](art/menus/Solstice-Preview.jpg) · [21-page visual review](art/menus/Solstice-Menus.pdf) · [Editable menu symbols](art/menus/source)

The PDF contains design renders. Battle backgrounds use the existing round 11 concept art, and the HUD examples use sample match states. The map images come from the repository data. Use the views to compare hierarchy and spacing. Capture fresh Game views for sign-off.

## 1. Bring the menu commit into the working copy

Save open scenes, close Unity and run from the repository root. Start from a clean worktree. Preserve the local V18 assets, two-tick timing work, import fixes, Wave event, vertical walls, health bars and any local smoke scripts. This change only needs the menu commit. It does not require another import of the model or terrain releases.

For the PC worktree, run the following in PowerShell. The V18 review branch has one menu commit on top of e0d063e. Cherry-picking just that change leaves the current simulation and timing history alone.

```powershell
git status --short --branch
git fetch origin refs/heads/review/solstice-menus-v18:refs/remotes/origin/review/solstice-menus-v18
git show --stat --oneline origin/review/solstice-menus-v18
git cherry-pick -x origin/review/solstice-menus-v18
```

For a mainline checkout use the following commands instead.

```powershell
git status --short --branch
git fetch origin refs/heads/review/solstice-menus:refs/remotes/origin/review/solstice-menus
git show --stat --oneline origin/review/solstice-menus
git cherry-pick -x origin/review/solstice-menus
```

If local menu changes conflict, merge the visual construction into the existing handlers. Keep the checkout's tutorial file loader. Preserve the WebGL Quit guards, all match request fields and the existing command callbacks. To cancel a conflicted pick use `git cherry-pick --abort`. No separate ZIP, patch, scene edit or extra canvas is needed. If a checkout already contains the menu ZIP changes, compare its files before applying anything.

## 2. Import and inspect in Unity 6

1. Open `rts/src/Game` in the editor version pinned by that checkout. Wait for import and script reload. Check the console for resource, duplicate GUID, missing script and font errors.
2. In `Assets/Resources/Solstice`, check that Horizon, Factions, Solstice and the symbols resolve as Texture2D assets. The faction atlas uses four quadrants. Keep its dimensions, alpha and clamp settings. Both Space Grotesk fonts must include their dynamic font data. Keep OFL.txt with the fonts.
3. Enter Play Mode with the normal idle startup and no forced script. AutoBootstrap constructs the Menu or HUD canvas at runtime. Keep one EventSystem with the Input System UI module. If a saved scene provides a canvas, check that it also uses Scale With Screen Size, 1920 × 1080, Expand. Confirm the painting disappears when a match starts.
4. Compare 1920 × 1080, 1280 × 720, 16:10, 4:3 and 21:9. The painting can crop at the edges. All foreground actions, slot rows and status text should remain visible. Check mouse hits on each edge after resizing.

## 3. Verify player flows

| Area | Exercise | Pass condition |
| --- | --- | --- |
| Main menu | Open each entry, use Back or Esc, launch First Flight and return | No duplicate canvas, title or background in play. Quit is absent in browser builds. |
| Skirmish | Cycle all four maps, each portrait, teams, kind, profile and seed mode | Slot numbers align with map starts. The large diamond is the Core. Mint and amber dots mark common and rare resources. A portrait changes only the sole human slot. |
| Validation | Try zero and two humans, one team, a closed opponent, a negative seed, then 0 and 2147483647 | Start is blocked with a readable reason for invalid settings. Valid manual seeds are retained. Random restarts still draw a fresh seed. |
| Roster scaling | With a local test fixture, try five and eight slots | The tip clears before it can cover rows. The portrait strip yields to the roster for six or more slots. The seed and footer remain usable. |
| Live HUD | Select a worker, press B, place a structure, switch to a producer, train, cancel, research and cast an ability | Hotkeys, disabled requirements, affordability, queue progress and cooldowns remain legible. Small selections use compact cards. No input passes through panels. |
| Core and tutorial | Capture the Core, choose a cycle, then check First Flight objectives, hints and messages | The chosen cycle stays highlighted. Wrapped objectives and notices remain readable. |
| F10 and results | Open mid-match, resume, restart, cancel surrender, then surrender. Check early elimination, Keep watching, win, loss, draw, mission complete, failure and timeout | The live clock continues during the menu. Correct actions appear for observer, desktop and browser states. The end screen stays above the HUD. |
| Replays | Test an empty folder, an unreadable file, multiple pages and a recording from the same build | Failed rows explain the error. Valid rows play. Space, speed changes, Tab, checkpoint status, progress and return work. The order card stays hidden during playback. |

## 4. Verify and report

Run the existing smoke and replay checks for the target checkout. Compare hashes with the same build and data before the menu commit. No simulation, AI, campaign, networking, projectile or balancing file is in this change. Keep local V18 release content outside the public push.

Capture the main menu, setup, in-match build and production cards, replay viewer and results at the target resolution. Record the branch and commit, Unity version, build target, console errors, input failures and any deviations from the review. If rollback is necessary, revert the local cherry-picked menu commit and let Unity reimport.

## Checks already performed

Both versions compiled outside the editor against managed dependencies from the V18 Windows player. The mainline variant also compiled with UNITY_WEBGL defined. A headless layout harness using stand-in UI components exercised the four maps, faction selection, slot and seed validation and replay paging. The 21-page review passed the sampled button bounds and overlap checks. Editor import, real pointer input, runtime rendering, the private PC worktree and fresh player builds still need verification.
