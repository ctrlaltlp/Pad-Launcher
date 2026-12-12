# Pad Launcher

![Pad Launcher angled artwork carousel showing Alice: Madness Returns in the PC list](assets/preview.png)

[View more Pad Launcher screenshots](https://imgchest.com/p/9249oda524n)

A transparent, controller-friendly Windows game launcher with angled, rectangular and grid layouts. Browse games from multiple launchers, emulators and custom entries, with optional game titles and list names. Organise your games into individual or combined lists and use existing launcher artwork, local images or SteamGridDB covers.

Launchers supported: **Steam**, **GOG Galaxy**, **Epic Games Store**, **EA App**, **Ubisoft Connect**, **Battle.net**, **Rockstar Games Launcher**, **Xbox app** (installed Xbox / Game Pass titles), and custom games. Optional **SteamGridDB** artwork uses your API key and is cached locally.

Choose **SteamGridDB** or **Libretro** artwork per emulator during setup and per list in Artwork settings, with fallback or single-source choices. Libretro needs no account or API key.

## Usage

**[Download the latest PadLauncher.exe](https://github.com/ctrlaltlp/Pad-Launcher/releases/latest/download/PadLauncher.exe)** for Windows 10/11 (64-bit).

Place `PadLauncher.exe` in its own writable folder before running it. The app creates `PadLauncher.Data` and `PadLauncher.Update` folders beside the executable for settings, artwork and temporary update files.

With a fresh data folder, an optional setup wizard helps configure launchers, emulators, artwork, controls and the overlay layout. Every page can be skipped; reopen it from **Settings → System → Restart setup**. Existing installations keep starting quietly in the notification area. Running the executable again toggles the overlay: opens it when hidden, or hides it when visible.

Launchers are detected automatically. If detection fails, set the installation folder in **Settings → Launchers**. Use **Emulators → Settings → Detect installed emulators** to review emulator paths found through Windows registrations, Start-menu shortcuts and standard installation folders, or browse manually. Emulator games can then be imported from libraries, scanned from ROM folders or added manually.

Add standalone games under **Settings → Custom games**. Choosing a Windows `.lnk` shortcut stores the shortcut's target executable, launch arguments and working folder, so Pad Launcher launches the game directly instead of the shortcut file.

## Emulators

Supports **DuckStation, PCSX2, RPCS3, xemu, Xenia, Dolphin, Eden, melonDS, Vita3K, RetroArch, PPSSPP, mGBA, Cemu, Azahar and shadPS4**. Configure emulator paths, import libraries (including RetroArch playlists), scan ROM folders or add games manually. Core selection and launch arguments are configurable; imported games can be organised into lists.

There are 2 ways to import emulator games to the app:
- Import library from emulator: Reads the emulator’s configured game folders, playlists, registered games or installed titles, depending on the emulator. Folder-based libraries may involve scanning those folders.
- Scan ROM folders: Separately scans a folder you choose in Pad Launcher, including its subfolders. It does not require a library configured inside the emulator, except RetroArch. RetroArch needs a library configured to import the games into the app, and has an Add game manually feature as well.
Both let you review detected games, rename new entries and choose a destination list before adding them. The confirmation shows the total number of new games, then an expanded dropdown for each emulator or RetroArch playlist with its destination and select-all toggle. Repeating an import or scan reuses existing game entries without creating duplicates. If artwork from an earlier import is still cached, the import offers to reuse it even when the game entries were recreated, matching names and systems with or without tags and title normalisation, or by the same game file path or file name, including the ROM name inside `.zip#...` and `.7z#...` archive members. Manually chosen Libretro covers are kept as manual choices for the reimported game. Choose **Yes** to reuse it, **No** to download normally, or **Cancel** to stop the import without changing anything.

If a ROM or game folder was moved, **Relocate games' directory…** in an emulator's Games section rebases the stored paths in place instead of deleting and reimporting. It previews every game as Found, Missing or Collision before applying. Game IDs, custom names, per-game cores, artwork, list membership, favourites and play history stay attached; archive members keep their member path. **Locate game file…** beside the selected game's path handles individually renamed files. Emulator-owned playlists and configuration files are never edited, so a moved RetroArch playlist still needs to be updated in RetroArch before importing from it again.

Automatic emulator lists use **Console · Emulator** names, such as **PS2 · PCSX2**. New RetroArch playlist lists use names such as **SNES · RetroArch**.

## Controls

Choose PlayStation, Xbox or Nintendo button labels in **Settings → Controls**. Options / Start (or F1) briefly shows control hints and the game title.

Use **Controls → Show/Change controls** to remap controller buttons and keyboard shortcuts independently for the overlay, search keyboard and search results. Conflicting assignments are flagged before saving; **Restore defaults** is available. The table below shows the defaults.

Controller input supports Xbox/XInput, DualShock 4, DualSense, and the original Switch Pro Controller through SDL. Switch Pro USB/Bluetooth support is implemented but still awaiting physical-controller testing; Joy-Cons and Switch 2 controllers are not enabled.

| Action | Controller | Keyboard / mouse |
| --- | --- | --- |
| Browse games | D-pad / left stick; right stick for faster browsing | Left / Right |
| Move between grid rows | D-pad / left stick up and down | Up / Down |
| Launch selected game | Cross / Xbox A / Nintendo B | Enter, or click a game panel |
| Dismiss overlay | Tap Circle / Xbox B / Nintendo A | Esc |
| Exit app completely | Hold Circle / Xbox B / Nintendo A for 1 second | Tray → Exit app |
| Change list | L1 / R1, Xbox LB / RB, Nintendo L / R | Page Up / Page Down |
| Toggle Grid ↔ previous Angled/Rectangular layout | Square / Xbox X / Nintendo Y | — |
| Move to next monitor | L2 / Xbox LT / Nintendo ZL | M |
| Search games with the gamepad keyboard | Triangle / Xbox Y / Nintendo X | Ctrl+F |
| Refresh games, artwork and lists | Select/Create / Xbox Back/View / Nintendo − | F5 |
| Toggle favourite | R3 / right stick click | F |
| Jump to a chosen list (optional) | L3 / left stick click | — |
| Brief control hints and game title | Options / Start / Nintendo + | F1 |
| Open Settings | — | Tray menu → Settings |

Left and right stick speeds are adjustable in Controls (both default to 5×). D-pad and left stick up/down switch lists in Angled and Rectangular layouts. Grid keeps up/down row navigation. R3 toggles favourites; show or hide the Favourites list under **Lists → Overlay lists**.

## Overlay layouts

**Overlay settings:** Choose your layout, artwork sizing, panel sizes, spacing and outlines. Adjust title and list-name visibility, select a monitor, and optionally remember layout switches across restarts. Individual lists can override layout and artwork preferences.

Choose **Angled** for a slanted artwork carousel or **Rectangular** for a straight carousel. Use the **Grid / carousel** shortcut to switch to Grid. Set its default size under **Overlay → Grid columns** and **Grid rows**. **Fixed (blurred edges)** keeps consistent panel sizing and fills unused edges with artwork colours; **Fit artwork** follows each cover's proportions to show the full image. Layout and sizing can be set globally or per list. Enable **Overlay → Remember layout changes made with controls** to keep layout switches for each list across restarts; this is off by default.

## Arc menu

Hold **R2 / RT / ZR** by default to open the **Arc menu**. Browse with D-pad Up/Down or scroll faster with the left stick. In **Settings → Arc**, choose a screen side and a menu mode. **Mirror overlay lists** always mirrors the lists enabled under **Settings → Lists → Overlay lists**, in the same order, with no separate Arc list selection. Disable a list in overlay lists and it disappears from Arc; enable one and it appears. **Use custom lists** lets you choose which available lists appear in Arc and reorder them with the ↑ and ↓ buttons. **Custom** uses slots for games, lists, and tags and starts with three slots; use **+** to add a slot or **−** to remove the last one, then save. Manage tags in **List editor → Tags**. With tray access enabled, Arc can open on its own. Selecting a list or tag reveals the game overlay behind it, and releasing the button closes Arc.

## Artwork

Pad Launcher uses existing launcher artwork and local images, plus **SteamGridDB (SGDB)** and **Libretro** downloads. SGDB requires your API key; Libretro does not. Downloaded images are cached locally, and manually chosen images take priority.

- **PC launcher games:** Use available launcher artwork, with SGDB for missing covers.
- **Custom games:** Use manually chosen or available Steam shortcut artwork, with SGDB for missing covers.
- **Emulator games:** DuckStation, PCSX2, xemu, mGBA and melonDS prefer Libretro by default; other emulators, including RetroArch, prefer SGDB. The other provider is used as fallback.

Change emulator defaults or override individual lists under **Settings → Artwork**. Choose a preferred provider with fallback, or **Only SteamGridDB / Only Libretro**. Lists using **Automatic** follow each game's emulator preference, even when games are imported into a custom list. Existing preferences are preserved.

## Lists

Choose which lists appear and arrange their order under **Settings → Lists → Overlay lists**. Each list can have its own layout, panel sizes and outlines under **Per-list layout**, plus its own artwork preference under **Artwork → Per-list artwork**. Create lists from individual games or merge existing lists into an independent new list. Existing combined lists still update with their source lists. You can show or hide any list you want on the overlay including the preconfigured ones.

Preconfigured lists:
- **Recently added:** Newly registered games from all sources, newest first. Tracking starts when this feature is first used; existing games have no historical added date. Refreshing or reimporting a game does not move it to the top.
- **Favourites:** Your hand-picked games. Press R3 / right stick click or F by default to add or remove the selected game.
- **Recently played:** Games ordered by their latest launch in Pad Launcher, newest first.
- **Most played:** Games ranked by how often you launch them through Pad Launcher. Counting starts with version 0.5.5.
- **Most played lately:** Games ranked by a decaying recent-play score built from actual Pad Launcher play time. A game loses half its play time score every 7 days without play. A session of at least 5 minutes marks the game as freshly played, including while the session is still running; shorter launches do not reset that clock. Games idle for more than 7 days get a stale penalty that ramps in smoothly between 7 and 10 days and bottoms out at 15% of their decayed score, so a large play history still outranks a one-minute session while a substantial fresh game can overtake it. Each launch after the first also adds 10 minutes of launch activity, capped at 2 hours and fading over 7 days; the list uses whichever is higher. A game launched many times in a short period, such as while testing or after crashes, can therefore rise near the top even with little play time, while a long session still outranks a few brief launches. It appears first by default; reordering the overlay lists overrides that position.

**Favourites**, **Recently played**, **Most played**, and **Most played lately** can be selected under **Lists → Jump to list** even when disabled in **Overlay lists**. Those choices are marked **(not in overlay)**. Use the assigned Jump to list button to open it. Regular list cycling skips it after you switch away. Enable **Always start from the beginning of the list when Jump to list is pressed** to reset the jump destination to its first game, including when that list is already open. Only pressing Jump to list resets it; normal list changes, refreshes and reopening keep the highlighted game.

**Remove missing emulator and custom games on refresh** can also be run on demand with **Remove missing games…** under **Lists**. It removes emulator and custom game entries whose game file or folder has been deleted, including their list memberships. Before removing anything it asks whether to also delete their artwork data; choose **No** if you plan to reimport the games. Disconnected drives and inaccessible folders are skipped.

**Settings → Activity** shows each game's last launched time, play time and launch count. Play time updates live while a game is running and records games launched through Pad Launcher, including Steam sessions and games started through supported launchers (EA App, Epic, GOG, Ubisoft Connect, Rockstar, Battle.net and Xbox app) using their install folders. Enable **Include imported play time** to show Steam's total imported play time instead. Sort the table by play time, last launched or launch count. **Clear activity stats** resets launch history, launch counts and recorded play time; it keeps favourites, list memberships, artwork and recently-added dates.

Open **Settings → Lists → List editor** to manage your lists.

- **Create** starts a list from individual games. Filter by name or use **Select all** to pick games in bulk.
- **Edit** renames a list or changes its games. **Show added games** filters to current members. **Uncheck added** clears their selections in the draft, and **Restore added** puts them back before you save.
- **Combine** creates or edits a live list that updates as its source lists change.
- **Merge** makes a snapshot of the selected lists. Keep the sources, delete all eligible sources, or choose which eligible sources to delete.
- **Duplicate** copies a list’s current games into a new list you can name and edit independently.
- **Delete** removes a custom or combined list. Choose **Delete list and unregister its games** to also remove those games from Pad Launcher. Game files stay on disk.

## Command-line shortcuts

Pass this argument to `PadLauncher.exe` from DS4Windows, reWASD or Controller Companion or another mapper:

- `--toggle-overlay` — Open the overlay, request focus if it is already open behind another window, or hide it if it already has focus.

## Credits

Controller artwork from **PS5 Button Icons and Controls**, **Xbox Series Button Icons and Controls**, and **Switch Button Icons and Controls** by [Zacksly](https://zacksly.itch.io), licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Pad Launcher crops and scales these images and adds interactive control labels and guide lines.

## Inspiration

https://github.com/motor-dev/wallpaperCarousel
