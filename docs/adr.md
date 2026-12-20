# Architecture Decision Records — Link Router

| # | Title | Status |
|---|---|---|
| 0001 | Record architecture decisions | Accepted |
| 0002 | Target Windows (primary) and Linux (secondary) | Accepted |
| 0003 | C# / .NET as language and runtime | Accepted |
| 0004 | Avalonia as the UI framework | Accepted |
| 0005 | Hexagonal architecture (Ports & Adapters) in three projects | Accepted |
| 0006 | Short-lived process per link click, no resident background app | Accepted |
| 0007 | DTOs between the app and the use cases | Accepted |
| 0008 | Functional core: browser suggestion as a pure function | Accepted, amended by 0016, 0029 |
| 0009 | Append-only history log as the source of truth for preferences | Accepted, amended by 0026, 0028 |
| 0010 | Command/Query Separation for the use cases | Accepted, amended by 0034 |
| 0011 | Unit tests on Core with hand-written fakes | Accepted, amended by 0033 |
| 0012 | Local JSON files next to the executable | Accepted, amended by 0014, 0026, 0030 |
| 0013 | Manual wiring in a composition root, no DI container | Accepted |
| 0014 | Browser icons extracted once, when a browser is added | Accepted, amended by 0023, 0034 |
| 0015 | Damaged data and interrupted writes never stop links from opening | Accepted |
| 0016 | Suggestion rule: a majority of the recent choices | Accepted |
| 0017 | Browser ids are given once; browsers are matched by path, then by executable name | Accepted, amended by 0018, 0022 |
| 0018 | Re-detection treats a browser as moved only if its executable is gone | Accepted |
| 0019 | A first run is when no browser list has been saved yet | Accepted |
| 0020 | Per-user registration as the link handler on Windows | Accepted, amended by 0024 |
| 0021 | A rule language for pre-selection, checked before the learned preference | Accepted |
| 0022 | Browsers on Linux are detected from desktop entries | Accepted, amended by 0033 |
| 0023 | Browser icons on Linux come from the hicolor icon theme | Accepted |
| 0024 | Per-user registration as the link handler on Linux, which makes the app the default | Accepted, amended by 0035 |
| 0025 | Renaming a browser renames it in the rules | Accepted |
| 0026 | The history keeps only the recent choices per domain | Accepted |
| 0027 | A removed browser's id isn't given again while the history holds it | Accepted |
| 0028 | Choices for links excluded from pre-selection aren't recorded | Accepted |
| 0029 | The whole pre-selection is one pure function | Accepted |
| 0030 | The history and the exclude list behind separate ports | Accepted |
| 0031 | Releases are self-contained ReadyToRun folders, one zip per platform | Accepted |
| 0032 | Storage failures are one Core exception, handled where their meaning is known | Accepted |
| 0033 | Unit tests for the adapters that hold logic | Accepted |
| 0034 | What detection changes is one pure function; detecting and adding are separate commands | Accepted |
| 0035 | The default-apps settings behind their own port | Accepted |

---

## ADR-0001: Record architecture decisions

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
The project is developed over a semester and will be presented to others. Reasons behind structural choices must not get lost, and code must not drift from the original intent without a written reference.

### Decision
Keep architecture decisions as ADRs in `docs/adr.md`, in the Context / Decision / Consequences format.

### Consequences
- Every structural change can be checked against a written reason.
- Small extra effort per significant decision.

---

## ADR-0002: Target Windows (primary) and Linux (secondary)

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
- The author will use the app daily on Windows.
- The course professor favours Linux.
- macOS has no user here.

### Decision
- Support Windows and Linux from one shared codebase.
- Windows is implemented first; Linux follows, reusing the same core and UI.
- macOS is out of scope.

### Consequences
- (+) Useful to the author and relevant to the course.
- (−) Every OS integration (browser detection, launching, handler registration, icons) has to be written and tested for both systems. Linux will get less real-world testing.
- (−) Platform-specific code must be isolated so it doesn't leak into shared logic (see ADR-0005).

---

## ADR-0003: C# / .NET as language and runtime

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
- The app starts on **every link click** (ADR-0006), so cold-start time is a user-facing cost. The target is a popup visible in under ~1 second.
- It needs a cross-platform desktop GUI, process launching, and (on Windows) registry access.
- The author knows Python best and C# to a lesser degree.

Options considered:
- **Python + a GUI toolkit (Qt / Tkinter)**: the most familiar language. But every click pays interpreter start-up plus GUI-toolkit import. Distributing it needs a bundler (e.g. PyInstaller), whose one-file mode unpacks itself on every launch. Expected to struggle with the start-up target; not measured.
- **C# / .NET**: compiled, cross-platform, and can be published ReadyToRun (pre-compiled) to cut start-up JIT work. Interfaces and static types fit the port/adapter design well. Mature tooling (Rider, xUnit).
- **Other languages (C/C++, Java, Rust)**: less familiar to the author, and a weaker cross-platform GUI story for the effort available. Not pursued.

### Decision
- Use **C# on .NET**, on an LTS release (currently `net8.0`).

### Consequences
- (+) Start-up headroom; static typing makes port contracts explicit; good test tooling.
- (−) Learning curve for the author.
- (−) More ceremony than Python (project files, one type per file).
- (!) Start-up time must be **measured** against the target, not assumed.

---

## ADR-0004: Avalonia as the UI framework

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
The UI is a small always-on-top popup that must run on Windows and Linux (ADR-0002) from one codebase.

Options considered:
- **WPF, WinForms**: Windows-only. Rejected.
- **.NET MAUI**: no official Linux desktop target. Rejected.
- **Avalonia**: cross-platform (Windows, Linux, macOS), XAML similar to WPF, actively developed.

### Decision
Use **Avalonia** (version 12) with the Fluent theme.

### Consequences
- (+) One UI codebase for both platforms; most WPF knowledge and examples transfer.
- (−) Avalonia's own start-up work (rendering engine, theme, fonts) counts against the start-up budget, so the popup's UI must stay small.
- (−) Native AOT is possible with Avalonia but requires trimming-safe code (no reflection-based bindings, etc.). ReadyToRun is the simpler first step; AOT is reconsidered only if measurements demand it.

---

## ADR-0005: Hexagonal architecture (Ports & Adapters) in three projects

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
- The core logic (which browser to suggest for a link, recording the user's choice) doesn't depend on the OS.
- Launching processes, detecting browsers, registering as URL handler and storing files all do, or are I/O.
- The logic must be unit-testable without touching the registry, real files or real processes.
- Ports & Adapters is also a course topic.

### Decision
Split the solution into three projects:

| Project | Contains | May reference |
|---|---|---|
| `LinkRouter.Core` | Domain types, application use cases, **ports** (interfaces), DTOs. No OS or UI code. | nothing |
| `LinkRouter.Infrastructure` | **Adapters** implementing Core's ports: `Windows/`, `Linux/`, `Storage/`. | Core |
| `LinkRouter.App` | Avalonia UI and the composition root that wires adapters into use cases. | Core, Infrastructure |

- Dependencies point **inward**. Project references enforce this at compile time: because `Core.csproj` references nothing, Core code *cannot* use an adapter even by accident.
- Onion architecture is not adopted separately; for an app this size it is the same idea with extra layers.
- **A port must earn its place.** It exists only if its implementation genuinely differs per OS or storage technology, or if tests need to substitute a fake. No speculative ports or empty adapters.

### Consequences
- (+) Platform adapters can be swapped or added without touching the logic.
- (+) Core is unit-tested against in-memory fakes.
- (+) The boundary is enforced by the compiler, not by discipline.
- (−) More projects and files than a single-project app of this size would need. The "earn its place" rule keeps this in check.

---

## ADR-0006: Short-lived process per link click, no resident background app

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
The app has to receive every clicked http/https link. Two models:
- **Resident app** (tray icon / background service) that receives URLs over IPC: instant popup, but constant memory use, auto-start registration, and an IPC channel to build and secure.
- **Short-lived process**: the OS starts the app per link with the URL as a command-line argument.

### Decision
- The app is registered as the OS `http`/`https` handler.
- Each click starts a fresh process, which reads its small on-disk state, shows the popup, launches the chosen browser and exits.
- Nothing stays running between clicks.

### Consequences
- (+) Zero idle CPU/memory; no IPC; no auto-start entry; a simple lifecycle.
- (−) Cold start is paid on every click, so start-up must stay small and be measured (ADR-0003, ADR-0004).
- (−) All state must persist on disk between runs.
- (−) Two quick clicks open two independent popups. Accepted for now; a single-instance check (lock file / named mutex) can be added later without a redesign.

---

## ADR-0007: DTOs between the app and the use cases

- **Status:** Accepted
- **Date:** 2026-10-11

### Context
- The app (UI) passes the clicked link into Core's use cases and gets back the list of browsers to display.
- The domain type `Browser` carries details the popup doesn't need, such as the executable path.
- The popup needs information the domain doesn't have, such as which browser is pre-selected.
- If the UI used domain types directly, every change to the domain would ripple into the UI.

### Decision
- Data crossing between the App and Core's use cases is carried by **DTOs**: immutable C# `record` types with no behaviour.
  - `LinkDto` goes into the use cases: raw URL, normalized domain, click time.
  - `BrowserDto` comes out to the UI: id, name, icon, whether it is pre-selected.
- Domain types (`Browser`, `LinkOpenedEvent`) stay inside Core and the adapters.

### Consequences
- (+) The UI depends only on the shapes it displays, not on domain internals.
- (+) Records give immutability and value equality without extra code.
- (−) Some mapping code between domain types and DTOs.
- (−) Fields derived from each other (the URL and its domain) must be kept consistent by whoever creates the DTO.

---

## ADR-0008: Functional core: browser suggestion as a pure function

- **Status:** Accepted, amended by ADR-0016 (the rule under Decision) and ADR-0029 (the pure function is the whole pre-selection; the exclude list moved out of the learned preference)
- **Date:** 2026-10-11

### Context
- The most important logic in the app decides which browser to pre-select for a link.
- That decision needs data read from disk (history, excluded domains, configured browsers), but the decision itself involves no I/O.
- Logic mixed with file access is hard to test and hard to reason about.

### Decision
- Follow the **functional core / imperative shell** pattern.
- The decision is a **pure function**, `BrowserSuggestionService.SuggestBrowserId(domain, history, excludedDomains, knownBrowserIds)`. It reads nothing from disk, keeps no state and has no side effects; the same inputs always give the same output.
- Reading the inputs and acting on the result (files, processes, UI) happens around it, in the use cases, adapters and app.
- The current rule:
  - a domain on the exclude list gets no suggestion;
  - otherwise the browser chosen most often for the domain wins, and on a tie the most recently chosen one;
  - browsers that are no longer configured are ignored.

### Consequences
- (+) Tested with plain data, without fakes, files or processes.
- (+) The rule can change (e.g. a different way of weighing recent choices) without touching any I/O code.
- (+) A future rule language can feed into the same function signature instead of becoming a parallel system.
- (−) The caller must load the whole history before calling. This is fine for a single user's local history; it would need revisiting only if the history grew very large.

---

## ADR-0009: Append-only history log as the source of truth for preferences

- **Status:** Accepted, amended by ADR-0026 (old entries are dropped) and ADR-0028 (choices for excluded links aren't recorded)
- **Date:** 2026-10-11

### Context
The app needs to know which browser the user prefers for each domain. Two ways to store that:
- **A preference table** (`domain → browser`), updated on every choice. Simple to read, but each update overwrites the past, so the rule can't be changed later without losing information.
- **A log of choices**: one entry per link opened (`domain`, `browser`, `time`), from which the preference is computed.

### Decision
- Store every choice as a `LinkOpenedEvent` in an **append-only** history log.
- Entries are only ever added, never modified or deleted by the app.
- The `domain → browser` preference is **derived** from the log on each run (ADR-0008); it is never stored itself.
- This is a light event-style log, not full Event Sourcing: only preferences are derived this way. Configured browsers and the exclude list are stored as plain current state.

### Consequences
- (+) The suggestion rule can change at any time and immediately applies to the whole past history.
- (+) Nothing is lost or overwritten; the log is easy to inspect by hand.
- (−) The log grows with every click, and deriving preferences means reading all of it. This is acceptable at a single user's volume; a size limit or a different storage format can be added if it becomes a real cost.

---

## ADR-0010: Command/Query Separation for the use cases

- **Status:** Accepted, amended by ADR-0034 (`RecordChoiceCommand` is now `OpenLinkCommand`)
- **Date:** 2026-10-11

### Context
The popup needs two operations from Core:
- before showing: which browsers to show, and which one to pre-select;
- after the user confirms: launch the chosen browser and remember the choice.

The first only reads state; the second starts a process and writes history. Mixing reading and side effects in one operation makes it harder to test and to reason about.

### Decision
- Apply **Command/Query Separation (CQS)**: an operation either returns data without side effects (a *query*) or causes side effects and returns no data (a *command*).
  - `SuggestBrowserQuery.Handle(link)` is the query. It returns the browsers as DTOs with the suggested one marked, and changes nothing.
  - `RecordChoiceCommand.Handle(link, browserId)` is the command. It launches the browser and, only if that succeeded, appends the choice to the history log. Its only return value is success or failure, which the UI needs to show a warning.
- Each use case is a small class that receives its ports through the constructor.
- **Not** full CQRS: there are no separate read and write models, buses or handlers infrastructure. Both use cases work on the same data through the same ports, which is all a single-user local app needs.

### Consequences
- (+) Asking for a suggestion can never change anything, so it is safe to call at any time.
- (+) Each use case has one job and is tested on its own.
- (−) The command returning a success flag is a small, deliberate bending of strict CQS.

---

## ADR-0011: Unit tests on Core with hand-written fakes

- **Status:** Accepted, amended by ADR-0033 (the storage adapters and the desktop-entry code are unit-tested too)
- **Date:** 2026-10-11

### Context
- The logic worth testing lives in Core: the suggestion rule and the two use cases.
- The use cases talk to the outside world (files, processes) only through ports (ADR-0005).
- Tests that touch the real registry, real files or real browser processes are slow, depend on the machine they run on, and can have side effects.

### Decision
- Use **xUnit** in a separate test project, `LinkRouter.Core.Tests`, that references **only Core**. Tests therefore cannot reach real adapters, even by accident.
- The pure suggestion function (ADR-0008) is tested with plain data.
- The use cases are tested by injecting **hand-written fakes** of the ports through their constructors: an in-memory browser list, an in-memory history, and a launcher that records the call instead of starting a process.
- No mocking library: the fakes are a few lines each and easier to read than mock setups.
- Test inputs are fixed (including dates), so every run is identical.
- The adapters (JSON files, process launching) and the UI are not unit-tested; they are thin and checked by running the app.

### Consequences
- (+) Fast, deterministic tests that run anywhere, with no setup.
- (+) This is the concrete payoff of the ports: the same use case runs against fakes in tests and real adapters in the app.
- (−) A fake can drift from the real adapter's behaviour; a bug in an adapter is only caught by running the app.

---

## ADR-0012: Local JSON files next to the executable

- **Status:** Accepted, amended by ADR-0014 (icons are stored as PNG in data/icons/), ADR-0026 (dropping old history entries rewrites `history.jsonl`) and ADR-0030 (the history and the exclude list have separate ports)
- **Date:** 2026-10-12

### Context
- Each run reads the app's state from disk and may write one change (ADR-0006): the configured browsers, the history log (ADR-0009) and the exclude list.
- The data is small, belongs to one user, and is never shared or synced.
- Options considered:
  - **JSON files**: no dependencies; built into .NET (`System.Text.Json`); readable and fixable by hand.
  - **SQLite**: indexed queries and safe concurrent writes, but an extra dependency and opaque files. Its benefits only matter at a data size this app isn't expected to reach.
  - **The OS's per-user folders** (`%APPDATA%`, `~/.config`) vs **a folder next to the executable**: per-user folders are the platform convention, but data next to the executable keeps the whole app in one folder, so it can be moved, backed up or deleted as a unit.

### Decision
- Store everything as **plain JSON** in a `data/` folder **next to the executable**:
  - `browsers.json`: the configured browsers;
  - `history.jsonl`: the history log in JSON Lines format (one JSON object per line), so a new entry is appended to the end of the file without rewriting it;
  - `excluded-domains.json`: the exclude list.
- Each file is handled by an adapter in `Infrastructure/Storage/` behind the Core ports `IBrowserRepository` and `IPreferenceStore`.

### Consequences
- (+) No dependencies; the files are human-readable; the app is self-contained in one folder.
- (+) Behind the ports, the format can change (e.g. to SQLite) without touching Core.
- (+) Recording a choice costs the same however long the history is, and a line damaged by a crash mid-write is skipped instead of making the whole history unreadable.
- (−) The app must live in a folder the user can write to (not `Program Files` or another system-owned location).
- (−) Plain files have no protection against two instances writing at the same moment; this is accepted together with ADR-0006's two-popups case.

---

## ADR-0013: Manual wiring in a composition root, no DI container

- **Status:** Accepted
- **Date:** 2026-10-12

### Context
- The use cases receive their ports through their constructors (dependency injection), which is what lets tests pass in fakes (ADR-0011).
- Something in the running app has to create the real adapters, pick the right ones for the current OS, and pass them into the use cases.
- .NET has a standard DI container (`Microsoft.Extensions.DependencyInjection`) that can do this automatically from registrations.

### Decision
- All wiring happens in one class in the App project, `CompositionRoot`. Its `Build()` method:
  - chooses the OS-specific adapters (e.g. the Windows or Linux browser detector);
  - creates the storage adapters for the `data/` folder next to the executable (ADR-0012);
  - creates the use cases with plain constructor calls.
- **No DI container.** With a handful of objects, created once per run, a container would add a package, start-up work and indirection without removing any real complexity.
- Only the App project knows the concrete adapter classes; everything else depends on Core's ports.

### Consequences
- (+) The whole object graph is visible in one short file, a readable map of the app.
- (+) No extra dependency and no container start-up cost on each click (ADR-0006).
- (−) Adding a dependency means editing `Build()` by hand. If the graph grows large, a container can be introduced in this one place without changing Core.

---

## ADR-0014: Browser icons extracted once, when a browser is added

- **Status:** Accepted, amends ADR-0012; amended by ADR-0023 (Linux icons are implemented) and ADR-0034 (two commands add browsers, sharing the icon step)
- **Date:** 2026-10-13

### Context
- The popup shows each browser as its icon, or as its name when no icon is available.
- Where the icon comes from depends on the OS:
  - **Windows:** it is embedded in the browser's executable.
  - **Linux:** executables carry no icon; the browser's desktop entry (`.desktop` file) names one with `Icon=`, and the image itself lives in the icon theme folders.
- Extracting icons on every click would add OS calls and file searches to the start-up that is paid per click (ADR-0006).
- Browsers are added by auto-detection today and will be added by hand later. Icon handling must not be repeated in each of these paths.
- The browser detector's only job is to find which browsers exist. Making it also fetch icons would mix two jobs and have one adapter call another.

### Decision
- A new port, `IIconExtractor`, with one adapter per OS. It earns its place under ADR-0005: the implementations differ completely per OS, and the use case needs a fake in tests.
  - `WindowsIconExtractor` takes the executable's icon with `Icon.ExtractAssociatedIcon` and saves it as PNG with `System.Drawing.Common`, a Windows-only package used by this adapter only. This gives the system's large-icon size, 32 px at 100% display scaling, and the popup shows icons at 32 px, so they aren't scaled. Asking the Windows shell for a 256 px icon (`SHDefExtractIcon`) was tried as well. It needs native interop code, and the 32 px icons already look sharp, so it wasn't kept.
  - `LinuxIconExtractor` is not implemented yet, so on Linux browsers are shown by name. It follows the Linux browser detection, which reads the same desktop entries (ADR-0002: Windows first, Linux follows).
- Icons are extracted **once, when a browser is added**, and stored as `icons/<id>.png` in the `data/` folder (an addition to ADR-0012). `IconPath` in `browsers.json` holds this path relative to `data/`, so the folder can still be moved as a unit.
- `AddBrowsersCommand` (a CQS command, ADR-0010) is the **single entry point for adding browsers**. It takes the browsers from the detector, has the extractor store each one's icon, and saves them through `IBrowserRepository`. Detector and extractor never call each other; the use case combines them. The app only calls the command, so domain `Browser` objects don't reach it (ADR-0007).
- A missing icon is not an error: the extractor returns no path, and the popup shows the name. The popup also falls back to the name when a stored icon file is missing or can't be read.

### Consequences
- (+) A click only loads a few small PNG files; no icon extraction happens on the click path.
- (+) Every future way of adding a browser gets an icon without extra code; the command is unit-tested with fakes (ADR-0011).
- (+) The detector stays single-purpose and unchanged.
- (−) A stored icon is a snapshot: if a browser update changes its icon, the old one stays until the browser is added again.
- (−) One more dependency on Windows: `System.Drawing.Common`.
- (−) Icons are 32 px. On a display scaled above 100% they are enlarged and may look soft; extracting a larger icon would then be a change to this one adapter.

---

## ADR-0015: Damaged data and interrupted writes never stop links from opening

- **Status:** Accepted
- **Date:** 2026-10-14

### Context
- The app is the system's link handler (ADR-0006): if it crashes at start-up, no link opens at all.
- Its state is plain JSON files that a person can edit by hand (ADR-0012), so they can be damaged by a typo, or by the app being killed while writing.
- The history log already survives this: it is only appended to, and a damaged line is skipped (ADR-0009, ADR-0012). The browser list and the exclude list are rewritten as a whole on every change, and reading a damaged one used to crash the app.

### Decision
- **Reading never fails on damaged data.** Unreadable JSON reads as an empty list; single entries that are unusable (a browser without an id, name or executable path, a blank excluded domain) are skipped.
- **Reading never changes a file.** Reads are queries (ADR-0010), so a damaged file is left as it is when read.
- **Nothing damaged is silently lost.** Before a damaged file is overwritten, the next write keeps a copy of it as `<name>.damaged`, so its contents can still be recovered by hand.
- **Rewrites are atomic.** A whole-file rewrite goes to a temporary file in the same folder, which is flushed to disk and then moved over the original. An interrupted write leaves either the old file or the new one, never a mix.
- The shared file handling lives in one helper in `Infrastructure/Storage/`; Core and its ports don't change.

### Consequences
- (+) A damaged browser list or exclude list can't stop a link from opening.
- (+) A crash or power cut during a write can't damage the file being written.
- (+) The read side stays free of side effects, consistent with ADR-0010.
- (−) The damage isn't reported in the popup: an empty browser list is filled by auto-detection again, and a damaged exclude list means those domains get suggestions until it is fixed. The `.damaged` copy is the only trace.
- (−) Only the latest damaged copy of each file is kept.

---

## ADR-0016: Suggestion rule: a majority of the recent choices

- **Status:** Accepted, amends ADR-0008
- **Date:** 2026-10-14

### Context
- ADR-0008 made the suggestion a pure function and started with a simple rule: the browser chosen most often for the domain, with ties going to the most recent choice.
- That rule counts the whole history equally, so it adapts slowly. After 100 links from a site opened in one browser, 101 choices of another one are needed before the suggestion moves.
- A pre-selection that is often wrong is worse than none: the user then has to notice it and correct it every time.

### Decision
- Look only at the **5 most recent choices** for the domain, among browsers that are still configured.
- Suggest a browser only if it has a **strict majority** of them: 3 of 5, or, while there are fewer choices, a majority of those (1 of 1, 2 of 3).
- When the recent choices are split (2 and 2, or 2, 2 and 1), there is **no suggestion**.
- Unchanged from ADR-0008: excluded domains get no suggestion, and browsers no longer configured are ignored. They are skipped before the 5 are taken, so they don't occupy places among the recent choices.
- The rule replaces the one listed in ADR-0008; the function, its signature and the functional-core decision stay as they are.

### Consequences
- (+) A changed habit is followed after 3 choices, however long the history is.
- (+) A domain without a clear habit gets no pre-selection, so the user chooses deliberately instead of correcting a guess.
- (+) Only the function and its tests changed; nothing that reads or writes data did (the payoff of ADR-0008).
- (−) Older history no longer affects suggestions. It is still kept (ADR-0009) and could feed a different rule later.
- (−) A single choice is already a majority, so one unusual choice of a browser for a new site pre-selects it next time. It is still only a pre-selection, never an automatic launch.
- (−) The window of 5 is a judgement call, not a measured value.

---

## ADR-0017: Browser ids are given once; browsers are matched by path, then by executable name

- **Status:** Accepted, amended by ADR-0018 (when re-detection treats a browser as moved) and ADR-0022 (executable names drop only a trailing `.exe`)
- **Date:** 2026-10-20

### Context
- The history and the popup refer to browsers by id (ADR-0009), so an id must be unique and must never change for the same browser.
- Ids used to come from the Windows detector's list of known browsers (e.g. `edge` for `msedge.exe`). Browsers added by hand, which is planned, need ids too.
- Adding a browser that is already configured (detecting again after a move or an update, or picking its executable by hand) should update the existing entry, not create a second one. That needs a way to tell whether an executable belongs to a configured browser.
- Options considered for telling browsers apart:
  - **The executable's file name:** simple, but different browsers can share one (Chrome and Chromium are both `chrome.exe`).
  - **The full path:** unique, but a browser that moves or is reinstalled elsewhere would become a new browser and lose its history.
  - **The executable's version information** (product name): separates Chrome from Chromium, but exists only on Windows and depends on each vendor filling it in.

### Decision
- The **id** and **matching** are separate, both pure functions in Core's domain (`BrowserIdentity`):
  - **Id:** given once, when a browser is first added, and never changed. It is the executable's file name, lowercase, without the extension (`…\msedge.exe` → `msedge`), with the first free suffix if that is taken (`chrome`, then `chrome-2`).
  - **Matching** an executable to a configured browser: first one with the **same full path**; otherwise one with the **same executable name**, which is taken to have moved.
- Detecting again (`AddBrowsersCommand`):
  - a matched browser gets the detected path and a fresh icon, and keeps its id, name and place in the list;
  - if several browsers share the executable name and none has the path, the one with the detected name is updated; if that doesn't single one out, none is changed rather than possibly the wrong one;
  - an unmatched browser is added with a new id.
- The detector reports each browser at most once (a browser in both Program Files folders: the first found). Two results with the same executable name in one run are therefore two browsers, and each gets its own entry.

### Consequences
- (+) Any number of browsers can share an executable name; the full path tells them apart.
- (+) Ids never change, so the history stays valid when a browser moves or is updated, and detecting again repairs moved browsers and refreshes icons.
- (+) The rules are pure and unit-tested, with nothing OS-specific and nothing extra stored.
- (−) A browser that moves while another browser with the same executable name is configured may not be recognised automatically; detection then leaves both alone, and adding it by hand asks the user.
- (−) Ids say little about the browser (`chrome-2`, or `launcher` for Opera, whose entry point is `launcher.exe`); the name is what the user sees.

---

## ADR-0018: Re-detection treats a browser as moved only if its executable is gone

- **Status:** Accepted, amends ADR-0017
- **Date:** 2026-10-20

### Context
- ADR-0017 matches a detected browser to a configured one by the same path, or otherwise by the same executable name, taking the second case to mean the browser has moved.
- Different browsers can share an executable name and both be installed: for example, Tor Browser and Firefox are both `firefox.exe`. With only Tor Browser configured, detecting again found Firefox, matched it to Tor Browser by name, and overwrote Tor Browser's path and icon with Firefox's.
- A browser that has really moved leaves a clear trace: its configured executable no longer exists.

### Decision
- When detecting again, a configured browser with the same executable name counts as the same, moved browser **only if its configured executable no longer exists**. If it still exists, the detected browser is a different one and is added with a new id.
- The rest of ADR-0017 is unchanged: the same path always matches; among several moved candidates the one with the detected name is chosen, and if none is singled out nothing is changed.
- Checking whether a file exists is I/O, so Core asks through a new port, `IFileSystem`, with one method, `FileExists`. It earns its place under ADR-0005: the tests need a fake to say which files "exist".
- Adding a browser by hand is unchanged: it still warns about every configured browser with the same executable name, and the user decides.

### Consequences
- (+) Detection can no longer overwrite one browser with another that shares its executable name.
- (+) Moved browsers are still repaired, now only when they have provably moved.
- (−) One more port and adapter, for a single method.
- (−) A browser whose old executable is still on disk (e.g. an old copy left behind after moving it) is not recognised as moved; detection adds the new location as a separate browser, and the old entry has to be removed by hand.

---

## ADR-0019: A first run is when no browser list has been saved yet

- **Status:** Accepted
- **Date:** 2026-11-03

### Context
- A fresh install has no configured browsers. Instead of guessing, the popup should ask how to set them up: find installed browsers automatically, or set them up by hand in the settings window.
- Before the settings window existed, an empty browser list was filled by auto-detection at start-up without asking (the behaviour ADR-0015's consequences describe). With browsers removable in the settings window, that would undo a list the user emptied on purpose.
- Options considered for recognising a first run:
  - **The browser list is empty:** simple, but can't tell a fresh install from a list emptied on purpose or one that reads as empty because it is damaged; after removing every browser, the question would return on every start.
  - **A separate marker** (e.g. a flag in its own file): explicit, but one more stored state that can disagree with the browser list.
  - **No browser list saved yet:** no extra state. `browsers.json` is written by the first change to the list and kept by every later write, even when the list is empty.

### Decision
- A first run is when **no browser list has been saved yet**. The port `IBrowserRepository` answers this with `HasStoredList()` (the JSON adapter: `browsers.json` exists), and the app asks through the query `IsFirstRunQuery`.
- On a first run, the popup asks as it opens: find installed browsers now, or set them up in the settings window. Closing the question does neither and saves nothing, so it is asked again on the next start.
- A saved list that is empty is not a first run: the popup says that no browsers are configured, and they are added in the settings window.
- Browsers are detected or added only when the user asks for it.

### Consequences
- (+) A fresh install gets a choice instead of silent detection, and a list emptied on purpose stays empty.
- (+) No state is stored beyond the browser list itself; deleting `browsers.json` (or the whole `data/` folder) gives a fresh start.
- (−) A damaged `browsers.json` reads as empty (ADR-0015) but still exists, so it is not a first run: there is no question and no automatic detection, and the popup says that no browsers are configured without naming the damage. Detecting or adding browsers in the settings window writes the list again, keeping the damaged file as `browsers.json.damaged` first. This replaces the refill by auto-detection mentioned in ADR-0015's consequences; ADR-0015's decision is unchanged.
- (−) Where auto-detection finds nothing (on Linux, until it is implemented), choosing to find browsers saves no list, so the question returns on every start until a browser is added by hand.

---

## ADR-0020: Per-user registration as the link handler on Windows

- **Status:** Accepted, amended by ADR-0024 (Linux has a registration adapter)
- **Date:** 2026-11-04

### Context
- The app only does its job once the OS sends it the clicked links: each click starts a fresh process with the link as its argument (ADR-0006).
- Windows offers as the default app for `http`/`https` only applications registered as link handlers in the registry; an arbitrary executable can't be chosen.
- Windows doesn't let an application make itself the default: the user's choice is stored in a protected form and reset if an application writes it. An application can only register itself and open the settings where the user chooses.
- The registration stores the path of the executable. The app lives in a folder the user chooses (ADR-0012) and may be moved, and more than one copy can exist (a development build and an installed one), so a stored path can go stale.
- Options considered:
  - **Machine-wide registration** (`HKEY_LOCAL_MACHINE`): needs administrator rights, for an app that otherwise needs none and lives in a user's folder.
  - **Per-user registration** (`HKEY_CURRENT_USER`): no administrator rights; it affects only the user who registers.
  - **Repairing a stale path automatically** on every start: a moved copy that isn't started can't repair anything, and merely running another copy (e.g. a development build) would silently take the links over.
  - **Showing the registration's state and re-registering on request:** predictable; the user acts once after moving the app.

### Decision
- The app is registered **per user**, under `HKEY_CURRENT_USER\Software`, and only when the user asks for it in the settings window ("Register this copy"):
  - `Classes\LinkRouter.Url`: a ProgId whose open command is the executable with the link as its argument, and its icon;
  - `LinkRouter\Capabilities`: the name and description Windows shows, and `URLAssociations` mapping `http` and `https` to that ProgId;
  - `RegisteredApplications`: the value "Link Router" pointing to the capabilities, which makes Windows list the app among the default apps.
- Nothing is written under `Clients\StartMenuInternet`: that would make the app a browser, both for Windows and for browser detection, which could then offer the app as one of its own browsers.
- After registering, the app opens Windows' default-apps settings (its own page there, where Windows supports it), where the user makes it the default, and closes, since its windows are always on top and would cover the settings.
- The settings window shows whether this copy, another copy (with its path), or no copy is registered. There is one registration per user; registering again overwrites it, so the last copy registered receives the links.
- Unregistering deletes the three entries; the settings window stays open. Another browser is expected to be made the default first, in Windows' settings, which the settings window can open while the app is registered.
- The registration is behind a new port, `ILinkHandlerRegistration`; it earns its place under ADR-0005 by being OS-specific. Comparing the registered path with the running executable is a Core query, tested with a fake. Only a Windows adapter exists; on other systems the settings window doesn't show the registration. Linux (a desktop entry and `xdg-settings`, which can set the default directly) is decided when it is built.
- Nothing is read or written when a link is opened; only the settings window reads the registration.

### Consequences
- (+) No administrator rights; the registration affects only the current user.
- (+) Updating the app in place needs no action: the path stays the same.
- (+) A moved or second copy is visible in the settings window and is fixed with one button.
- (+) The app's start-up time is unaffected.
- (−) After the app is moved, links fail until a copy is registered again; Windows reports that the program can't be found.
- (−) Deleting the app without unregistering leaves stale entries; unregistering from any copy removes them.
- (−) Unregistering while the app is still the default leaves Windows without a handler for links; it asks which app to use on the next click.
- (−) One Win32 function (`SHChangeNotify`) is called directly, so that Windows' settings show a change at once.
- (−) Linux has no registration yet.

---

## ADR-0021: A rule language for pre-selection, checked before the learned preference

- **Status:** Accepted
- **Date:** 2026-11-10

### Context
- The learned preference (ADR-0016) works per exact domain. It can't express a choice that depends on the path (one organisation's repositories in one browser, the rest of the site in another), nor one decision for a family of hosts (`youtube.com`, `m.youtube.com`, `youtu.be`), which the exclude list needs one entry per host for.
- Such choices are the user's explicit wishes, so they should come before what was learned, and stay readable and editable.
- Options considered:
  - **A table in the settings window** (host, path, browser per row): nothing to learn, but conditions can't be combined, and every new kind of condition needs more interface.
  - **Regular expressions:** powerful, but hard to read and write for hosts full of dots.
  - **A small rule language with simple patterns:** one line per rule, conditions that combine, parsed into a syntax tree and evaluated by a pure function.

### Decision
- Rules are lines of text in a small language:
  - the conditions `host(pattern)` and `path(pattern)`, combined with `and`, `or`, `not` and parentheses; `not` binds tightest, then `and`, then `or`;
  - `-> "Browser name"` pre-selects that browser; `-> exclude` pre-selects nothing;
  - `#` starts a comment, blank lines are ignored, and keywords, patterns and browser names ignore case.
- Patterns are globs: `*` stands for any characters, dots and `/` included, or none, and the whole host or path must match. The host is the normalized one the learned preference uses (lowercase, no leading `www.`); a leading `www.` in a host pattern is dropped to match it. The path doesn't include the query or the fragment.
- Rules name browsers by their display name, which the user sees, rather than by id (`launcher` for Opera, `firefox-2`). A rule whose name no configured browser has, or several share, is skipped.
- The rules are checked from the top, before the learned preference; the first rule that matches and can be applied decides. Only if none does are the history and the exclude list consulted, unchanged (ADR-0016). Like a suggestion, a rule only pre-selects a browser, never opens one.
- A line that can't be parsed is skipped: the other rules still apply, and links still open (as in ADR-0015).
- The language is pure code in Core's domain: a syntax tree of records, a tokenizer and recursive-descent parser, a glob matcher and an evaluator, all unit-tested. The rules are stored as text in `data/rules.txt` (ADR-0012), which keeps their comments and order.

### Consequences
- (+) Path-dependent choices and families of hosts take one line each.
- (+) The learned preference and its tests don't change; the rules are one more pure step before it (ADR-0008).
- (+) Parsing and evaluation are pure and fully unit-tested.
- (−) A pattern can match more hosts than intended (`*youtu*be*` also matches `youtubetomp3.example`); the cost is only a different pre-selection.
- (−) Renaming a browser silently disables the rules that use its old name, until they are edited.
- (−) Sites can be excluded in two ways: the exclude list for exact domains, `-> exclude` rules for patterns.
- (−) The syntax has to be learned; the help window documents it.

---

## ADR-0022: Browsers on Linux are detected from desktop entries

- **Status:** Accepted, amends ADR-0017; amended by ADR-0033 (reading desktop entries is unit-tested)
- **Date:** 2026-11-11

### Context
- On Windows, detection checks a list of well-known install locations. On Linux, the same browser is in different places depending on how it was installed (the distribution's packages, Flatpak, Snap) and on the distribution, so such a list would need upkeep per distribution.
- Linux desktops share a standard for how installed applications present themselves: desktop entries (`.desktop` files, freedesktop.org Desktop Entry Specification), in the `applications` folders of the data folders named by `XDG_DATA_HOME` and `XDG_DATA_DIRS`. Packages, Flatpak and Snap all install them.
- Not every entry in the web-browser category opens a link directly: some open a settings window (`--settings`), and some are helpers that open "the default browser" (`exo-open --launch WebBrowser`), which would open Link Router again once it is the default. Flatpak apps are started with `flatpak run <app-id>` rather than through an executable of their own. One program can have several entries.
- Browser ids and the matching of moved browsers use the executable's name without its extension (ADR-0017). Linux programs have no extension, and Flatpak names its programs after the app (`org.torproject.torbrowser-launcher`): everything after the last dot was dropped, so `org.mozilla.firefox` and `org.mozilla.Thunderbird` would both be `org.mozilla`.

### Decision
- On Linux, detection reads the desktop entries in the specification's order of priority: the folder in `XDG_DATA_HOME`, then each folder in `XDG_DATA_DIRS`; an entry hides a later one with the same file name. Only the `[Desktop Entry]` group is read.
- An entry is a browser when:
  - it is in the `WebBrowser` category, isn't hidden, and its `TryExec` program, if it names one, exists;
  - its `Exec` line runs one program with the link and nothing else: the placeholders for the link or files and Flatpak's forwarding markers are removed, a leading `env VAR=value` is skipped, and a program given by name is looked up in `PATH`;
  - that program doesn't open the default browser (`xdg-open`, `exo-open`, `gio`, `sensible-browser`, `x-www-browser`, `gnome-www-browser`, `www-browser`) and isn't Link Router itself.
- A Flatpak entry (`flatpak run [options] <app-id>`) is run through the script Flatpak exports for the app (`<root>/exports/bin/<app-id>`), which passes its arguments on, like any program.
- Each program is reported once, with the entry's name as the browser's name.
- Executable names drop only a trailing `.exe`, in any case, and nothing else. Ids on Windows stay the same, since browsers there are `.exe` files; names on Linux keep their dots. This replaces ADR-0017's "without the extension".
- The reading of desktop entries is an adapter, so it is tested on a Linux machine, not by unit tests (ADR-0011).

### Consequences
- (+) One rule finds browsers however they were installed, on any distribution that follows the standard, with no list to maintain.
- (+) Helpers that would lead back to Link Router, settings entries and duplicate entries are left out.
- (+) Ids and matching work for Linux and Flatpak program names.
- (−) Every browser that declares itself is found, including ones the user doesn't use; they are removed in the settings window.
- (−) A browser without a desktop entry (e.g. unpacked from an archive) isn't found; it is added by hand.
- (−) A Flatpak entry that runs another command than its app's default is started with the default command, through the exported script.
- (−) The desktop-entry code has no unit tests.

---

## ADR-0023: Browser icons on Linux come from the hicolor icon theme

- **Status:** Accepted, amends ADR-0014
- **Date:** 2026-12-01

### Context
- ADR-0014 left the Linux icon extractor unimplemented until Linux browser detection existed; it does now (ADR-0022), and it reads the same desktop entries.
- On Linux an executable carries no icon. The application's desktop entry names one with `Icon=`: usually a name, looked up in the icon themes, sometimes an absolute path.
- Icon themes keep each icon in several sizes and formats (PNG, often also SVG). Themes the user chooses may replace an application's icon; the `hicolor` theme is the fallback that every application installs its own icon into.
- The popup loads icons with Avalonia's `Bitmap`, which reads PNG but not SVG, and shows them at 32 px (ADR-0014).

### Decision
- `LinuxIconExtractor` takes the `Icon=` of a desktop entry that runs the browser's program: the same path, or one that leads to the same file through links, so a browser added by hand also gets its icon. Entries of any category count.
- An absolute path is used if it is a PNG file. A name is looked up only in the `hicolor` theme, in `~/.icons` and the `icons` folder of each XDG data folder (Flatpak's exported icons included), as `<size>x<size>/apps/<name>.png`: 32 px first, then the nearest larger sizes, then smaller ones; finally in `/usr/share/pixmaps`.
- The PNG found is copied to `icons/<id>.png` in the data folder, as on Windows (ADR-0014). SVG-only icons aren't used: the popup shows the name instead.
- Replaces ADR-0014's "`LinuxIconExtractor` is not implemented yet"; the rest of ADR-0014 is unchanged.

### Consequences
- (+) Browsers on Linux are shown by their icons, however they were installed.
- (+) The icon is the application's own, not the user's theme's, so it looks the same whatever theme is chosen.
- (−) An application that installs only an SVG icon is shown by name.
- (−) A user's theme icon for a browser is ignored.
- (−) Icons larger than 32 px are scaled down by the popup.

---

## ADR-0024: Per-user registration as the link handler on Linux, which makes the app the default

- **Status:** Accepted, amends ADR-0020, amended by ADR-0035 (the default-apps settings have their own port)
- **Date:** 2026-12-02

### Context
- ADR-0020 registered the app as the link handler on Windows only and left Linux to be decided when it was built.
- On Linux, an application is offered for links through a desktop entry that declares the `x-scheme-handler/http` and `x-scheme-handler/https` types (the same kind of file the browser detection reads, ADR-0022). Unlike Windows, Linux lets a program set the default app for a type itself, with the standard `xdg-utils` tools.
- `xdg-settings set default-web-browser` sets the default browser, but on many desktops it also makes the program the default for local `.html` files. Link Router opens only `http` and `https` links and quietly exits on anything else, so opening a local HTML file would then do nothing. `xdg-mime default` sets the default for exactly the types it is given.
- When the app stops being the link handler, links need a default again; Linux doesn't restore one by itself.
- The settings window's link-handling texts and its "Open Windows default apps" button were written for Windows; desktops on Linux have no common settings page to open.

### Decision
- On Linux, registering writes a desktop entry, `link-router.desktop`, in the user's own applications folder (`XDG_DATA_HOME`): it runs the executable with the link, declares `http` and `https` links, names the app's icon (a PNG copied next to the program), and is kept out of the application menu. Then it makes the entry the default for `x-scheme-handler/http` and `x-scheme-handler/https` with `xdg-mime`; not with `xdg-settings`, so local HTML files keep their app. No manual step is needed, as the specification wanted.
- The desktop entry also keeps, in its own key, the entry that opened https links before the first registration (e.g. `firefox.desktop`). Registering again, e.g. after a move, keeps that value.
- Unregistering makes that entry the default for links again, unless the user has chosen another one since, and then deletes the desktop entry. If the default can't be given back, the app stays registered, so links keep working.
- The settings window stays open after registering on Linux, since nothing opens over it. The port tells whether registering makes the app the default (`SetsDefaultDirectly`), and the settings window and the help window word the link handling accordingly; the "Open Windows default apps" button is shown only where the OS settings decide (Windows).
- The registered executable is read back from the entry's `Exec` line, as on Windows from the registry. A path containing characters that would need escaping there (`"`, `` ` ``, `$`, `\`) is refused.
- The Linux adapter is tested on a Linux machine, not by unit tests (ADR-0011).

### Consequences
- (+) On Linux, one button makes Link Router the default for links, and another gives links back to the previous browser; the user's browser setting can't be lost.
- (+) Local HTML files keep opening in the user's browser.
- (+) Moving, updating and status work as on Windows (ADR-0020): the settings window shows which copy is registered, and registering again overwrites the entry.
- (−) It depends on `xdg-utils` (`xdg-mime`), which desktop distributions include; without it, registering reports a failure.
- (−) Some desktops' "default web browser" settings look at more types than `http` and `https`, so they may not show Link Router as the default browser even though links go to it.
- (−) A folder whose path contains one of the refused characters can't be registered.

---

## ADR-0025: Renaming a browser renames it in the rules

- **Status:** Accepted
- **Date:** 2026-12-04

### Context
- Rules name browsers by their display name, not by id (ADR-0021), and its consequences accept that renaming a browser silently disables the rules that use the old name.
- Browsers can now be renamed directly, with Edit in the settings window. A rename usually means the same browser under a better name, so the rules should keep choosing it.
- Options considered:
  - **Leave it to the user:** nothing to build, but every rename silently turns rules off, with nothing showing it.
  - **Name browsers by id in rules:** survives renames, but ADR-0021 rejected ids because the user doesn't see them (`launcher` for Opera, `firefox-2`).
  - **Rewrite the rules on a rename:** the rules keep working and stay written in names.

### Decision
- When a browser is renamed with Edit, every rule that pre-selects it by its old name (ignoring case, as rules compare names) gets the new name. Only the quoted name changes; other rules, comments, lines that aren't valid rules, spacing and line endings stay as written.
- The rewrite is part of the rule language, in Core's domain: a pure function that reuses its tokenizer and parser, so it finds exactly the names the evaluator would read. The edit command calls it and saves the rules only if something changed.
- If another configured browser had the same old name, the rules are left as they are: they were skipped as ambiguous, and which browser they meant is unknown.
- Browser names can't contain `"`, so a new name always fits between the quotes.
- Edit is the only way to rename a browser: adding by hand and detection keep the name of a browser they update.

### Consequences
- (+) Renaming a browser keeps the rules choosing it. This replaces the consequence in ADR-0021 that renaming a browser silently disables its rules; ADR-0021's decision is unchanged.
- (+) The rewrite is pure and unit-tested; it changes only what the evaluator reads as the browser's name.
- (−) The app now also writes the rules text, not only the user: when a rename changes the saved rules, unsaved edits in the settings window's rules box are replaced by the saved rules; the edit dialog says so beforehand.
- (−) Lines that aren't valid rules aren't updated, even if they mention the old name.
- (−) Renaming to a name another browser already has makes the renamed rules ambiguous, so they are skipped; the edit dialog warns about a shared name.

---

## ADR-0026: The history keeps only the recent choices per domain

- **Status:** Accepted, amends ADR-0009, ADR-0012
- **Date:** 2026-12-04

### Context
- ADR-0009 keeps every choice forever, so `history.jsonl` becomes a full timeline of which sites were opened from other apps (mail, chat, documents) and when. It is a plain file, readable by anyone logged in as the user.
- Since ADR-0016, the suggestion looks only at the 5 most recent choices per domain; everything older affects nothing.
- Options considered:
  - **Encrypt the history:** a password doesn't fit a new process per click (ADR-0006: there is nowhere to keep an unlocked key, and a prompt per link would defeat the start-up goal); a key built into the program only hides the data, since the program and its code are public; encryption tied to the OS account (DPAPI on Windows, the keyring on Linux) protects only against other accounts and a stolen disk, which file permissions and disk encryption already cover, and needs different, partly unreliable mechanisms on the two systems. Browsers don't encrypt their own history either.
  - **Keep everything (ADR-0009 as it is):** a different suggestion rule could still use the whole past, at the cost of keeping it.
  - **Keep only what the suggestion uses:** the file stops being a timeline.

### Decision
- The history keeps, per domain, only the most recent choices the suggestion looks at (its window, 5 since ADR-0016); older entries are deleted. This amends ADR-0009's "never modified or deleted": entries are still never modified, but old ones are dropped.
- The choice of entries to keep is a pure function in Core's domain, next to the suggestion, and uses the suggestion's window, so the two can't drift apart. It counts every choice for the domain, including choices of browsers that were removed since.
- Trimming happens when a choice is recorded, never when the history is read (ADR-0010: reading has no side effects). A new entry is still appended when nothing has to go; otherwise the history is rewritten in one step (ADR-0015's atomic rewrite). This amends ADR-0012, where a new entry never rewrites the file. A history from before this decision is trimmed by the next recorded choice.
- No encryption: the history stays plain JSON Lines, readable and fixable by hand (ADR-0012).

### Consequences
- (+) The history holds at most 5 entries per domain: which browser was chosen for a site recently, not every visit with its time.
- (+) The file stays small, and reading it stays cheap, however long the app is used.
- (+) Suggestions are unchanged while all recent choices are of configured browsers.
- (−) A different suggestion rule can no longer use older history (ADR-0009's and ADR-0016's "the rule can change and applies to the whole past" now covers only the kept entries).
- (−) Removed browsers' recent choices still take places among the 5, so after removing a browser, a domain can have fewer usable choices until new ones are made; before, older choices of configured browsers filled in.
- (−) Recording a choice for a frequently used site usually rewrites the file. It is small, and it happens after the browser was started.
- (−) Two popups recording a choice at almost the same moment can now lose one of the two entries, since a rewrite can replace an append made in between; ADR-0012 already accepted unprotected concurrent writes.

---

## ADR-0027: A removed browser's id isn't given again while the history holds it

- **Status:** Accepted
- **Date:** 2026-12-07

### Context
- The history refers to browsers by id (ADR-0009), and removing a browser keeps its choices (ADR-0016 ignores them while no configured browser has that id).
- A new id is the executable name with the first free suffix (ADR-0017). Free meant "not configured", so a removed browser's id could be given again: after removing Chrome (`chrome`), adding Chromium, also `chrome.exe`, gave it `chrome`, and Chrome's choices then pre-selected Chromium.
- Since ADR-0026, up to 5 of those choices per domain stay in the history.
- Options considered:
  - **Keep reusing ids:** a re-added Chrome gets its old choices back, but so does any other browser with the same executable name.
  - **Delete a browser's choices when it is removed:** frees the id cleanly and stores less, but removing a browser would then also undo its learning, which the specification keeps, and the remove use case would write to the history.
  - **Treat the ids in the history as taken:** nothing is deleted, and an id is free again only once no choice refers to it.

### Decision
- When a new browser gets an id, the ids the history still holds count as taken, like those of configured browsers. The rule for building ids (ADR-0017) is unchanged.
- An id becomes free again once the history no longer holds it: its choices were trimmed away (ADR-0026) or the history was cleared.

### Consequences
- (+) Choices always belong to the browser that was chosen; a new browser never inherits another one's pre-selections.
- (+) Nothing is deleted, and removing a browser stays as cheap as before.
- (−) A browser removed and added again gets a new id (`chrome-2`) and starts learning from scratch; its old choices stay, unused, until they are trimmed away.
- (−) Adding a browser now also reads the history. If it can't be read at that moment, it counts as empty (see the history's error handling), and an id held only there could be given again.

---

## ADR-0028: Choices for links excluded from pre-selection aren't recorded

- **Status:** Accepted, amends ADR-0009
- **Date:** 2026-12-07

### Context
- ADR-0009 records every choice. Some links can never get a pre-selection from the history: those excluded by an `-> exclude` rule (ADR-0021), and, when no rule decides, those on the exclude list (the order of decision 24: rules, then the exclude list, then the history).
- Their choices are kept anyway, although ADR-0026 keeps only what the suggestion can use; sites someone excludes are often the ones they mix browsers for, or would rather not have on record.
- Options considered:
  - **Record everything (as before):** if an exclusion is lifted later, its past choices count at once.
  - **Record nothing excluded:** stores less; an exclusion lifted later starts learning from the choices kept from before it, or from none.
  - **Also record nothing for links a rule pre-selects a browser for:** those choices aren't used while the rule exists either, but deleting the rule should leave a sensible history behind, so they are kept.

### Decision
- A choice is not recorded when the user excluded its link from pre-selection: an `-> exclude` rule matches it, or no rule decides and its domain is on the exclude list. This amends ADR-0009's "store every choice".
- Exclusion is decided in the same order as the pre-selection: a matching rule that names a browser decides too, so such a link is recorded even if its domain is on the exclude list.
- The browser is still launched as chosen; only the record is skipped.
- Choices recorded before a site was excluded stay until the history is cleared.

### Consequences
- (+) The history holds nothing for sites the user keeps out of pre-selection.
- (+) The choice is checked against the link actually opened (after editing the URL bar), by the same rules and list as the pre-selection.
- (−) Lifting an exclusion doesn't bring back choices made while it was in place.
- (−) Recording a choice now also reads the rules and the exclude list; both are small files.
- (−) The order of rules, exclude list and history is applied in two places (the suggestion query and the record command); a comment in each points to the other.

---

## ADR-0029: The whole pre-selection is one pure function

- **Status:** Accepted, amends ADR-0008
- **Date:** 2026-12-08

### Context
- ADR-0008 made the suggestion a pure function, which also applied the exclude list. The rule language (ADR-0021) was then put in front of it in the suggestion query, so the order of the pre-selection (rules, then the exclude list, then the history) was decided partly in the application layer.
- ADR-0028 needs the same order to decide whether a choice is recorded, so it was written a second time, in the record command; its consequences list that as a risk of the two drifting apart.
- Since then, the suggestion function is called `LearnedPreference`: it is only the last of the three steps.

### Decision
- The pre-selection is one pure function in Core's domain, `Preselection.Decide(rules, excludedDomains, history, domain, path, configuredBrowsers)`. It returns the browser to pre-select (or none) and what decided it: a rule naming a browser, an `-> exclude` rule, the exclude list, or the learned preference.
- It checks, in this order: the first rule that matches and can be applied; then the exclude list; then the learned preference, which no longer looks at the exclude list itself (this amends ADR-0008's function and its first rule, which move into `Decide`).
- Both the suggestion query and the record command load the inputs through the ports and call it; the command records nothing when the result says the link was excluded (ADR-0028).
- The parts stay as they are and keep their own tests: the rule evaluator (ADR-0021) and the learned preference (ADR-0016).

### Consequences
- (+) The order exists in one place, tested with plain data, without fakes; the use cases only load and act. This replaces ADR-0028's consequence about the order being applied in two places.
- (+) The result says what decided, so a later feature (e.g. showing why a browser is pre-selected) needs no second copy of the order.
- (−) The query now always loads the history and the exclude list, also when a rule decides; both files are small.

---

## ADR-0030: The history and the exclude list behind separate ports

- **Status:** Accepted, amends ADR-0012
- **Date:** 2026-12-08

### Context
- ADR-0012 put the history and the exclude list behind one port, `IPreferenceStore`, as both were "preferences".
- They have since grown apart. The history is written by every link click; it is trimmed (ADR-0026), can be cleared, and its reads and writes never throw. The exclude list changes only in the settings window, keeps a `.damaged` copy of a damaged file (ADR-0015), and its writes may fail and are reported.
- Of the six use cases using the port, four needed only one half of it. The configured browsers already have their own port because they "change independently" of the preferences; the same holds between these two.

### Decision
- Two ports replace `IPreferenceStore`: `IHistoryStore` (load, append, replace) and `IExcludedDomainsStore` (load, set), each with its own JSON adapter (`JsonHistoryStore`, `JsonExcludedDomainsStore`) and its own fake for the tests. The files (`history.jsonl`, `excluded-domains.json`) don't change.
- Each use case depends only on the port it uses; the suggestion query and the record command take both.

### Consequences
- (+) Each port states one contract; a change to how the history is kept doesn't touch the exclude list, its adapter or its tests.
- (+) A use case's constructor shows exactly what it reads and writes.
- (−) One more port, adapter and fake; the two use cases that need both take one more argument.

---

## ADR-0031: Releases are self-contained ReadyToRun folders, one zip per platform

- **Status:** Accepted
- **Date:** 2026-12-09

### Context
- Link Router is distributed as GitHub releases for Windows (x64) and Linux (x64). Its users are not expected to have .NET installed.
- Every link click starts the app (ADR-0006), so start-up time is the requirement that matters most: under about 1 second from a click to the popup. ADR-0003 requires it to be measured, and ADR-0004 keeps Native AOT for the case that measurements demand it.
- The program needs files next to it: the `data/` folder it creates (ADR-0012) and, on Linux, the icon its link-handler registration names (ADR-0024).
- The storage adapters use `System.Text.Json`'s reflection-based serialization, which .NET 8 disables in trimmed apps.
- Options considered:
  - **Framework-dependent:** smaller downloads, but every user must install the matching .NET runtime first.
  - **Self-contained:** the runtime ships with the app; nothing else to install.
  - **ReadyToRun:** code compiled ahead of time, so less work for the JIT at start-up; larger files.
  - **Single file:** one executable instead of a folder.
  - **Trimming:** smaller files, but it breaks the JSON storage.

### Decision
- Releases are published **self-contained** and **ReadyToRun**, for `win-x64` and `linux-x64`, with **trimming off**, as a **folder**, not a single file. Debug symbols are left out.
- Both are built on Windows, which can compile ReadyToRun code for Linux too.
- Each platform's folder is zipped as `LinkRouter-<version>-<runtime>.zip` and attached to the GitHub release, whose tag is `v<version>`.

### Consequences
- (+) A self-contained `win-x64` Release build with ReadyToRun showed its popup in about 0.75 s from the click, timed by hand: within the target, so Native AOT isn't needed (ADR-0004).
- (+) Nothing to install: unpack into a writable folder and run.
- (+) The same commands produce both platforms' builds on one machine.
- (−) Large downloads: the .NET runtime is in every zip.
- (−) A single file would not have removed the folder, since `data/` and the icon live next to the program anyway; the release stays a folder of many files.
- (−) A zip made on Windows doesn't keep Linux's execute permission: Linux users run `chmod +x` once, as the README says.

---

## ADR-0032: Storage failures are one Core exception, handled where their meaning is known

- **Status:** Accepted
- **Date:** 2026-12-19

### Context
- ADR-0015 covers damaged data. A file that can't be read or written at all (in use by another program, no permission, a full disk) was handled differently by each storage port: the history returns "empty" or `false`; the rules read as empty; the browser list and the exclude list let .NET's file exceptions through, which their ports didn't mention.
- This had three consequences:
  - an unreadable browser list or exclude list stopped a link from opening, since nothing caught the exception while the popup was being built;
  - the settings window showed unreadable rules as an empty box, and saving then replaced all of them;
  - the adapters created the data folder when they were constructed, so in a folder that isn't writable the app closed before it could say so.
- The App caught .NET's file exceptions itself. It therefore depended on the data being in files, although ADR-0012 keeps the format replaceable behind the ports.
- What a failed read means depends on who asks: for a link click the link matters more than the pre-selection; for editing, "couldn't be read" must not look like "empty".
- Options considered:
  - **Each adapter returns a harmless value:** callers stay simple, but can't tell "empty" from "unreadable", which is how the rules could be lost.
  - **A result type or `bool` on every method:** explicit, but every use case would pass it on by hand.
  - **.NET's file exceptions as part of the contract:** nothing to add, but the ports would promise that the data is in files.
  - **One exception type in Core:** the adapters translate, and only the places that can do something about it catch it.

### Decision
- `StorageException`, in Core's application layer, means that stored data couldn't be read or written right now. It is part of the contract of `IBrowserRepository`, `IExcludedDomainsStore` and `IRuleStore`, whose adapters throw it in place of .NET's file exceptions.
- `IHistoryStore` stays as it is: its reads and writes never throw. A missing history only means no learned preference.
- **On a link click, the use cases decide:**
  - the rules or the exclude list can't be read: nothing is pre-selected, and the choice isn't recorded. Going on without them could pre-select or record what the user excluded;
  - the browser list can't be read: the popup opens and says so.
- **In the settings window and its dialogs, the failure is shown.** A failed save is reported as before. Rules that couldn't be read can't be edited.
- The data folder is created by the first write, not when the adapters are constructed.

### Consequences
- (+) An unreadable file can no longer keep the popup from opening, close the app after a launch, or lead to the rules being saved over.
- (+) In a folder that isn't writable, the app starts and reports the first save that fails.
- (+) The App and the use cases don't know that the data is in files; other storage only has to throw the same exception.
- (+) The behaviour on a failure is in the use cases, tested with fakes that can be told to fail.
- (−) C# doesn't check that an exception is handled: a new call to these ports has to be handled by whoever adds it.
- (−) While the rules can't be read, the learned preference isn't used either; before, it was used as if there were no rules.

---

## ADR-0033: Unit tests for the adapters that hold logic

- **Status:** Accepted, amends ADR-0011, ADR-0022
- **Date:** 2026-12-19

### Context
- ADR-0011 left all adapters without unit tests because they were thin. Since then, some have come to hold logic of their own: the storage adapters recover damaged files, replace files atomically and translate failures (ADR-0015, ADR-0032); the Linux adapters parse desktop entries and their command lines (ADR-0022).
- The fakes in Core's tests can't show whether a real adapter keeps its port's promises. Two faults of this kind had gone unnoticed: unreadable rules read as "no rules", and an unreadable browser list stopped a link from opening (ADR-0032).
- The reasons against testing adapters still hold where a test would touch the real registry, real browsers or the desktop's settings. They don't hold for files: a temporary folder is fast, the same on every machine, and leaves nothing behind.
- Options considered:
  - **Keep testing all adapters by hand:** nothing to maintain, but locked and damaged files are awkward to reproduce by hand, so they rarely are.
  - **Put a port for file access under the storage adapters and fake it:** no real files, but the fake would then have to imitate the behaviour in question (locks, atomic moves).
  - **Test the adapters that hold logic against real temporary files.**

### Decision
- A second xUnit project, `LinkRouter.Infrastructure.Tests`, tests:
  - the four storage adapters, on a temporary data folder per test: missing, damaged and locked files, and a folder that can't be created;
  - the reading of desktop entries and their command lines (`DesktopEntry`, `DesktopEntryCommand`), on sample files.
- Both run on Windows and Linux. `DesktopEntry` takes the data folders to read as a parameter for this, with the XDG folders as the default.
- `LinkRouter.Core.Tests` still references only Core (ADR-0011).
- Still tested by hand: the registry, `xdg-mime`, icons, starting browsers, the Windows browser detection, and the UI.

### Consequences
- (+) The storage ports' contracts are checked against the real adapters, not only assumed by the fakes.
- (+) The Linux parsing can be checked while developing on Windows.
- (−) One more project, and tests that use the disk, slower than Core's.
- (−) The helpers in Infrastructure are internal, so the project makes them visible to its tests (`InternalsVisibleTo`).
- (−) Looking a program up in `PATH` and the XDG variables isn't covered: both split lists at `:`, which Windows paths contain.

---

## ADR-0034: What detection changes is one pure function; detecting and adding are separate commands

- **Status:** Accepted, amends ADR-0010, ADR-0014
- **Date:** 2026-12-19

### Context
- Whether a detected browser is a configured one, a moved one, a new one or can't be told (ADR-0017, ADR-0018) was decided inside `AddBrowsersCommand`, between checking files, taking icons and saving. It is one of the most intricate rules in the app, but unlike the pre-selection (ADR-0029) it wasn't a pure function and could only be tested through five fakes.
- `AddBrowsersCommand` had two operations, detecting and adding by hand, while every other use case is one class with one `Handle`. Each caller needed only one of them, and adding by hand didn't need the detector or the file system. ADR-0014 kept them together so that every browser gets its icon in the same way.
- `RecordChoiceCommand` was named after its second step. Its main effect is starting a browser; recording the choice can be skipped (ADR-0028) or fail without consequences. In CQS, a command's name should tell what it changes.

### Decision
- What detection changes is decided by a pure function in Core's domain, `DetectionPlan.Decide(configured, detected, goneIds, historyIds)`. It returns the browsers to add and to update. The rules of ADR-0017 and ADR-0018 are unchanged.
- `AddBrowsersCommand` becomes two commands, which amends ADR-0014's single entry point:
  - `DetectBrowsersCommand` gathers the inputs, calls `DetectionPlan.Decide`, and saves its changes;
  - `AddBrowserCommand` adds an executable picked by hand, or updates a configured browser with it.
- Both take the icon and save the browser through the same helper, `BrowserSaving`, so ADR-0014's reason still holds: every browser gets its icon the same way, once.
- `RecordChoiceCommand` is renamed `OpenLinkCommand`; what it does is unchanged. Earlier ADRs keep the old names.
- Leaving the rules alone when two browsers shared the renamed name (ADR-0025) is decided in `RuleRewriter.RenameBrowser`, with the rest of the renaming, instead of in the edit command.

### Consequences
- (+) The detection rules are tested with plain data; the command's own tests only cover gathering and saving.
- (+) Every use case is one class with one `Handle`, and its constructor shows exactly what it needs.
- (+) The composition root and the popup's code say that choosing a browser opens the link.
- (−) One more class per command, and a helper that both share.
- (−) Detection now checks the programs of all configured browsers, not only of those with a matching file name; there are only a few, and detection runs only when the user asks for it.

---

## ADR-0035: The default-apps settings behind their own port

- **Status:** Accepted, amends ADR-0024
- **Date:** 2026-12-20

### Context
- `ILinkHandlerRegistration` did two things: registering the app (both OSes), and opening the OS settings where the user chooses the default app for links, which only Windows needs (ADR-0020, ADR-0024).
- The Linux adapter therefore had a method that always returned `false` and was never called, and the port had a flag, `SetsDefaultDirectly`, that told callers when not to call it. The flag was passed on through the status query and its DTO, although it says nothing about the registration's status.
- ADR-0005 wants no empty adapters.

### Decision
- Opening the settings gets its own port, `IDefaultAppsSettings`, with one adapter, `WindowsDefaultAppsSettings`. Linux has none: registering makes the app the default there.
- `SetsDefaultDirectly` is removed from the port, the status query and the DTO, which amends ADR-0024. Whether the adapter exists says the same: the composition root creates `OpenDefaultAppsSettingsCommand` only where it does, and the link-handling view model words its texts and shows the "Open Windows default apps" button accordingly.
- What the user sees is unchanged.

### Consequences
- (+) Each adapter implements every method of its port, and the link-handler status holds only the status.
- (+) The settings can't be opened by mistake on an OS that has none: there is nothing to call.
- (−) One more port, adapter and file.
- (−) The view model's command for the settings can be null, which it has to check.
