# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project overview

- Multiplayer action RPG built in Unity **6000.4.7f1** (Unity 6), 2D (Tilemap and 2D packages are installed) with the Universal Render Pipeline.
- Networking: **Netcode for GameObjects 2.11.2** with **Unity Multiplayer Services 2.1.3** (Lobby/Relay/Sessions as needed) and Multiplayer Tools.
- Input: **new Input System** (`com.unity.inputsystem` 1.19.0). Do not add `UnityEngine.Input` calls; use the Input System.
- UI: uGUI (`com.unity.ugui`) and TextMesh Pro. Check the existing UI scripts before introducing UI Toolkit.

## Repository layout

- `Assets/_Scripts/` is the main code root. Subfolders:
  - `Camera/`, `Characters/` (Player, Enemy, NPC, state machines, skills, stats), `Combat/`, `Effects/`, `Environment/`, `Interfaces/`, `Manager/`, `Misc/`, `Network/`, `UI/`, `Utilities/`
- `Assets/Prefabs`, `Assets/Scenes`, `Assets/ScriptableObjects`, `Assets/Widgets`, `Assets/Multiplayer Widgets`, `Assets/Art`, `Assets/Animation`, `Assets/Shaders`, `Assets/Resources`, `Assets/Settings`.
- Do not edit `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, `Assembly-CSharp*.csproj`, or `.vs/`. These are generated.
- `GeneratedAssets/` and `GeneratedAssets_deleted/` are not source. Do not modify them without asking.

## Code conventions

- Follow the existing patterns in `_Scripts/Characters` before adding new ones. Player and enemy/NPC logic use a **state machine** with one class per state under a `States/` subfolder. Add new behaviour as a state, not as a large `if` chain.
- Networked classes derive from `NetworkBehaviour`. Only the server modifies authoritative state (health, stats, inventory, loot, quest progress). Clients request changes with `ServerRpc` and receive updates with `ClientRpc` or `NetworkVariable`.
- Use `[SerializeField] private` fields instead of public fields. Use `ScriptableObject`s for data definitions (skills, items, stats), not hard-coded values.
- Keep one `MonoBehaviour` per file, and name the file after the class.
- Do not use `Find`, `FindObjectOfType`, or `GameObject.Find` in per-frame code. Cache references in `Awake` or `OnNetworkSpawn`.
- Do not allocate in `Update`. Avoid LINQ and string concatenation in hot paths.

## Unity workflow

- Prefer editing scripts and prefabs by reading the YAML or the C# code. Do not change `.meta` files or GUIDs. Do not rename or move assets outside Unity. Moving files outside the Editor breaks references.
- Scene and prefab edits are easier to make in the Editor. Ask before making large changes to `.unity` or `.prefab` YAML.
- After changing C# code, check that it compiles. Use the Unity Editor console, or the Unity MCP/Editor if available, to confirm there are no errors.

## Testing

- Tests use **Unity Test Framework 1.6.0**. Put EditMode tests in an `Tests/EditMode` folder and PlayMode tests in `Tests/PlayMode`. Run them from the Test Runner window.
- For networking changes, test with **Multiplayer PlayMode** (Multiplayer Play Mode 2.0.2) using at least two clients.

## Git

- Work on feature branches. Do not commit directly to `main` unless asked.
- Keep commits focused. Do not commit `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, or `.vs/`. `.gitignore` should cover these; check before committing.
- Do not commit `.meta` files separately from their assets.

## Things to ask before doing

- Changing networking topology, authority model, or the serialization format of saved player data.
- Deleting or renaming scenes, prefabs, or ScriptableObjects that other assets reference.
- Changing package versions in `Packages/manifest.json`.
- Anything in `GeneratedAssets*`.

## Notes for Claude

- The project is large (around 6,000 C# files under `Assets`). Use targeted searches on the specific folder rather than whole-project scans.
- Prefer the existing abstractions (state machines, `CharacterStats`, `PlayerSave`, network managers in `_Scripts/Network`) over new parallel systems.
