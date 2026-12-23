# Link Router

**Choose which browser opens each link.**

![The Link Router popup: the link in an editable URL bar above a row of browser icons, one of them selected](docs/images/popup.png)

Link Router is a small desktop utility for Windows and Linux that sits between a clicked link and your browsers. Instead of every link opening in the default browser, a small popup appears with the link and your browsers, and you pick the one that opens it: one key press when the browser selected in advance is right, a few when it isn't.

It is made for people who keep different browsers for different things: one for work or study, another for everything else.

## Features

- **A popup for every link** clicked in any app (mail, chat, documents): the link, which you can edit, and a row of your browsers.
- **Keyboard first:** arrow keys and Enter, or a click on a browser.
- **Learns your habits:** for each site, the browser you chose most often in your last five choices is selected in advance. It is never opened on its own: you always confirm.
- **Rules** for anything more specific, in a small, readable language:
  ```
  host(github.com) and path(/my-org/*) -> "Google Chrome"
  host(*youtu*be*) -> exclude
  ```
- **Excluded sites** that never get a browser selected in advance.
- **Finds your browsers** automatically, or lets you add any browser's program yourself, including portable ones.
- **Private by design:** everything stays on your computer, in plain files next to the app. Nothing is sent anywhere, and there is no telemetry.
- **Nothing runs in the background:** each click starts Link Router, and it closes as soon as the link is open.

## How it works

1. You click a link in any app. The system starts Link Router with that link, instead of a browser.
2. The popup shows the link and your browsers, with one of them selected in advance (see below).
3. You press Enter, or click a browser. That browser opens the link, and Link Router closes.

The popup waits as long as you like; nothing happens until you choose. Esc closes it without opening anything.

### Which browser is selected in advance

Link Router checks, in this order:

1. **Your rules**, from the top: the first rule that matches the link decides. It can select a browser, or select none (`exclude`).
2. **Excluded sites:** a site on this list gets no browser selected.
3. **Your recent choices for the site:** the browser that has a majority of your last five choices there (3 of 5; with fewer choices so far, a majority of those, such as 1 of 1 or 2 of 3).

If none of these decides, the first browser in the row is highlighted, so Enter still works.

A **site** is the link's address without `www.`: `www.youtube.com` and `youtube.com` are the same site, `m.youtube.com` is another one.

Only links that actually opened are remembered, and not links that were excluded, by a rule or by the list: those choices could never be used.

## Installation

Link Router is distributed on the [Releases](https://github.com/stvake/LinkRouter/releases) page, for Windows (x64) and Linux (x64). Everything it needs is included; there is nothing else to install.

1. Download the archive for your system (`LinkRouter-<version>-win-x64.zip` or `LinkRouter-<version>-linux-x64.zip`) and unpack it into a folder you can write to, such as one in your home folder. Link Router keeps its data in a `data` folder next to its program, so `Program Files` and other system folders won't work.
2. **Linux:** make the program executable: `chmod +x LinkRouter.App`.
3. Start `LinkRouter.App`. On the first start, it asks whether to find your installed browsers or to let you set them up yourself:

   ![The first-start question: find the installed browsers, or set them up yourself](docs/images/first-run.png)

4. Open the settings (**S**) and, under **Link handling**, press **Register this copy**:
   - **Windows** opens its default-apps settings: choose Link Router there for HTTP and HTTPS. Windows doesn't let apps make themselves the default, so this one step is done by hand.
   - **Linux:** Link Router becomes the default app for links right away.

From then on, every `http`/`https` link you click opens the popup.

**Moving or removing it:** after moving Link Router to another folder, register it again from there; until then, links fail. Updating it in place needs nothing. To stop using it, press **Unregister** in the settings. On Windows, make another browser the default in Windows Settings first; on Linux, links go back to the browser that was the default before.

## Using the popup

| Key | Action |
|---|---|
| Left / Right | select a browser |
| Enter | open the link in the selected browser |
| click a browser | open the link in it |
| U | edit the link in the URL bar |
| Esc | in the URL bar: back to the browsers; elsewhere: close without opening anything |
| S | open the settings |

- **Editing the link:** the edited link is the one that opens. It must still be an `http`/`https` link; otherwise the popup says so and opens nothing.
- **A browser that can't start**, for example one that was uninstalled, leaves the popup open with a warning, so you can pick another one.
- **Started directly**, without a link, the popup opens with an empty URL bar: you can paste a link into it, or just open the settings.
- The popup stays on top of other windows, has no title bar and follows the system's light or dark theme.

## Settings

The settings window has a section for each thing you control. Every change is saved at once, except the rules, which have their own **Save rules** button. **Help**, at the bottom, explains all of it inside the app.

![The settings window: the browser list with Add, Edit, Remove and Detect browsers, and the rules below it](docs/images/settings-browsers-rules.png)

### Browsers

- **Detect browsers** finds the browsers installed on this computer:
  - **Windows:** Google Chrome, Microsoft Edge, Mozilla Firefox, Brave, Vivaldi and Opera, in their usual install folders. Others are added by hand.
  - **Linux:** the browsers in the desktop's list of applications (their desktop entries in the web-browser category), whether installed from the distribution's packages, Flatpak or Snap. Helpers that only open the default browser are left out.

  Running it again updates browsers that have moved and adds new ones; nothing you set up is lost. A second browser with the same program name, such as Tor Browser next to Firefox (both `firefox.exe`), is added separately, under a numbered name if its name is taken.
- **Add** lets you pick any browser's program yourself, for example a portable one. The name is filled in, with the browser's usual name for well-known browsers and the file name otherwise; you can change it. A program that is already in the list isn't added twice. If the program looks like a browser you already have, you choose whether to update that browser or to add it as a separate one:

  ![The add dialog: Tor Browser's firefox.exe matches the configured Mozilla Firefox; Update, or Add as separate browser](docs/images/add-browser.png)

- **Edit** renames a browser, or changes the program it starts (**Change…**), for example after the browser was installed another way. Its past choices still count. Renaming also renames it in your rules, and the dialog warns when that would replace unsaved changes to the rules:

  ![The edit dialog for Chrome, with the warning that renaming also updates the rules](docs/images/edit-browser.png)

- **Remove** takes a browser off the list. Its past choices are kept but no longer count, also if you add it again.

Each browser's icon is taken once, when it is added. If there is none, the popup shows the browser's name instead. A name can't contain `"`, since rules write names in quotes, and two browsers shouldn't share a name: rules can't tell them apart, and the dialogs warn about it.

### Rules

Rules decide which browser is selected in advance, before your recent choices are considered. Write one per line:

```
# a comment, from # to the end of the line
host(github.com) and path(/my-org/*) -> "Google Chrome"
host(*youtu*be*) -> exclude
host(*reddit.com) and not path(/r/programming/*) -> "Mozilla Firefox"
(host(docs.google.com) or host(drive.google.com)) and not path(/a/*) -> "Microsoft Edge"
```

| Part | Meaning |
|---|---|
| `host(…)` | the site, without `www.` |
| `path(…)` | what follows the site, without anything from `?` or `#` |
| `*` | any characters, or none |
| `and`, `or`, `not`, `( )` | combine conditions; `not` binds tightest, then `and`, then `or` |
| `-> "Name"` | select the browser with that name in your list |
| `-> exclude` | select no browser, and don't remember the choice |

- Rules are checked **from the top**, and **the first one that matches** decides. A rule only selects a browser; it never opens one.
- The **whole** site or path has to match: `host(youtube.com)` doesn't match `m.youtube.com`. For a site and its sub-domains, write `host(youtube.com) or host(*.youtube.com)`; `host(*youtube.com)` would also match `notyoutube.com`.
- `path(/r/memes/*)` matches `/r/memes/` and everything under it, but not `/r/memes` without the final slash. For both, write `path(/r/memes) or path(/r/memes/*)`.
- Upper or lower case doesn't matter, in keywords, patterns or names.

A line with a mistake is kept as you wrote it, but ignored; the other rules still work. So is a rule that names a browser you don't have, or a name two of your browsers share. When the settings open, after you save, and when your browsers change, the ignored lines are listed under the button, with the line, the position and the reason:

![The rules section with three invalid lines, listed under Save rules with their line, column and reason](docs/images/rules-ignored.png)

The full description of the language is in [docs/rule_language.md](docs/rule_language.md).

### Excluded sites

Sites on this list never get a browser selected in advance, unless a rule selects one, and your choices for them aren't remembered. Type a site, such as `youtube.com`, or paste a whole link to it.

![The excluded sites section listing example.com and github.com](docs/images/excluded-sites.png)

### History

Link Router keeps your last five choices for each site, which is all it needs to select a browser in advance. **Clear history** forgets them all at once; the browsers, rules and excluded sites stay.

### Link handling

Registers this copy of Link Router as the app that opens links, or removes it, and shows whether this copy, another copy (with its path) or none is registered. There is one registration per user: the copy registered last receives the links.

![The link handling section: registered for this copy, with Register this copy, Unregister and Open Windows default apps](docs/images/link-handling.png)

On Windows, **Register this copy** and **Open Windows default apps** open Windows Settings and close Link Router, since its windows stay on top and would cover them. On Linux, registering is done in place.

### Help

Everything above, in short, inside the app: the keys, how browsers are selected in advance, managing browsers, writing rules, and registering.

![The help window](docs/images/help.png)

## Your data

Everything is stored in the `data` folder next to the program, in plain files:

| File | Contents |
|---|---|
| `browsers.json` | your browsers |
| `rules.txt` | your rules, exactly as you wrote them |
| `excluded-domains.json` | the excluded sites |
| `history.jsonl` | your last five choices for each site |
| `icons/` | the browsers' icons |

The files are never sent anywhere and can be deleted at any time. Outside this folder, Link Router writes only its registration as the link handler: registry entries for the current user on Windows, a desktop entry in your home folder on Linux.

A damaged file never stops a link from opening: Link Router reads what it can, and keeps a `.damaged` copy of a damaged browser list or exclude list before it saves over it. Neither does a file that is in use by another program at that moment: if the rules or the excluded sites can't be read, nothing is selected in advance for that link; if the browser list can't be read, the popup says so. The settings window shows which section couldn't be read.

## Troubleshooting

- **A rule doesn't apply.** Open the settings: the lines that are ignored are listed under **Save rules**. Check the browser's name against the list, and the end of the path (see the slash in [Rules](#rules)).
- **Links open nothing after moving Link Router.** Register this copy again in the settings.
- **The settings can't be saved.** Usually Link Router's folder isn't writable; move it to a folder in your home folder.
- **A browser isn't found by Detect browsers.** Add it with **Add**.
- **Linux: a browser is shown by name, without its icon.** It provides only an SVG icon, which Link Router can't show.

## For developers

Link Router is written in C# on .NET 8, with [Avalonia](https://avaloniaui.net/) for the UI, using a hexagonal (ports and adapters) architecture. It is also a university software-architecture course project.

The developer documentation is in [docs/](docs/README.md): the specification, the architecture, the architecture decision records, the code structure, the data formats, the rule language, platform details, and how to build and test.

## License

Link Router is released under the [MIT License](LICENSE).
