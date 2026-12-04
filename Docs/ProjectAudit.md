# SOLEDAR — Project audit against the full blueprint

Date: 2026-11-19 · Updated: 2026-12-04 · Editor: Unity 6.3 (6000.3.x) · Scope: read of every script, scene, prefab and
ScriptableObject in the repo, plus live play-mode checks where noted.

This audit answers the blueprint's "first task" (inspect the project before building more) and
sets the order for the next phases. It records what is actually in the project, not what is planned.

## 1. What exists and works

| System | State | Where |
| --- | --- | --- |
| Movement: run, variable jump, coyote time, jump buffer, wall slide/jump, dash (+ trail), double jump gated on `windOfAtlas` | Built, verified in earlier phases | `Player/PlayerMovement.cs`, `PlayerInputReader.cs` |
| Input: keyboard + gamepad (A/B/X/Y, Start), Input System actions asset | Built | `Assets/InputSystem_Actions.inputactions` |
| Combat: 3-hit Khoumya combo, up/down/dash attacks, hitboxes, i-frames, knockback, hit-stop, camera shake | Built | `Player/PlayerAttack.cs`, `Combat/*` |
| Health: 5 masks, damage flash, respawn, death pit | Built, verified | `Player/PlayerHealth.cs`, `Player/PlayerRespawn.cs` |
| Enemies: Dust Crawler, Medina Guard, Medina Warden, Lost Soul (ranged) with data assets and state AI | Built | `Enemies/*`, `ScriptableObjects/Enemies/*` |
| Boss: The Gatekeeper with phases, arena lock, boss bar, intro/death, reward | Built, verified | `Enemies/GatekeeperBoss.cs`, `World/BossArena.cs` |
| World: Sunken Medina, Silent Palace, doors, keys, benches (save/rest/cp), room discovery, scene transitions | Built, verified | `Scenes/*`, `World/*` |
| Persistence: versioned JSON save, health/position/keys/doors/abilities/bosses/rooms/items/charms/dirhams/scene checkpoint, corrupt-file fallback | Built, verified | `Core/SaveManager.cs`, `Core/SaveApplier.cs` |
| Dialogue: data assets, typing, skip, speaker/body/hint hierarchy, NPC + one-item merchant chain | Built | `Dialogue/*` |
| UI: main menu (New Game/Continue), pause stack (Abilities, Map, Inventory, Quests, Settings, Main Menu, Quit), relic shop, masks, Echo Energy meter, currency, boss bar, prompts, dialogue, banners, ink fader | Built, verified | `UI/*` |
| Echo Energy + Lantern healing: energy from landing hits, hold-to-focus heal, bench refill, HUD meter | Built, verified 2026-11-22 | `Player/PlayerEnergy.cs`, `Player/PlayerHealing.cs`, `UI/EnergyUI.cs` |
| Quests: six authored assets, read-only projection of doors/bosses/abilities/relic ownership, pause log with summary and relic progress | Built, verified 2026-12-04 | `Core/QuestDefinition.cs`, `Core/QuestCatalog.cs`, `Core/QuestLog.cs`, `UI/QuestsPanel.cs` |
| Camera follow + shake | Built (pre-Cinemachine) | `Combat/CameraShake.cs`, camera rig in scenes |

Placeholder art across the board (`Docs/AssetRegister.md`): tiles, characters and UI are original
temporary shapes, not production art.

## 2. Gaps against the blueprint

Ordered by what blocks the 15–30 minute vertical slice, not by ambition.

1. ~~No Echo Energy and no healing.~~ Done 2026-11-22: energy, focus healing, bench refill and HUD meter.
   Inventory now exists; Lantern upgrades (heal count, focus speed) remain open.
2. ~~No map.~~ Done 2026-11-22/23: the pause Map page draws charted rooms, the player, benches and NPCs, with fog-of-war from `discoveredRooms`. Still open: collectible/boss markers and the city-wall/upper-medina rooms (including Aisha) outside the four charted Medina chambers.
3. ~~No inventory / charms / relics.~~ Done 2026-11-29: seven relic assets, three-notch loadout,
   live effects, a pause Inventory page, six world pickups and the Relic Peddler shop (dirham prices
   are charged, purchases persist). Still open: relic art beyond the placeholder shapes and vendor dialogue.
4. ~~No settings.~~ Done 2026-11-29: master/music/SFX volumes, fullscreen and screen-shake toggle,
   stored in PlayerPrefs outside the run save, and the volume sliders drive the live audio layer
   (2026-12-04). Still open: key/button remapping.
5. ~~No audio.~~ Done 2026-12-04: `GameAudio` with a per-region ambience bed and a 12-voice SFX pool,
   22 hooked one-shots and runtime player footsteps. Still open: a mixer (groups/snapshots/ducking),
   spatialised world sound and original music.
6. ~~Pause menu is four actions.~~ Done 2026-12-04: eight-action stack with Abilities, Map, Inventory,
   Quests, Settings, Main Menu and Quit, plus the vendor-opened relic shop. All blueprint pause
   submenus now exist.
7. **Two gameplay regions, not six.** Sunken Medina and Silent Palace are built; Kasbah, Dunes,
   Cistern, Sanctum are not. The vertical slice only needs Medina, so this is intentional for now.
8. ~~No quest system.~~ Done 2026-12-04: six authored quests and a read-only pause log projected from
   existing save flags; no schema bump. Still open: save slots, language/localisation and the Steam
   layer. Quest rewards, turn-in steps and a tracking HUD are not built.
9. **No automated tests.** 0 test files; verification has been manual/MCP-driven per phase.
10. ~~Ability set is partial.~~ Updated 2026-12-04: dash, double jump (Wind of the Atlas), Shadow
    Passage, Lantern heal and Descent of Ash exist; `AbilityGate` blocks use saved abilities. No new
    ability is required for the current slice.

## 3. Recommended order for the next increments

Each is small enough to finish and verify in one pass, and each unblocks the next.

1. ~~**Pause submenus**~~ Done: Abilities (2026-11-22), Map (2026-11-22/23), Inventory + charms
   (2026-11-29), Settings (2026-11-29), Quests (2026-12-04). The pause stack now has eight actions
   and the vendor-opened relic shop.
2. ~~**Audio pass**~~ Done 2026-12-04: region ambience, combat/movement SFX, Settings-driven volumes.
   Remaining polish: mixer groups/ducking, spatialised enemy and projectile sound, original music.
3. **Quest depth (optional)** — the page is a read-only projection; add rewards, turn-in steps or a
   tracking HUD only if the vertical slice needs them.
4. **Content** — build the remaining regions (Kasbah, Dunes, Cistern, Sanctum) after the vertical slice.
5. **Platform/tests** — save slots, localisation, Steam layer and automated tests.

## 4. Technical notes for whoever continues

- Legacy `UnityEngine.UI.Text` only; no TMP in this project yet. Type hierarchy comes from
  `UI/SoledarUITheme.cs` tokens (display 84 / title 40 / heading 22 / body 21 / label 20 / small 15).
- The MCP `RunCommand` reports only its own assembly; after editing project scripts, check
  `Unity_GetConsoleLogs` for real compile errors before trusting "command executed".
- When the MCP relay is unavailable, a temporary `[InitializeOnLoad]` editor runner plus a play-mode
  probe works. Remove both scripts, refresh Unity, and confirm a clean recompile and an unchanged save
  hash before committing.
- Play-mode frames freeze when the editor is unfocused: set `Application.runInBackground = true`
  during a test and revert `PlayerSettings.runInBackground` afterwards.
- Game view is 568×473; use a temporary camera + RenderTexture for readable HUD captures, and read
  colors numerically — the offscreen capture can render darker than the real overlay canvas.
- The project is under git; see `git log` for the latest committed increment. `Assets/_Recovery/`,
  `.agents/` and `ProjectSettings/Packages/com.unity.ai.assistant/` are pre-existing untracked files.
