# Data

Everything Link Router stores, file by file: format, example, who writes it, and what happens when a file is missing or damaged. Why the data is kept this way is in [ADR-0012](adr.md#adr-0012-local-json-files-next-to-the-executable) and [ADR-0015](adr.md#adr-0015-damaged-data-and-interrupted-writes-never-stop-links-from-opening).

## The data folder

All data lives in a `data/` folder **next to the executable**, not in the user profile (`AppPaths.DataDirectory`). The app must therefore be placed in a folder the user can write to, not in `Program Files` or another system-owned location.

| File | Contents | Adapter |
|---|---|---|
| `browsers.json` | the configured browsers | `JsonBrowserRepository` |
| `history.jsonl` | the history of choices: the last 5 per domain | `JsonHistoryStore` |
| `excluded-domains.json` | the exclude list | `JsonExcludedDomainsStore` |
| `rules.txt` | the rules, as the user wrote them | `TextRuleStore` |
| `icons/<id>.png` | one icon per browser | `WindowsIconExtractor`, `LinuxIconExtractor` |

Nothing else is stored: no settings file, no usage statistics, no logs. The folder and every file in it are created when something is first written; a missing file means "nothing saved yet". Outside the data folder, the app writes only its registration as the link handler (registry keys on Windows, a desktop entry on Linux; see [platforms.md](platforms.md)).

## `browsers.json`

The configured browsers, as an indented JSON array, in the order the popup shows them.

```json
[
  {
    "Id": "chrome",
    "Name": "Google Chrome",
    "ExecutablePath": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
    "IconPath": "icons/chrome.png"
  },
  {
    "Id": "firefox",
    "Name": "Mozilla Firefox",
    "ExecutablePath": "C:\\Program Files\\Mozilla Firefox\\firefox.exe",
    "IconPath": null
  }
]
```

| Field | Meaning |
|---|---|
| `Id` | Given once, when the browser is added, and never changed: the executable's file name in lowercase, with only a trailing `.exe` removed; `-2`, `-3`… if that id is taken. An id still held by the history counts as taken ([ADR-0017](adr.md#adr-0017-browser-ids-are-given-once-browsers-are-matched-by-path-then-by-executable-name), [ADR-0027](adr.md#adr-0027-a-removed-browsers-id-isnt-given-again-while-the-history-holds-it)). The history refers to browsers by id. |
| `Name` | The display name, also the name rules use. Never contains `"`. |
| `ExecutablePath` | The program that is started with the link. |
| `IconPath` | The icon, relative to the data folder; `null` when no icon could be taken (the popup then shows the name). |

- **The file's existence** decides the first run: while it is missing, the popup asks how to set up browsers ([ADR-0019](adr.md#adr-0019-a-first-run-is-when-no-browser-list-has-been-saved-yet)). An empty list (`[]`) is not a first run.
- **Written** when browsers are added (detection or by hand), edited or removed, always as a whole file.

## `history.jsonl`

The history of choices, in [JSON Lines](https://jsonlines.org/): one JSON object per line, one line per recorded choice.

```
{"Domain":"github.com","BrowserId":"chrome","OpenedAtUtc":"2026-12-08T09:41:07.5121940+00:00"}
{"Domain":"youtube.com","BrowserId":"firefox","OpenedAtUtc":"2026-12-08T10:02:55.0076512+00:00"}
```

| Field | Meaning |
|---|---|
| `Domain` | The link's host, lowercase, without a leading `www.`, international domains in readable letters (`SiteDomain`), which JSON writes as `\u` codes |
| `BrowserId` | The id of the browser it was opened in |
| `OpenedAtUtc` | When the link was clicked, in UTC |

- **The learned preference is computed from this file** each time and never stored ([ADR-0009](adr.md#adr-0009-append-only-history-log-as-the-source-of-truth-for-preferences)).
- **Only the 5 most recent choices per domain are kept**, the ones the suggestion looks at ([ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain)). A new choice is appended to the file; when it pushes an older choice for its domain out, the file is rewritten without it instead.
- **Only successful launches are recorded**, and not for links excluded from pre-selection ([ADR-0028](adr.md#adr-0028-choices-for-links-excluded-from-pre-selection-arent-recorded)).
- **A removed browser's choices stay** until newer choices push them out or the history is cleared; they no longer influence suggestions, and their id isn't given to another browser meanwhile.
- **Clear history** in the settings window rewrites the file empty.

## `excluded-domains.json`

The domains that never get a pre-selection from the history, as an indented JSON array of strings.

```json
[
  "youtube.com",
  "reddit.com"
]
```

- Each entry is normalized like a clicked link's domain (`SiteDomain`): lowercase, without a leading `www.`, international domains in readable letters. The settings window normalizes what the user types or pastes (`LinkParser.ParseDomain`), and reading the file normalizes entries written by hand.
- The order in the file has no meaning; the settings window shows the list sorted.

## `rules.txt`

The rules as plain UTF-8 text, exactly as the user wrote them: one rule per line, comments and invalid lines included.

```
# work on GitHub in Chrome
host(github.com) and path(/my-org/*) -> "Google Chrome"
host(*youtu*be*) -> exclude
```

- Written by the settings window's **Save rules** button, and when a browser is renamed ([ADR-0025](adr.md#adr-0025-renaming-a-browser-renames-it-in-the-rules)). It can also be edited by hand.
- Invalid lines are kept in the file but ignored. The language is described in [rule_language.md](rule_language.md).

## `icons/`

One PNG per browser, named after the browser's id (`icons/chrome.png`), so `IconPath` is always `icons/<id>.png` or `null`.

- **Taken** when a browser is added, and again when its program is updated (re-detection, Add, Edit); never when a link is opened ([ADR-0014](adr.md#adr-0014-browser-icons-extracted-once-when-a-browser-is-added)).
- **Windows:** the executable's icon, 32 px. **Linux:** the PNG named by the browser's desktop entry, copied from the `hicolor` icon theme; a browser with only an SVG icon gets none ([ADR-0023](adr.md#adr-0023-browser-icons-on-linux-come-from-the-hicolor-icon-theme)). Details in [platforms.md](platforms.md).
- A removed browser's icon file stays in the folder.
- A missing or unreadable icon file isn't an error: the popup shows the browser's name instead.

## Writing safely

- **Atomic rewrites.** A file that is rewritten (`browsers.json`, `excluded-domains.json`, `rules.txt`, and `history.jsonl` when trimmed or cleared) is written to `<name>.tmp` next to it, flushed to disk, then moved over the original in one step (`SafeFile.WriteAllTextAtomically`). An interrupted write leaves either the old file or the new one, never half of each. A leftover `.tmp` file is overwritten by the next write.
- **Appends.** A new history entry is appended to `history.jsonl` with nothing else rewritten. An append cut off halfway leaves one damaged line, which is skipped when reading; the next entry starts on a new line, so it isn't affected.
- **Reads never change a file.** Damage found while reading is only noted.
- **`.damaged` copies.** Before a damaged `browsers.json` or `excluded-domains.json` is overwritten, a copy is kept as `<name>.damaged` (replacing an older copy), so its contents can still be recovered by hand. The history gets no such copy: it would keep old history around. `rules.txt` is plain text and has no damaged state.

## Missing, damaged or busy files

Damaged data never stops a link from opening ([ADR-0015](adr.md#adr-0015-damaged-data-and-interrupted-writes-never-stop-links-from-opening)).

| File | Missing | Damaged | Can't be read or written right now |
|---|---|---|---|
| `browsers.json` | first run | the readable entries are used: an entry without id, name or path is skipped, and invalid JSON reads as an empty list (not a first run) | reading: the popup or the settings window opens and says so; a failed save shows a warning |
| `history.jsonl` | no history | a damaged line is skipped | reading: counts as no history for this popup; recording: the choice is skipped (the browser is already open); clearing: the settings window says it failed |
| `excluded-domains.json` | empty list | the readable entries are used: blank entries are skipped, and invalid JSON reads as an empty list | reading: nothing is pre-selected and the choice isn't recorded, and the settings window says so; a failed save shows a warning |
| `rules.txt` | no rules | an invalid line is ignored | reading: nothing is pre-selected and the choice isn't recorded, and the settings window says so and doesn't let the rules be edited; saving: a warning, and the edits stay in the box |

Two popups can be open at once (one per click). Only `history.jsonl` is written in place, so it is the one file whose reads and writes by the app itself can collide. The other files are replaced through a `.tmp` file, so a read never meets a half-written one; they can still be unreadable for a moment because of another program, e.g. an editor. The table's last column covers both cases ([ADR-0032](adr.md#adr-0032-storage-failures-are-one-core-exception-handled-where-their-meaning-is-known)).

## Privacy

- Everything stays in the data folder; nothing is sent anywhere.
- The files are plain text, readable by anyone logged in as the same user, like browsers' own history. The history is not encrypted; [ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain) gives the reasons. What it limits instead is how much is kept: 5 choices per domain, and none for excluded links. The settings window can clear it at once.
