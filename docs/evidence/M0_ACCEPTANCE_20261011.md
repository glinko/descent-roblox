# M0 final acceptance — 2026-10-11

Result: passed. Revision: Git tag `m0-foundation` (use `git rev-parse m0-foundation` for the commit). M1 is not implemented.

## Environment and saved place

- Local Roblox Studio installation: version-9b554450a0fc4e65; process RobloxStudioBeta.exe.
- Canonical place: C:\Users\admin\viruswar\descent-roblox\ProjectDescent.rbxlx.
- Closed the saved place, reopened the canonical path through Studio's Open dialog, and inspected its Edit DataModel through the built-in local MCP.
- Reopened MCP session: 4c7dc915-3622-4b9c-bf5b-4b83ba67149f, name ProjectDescent.rbxlx.
- Original Documents/descent/ProjectDescent.rbxl remained unchanged, SHA256 B421DF73D98E38E622178C19E9F9510B45DDE2C08CF1042976892A696CDD2C2E.

## Script Sync

| Studio instance | Parent chosen in Sync to… | Resulting source |
|---|---|---|
| ReplicatedStorage.Shared | src | src/shared |
| ServerScriptService.Services | src/server | src/server/Services |
| ServerScriptService.ServerBootstrap | src/server | src/server/ServerBootstrap.server.luau |
| StarterPlayer.StarterPlayerScripts.Controllers | src/client | src/client/Controllers |
| StarterPlayer.StarterPlayerScripts.ClientBootstrap | src/client | src/client/ClientBootstrap.local.luau |

- Sync icons on all five roots resumed after closing and reopening the place. Services and Controllers remain empty, as intended for M0.
- A temporary comment added to each of ProjectConfig, ServerBootstrap and ClientBootstrap on disk appeared in Studio Source and ScriptEditorService.GetEditorSource.
- A second temporary comment appended through ScriptEditorService.UpdateSourceAsync appeared in all three disk files.
- Original source backups are retained under snapshots/M0-sync-verification. Restored all three sources, allowed sync to settle, and saved again. No probe markers remain in the source files or place.
- Parsed the saved XML place and compared all three script sources with their disk files after normalizing line endings: all match. No unexpected script was found in the saved place.
- The first nested Shared export is preserved under snapshots/Shared-first-sync-export, outside the active sync tree.

## DataModel

- Shared contains Config/ProjectConfig and the empty Types, Math, Weapons and Net folders. Remotes is empty.
- Services and Controllers are empty; the two bootstraps are Script (RunContext.Server) and LocalScript respectively.
- ServerStorage Ships, Weapons, Pickups and Maps are empty.
- Workspace Arena, Ships, Projectiles and Runtime are empty. Original Baseplate and SpawnLocation are preserved.
- ProjectConfig: Milestone = M0, GameplayEnabled = false.

## Blank playtest

Started Play through the local MCP, inspected both runtime DataModels, captured the viewport, then stopped Play and confirmed Edit mode.

Server inspection: one player; ServerBootstrap enabled with RunContext.Server; Services has zero children; GameplayEnabled=false.

Client inspection: LocalPlayer and character present; PlayerScripts.ClientBootstrap is a LocalScript; Controllers has zero children; GameplayEnabled=false.

Output before and after stopping contained exactly:

```text
[Project Descent] M0 server ready (M0)
[Project Descent] M0 client ready (M0)
```

No warning or error was returned by Studio Output. The screenshot shows the standard avatar on the preserved baseplate and spawn:

![M0 blank playtest](m0-blank-playtest-20261011.jpg)

## Desktop operation

The parent workspace's desktop-controller/DesktopController.exe supplied mouse coordinates, Escape/Enter and Unicode paths for native Windows dialogs. It successfully dismissed the missing ms-gamingoverlay popup without user attendance. This program operates locally through Win32 SendInput at normal privilege, with optional window-handle checks. It has no listener or network dependency. Screenshots use the installed Computer Use integration.

No publishing, third-party models or gameplay systems were added during M0.
