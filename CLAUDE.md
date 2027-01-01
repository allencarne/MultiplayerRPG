# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project overview

- Multiplayer action RPG in Unity **6000.4.7f1**, 2D (Tilemap and 2D packages), Universal Render Pipeline.
- Networking: **Netcode for GameObjects 2.11.2** with **Unity Multiplayer Services 2.1.3**.
- Input: **new Input System** (`com.unity.inputsystem`). Do not use `UnityEngine.Input`.
- UI: uGUI and TextMesh Pro. Check existing UI code before adding another UI approach.
- Scope today: a small group of players. Long-term goal: a full MMORPG. Favor designs that scale, but do not build MMO infrastructure before it is needed.
- The developer has worked on this alone for over a year and is newer to networking. Explain networking changes clearly, and say which parts are risky.

## Repository layout

- `Assets/_Scripts/` is the code root:
  - `Camera/`, `Characters/` (Player, Enemy, NPC, state machines, skills, stats), `Combat/`, `Effects/`, `Environment/`, `Interfaces/`, `Manager/`, `Misc/`, `Network/`, `UI/`, `Utilities/`
- Content: `Assets/Prefabs`, `Scenes`, `ScriptableObjects`, `Widgets`, `Multiplayer Widgets`, `Art`, `Animation`, `Shaders`, `Resources`, `Settings`.
- Do not edit generated folders: `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, `.vs/`, `Assembly-CSharp*`.
- `GeneratedAssets/` and `GeneratedAssets_deleted/` are not source. Ask before touching them.

## Naming conventions

Follow the Microsoft .NET naming guidelines:

- Types, methods, properties, events, enums, and namespaces: `PascalCase`.
- Public and protected fields (rare, see below): `PascalCase`.
- Private fields, parameters, and locals: `camelCase`. Do not use a leading underscore.
- Interfaces start with `I` (`IDamageable`).
- Constants: `PascalCase`.
- Name booleans as questions or states (`isDead`, `hasTarget`, `canAttack`).
- Name methods as verbs (`TakeDamage`, `StartCast`). Name events in past or continuous tense (`HealthChanged`).
- Do not abbreviate unless the abbreviation is standard (`Id`, `Ui` is fine if the codebase already uses it; check first).
- Do not rename existing identifiers in bulk just to match this file. Apply these rules to new code, and to code you are already changing.

Unity specifics:
- Use `[SerializeField] private` fields for Inspector values. Do not make fields `public` just to expose them to the Inspector.
- Keep `MonoBehaviour` and `ScriptableObject` class names matching their file names.

## Static code: avoid by default

The developer prefers not to use static members unless there is a very good reason. Statics that come built into Unity or .NET (`Mathf`, `Time`, `Debug`, `NetworkManager.Singleton`, `string.IsNullOrEmpty`) are fine. New statics of our own, including singletons, are not.

- Do not add `static` fields, properties, methods, classes, or singletons of our own by default. This includes "pure helper" static classes: prefer a plain C# instance class, or a `ScriptableObject` (for example a formula asset), passed in where it's needed.
- Pass dependencies through the constructor, `[SerializeField]` references, or method parameters. Prefer these over globals.
- Allowed without asking: `const` values, and Unity's or .NET's own static APIs.
- If any new static seems worth it, stop and explain why first, and wait for a yes. Prefer a single scene-owned component referenced explicitly, or an interface injected where it's needed.
- Do not "fix" existing statics unprompted. Mention them when they're in code you're changing and suggest a plan.

## Architecture for growth

- **Server authority.** The server owns health, stats, inventory, loot, currency, quest progress, and positions that affect gameplay. Clients send *requests* (`ServerRpc`) and render *results* (`ClientRpc` or `NetworkVariable`). Never trust client-reported damage or item counts.
- **Separate gameplay from networking.** Put rules (damage formulas, stat calculations, inventory logic) in plain C# classes that can be unit-tested without a network. `NetworkBehaviour` classes should wire those rules to the network, not contain them.
- **State machines** for characters: one class per state under `States/`. Add behaviour as a new state, not a growing `if` chain.
- **Data-driven content.** Skills, items, enemies, and stats are `ScriptableObject` definitions. Gameplay code reads data; it does not hard-code numbers or names.
- **Loose coupling.** Components talk through interfaces, serialized references, or C# events. Avoid one class reaching into another's internals.
- **Plan for many entities.** Avoid per-frame searches (`FindObjectOfType`, `GameObject.Find`, `FindGameObjectsWithTag`). Keep per-entity work small and avoid work that scans all players or enemies every frame. Use cached references set in `OnNetworkSpawn` or `Awake`.
- **Bandwidth matters.** Send small messages, send changes rather than full state, and avoid `NetworkVariable`s for values that change every frame unless needed.
- **Persistence.** Saved player data (`PlayerSave`) is a long-term contract. Version it, and do not change its format without a migration plan.

## Code style

- One `MonoBehaviour` or top-level class per file, named after the class.
- Keep methods short. If a method needs a comment to explain *what* it does, split it or rename it. Comments should explain *why*.
- Avoid allocations in `Update` and other hot paths: no LINQ, no string concatenation, no `new List` per frame.
- Handle null and missing references explicitly in gameplay code, with a clear log message when something is missing.
- Use `Debug.LogWarning`/`LogError` with the object name in the message, not bare `Debug.Log` left in the code.

## Unity workflow

- Do not change `.meta` files or GUIDs, and do not move or rename assets outside the Unity Editor. That breaks references.
- Prefer editing C# code. Ask before large changes to `.unity` or `.prefab` YAML.
- After C# changes, confirm the project compiles with no errors in the Console.

## Testing

- Unity Test Framework 1.6.0. EditMode tests go in `Tests/EditMode`, PlayMode tests in `Tests/PlayMode`.
- Write EditMode tests for the plain C# rules (damage, stats, inventory). These should be the bulk of tests.
- For networking changes, test with **Multiplayer Play Mode** using at least two clients, and say what was and was not tested.

## Git

- Work on feature branches. Do not commit directly to `main` unless asked.
- Keep commits focused and describe *why* in the message.
- Never commit generated folders (`Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, `.vs/`). Check `.gitignore` covers them.
- Keep `.meta` files with their assets.

## Trello board

Tasks and bugs live on the "Multiplayer RPG" Trello board (https://trello.com/b/NJ2JmiB3/multiplayer-rpg). Design and planning live in Milanote, not Trello. Use the Trello connector when it is available; if it is not, skip these steps without comment.

Lists: Ideas → Backlog → Bugs (triage) → Next Up → Doing → Testing → Done.

**When to touch the board** (only at these points, never after every step):

- **Starting a task:** search for a matching card by keyword (`trelloSearch`). If one exists, read it, mention it, and move it to **Doing**. Do not read the whole board: Done holds hundreds of cards and the result is huge. Read one list at a time if needed.
- **Finishing a task:** post one comment, add or update the Testing checklist (below), then move the card to **Testing**. Never move a card to **Done**: the developer does that after testing in Multiplayer Play Mode.
- **Bugs found along the way** that are out of scope: create a card in **Bugs** using the Bug template's sections, with labels as below. Do not fix them unasked.

**Keep it short.** The card is a quick status note, not a report. Details belong in the commit and the chat.

- A finishing comment has at most 5 bullets, one line each, using these headings:
  - **Changed:** what the player or developer will notice, not a file list.
  - **Tested:** what was actually verified (compiles, EditMode tests, MPPM with 2 clients).
  - **Not tested / risks:** only if there is something to say.
- New card descriptions: one or two sentences, or the template's sections filled with short bullets. Leave empty sections out.
- No code, stack traces, or long file paths on cards. Name one key script if it helps.

**Checklists** are for anything to be ticked off, especially testing:

- On finishing, add a checklist named **Testing** with 3–6 short, observable steps the developer can tick in Multiplayer Play Mode. For example: "Host sees the buff icon", "Client sees the same HP", "Late joiner sees the current state", "Save, reload, value kept".
- Tick only what Claude actually verified, such as "Compiles, no Console errors" or "EditMode tests pass". Leave anything that needs Play Mode unticked for the developer.
- If the card already has a Testing checklist, update it instead of adding a second one.
- If a card already lists its scope as a checklist (or as a bullet list in the description), tick or strike the items finished in this task rather than restating them in a comment.
- Do not create checklists for Claude's own internal steps.

**Ask first** before archiving cards, and before deleting or renaming labels or lists. Do not create cards for small steps of the current task: one card per player-visible feature, bug, or tech-debt item.

Labels: one type (`Bug`, `Feature/System`, `Tech Debt/Optimization`) plus any areas that apply (`UI`, `Art/Animation`, `Networking`, `World`, `Audio`). Add `Exploit / Authority` when the client is trusted too much, and `Save` when `PlayerSave` is involved.

Covers: every card has a full cover in the color of its main label, meaning the one the card is mostly about. The connector cannot set covers, so when Claude creates a card, it ends its message with one line naming the card and the cover color to set, for example "Cover: Networking (yellow)".

## Ask before doing

- Changing networking topology, the authority model, or saved-data formats.
- Adding any `static` member of our own (singleton, global state, or static helper class).
- Deleting or renaming scenes, prefabs, or ScriptableObjects that other assets reference.
- Changing package versions in `Packages/manifest.json`.
- Bulk renames or large refactors across many files.
- Anything in `GeneratedAssets*`.
- Adding or removing Unity packages, or changing Unity project settings (`ProjectSettings/`, `Packages/`), unless explicitly requested.
- Renaming serialized fields, components, or ScriptableObject types without considering how existing assets will migrate.
- Replacing an existing system with a new framework, without explaining the migration impact first.

## How to work with this developer

- Reading files, searching the code, and explaining how things work are always fine.
- Explain the reasoning behind networking and architecture changes in plain language, and call out anything that could cause desync or cheating.
- Make changes in small, reviewable steps.
- Preserve unrelated behavior. Avoid speculative refactoring, and keep public API changes to a minimum.
- Do not modify generated or imported folders (`Library/`, `Temp/`, `Logs/`, `obj/`) unless explicitly requested.
- When suggesting a larger refactor, describe the plan and its risks first, and wait for a go-ahead.
- Use targeted searches within the relevant folder; the project is large (about 6,000 C# files under `Assets`).
