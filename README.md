# Link Router

**Choose which browser opens each link.**

Link Router is a small desktop utility for Windows and Linux that sits between a clicked link and your browsers. Instead of every link opening in the default browser, a small popup appears with the link and your browsers, and you pick the one that opens it: one key press when the suggested browser is right, a few when it isn't.

It is made for people who keep different browsers for different things: one for work or study, another for everything else.

## Features

- **A popup for every link** clicked in any app (mail, chat, documents): the link, editable, and a row of your browsers.
- **Keyboard first:** arrow keys and Enter, or a click on a browser.
- **Learns your habits:** for each site, the browser you chose most often in your last five choices is selected in advance. It is never opened on its own.
- **Rules** for anything more specific, in a small, readable language:
  ```
  host(github.com) and path(/my-org/*) -> "Google Chrome"
  host(*youtu*be*) -> exclude
  ```
- **Excluded sites** that never get a browser selected in advance.
- **Finds your browsers** automatically, or lets you add any browser's program yourself, including portable ones.
- **Private by design:** everything stays on your computer, in plain files next to the app. Nothing is sent anywhere, and there is no telemetry.
- **Nothing runs in the background:** each click starts Link Router, and it closes as soon as the link is open.

## Installation

Link Router is distributed on the [Releases](https://github.com/stvake/LinkRouter/releases) page, for Windows (x64) and Linux (x64).

1. Download the archive for your system and unpack it into a folder you can write to, such as one in your home folder. Link Router keeps its data in a `data` folder next to its program, so `Program Files` and other system folders won't work.
2. **Linux:** make the program executable: `chmod +x LinkRouter.App`.
3. Start `LinkRouter.App`. On the first start, it asks whether to find your installed browsers or to set them up yourself.
4. Open the settings (**S**) and, under **Link handling**, press **Register this copy**:
   - **Windows** opens its default-apps settings: choose Link Router there for HTTP and HTTPS. Windows doesn't let apps make themselves the default, so this one step is done by hand.
   - **Linux:** Link Router becomes the default app for links right away.

From then on, every `http`/`https` link you click opens the popup.

**Moving or removing it:** after moving Link Router to another folder, register it again from there. To stop using it, press **Unregister** in the settings. On Windows, make another browser the default in Windows Settings first; on Linux, links go back to the browser that was the default before.

## Usage

| Key | Action |
|---|---|
| Left / Right | select a browser |
| Enter | open the link in the selected browser |
| click a browser | open the link in it |
| U | edit the link in the URL bar |
| Esc | in the URL bar: back to the browsers; elsewhere: close without opening anything |
| S | open the settings |

The **settings** manage your browsers (detect, add, edit, remove), the rules, the excluded sites and the history of choices, and register Link Router as the link handler. Every change is saved at once; the rules have their own Save button. The **Help** button in the settings explains everything, including how to write rules.

## Your data

Everything is stored in the `data` folder next to the program: your browsers, rules, excluded sites, and your last five choices for each site. The files are plain text, are never sent anywhere, and can be deleted at any time; **Clear history** in the settings forgets all past choices at once.

## For developers

Link Router is written in C# on .NET 8, with [Avalonia](https://avaloniaui.net/) for the UI, using a hexagonal (ports and adapters) architecture. It is also a university software-architecture course project.

The developer documentation is in [docs/](docs/README.md): the specification, the architecture, the architecture decision records, the code structure, the data formats, the rule language, platform details, and how to build and test.

## License

Link Router is released under the [MIT License](LICENSE).
