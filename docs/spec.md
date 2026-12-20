# Link Router — Specification

What the app does and must do. How the code is organised is in [architecture.md](architecture.md), and the reasons behind each decision are in [adr.md](adr.md).

## 1. Overview

Link Router is a small desktop utility that sits between a clicked link and the browser. Instead of a link opening in the system's default browser, a small popup appears. It shows the link and the browsers installed on the machine, and the user chooses which one opens it.

It is built for daily use by someone who keeps different browsers for different purposes (for example, one for work and study, another for entertainment). It is also a university software-architecture course project.

- **Platforms:** Windows (primary), Linux (secondary).
- **Language / UI:** C# on .NET, Avalonia.

## 2. Goals

- **Fast:** the popup must appear quickly enough not to feel like a tax on normal browsing. Target: under ~1 second from click to popup, measured on a release build.
- **Useful every day:** choosing a browser takes one keystroke when the suggestion is right, and a few when it isn't.
- **One codebase for Windows and Linux,** with platform differences isolated in a thin adapter layer.
- **Private:** everything stays on the local machine. Nothing is sent anywhere.

## 3. Functional requirements

### 3.1 Popup and interaction

- A small window, always on top, appears for every clicked `http`/`https` link. It also appears when the app is started directly, without a link; the URL bar is then empty and nothing is suggested (there is no domain), so the first browser is selected.
- It shows:
  - the **link** in an editable URL bar;
  - a **row of the configured browsers**, each shown as its icon, or as its name when no icon is available. The row is centred and wraps onto further rows when it doesn't fit the window's width.
- A small **Settings** button (or the **S** key) opens the settings window (§3.2); when it is closed, the browser row reflects the changes.
- **Window frame** (the same for every window of the app): no title bar and no window buttons; windows can't be minimized. The OS draws the rest: rounded corners on Windows 11, its own look on Windows 10 and Linux. Nothing is styled per OS.
- **Appearance:** follows the system's light or dark theme.
- **Keyboard:**
  - Left/Right arrows move the selection between browsers.
  - **Enter** opens the link in the selected browser and closes the popup. With an empty URL bar, a warning says no link was entered and nothing is launched.
  - **Esc** closes the popup without opening anything.
  - While the URL bar has focus, Left/Right move the text cursor, and Esc returns focus to the browser row instead of closing.
  - **U** (while the URL bar doesn't have focus) moves focus to the URL bar.
  - **S** (while the URL bar doesn't have focus) opens the settings window.
- **Mouse:** clicking a browser opens the link in it.
- The user always makes the final choice. A suggested browser is only **pre-selected**, never launched automatically.
- There is no timeout: the popup waits until the user acts.
- If the URL was edited, the edited URL is opened. It must still be a valid `http`/`https` URL; otherwise a warning is shown and nothing is launched.

### 3.2 Browser management

- **First run:** while no browser list has been saved yet (a fresh install), the popup asks whether to find installed browsers automatically now, or to set them up manually in the settings window. Closing the question without choosing (Esc) does neither, and it is asked again on the next start. A list that was saved and later emptied (every browser removed) is not a first run; the popup then says that no browsers are configured.
- **Auto-detection** finds commonly installed browsers on the machine: on Windows, well-known install locations; on Linux, the desktop entries (the standard `.desktop` files that packages, Flatpak and Snap install) in the web-browser category that open a link with one program, leaving out helpers that open the default browser, and Link Router itself. It can also be run again later; a browser that is already configured (same path) gets a fresh icon; one that has moved (same executable name, and its configured executable no longer exists) gets its new path and a fresh icon, and keeps its name. A found browser that shares an executable name with a configured one that is still installed (e.g. Firefox and Tor Browser, both `firefox.exe`) is added separately. A newly added browser whose name is taken gets a number (`Firefox (2)`), so rules that name the other one keep working. If it can't be told which configured browser a found one is, nothing is changed.
- **Manual management:** the user can add a browser by pointing at its executable, edit a configured browser, and remove one. When adding, the user confirms the browser's name, pre-filled with the known name for well-known browsers, otherwise the file name. If another browser already has the name, the add and edit windows warn that rules can't name either of them (§3.3). Editing changes a browser's name or the program it starts (e.g. after it was installed another way, under another file name); it keeps its history, and a new program also gets its icon (the old icon stays if none can be taken). A rename is also made in the rules that name the browser (§3.3); if that changes the saved rules while the rules box has unsaved edits, those edits are replaced, and the edit window says so beforehand. A browser's name can't contain `"` (rules write names in quotes). Removing a browser keeps its history, which then no longer influences suggestions: a browser added later never gets an id the history still holds, so it never takes over those choices (also when the same browser is added again).
- **Identity:** adding a browser that is already configured updates it instead of adding it twice. An executable is the same browser as a configured one if it has the same path, or otherwise the same file name (the browser has moved). Different browsers that share an executable name (e.g. Chrome and Chromium, both `chrome.exe`) are kept apart by their paths. When adding by hand matches configured browsers, the user is told which ones. An executable that is already configured (same path) isn't added again: the add can only be cancelled, and the browser is changed with Edit; the same executable is never configured twice, also not by editing. One that only shares the file name can update one of the matches (which gets the new path and keeps its name), be added as a separate browser, or the add cancelled.
- **Settings window:** browser management (add, edit, remove, re-run detection), the rules (§3.3), the exclude list, clearing the history (§3.3) and the registration as the link handler (§4) are done in a settings window. It is opened from the popup. Every change is saved immediately; there is no separate Save step, except for the rules, which are edited as text and saved with a button (unsaved edits are lost when the window closes). Its sections scroll when they don't fit a limited height. It also has a help window: the controls, how to use the app, how to configure browsers and how to write rules.
- **Icons:** each browser's icon is taken from the system (the executable on Windows; on Linux, the PNG named by the browser's desktop entry, from the `hicolor` icon theme) when the browser is added, and again when its program is updated (re-detection, Add, Edit); never when a link is opened. If that fails (e.g. a Linux browser with only an SVG icon), the browser's name is shown instead.

### 3.3 Pre-selection: rules and learned preference

- **Rules** are checked first. They are written in the settings window, one per line, in a small language (described in full in [rule_language.md](rule_language.md)):
  ```
  # a comment
  host(github.com) and path(/my-org/*) -> "Google Chrome"
  host(*youtu*be*) -> exclude
  host(*reddit.com) and not path(/r/programming/*) -> "Mozilla Firefox"
  ```
  - `host(…)` matches the link's host (normalized like a domain below), `path(…)` its path (without the query or fragment, %-escapes decoded). In patterns, `*` stands for any characters (dots and `/` included) or none, and the whole host or path must match.
  - Conditions combine with `and`, `or`, `not` and parentheses (`not` binds tightest, then `and`, then `or`).
  - `-> "Browser name"` pre-selects the configured browser with that display name; `-> exclude` pre-selects nothing, whatever the history says.
  - The first rule that matches and can be applied decides. A rule naming no configured browser, or a name several browsers share, is skipped. Keywords, patterns and names ignore case; `#` starts a comment.
  - A line that isn't a valid rule is kept in the text but ignored.
  - The settings window lists the saved rules that are ignored, with the line and the reason: a line that isn't a valid rule (and the column), or a rule whose browser name no configured browser has, or several have. It checks them when it opens, when the rules are saved and when the browsers change, not while typing. At most five are listed, then how many more there are. Saving is never refused.
  - Renaming a browser (Edit, §3.2) renames it in the rules that name it; only the quoted name changes. Not if another browser had the same name: which one those rules meant is unknown.
  - Only if no rule decides is the learned preference below used.
- For each **domain**, the app remembers which browser the user chose. When a domain has a clear preference, that browser is pre-selected.
- **Domain:** the link's host, lowercase, without a leading `www.`. An international domain counts as one in both its spellings (`приклад.укр` and `xn--80aikifvh.xn--j1amh`) and is shown in the readable one. Sub-domains count as separate domains (e.g. `m.youtube.com` ≠ `youtube.com`).
- **Clear preference:**
  - A browser with a strict majority of the domain's **5 most recent choices** (3 of 5; with fewer choices so far, a majority of those, e.g. 1 of 1 or 2 of 3), so the suggestion follows a changed habit after a few choices.
  - If the recent choices are split, nothing is pre-selected.
- The preference is **derived from a history of choices** (a log of "this domain was opened in this browser at this time"); it is never stored directly. The history keeps only the 5 most recent choices per domain, the ones the suggestion looks at; older ones are deleted when a new choice is recorded. It is not encrypted (a plain file, like browsers' own history). The settings window can clear the whole history at once, without asking; the browsers, rules and exclude list stay.
- Only successful launches are recorded, and not for links excluded from pre-selection (by an `-> exclude` rule, or, if no rule decides, by the exclude list): their choices could never be used. A link whose rule pre-selects a browser is recorded.
- **Exclude list:** specific domains can be marked to never get a pre-selection, whatever the history says. They are managed in the settings window; the user can type a domain (`youtube.com`, `www.YouTube.com`) or paste a whole link, and it is normalized the same way as a clicked link's domain.
- No other data is collected: no usage statistics, timing or analytics.

### 3.4 Storage

- All data lives in a `data/` folder **next to the executable**, not in the user profile (formats and examples: [data.md](data.md)):

  | File | Contents |
  |---|---|
  | `browsers.json` | configured browsers (JSON array) |
  | `history.jsonl` | the choice history, one JSON object per line: the last 5 choices per domain |
  | `excluded-domains.json` | the exclude list (JSON array) |
  | `rules.txt` | the rules (§3.3), as plain text, as the user wrote them |
  | `icons/` | extracted browser icons (`<id>.png`) |

- A damaged `browsers.json` or `excluded-domains.json` is kept as `<name>.damaged` before it is overwritten (§3.5).
- The app must therefore be placed in a folder the user can write to, not in `Program Files` or another system-owned location.

### 3.5 Error handling

- If a browser's executable no longer exists or fails to start, the popup **stays open** and shows a warning. There is no retry and no automatic repair.
- If no browsers are configured, the popup says so.
- Damaged data must not stop links from opening:
  - a damaged history line is skipped;
  - a rule line that isn't valid is skipped;
  - a damaged browser list or exclude list is read as far as possible (unusable entries are skipped; unreadable content counts as empty) and is never changed by reading; before it is next overwritten, a copy is kept as `<name>.damaged`. A damaged browser list is not treated as a first run: the popup says no browsers are configured;
  - a file is never left half-written: changes are written to a temporary file that then replaces the original in one step.
- A file that can't be read right now (in use by another program, no permission) must not stop the popup from opening either, and is never taken for an empty one:
  - rules or an exclude list: nothing is pre-selected, and the choice isn't recorded, since the link may be excluded;
  - the browser list: the popup opens and says so;
  - in the settings window, the section says so, and rules that couldn't be read can't be edited.
- A change that can't be saved (e.g. the data folder isn't writable) shows a warning, and nothing typed is lost.
- Two popups using the history file at the same moment must not stop a link from opening: a history that can't be read right now counts as empty for that popup, and a choice that can't be recorded is skipped (the browser is already open). Clearing the history that fails says so in the settings window.
- If the app is started with an argument that isn't a valid `http`/`https` URL, it exits without showing a popup. Started without any argument, it shows the popup with an empty URL bar (§3.1).

## 4. Launch model and system integration

Platform details are in [platforms.md](platforms.md).

- The app is **not resident**: nothing runs in the background. It is registered as the system's `http`/`https` handler, and each click starts a fresh instance with the URL as a command-line argument. That instance reads its data, shows the popup, launches the chosen browser and exits.
- **Simultaneous clicks** open independent popups.
- **Windows:** the app registers itself for the current user (no administrator rights) as an app that can open `http`/`https` links, when the user asks for it in the settings window. Windows doesn't let apps change the default, so the app then opens Windows' default-apps settings, where the user selects Link Router once, and closes. This is a one-time step, not a bug.
  - The settings window shows whether this copy of the app, another copy (with its path), or none is registered. Registering again replaces the registration; the last copy registered receives the links.
  - After the app is moved, links fail until it is registered again from its new place. Updating it in place needs nothing.
  - Unregistering removes the registration; another browser should be made the default first (the settings window can open Windows' default-apps settings while the app is registered).
- **Linux:** when the user asks for it in the settings window, the app installs a `.desktop` entry for the current user and makes itself the default for `http`/`https` links through `xdg-mime` (not `xdg-settings`, which would also take local `.html` files). No manual step is needed; the settings window stays open.
  - The status (this copy / another copy / none), moving and updating work as on Windows.
  - Registering remembers the browser that was the default before; unregistering gives links back to it (unless the user chose another one since) and removes the entry.
  - If registering can't make the app the default (e.g. `xdg-mime` is missing), the entry is put back as it was before (the earlier registration, or none), and the settings window says registering failed.

## 5. Distribution

- Published builds for Windows (x64) and Linux (x64) are distributed as GitHub releases.
