# Platforms

Link Router runs on Windows (the primary platform) and Linux (secondary); there is no macOS version ([ADR-0002](adr.md#adr-0002-target-windows-primary-and-linux-secondary)). Core and the UI are the same on both. What differs is behind ports whose adapters the composition root chooses for the running OS ([dependency_graph.md](dependency_graph.md#ports-and-adapters)).

| | Windows | Linux |
|---|---|---|
| Finding browsers (`IBrowserAutoDetector`) | well-known install locations | desktop entries in the web-browser category |
| Browser icons (`IIconExtractor`) | the executable's own icon | the PNG the desktop entry names, from the `hicolor` icon theme |
| Link-handler registration (`ILinkHandlerRegistration`) | per-user registry keys; the user then picks Link Router in Windows Settings | a per-user desktop entry, made the default with `xdg-mime` |
| Becomes the default by registering | no; `IDefaultAppsSettings` opens the settings where the user chooses | yes |

Shared by both: launching a browser (`ProcessBrowserLauncher`, which passes the link as a single argument, so its characters are never interpreted by a shell), the data files, and the window settings (no title bar, no minimizing; the OS draws the rest).

## Windows

### Finding browsers

`WindowsBrowserAutoDetector` looks for these executables under `Program Files` and, on 64-bit Windows, `Program Files (x86)`; the first one found is used.

| Name | Path under Program Files | Id |
|---|---|---|
| Google Chrome | `Google\Chrome\Application\chrome.exe` | `chrome` |
| Microsoft Edge | `Microsoft\Edge\Application\msedge.exe` | `msedge` |
| Mozilla Firefox | `Mozilla Firefox\firefox.exe` | `firefox` |
| Brave | `BraveSoftware\Brave-Browser\Application\brave.exe` | `brave` |
| Vivaldi | `Vivaldi\Application\vivaldi.exe` | `vivaldi` |
| Opera | `Opera\launcher.exe` | `launcher` |

- A browser installed elsewhere (for example per user, or Tor Browser) is added by hand.
- When a browser is added by hand, its name is pre-filled from this list if its path **ends** with one of these paths, so a per-user install under another folder is still recognised. The file name alone isn't enough: Chromium's executable is also `chrome.exe`.
- The id is given when the browser is added; if it is taken, `-2`, `-3`… is added ([data.md](data.md#browsersjson)).

### Icons

`WindowsIconExtractor` takes the icon embedded in the executable (`Icon.ExtractAssociatedIcon`, from `System.Drawing.Common`), 32 px, and saves it as `data/icons/<id>.png`. Any failure means no icon: the popup shows the browser's name.

### Registration as the link handler

`WindowsLinkHandlerRegistration` writes only under `HKEY_CURRENT_USER`, so no administrator rights are needed ([ADR-0020](adr.md#adr-0020-per-user-registration-as-the-link-handler-on-windows)):

| Key | Contents |
|---|---|
| `Software\Classes\LinkRouter.Url` | how to open a link: `shell\open\command` is `"<exe>" "%1"`, the only place the executable's path is stored; `DefaultIcon` is the app's icon |
| `Software\LinkRouter\Capabilities` | the name and description Windows shows; `URLAssociations` maps `http` and `https` to `LinkRouter.Url` |
| `Software\RegisteredApplications` | the value `Link Router`, pointing to the capabilities; Windows' default-apps settings list only the apps found here |

- The `RegisteredApplications` value is written last and deleted first, so Windows never offers a half-written registration. Windows is told that link handlers changed (`SHChangeNotify`), so its settings show the change at once.
- Nothing is written under `Software\Clients\StartMenuInternet`, which would make Link Router a browser in Windows' eyes.
- **Windows doesn't let an app make itself the default.** After registering, the app opens Windows' default-apps page for Link Router (`ms-settings:defaultapps?registeredAppUser=Link%20Router`, `WindowsDefaultAppsSettings`), and then closes, since its windows stay on top and would cover Windows Settings. The user selects Link Router there once.
- **Status:** the settings window shows whether this copy, another copy (with its path) or none is registered, by comparing the stored path with the running executable's. Registering again replaces the registration: the last copy registered receives the links.
- **Moving the app** breaks links until it is registered again from its new place; updating it in place needs nothing.
- **Unregistering** deletes the keys. Another browser should be made the default first; the settings window can open the default-apps page while the app is registered.

### Look

Windows 11 rounds the corners of the app's windows, which have no title bar. Windows 10 shows them square. The app follows the system's light or dark theme.

## Linux

### Finding browsers

On Linux the same browser lives in different places depending on how it was installed (distribution packages, Flatpak, Snap), so detection reads **desktop entries** (`.desktop` files) instead of a list of paths ([ADR-0022](adr.md#adr-0022-browsers-on-linux-are-detected-from-desktop-entries)).

- **Where:** the `applications` folders of `XDG_DATA_HOME` and then `XDG_DATA_DIRS` (by default `~/.local/share`, `/usr/local/share`, `/usr/share`), including sub-folders. An entry in an earlier folder hides one with the same id in a later folder (`DesktopEntry`).
- **A browser** is an entry that:
  - is in the `WebBrowser` category, isn't hidden, and its `TryExec` program, if any, exists;
  - runs **one program with the link and nothing else** (`DesktopEntryCommand`): the link placeholders (`%u`, `%U`, …) are removed, a leading `env VAR=value` is skipped, and a program given by name is looked up in `PATH`. An entry with any other argument (`--settings`, `exo-open --launch WebBrowser`) is not a browser;
  - isn't a helper that opens "the default browser" (`xdg-open`, `exo-open`, `gio`, `sensible-browser`, `x-www-browser`, `gnome-www-browser`, `www-browser`), which would open Link Router again once it is the default, and isn't Link Router itself.
- **Flatpak:** an entry `flatpak run [options] <app-id>` is run through the script Flatpak exports for the app, `<root>/exports/bin/<app-id>`.
- Each program is reported once, and the list is sorted by name.
- **Ids:** only a trailing `.exe` is removed from a file name, so Linux and Flatpak names keep their dots (`org.mozilla.firefox`).

### Icons

Linux executables carry no icon. `LinuxIconExtractor` finds the desktop entry that runs the browser's program (the same path, or the same file after following links) and its `Icon=` value ([ADR-0023](adr.md#adr-0023-browser-icons-on-linux-come-from-the-hicolor-icon-theme)):

- an absolute path is used if it is a PNG;
- a name is looked up in the `hicolor` theme only (the fallback theme every application installs into), in `~/.icons` and the `icons` folder of each XDG data folder (Flatpak's exported icons included), as `<size>x<size>/apps/<name>.png`, trying 32 px first, then 48, 64, 96, 128, 256, 512, 24, 22 and 16; then in `/usr/share/pixmaps`;
- the PNG is copied to `data/icons/<id>.png`.

SVG icons are skipped: the UI can't load them. A browser with only an SVG icon shows its name.

### Registration as the link handler

`LinuxLinkHandlerRegistration` works for the current user only ([ADR-0024](adr.md#adr-0024-per-user-registration-as-the-link-handler-on-linux-which-makes-the-app-the-default)):

1. It remembers the browser that currently opens `https` links (`xdg-mime query default x-scheme-handler/https`).
2. It writes `link-router.desktop` to the user's own applications folder (usually `~/.local/share/applications`): it runs `"<exe>" %u` (the only place the path is stored), declares `http` and `https` links, names the app's icon (`Assets/link-router.png`, copied next to the program by the build), is hidden from the application menu (`NoDisplay=true`), and stores the previous default in `X-LinkRouter-PreviousDefault`.
3. It runs `update-desktop-database` if it is installed (optional).
4. It makes the entry the default with `xdg-mime default link-router.desktop x-scheme-handler/http x-scheme-handler/https`.

- **Not `xdg-settings set default-web-browser`:** on many desktops it also makes the program the default for local `.html` files, which Link Router can't open.
- **No manual step:** registering makes the app the default, so the settings window stays open and shows the new status.
- **If step 4 fails** (for example `xdg-mime` is missing), the entry is put back as it was (the earlier registration, or none) and the settings window says registering failed.
- **Unregistering** gives `http` and `https` back to the remembered browser, unless the user has chosen another one since, and then deletes the entry. If giving the links back fails, the app stays registered, so links still work.
- **Status, moving and updating** work as on Windows.
- An executable path containing `"`, `` ` ``, `$`, `\` or `%` is refused: it would need escaping in the entry.
- The external programs are run with their arguments passed one by one, never through a shell.

### Look

The window manager decides the windows' corners and decorations. The app follows the system's light or dark theme.

## Known limitations

- **Windows:** only the six well-known browsers are found automatically; others are added by hand.
- **Windows 10:** registration works, and Link Router can be chosen in the default-apps settings under "Choose default apps by protocol". The link that opens Link Router's own page is documented for Windows 11 and hasn't been tested on Windows 10.
- **Linux, Tor Browser installed with Flatpak (Tor Browser Launcher)** opens without the link. The desktop's own launcher loses the link the same way, so this is outside Link Router. Firefox installed with Flatpak receives links normally.
- **Linux, SVG-only icons:** such browsers are shown by name.
- **Linux:** if `xdg-mime` sets `http` and then fails on `https` in the same call, the partial change isn't undone.
- **Tested on:** Windows 11; Linux Mint with Cinnamon on X11.
