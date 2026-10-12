# Local Windows Computer Use diagnosis

Date: 2026-10-10. This report contains diagnostic facts only; the capture failure is not resolved.

## Environment

- Apple MacBookAir7,2 running Windows 10 Enterprise LTSC 21H2, build 19044.7725.
- Intel HD Graphics 6000, signed Intel driver 20.19.15.4531 dated 2016-09-28, oem36.inf.
- ChatGPT reports installed version 26.1007.21434, build 13901, prod channel; its configured updater reports up_to_date.
- Computer Use plugin 26.1007.21434 is installed/enabled. Bundled @oai/sky is version 0.7.6.
- The native helper runs in the same Windows session as Studio and ChatGPT.

## Verified behavior

1. sky.list_apps and sky.list_windows identify local Roblox Studio and Notepad.
2. Text-only get_window_state reads both apps' accessibility trees.
3. In a newly opened, otherwise empty Notepad, sky.set_value successfully wrote `Computer Use diagnostic — 2026-10-10` into the Text Editor. The refreshed accessibility state reported this exact text. Thus basic accessibility input is working.
4. Image capture fails in both Roblox Studio and Notepad, including a foreground Notepad window. Errors: `FrameArrived timed out: timed out waiting on channel` and `window capture timed out: timed out waiting on channel`.
5. Windows GraphicsCaptureSession.IsSupported() returns True. This establishes API availability, not successful delivery of image frames.
6. No explicit programmatic graphics-capture denial was found in the checked AppPrivacy policy and HKLM/HKCU graphicsCaptureProgrammatic consent locations. These narrow checks do not prove the absence of every possible policy restriction.

## Recovery performed

- Reset the JavaScript connection.
- Found two main codex-computer-use helper processes (PIDs 1756 and 11976), both belonging to the ChatGPT process. Stopped only those two helpers using their verified executable path and parent-pid command line.
- Reconnected using the supported @oai/sky entry point. The application automatically started a fresh helper (PID 12500).
- Window enumeration resumed; the same Notepad image capture error persisted. Duplicate helpers are therefore not a sufficient explanation for this failure.
- No graphics driver, Windows privacy/security setting, application permission, or game source was changed.

## Assessment

The reproducible failure is in the Computer Use image capture path, before a usable frame and coordinate geometry are available. It is not limited to Roblox Studio and is not caused by a missing plugin. Some element-based input continues to work; mouse input that needs image geometry cannot be relied on.

The current evidence does not distinguish a native helper implementation problem from an interaction with the Windows graphics stack. The 2016 Intel driver is a plausible compatibility factor, not a confirmed root cause. Updating it cannot be promised to fix this issue.

The current desktop application log files are empty, and no relevant recent Computer Use diagnostic entry was found in the queried local log database. There is no supporting low-level GPU error trace in this report.

## Further investigation

- Compare behavior with a manufacturer-appropriate newer graphics driver, preserving the existing driver for rollback and allowing for a display reset/reboot. This is a separate system change, not yet performed.
- If the same capture failure remains, provide this minimal reproduction to OpenAI support: current app/plugin/sky versions; OS/GPU/driver metadata; Notepad capture failure; successful text-only inspection and set_value; and failure after a fresh native helper.

Official Computer Use documentation: https://learn.chatgpt.com/docs/computer-use

Intel's driver page lists HD Graphics 6000, but this Apple Boot Camp machine requires checking OEM compatibility before choosing a driver: https://www.intel.com/content/www/us/en/download/18369/intel-graphics-driver-for-windows-15-40.html

## Boot Camp follow-up

- Installed Boot Camp Services: 6.0.6136; Apple Software Update: 2.2.0.150.
- Display hardware ID: PCI\VEN_8086&DEV_1626&SUBSYS_011B106B&REV_09. The subsystem vendor is Apple.
- Queried Apple's software update catalog and found model-matched product 041-98143, published 2019-10-10. Its distribution explicitly includes MacBookAir7,2.
- The BootCampESD.pkg download is 1,614,464,893 bytes. Only catalog/distribution metadata was fetched; the driver package was not downloaded or installed.
- The catalog publication date does not establish the bundled Intel driver version or prove it is newer than the installed driver. Package contents must be inspected before treating this as an update candidate.
- Official Apple instructions: https://support.apple.com/en-us/102465
- Model match evidence: https://swdist.apple.com/content/downloads/62/58/041-98143-A_HN8B941A1T/nknv1gt3xcgylggwc11kl5e0j4296tjfo1/041-98143.English.dist

## Intel package preparation (2026-10-10 continuation)

- The official Intel page opened successfully in the connected Chrome browser. The in-app browser was unavailable; this is separate from native Windows capture failure.
- Read the ZIP download control's DOM metadata: https://downloadmirror.intel.com/30196/a08/win64_15.40.5171.zip. Downloaded via HTTPS to `C:\Users\admin\viruswar\driver-diagnostics\win64_15.40.5171.zip` (215857077 bytes).
- SHA256 verified against Intel's published value: 27F9FDC710F256B58D8695FC5051E7E752F1A1F90AF708122DF2680234D904AD.
- Candidate Graphics/igdlh64.inf: DriverVer=11/04/2020,20.19.15.5171. IntelGfx.NTamd64.10.0 contains PCI VEN_8086 DEV_1626.
- Extracted only the Graphics subtree, 559179976 bytes. Its catalog signature is Valid, signed by Microsoft Windows Hardware Compatibility Publisher.
- `pnputil /export-driver oem36.inf` succeeded, preserving 222 files (558414536 bytes) in `driver-diagnostics\rollback-4531`, with a SHA256 manifest.
- Current and candidate INF both use a generic PCI device match and contain no Apple/106B entries. This does not prove preservation of all Boot Camp customizations.
- Prepared guarded `Install-Intel5171.ps1` and standard UAC launcher `Launch-DriverUpdate.ps1`. Neither has been executed. Installation retains normal PnP driver ranking and does not delete drivers or restart Windows automatically.
- The shell's Windows token is not elevated. Installation requires a human to approve standard Windows UAC. No elevation bypass was attempted.
- Disk C has 3201691648 bytes (2.98 GiB) free after preparation. No existing user files were deleted.
- Intel states this legacy family has known security issues and no further updates since 2024-06-15. Treat it as a diagnostic candidate, not a supported long-term solution or a confirmed capture fix.

## Driver installed; capture still failing (2026-10-10 17:38-17:40 local)

- User authorized proceeding. Standard RunAs/UAC launch succeeded; no security bypass was used.
- PnPUtil added oem54.inf and reported installation on the Intel HD 6000 device, exit code 0. Windows setupapi.dev.log ended with SUCCESS and verified device restart.
- Installation transcript: `C:\Users\admin\viruswar\driver-diagnostics\install-20261010-173719.log`.
- Immediately after installation Win32_PnPSignedDriver still reported the old version. DEVPKEY_Device_DriverVersion then reported 20.19.15.5171, DriverInfPath oem54.inf, ProblemCode 0; Win32_VideoController confirmed 20.19.15.5171, Status OK, ConfigManagerErrorCode 0.
- A fresh empty Notepad window (1180388) reproduced the capture timeout. A JavaScript session reset and retry reproduced FrameArrived timeout.
- Restarted the verified Computer Use main helper after the GPU update. The supported sky connection automatically started a fresh helper (PID 11148). Capture again failed with `FrameArrived timed out: timed out waiting on channel`.
- Studio was not running in the post-install process/window inventory, so no Studio capture or M0 continuation was claimed.
- Windows was not rebooted; no user files were deleted. Original-driver backup remains present. Disk C free: 2213609472 bytes (approximately 2.06 GiB).
- The driver update is complete, but Computer Use image capture is unresolved. A user-approved Windows restart followed by a fresh capture check is the next recovery step; do not claim a confirmed driver root cause or a guaranteed reboot fix.

## Verification after user restart (2026-10-10)

- User reported restarting Windows. Win32_OperatingSystem.LastBootUpTime confirms 2026-10-10 17:41:28 local.
- Win32_VideoController confirms Intel HD Graphics 6000, driver 20.19.15.5171, Status OK, ConfigManagerErrorCode 0.
- Disk C free: 3866230784 bytes (approximately 3.60 GiB). No cleanup was performed by the agent.
- Reset the JavaScript connection and initialized supported @oai/sky. Window/app enumeration works.
- Launched a fresh Notepad through its returned app ID. Window 328196, Untitled - Notepad.
- Screenshot capture failed with `FrameArrived timed out: timed out waiting on channel`.
- Refreshed selection, activated the uniquely returned Notepad window, retried once. Capture failed with `window capture timed out: timed out waiting on channel`.
- Text-only get_window_state succeeds and returns the editor, menus, and focused Text Editor. The plugin is available; its image-capture path is still failing.
- Fresh desktop log confirms the computer-use runtime was resolved and native pipe startup was ready after reboot. No relevant Display/igfx/Dxg/Dwm warning/error event was found since this boot. These facts do not identify the capture root cause.
- Fresh log line 165 at 2026-10-10T21:42:51.741Z records `[windows-capture-native-bridge] Windows Appshot hotkey registration failed`, `Appshot capture deadline expired`, hotkey DoubleAlt. This is an additional native capture bridge failure during startup, not proof that hotkey registration is the cause of get_window_state screenshot timeouts. Log: `C:\Users\admin\AppData\Local\Codex\Logs\2026\10\10\codex-desktop-ec26709f-bce8-47cf-9118-a4b2a32153a5-7732-t0-i1-214225-0.log`.
- Updating the driver and fully restarting Windows did not resolve capture. Do not request another restart as the same recovery step, or claim Boot Camp/driver fault was confirmed. This report can support investigation of the native capture component; it has not been sent externally.

## Further native-component investigation (2026-10-10 continuation)

- Official OpenAI Computer Use setup guide was searched and fetched again. It requires a visible target on the active Windows desktop; no documented fix for these specific capture timeouts was found in the fetched Computer Use/Windows-app pages.
- Verified native helper Authenticode signature Valid, signer OpenAI OpCo, LLC. SHA256: 58FFF5E2359AA09528F48EF37651B9013B204F99E2FD381F0D3D980CF9D2E88D.
- App/helper/DWM/Notepad all run in console session 1. WTSINFOEX level 1 reports session flags 1 (unlocked).
- Sent `a` through supported sky.press_key to the initially empty diagnostic Notepad after reading its focused Text Editor. The refreshed tree shows a modified title; capture after this input still timed out. No user document was edited.
- Generated read-only DxDiag report `C:\Users\admin\viruswar\driver-diagnostics\dxdiag-capture.txt`. Display/input/sound report no problems. DirectX 12, DDI 12, WDDM 2.0, feature level 11_1, D3D enabled, current mode 1440 x 900 at 60 Hz.
- GraphicsCaptureSession.IsSupported() still returns True after the driver update and reboot. This does not prove successful frame delivery.
- Power configuration says display timeout 60 minutes AC / 30 minutes battery. Generic PnP monitor WMI Availability=8 is not definitive evidence of actual screen power state. Asked the user whether lid is open and the physical display is on; no answer yet.
- Prepared minimal support reproduction in `C:\Users\admin\viruswar\driver-diagnostics\COMPUTER_USE_SUPPORT_REPORT.md`; it was not sent externally. Avoid sharing full raw logs/DxDiag without review because they may contain identifiers or unrelated session context.
- Native capture remains unresolved; no additional system configuration, app data, installed driver, or Roblox gameplay change was made in this continuation.

## Physical screen confirmed; package requirements checked

- User explicitly confirmed the lid is open, display is on, and Windows desktop is visible.
- Launched another fresh Notepad window 393990 through the supported returned app ID, selected it uniquely, activated it, and requested image/text state. It failed with `FrameArrived timed out: timed out waiting on channel` under the confirmed visible-screen conditions.
- Queried narrow AppPrivacy capture policy fields and HKCU/HKLM graphicsCaptureProgrammatic consent values; no explicit denial was returned. This remains a narrow check, not proof that all OS permission paths are clear.
- Get-AppxPackage from PowerShell 7 was unavailable due to the Appx module's platform exception. Repeated the read-only package/manifest query with Windows PowerShell 5.1 successfully; this shell-module issue is separate from native image capture.
- Registered OpenAI.Codex package: version 26.1007.2314.0, Architecture X64, Status Ok. Manifest declares graphicsCaptureProgrammatic and graphicsCaptureWithoutBorder, Windows.Desktop MinVersion 10.0.19041.0 and MaxVersionTested 10.0.26100.0.
- Installed Windows build 19044 exceeds the package's declared minimum and the Windows 10 1903/build 18362 minimum documented for IGraphicsCaptureItemInterop::CreateForWindow. This does not establish that every runtime operation is compatible with LTSC or this GPU.
- Microsoft API requirement source: https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow
- Root cause remains unconfirmed. Evidence supports a repeatable native capture/frame-delivery failure with supported access still available for enumeration/text/input. No documented local remedy was established in this investigation. The support report was updated and remains unsent.

## Capture startup confirmed through native ETW (2026-10-10)

- Inspected bundled transport/error paths without calling a private helper protocol or modifying/spawning the native binary. The native `FrameArrived` wait fails after about two seconds, before the JavaScript transport's ten-second response timeout. A longer JavaScript timeout is not a remedy for this observed failure.
- Ran a bounded 45-second ETW recording through normal UAC; its own session was stopped in a finally block. Providers: Graphics-Capture-Server, WinRT-Error, Direct3D11, DXGI. Artifacts live in `C:\Users\admin\viruswar\driver-diagnostics`: `capture-B.etl`, `capture-B.xml`, `capture-B-transcript.log`.
- Fresh foreground diagnostic Notepad 656218 failed between 2026-10-10T23:25:43.993Z and 23:25:46.076Z with `FrameArrived timed out: timed out waiting on channel`.
- Windows CaptureService PID 8900 logged CAPTURE_STARTED for helper PID 5364 at 19:25:44.062767700 -04:00, then CAPTURE_STOPPED at 19:25:46.071816100 -04:00. Capture starts successfully and ends after approximately 2.009 seconds while the capture-result wait times out. Callback entry and subsequent processing are not observed by this trace.
- Two 1440 x 900 format-87 textures and a shared handle appear in the helper's Direct3D trace at capture startup; its DXGI adapter-description call returns zero. Resource setup is observed, but successful frame production is not established.
- All 85 WinRT-Error events in the recording belong to another process, not the capture helper. No nonzero selected HRESULT/result/error field was found for the helper during this capture interval. These are limited-provider observations, not proof that every GPU/OS call succeeds.
- The child helper is explicitly the system cursor manager. Multiple helper processes are not, by themselves, a confirmed cause.
- No user files were removed or private protocol/security settings changed. Raw ETW contains unrelated system context and remains local. The minimal support report now includes these findings.
- Prepared a separate, bounded 35-second DWM/Graphics-Capture trace (`Trace-Capture-Dwm.ps1`) to investigate compositor frame activity. Its execution is subject to the standard Windows UAC prompt. Record the actual outcome separately rather than assuming a prepared trace has run.
- M0 remains incomplete. No flight/gameplay or milestone commit was added during diagnosis.
- Follow-up DWM trace launch ended with standard RunAs error `The operation was canceled by the user`. No capture-C marker or trace output was produced. The trace script remains prepared; it was not executed, and no automatic retry of elevation was made. The first ETW recording stopped successfully.

## DWM recording after subsequent user confirmation

- User subsequently replied that UAC was confirmed. A fresh standard launch ran trace C and automatically stopped it. Screenshot-only Notepad request 23:35:06.766Z-23:35:08.897Z failed with FrameArrived timeout. The circular trace retained only provider events from 19:35:15.258448700 onward, so this recording cannot describe the capture interval. No absence-of-capture-events conclusion is valid for trace C.
- Reduced volume and stopped trace D after the request. The entire interval is retained: 19:37:48.549427400-19:38:04.611042300, EventsLost=0, BuffersLost=0, ETL 5,177,344 bytes below the 16 MiB cap.
- Repeated screenshot request 23:37:58.477Z-23:38:03.564Z failed with `window capture timed out`. Over local seconds 19:37:58-19:38:03 DWM recorded 359 successful DXGI presents, approximately 60 per second; no level-2 DWM error was seen. Compositor activity is confirmed during the wait, not successful capture-frame delivery.
- No Capture-Server start/stop event is present in trace D. This repeated request may be affected by previously failed cached state and cannot establish the initial fresh-session failure stage.
- A supported node_repl reset followed by @oai/sky initialization started a fresh helper PID 7492. Text-only Notepad state succeeded. Trace E was prepared to observe its first screenshot; record its actual outcome separately.
- Public matching issue and current-hash comparison are documented in `C:\Users\admin\viruswar\driver-diagnostics\COMPUTER_USE_SUPPORT_REPORT.md`. The leading hypothesis is the reported native Windows 10 bitmap-conversion stall, not a confirmed Boot Camp-specific fault. The error name alone does not prove that FrameArrived was never entered. No runtime binary was patched, and no report was sent externally.
- Trace E launch ended with standard RunAs cancellation and produced no marker/output. No fresh-helper screenshot result is claimed; no further elevation retry was made. Completed C/D recordings stopped successfully. M0 remains incomplete.

## DLL workaround installed and short verification passed (2026-10-11)

- User explicitly authorized the reviewed DLL. Added CodexComputerUseFix v0.1.0 version.dll and installation record beside the exact helper; original helper hash and Valid OpenAI signature preserved. Backed up the original; no user data deleted, driver/security setting changed or Windows reboot required.
- Verified the local DLL loaded in fresh helper processes. All UI actions used supported node_repl + @oai/sky.
- Seven primary Notepad captures succeeded, including coordinate menu/editor clicks, Russian typing, maximize from 801 x 617 to 1440 x 860, and a supported connection reset followed by fresh capture.
- Local Roblox Studio returned two 1282 x 861 home-window images. A Recent-project card click was blocked by an Explorer-owned missing ms-gamingoverlay-app popup. No project-open or DataModel modification is claimed.
- Full evidence and prepared file-preserving rollback: `C:\Users\admin\viruswar\driver-diagnostics\workaround-review-20261011\INSTALLATION_RESULT.md`.
- Short capture/input functionality is restored. Long-duration, Windows/app reboot persistence and Studio playtests were not verified here. M0 remains incomplete; no milestone commit or gameplay added.

## M0 continuation completed using local desktop controller (2026-10-11)

- At the user's request, built desktop-controller/DesktopController.exe in the parent workspace. It accepts JSON coordinates/buttons/key chords/Unicode text using public Win32 SendInput. No private Computer Use helper protocol is used.
- WindowFromPoint identified the missing Game Bar popup as Shell_Flyout; a coordinate click focused it and Escape dismissed it. This resolved the blocker without an on-site user.
- Screenshots continued to work while configuring all five Script Sync roots, saving the canonical place, closing/reopening it and running a blank local Studio playtest.
- M0 final evidence is in evidence/M0_ACCEPTANCE_20261011.md. M0 gates passed; gameplay remains unimplemented. Earlier incomplete-status entries describe their historical checkpoints.
