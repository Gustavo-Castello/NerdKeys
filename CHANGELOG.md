# Changelog

All notable changes to NerdKeys (called MacKeyMapper up to 2.3.1) are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/).

## [3.6.1] - 2026-12-24

### Fixed
- **The Lock button locks the PC on the first press again.** If the key was still down when the lock screen
  appeared, NerdKeys never saw it being released and ignored the next press after unlocking. fn and ⌘ held
  while the PC locked no longer get stuck either.

## [3.6.0] - 2026-12-23

### Added
- **All Bluetooth Magic Keyboards, 2015 to 2024**, are now recognized for the fn fix, the battery level and the
  charge-only cable, including the 2024 model without Touch ID (A3203, `0x0320`). Thanks to @Behav10ur (#1).
  If charge-only cable was already on, turn it off and on once to cover the new models.

### Changed
- With more than one Magic Keyboard paired, the fn fix now covers all of them even if one can't be patched.

## [3.5.1] - 2026-12-15

### Added
- **Charging notice.** When you plug the cable into the Magic Keyboard, a Windows 11 style flyout appears above the
  taskbar (same size, position and animation as the brightness indicator) with a battery that fills with a soft
  pulse, a bolt, "Charging" and the percentage. It follows the light/dark theme and speaks Portuguese, English
  and Spanish. Nothing to turn on.

## [3.5.0] - 2026-12-11

### Changed
- **Mac actions only for the Apple keyboard.** With no Apple keyboard connected, NerdKeys leaves every key alone:
  F1 … F12 are plain function keys again, ⌘/⌥ shortcuts and the brightness indicator are off, and the tray says
  it is waiting for the Apple keyboard. With both keyboards connected, keys typed on the other keyboard also pass
  through untouched. Windows tells apps which keyboard a key came from only after the key has been handled, so
  right after switching from the Magic Keyboard, F-keys on the other keyboard can still get the Mac action until
  you type any letter there.
- **Tray icon in gray**: a ⌘ keycap in light gray on a dark taskbar and dark gray on a light one, following the
  Windows mode, instead of the blue app icon.

### Removed
- The separate battery icon in the tray (and its switch and menu item). The charge is still shown in the app
  header.

## [3.4.3] - 2026-12-10

### Fixed
- Right after turning the PC on, the Magic Keyboard typed on the Windows layout for up to 2 minutes: Windows holds
  back startup apps for a while after you sign in, and NerdKeys was not running yet. The Setup now adds a "when you
  sign in" task that opens NerdKeys right away. Turning off **Start with Windows** still works (the app closes at
  once when the task opens it).

## [3.4.2] - 2026-12-09

### Fixed
- After locking the PC and coming back on the Magic Keyboard, typing stayed on the Windows layout until you pressed
  Win+Space or typed on the other keyboard. NerdKeys now listens for the unlock and applies the Mac layout again on
  the first key.

## [3.4.1] - 2026-12-09

### Fixed
- Right after Windows starts, typing on the Magic Keyboard could stay on the Windows layout until you used the
  other keyboard. The first switch can fail when no window is in front yet; NerdKeys now checks on the next key
  and tries again (up to 5 times) until the Mac layout is really on. A manual switch (Win+Space, Alt+Shift) in
  between still wins.

### Changed
- The brightness indicator now has the same size, position and colors as the Windows volume indicator
  (192×48, 13 px above the taskbar) and shows the brightness number on the right, like the volume one.

## [3.4.0] - 2026-12-08

### Fixed
- Picking a second layout that was not in Windows yet now adds it too (only the first one was added).
- After a manual switch with Win+Space, the automatic switch kept the same layout on both keyboards. Now the other
  keyboard always goes back to the layout it was last using, and a switch that starts with Win+Space, Alt+Shift,
  Ctrl or Shift waits for the first key that types instead of being skipped.
- Layouts that NerdKeys added to Windows and no longer uses (like the US-International from 3.3 once the Mac
  layout takes over) are removed from the Windows list, so it shows only your keyboard's layout and the Magic
  Keyboard's. Layouts you added yourself are never removed.

### Added
- **Mac keyboard layouts.** NerdKeys now installs its own Mac-style layouts: **Português (Brasil) – Mac** and
  **US International – Mac** (accent keys ' ` ~ ^ " like on a Mac, ' + c = ç) and **ABC – Mac** (accents with Option).
  All of them have the Mac's Option (⌥) symbols: ⌥2 = ™, ⌥8 = •, ⌥- = –, ⌥g = ©, ⌥; = …, ⌥[ = “ and the rest.
  They show up in **Keyboard layout** under **Mac layouts**, and **Automatic** now uses the Mac international layout
  in your Windows language.
- **Every macOS layout.** The Setup also installs all 130+ keyboard layouts from macOS, generated from the
  Unicode CLDR data: French, German, Spanish, Italian, Russian, Ukrainian, Greek, Hebrew, Arabic, Persian, Hindi,
  Thai, Vietnamese and many more, each with its Option (⌥) layer, accent keys and Caps Lock like on a Mac. In
  **Keyboard layout** they are grouped by language (yours first) and the search finds any of them.
- **Chinese, Japanese and Korean.** The Windows input methods (Pinyin, Bopomofo, Japanese IME, Korean IME) show up
  in **Keyboard layout** too; Windows adds the language the first time. On a Japanese (JIS) Magic Keyboard, かな
  turns kana input on and 英数 turns it off, like on a Mac.
- **Left Option (⌥) types symbols too**, like on a Mac, while a Mac layout is in use (Alt+Tab, Alt+F4 and Alt+arrows
  keep working). The right Option already did.

## [3.3.0] - 2026-12-08

### Added
- **Keyboard layout follows the keyboard you type on.** As soon as you type on the Magic Keyboard, Windows switches
  to your language with the **US-International** layout (for example, Portuguese (Brazil) – US-International), so
  accents work the Mac way (' + e = é, ~ + a = ã, " + u = ü). Type on another keyboard and Windows goes back to the
  layout you had. If the layout is not in Windows yet, NerdKeys adds it on its own. It is on by default; in
  the main window, **Keyboard layout** opens a screen with the layouts for the Magic Keyboard (Automatic, U.S.,
  British, Portuguese ABNT/ABNT2, Portugal, Spanish, Latin American, French, German, Italian, or **Don't switch**),
  grouped by language with a search box, and a drawing of the white Magic Keyboard (aluminium body, function row,
  arrow keys) showing what every key types, with Shift and with the right Option (⌥) key, and the accent keys
  highlighted. Double-click a layout or press Enter to use it. Changing the layout by hand
  (Win+Space) still works: your choice holds until you switch keyboards, and then the automatic switch takes over
  again. A layout you pick by hand on the other keyboard is remembered for it.
  Windows only says which keyboard a key came from after that key reaches the app, so the first key after switching
  keyboards is typed in the old layout. When it came out differently, NerdKeys erases it and types it again in the
  new layout, so even the first key comes out right (including a pending accent, like ' or ~).

## [3.2.0] - 2026-12-08

### Added
- **Bluetooth pairing assistant.** Plug the Magic Keyboard into the PC with the cable and, if it is not paired over
  Bluetooth yet, NerdKeys opens the assistant on its own. Turn the keyboard off and on, and NerdKeys finds it and
  pairs it without going through Windows Settings. If Windows asks for a code, the assistant shows it: type it on
  the keyboard and press Enter. After pairing, the fn fix and the Mac top row are applied automatically. You can
  also open it from the tray (**Pair keyboard over Bluetooth…**) or from the main window.
  The assistant appears over the NerdKeys window (only the app is dimmed, not the whole screen) and closes on its
  own a few seconds after the keyboard is paired.
  It also opens when NerdKeys starts and no Magic Keyboard is paired over Bluetooth yet, with or without the cable.
  A Mac pairs over the cable itself using an Apple protocol that is not public, so on Windows the cable is the
  trigger and the pairing happens over Bluetooth.
- **NerdKeys locks its window until the keyboard is connected.** When the Magic Keyboard is not connected, the
  main window turns gray and nothing can be clicked. It shows what to do: turn Bluetooth on (with a button to the
  Bluetooth settings), pair the keyboard (the pairing assistant also opens by itself, including when the keyboard is
  removed from Bluetooth while NerdKeys is running), or just turn the keyboard on. It unlocks as soon as the keyboard
  connects.
- **Tidier main window.** **Mac top row** and **Pair keyboard over Bluetooth…** moved to the right panel, under
  **Open config folder**, and Language and Appearance take less space, so the mappings toolbar only has the
  buttons that work on the list.
- If the keyboard was paired before but no longer connects (for example, after using it with a Mac), the assistant
  removes the old pairing and pairs it again.

## [3.1.0] - 2026-12-08

### Fixed
- **The Mac top row now turns on by itself after a fresh install.** NerdKeys checked only once, for 5 seconds at
  startup, whether the fn key was ready, and a cached answer made even that one check see "not yet". Right after
  installing, the keyboard is usually still reconnecting, so you had to click **Mac top row** yourself. Now
  NerdKeys keeps checking every 5 seconds and turns the top row on (brightness, media, volume, emoji on fn, lock
  key, fn+Delete) as soon as the keyboard is ready, even if it is paired or turned on later. If the main window is
  open, the list updates on its own. This happens only once: after that your changes are kept.

### Changed
- **Start with Windows is on for new installs.** Without NerdKeys running the keys go back to plain Windows
  behavior, so a fresh install now starts with Windows. You can still turn it off in Quick settings or the tray.
  Updates keep your current choice.

### Tests
- Automated checks that a fresh install is detected, starts with Windows by default and leaves the top row for the
  automatic step.

## [3.0.0] - 2026-12-06

### Changed
- **MacKeyMapper is now NerdKeys.** New name for the app, the installer, the tray, the window and the GitHub
  repository (github.com/Gustavo-Castello/NerdKeys; the old address redirects). Nothing changes in how it works.
- **Automatic move from MacKeyMapper.** Updating from MacKeyMapper 2.1.0 or later through the tray installs NerdKeys
  and removes the old install (folder in Program Files, Start menu shortcut, scheduled task and the entry in
  Installed apps). Your mappings and settings are copied from `%APPDATA%\MacKeyMapper` to `%APPDATA%\NerdKeys`
  (the old folder stays as a backup), and **Start with Windows** keeps working with the new app.
- The program is now `NerdKeys.exe`, installed in `C:\Program Files\NerdKeys`. The error log is `NerdKeys.log`.
- Each release also carries `MacKeyMapper-Setup.zip` (same content as `NerdKeys-Setup.zip`) so older versions
  find the update.

### Tests
- Automated checks for the move: settings and backups are copied, existing NerdKeys settings are never overwritten,
  the old folder is kept, and **Start with Windows** moves from the old entry to the new one.

## [2.3.1] - 2026-12-06

### Changed
- **No more scroll bars in the main window.** It opens taller and a little wider (1120 × 880), so Quick settings
  fit without a scroll bar and the mappings table has no horizontal scroll bar, in English, Português and Español.
  On smaller screens the window is limited to the free area of the screen (above the taskbar); there the Quick
  settings panel still scrolls when needed.

## [2.3.0] - 2026-12-06

### Added
- **Dark mode.** MacKeyMapper follows the light or dark mode of Windows, including the title bars, lists,
  text boxes and the tray menu, and switches as soon as Windows does. A new **Appearance** setting
  (Automatic, Light, Dark) in the main window lets you force one.

### Changed
- **Quick settings are easier to read.** Language and Appearance show their title and description on top and
  a full-width list below, instead of squeezing the title and text next to the list. The panel scrolls when the
  window is short, so the last button is never cut off.
- **The mappings table no longer cuts off words.** The Enabled, fn and Suppress columns fit their text in English,
  Português and Español, and the window opens a little larger (1100 × 760).
- Check boxes, drop-down lists, text boxes, scroll bars and tooltips follow the app's style in both themes.

### Tests
- Automated checks that the light and dark palettes define the same colors, that text stays readable
  (WCAG contrast of at least 7:1 for main text and 4.5:1 for secondary text, links and buttons), and that every
  theme color is used dynamically in `App.xaml`.

## [2.2.0] - 2026-12-06

A reliability release. Nothing changes in how your keys work; MacKeyMapper just gets harder to break.

### Added
- **Only one copy runs at a time.** Opening MacKeyMapper again (Start menu, desktop shortcut, or while it
  already started with Windows) now brings up the settings window of the copy that is running. Before, a
  second copy installed a second keyboard hook and every mapped key fired twice (volume jumping two steps,
  two emoji panels).
- **Error log.** Unexpected errors are written to `MacKeyMapper.log` in the settings folder
  (tray menu → **Open settings folder**) and the app keeps running. The log stays on your PC; nothing is sent.
- **Report a problem…** in the tray menu opens the GitHub issue form, which asks for the details needed to help.
- Bug report and feature request forms on GitHub.
- Automated build on GitHub Actions for every change: build, more than 130 automated checks, a syntax check of every
  installer script, and the installer package.
- Releases are now built by GitHub Actions from the tagged source code, so the published
  `MacKeyMapper-Setup.zip` always matches what is in the repository.

### Changed
- **Settings are saved safely.** The settings file is written to a temporary file first and then swapped in,
  so a crash or power cut while saving can no longer leave a half-written file.
- **A damaged settings file is kept, not thrown away.** If `appsettings.json` cannot be read, MacKeyMapper
  saves a copy as `appsettings.corrupt-<date>.json`, starts with the defaults, and tells you where the copy is.
  Before, the defaults silently replaced your mappings on the next save.
- **Updates are always verified.** An update is offered only when GitHub publishes the SHA-256 of the package,
  and the download is always checked against it. Leftover downloads from earlier updates are cleaned up.

- **The battery icon follows the cable in about 2 seconds** instead of up to 10. With charge-only cable mode the
  charging state comes from the keyboard's Bluetooth battery report, which changes within 3 seconds of plugging
  or unplugging the cable (measured); MacKeyMapper now reads it every 2 seconds, reusing the keyboard's device
  path so each read costs one small Bluetooth request. The icon is only redrawn when something changes.

### Fixed
- The settings window's timers kept reading the battery after the window was closed.
- Battery reading is now covered by automated checks of the Bluetooth battery report, which is the only source of
  the percentage and the charging state while charge-only cable mode is on.
- A compiler warning in the brightness indicator (no visible change).

## [2.1.0] - 2026-12-05

### Added
- **fn keeps working while the keyboard charges.** "Charge-only cable" mode, on by default: the USB-C cable
  only charges and the keyboard stays on Bluetooth, where the fn fix works.
- Charging is detected over Bluetooth; the tray battery icon shows a bolt and refreshes every 10 seconds.
- In-app updates from GitHub Releases, with SHA-256 verification and one administrator prompt.
- Windowless `Setup.exe` with a small progress window, and an entry in **Settings → Apps → Installed apps**
  for uninstalling.
- Interface, installer and dialogs in English, Português (Brasil) and Español, following the Windows language.
- On-screen brightness indicator in the Windows 11 style when F1/F2 change the monitor brightness.
- A read-only HID report recorder (`tools/hid-probe/read-hid-reports.ps1`) for diagnosing keys.
- "Powered by NerdWork" in the app window and tray menu.

The `MacKeyMapper-Setup.zip` of 2.1.0 was refreshed on 2026-12-05 with the installer, update and language
features above. If you installed the first 2.1.0 package (with `Setup.cmd`), install 2.2.0 from the Releases page.

## [2.0.0] - 2026-12-05

### Added
- First public release, in no-driver mode: fn and the lock button are reported as F24 and F23 by rewriting the
  keyboard's cached Bluetooth HID descriptor. No kernel driver, no Test Mode, Secure Boot stays on.
- Mac top row (brightness, media, volume), fn + F1…F12 as plain function keys, fn + Delete as forward delete,
  fn/Globe alone for the emoji panel, the lock button to lock the PC.
- Optional Mac-style ⌘ shortcuts and full Mac mode.
- Keyboard battery in the system tray.
- Automatic detection of new or re-paired Apple keyboards.

[3.0.0]: https://github.com/Gustavo-Castello/NerdKeys/compare/v2.3.1...v3.0.0
[2.3.1]: https://github.com/Gustavo-Castello/NerdKeys/compare/v2.3.0...v2.3.1
[2.3.0]: https://github.com/Gustavo-Castello/NerdKeys/compare/v2.2.0...v2.3.0
[2.2.0]: https://github.com/Gustavo-Castello/NerdKeys/compare/v2.1.0...v2.2.0
[2.1.0]: https://github.com/Gustavo-Castello/NerdKeys/compare/v2.0.0...v2.1.0
[2.0.0]: https://github.com/Gustavo-Castello/NerdKeys/releases/tag/v2.0.0
