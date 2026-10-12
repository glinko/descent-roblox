# M0 Studio setup runbook

## Already completed

- Inspected Place1 in the locally connected Roblox Studio instance.
- Preserved the starter Baseplate and SpawnLocation.
- Created Shared, Remotes, Services, Controllers, and the planned empty storage/workspace folders.
- Added ProjectConfig, ServerBootstrap, and ClientBootstrap to the open DataModel.
- Ran Play and returned to Edit. Output contained both expected M0 readiness messages and no reported warning/error.

## Remaining Studio work

The following checklist is retained as the setup procedure; it was completed on 2026-10-11. See the final verification below.

These steps use Roblox Studio's built-in Script Sync interface. Before resolving any sync prompt, review its proposed additions, changes, and deletions; preserve the DataModel and source versions when they differ unexpectedly.

1. Use File → Save to File As and save a copy as ProjectDescent.rbxlx in the project root. Keep the original Place1 file untouched.
2. In Explorer, choose Script Sync → Sync to… for ReplicatedStorage/Shared and select the parent src directory. Studio appends Shared, reusing src/shared on Windows.
3. For ServerScriptService/Services, select src/server; Studio appends Services.
4. For the individual ServerScriptService/ServerBootstrap script, select src/server; Studio creates ServerBootstrap.server.luau.
5. For StarterPlayer/StarterPlayerScripts/Controllers, select src/client; Studio appends Controllers.
6. For the individual StarterPlayer/StarterPlayerScripts/ClientBootstrap LocalScript, select src/client; Studio creates ClientBootstrap.local.luau.
7. Save the place and reopen the saved project once to confirm Script Sync resumes and all five roots still point into this repository.
8. Run the blank playtest again, verify the M0 messages and clean Output, then complete docs/MVP.md and commit M0.

The intended filename suffixes follow Roblox Script Sync's current mapping: .luau for ModuleScript, .server.luau for a server Script, and .local.luau for a LocalScript.

## Gate

Do not start M1 until the saved place reopens, the sync roots are verified, and the blank playtest gate passes. Roblox's current documentation describes Script Sync setup through Explorer's Sync to… command and supports both folder roots and individual scripts.

## Local setup diagnosis — 2026-10-10

- Computer Use is installed and enabled as computer-use@openai-bundled, version 26.1007.21434. Its Windows runtime lists the local Studio window.
- The active file is C:\Users\admin\Documents\descent\ProjectDescent.rbxl. MCP still identifies the same session as Place1; its inspected structure contains the intended M0 folders and three source instances.
- Window image capture fails with `window capture timed out: timed out waiting on channel`. Text-only accessibility inspection works.
- Ctrl+Shift+S opened Save As. Element actions failed with `coordinate input geometry is unavailable`, `element ... is not available in cached app state`, `Cannot set a value for an element that is not settable`, and `element ... has no cached secondary actions`. Resetting the JavaScript connection did not resolve the problem.
- A disk checkpoint of the already saved file was copied to snapshots/ProjectDescent-pre-sync.rbxl (77,639 bytes). Both files have SHA256 B421DF73D98E38E622178C19E9F9510B45DDE2C08CF1042976892A696CDD2C2E. This checkpoint does not prove that unsaved Studio changes or Script Sync settings are persisted.
- The five Script Sync roots, canonical project save/reopen, and final M0 gate are still pending. No M0 commit or M1 implementation has been made.
- Follow-up diagnosis is recorded in COMPUTER_USE_DIAGNOSTICS.md. Basic accessibility input succeeded in Notepad, while image capture failed in both apps even after restarting the native helper. The graphics driver is a hypothesis, not a confirmed cause.

## Final verification — 2026-10-11

- Native screenshots now work with the previously authorized capture compatibility DLL. The separately built desktop-controller program in the parent workspace supplied coordinate clicks and Unicode/keyboard input for native dialogs, including dismissing the missing ms-gamingoverlay popup with Escape.
- Saved ProjectDescent.rbxlx into this repository. The original Documents/descent/ProjectDescent.rbxl remains unchanged; SHA256 still matches the pre-sync checkpoint.
- Connected all five roots using the parent-directory choices above. No user files were deleted. A first nested Shared export was moved to snapshots/Shared-first-sync-export before correcting its binding.
- Added temporary comments to all three source files on disk and observed them in Studio; appended comments through ScriptEditorService and observed them on disk. Restored the original sources from snapshots/M0-sync-verification and confirmed no markers remain in source or the saved place.
- Saved, closed the place, and reopened the canonical file. All five sync icons resumed automatically; the complete M0 structure remained present.
- Started and stopped Play through the local Studio MCP. Verified server/client configuration, bootstraps and empty Services/Controllers. Output contained only the two expected readiness messages, without warnings or errors.
- Recorded durable viewport and acceptance evidence under docs/evidence. M0 gates passed; M1 gameplay has not started.
