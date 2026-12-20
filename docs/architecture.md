# Architecture

How Link Router's code is organised, and why. What the app does is in [spec.md](spec.md); the full reasoning behind each decision is in [adr.md](adr.md); what depends on what, down to single classes, is in [dependency_graph.md](dependency_graph.md).

The diagrams follow the C4 model, drawn as plain Mermaid flowcharts; see the [diagram key](#diagram-key).

## The project and the course

Link Router is a master's course project on software architecture, and a tool the author uses every day. The course asks for a project that applies the lecture topics and is genuinely useful.

| Course topic | Where Link Router uses it |
|---|---|
| Hexagonal architecture (Ports & Adapters) | Three projects: Core defines the ports, Infrastructure implements them ([ADR-0005](adr.md#adr-0005-hexagonal-architecture-ports--adapters-in-three-projects)) |
| Dependency injection, unit tests with fakes | Constructor injection, wired by hand in the composition root; Core tested with hand-written fakes ([ADR-0011](adr.md#adr-0011-unit-tests-on-core-with-hand-written-fakes), [ADR-0013](adr.md#adr-0013-manual-wiring-in-a-composition-root-no-di-container)) |
| DTOs | The UI and Core exchange DTOs, never domain types ([ADR-0007](adr.md#adr-0007-dtos-between-the-app-and-the-use-cases)) |
| Functional core, imperative shell | Domain rules are pure functions; use cases do the I/O around them ([ADR-0008](adr.md#adr-0008-functional-core-browser-suggestion-as-a-pure-function), [ADR-0029](adr.md#adr-0029-the-whole-pre-selection-is-one-pure-function)) |
| Command/Query Separation | Every use case is a query or a command ([ADR-0010](adr.md#adr-0010-commandquery-separation-for-the-use-cases)) |
| A light event log | The history of choices, from which the learned preference is derived ([ADR-0009](adr.md#adr-0009-append-only-history-log-as-the-source-of-truth-for-preferences), [ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain), [ADR-0028](adr.md#adr-0028-choices-for-links-excluded-from-pre-selection-arent-recorded)) |
| MVVM | Views bound to view models with hand-written change notification |
| DSL and abstract syntax tree | The rule language for pre-selection ([ADR-0021](adr.md#adr-0021-a-rule-language-for-pre-selection-checked-before-the-learned-preference)) |
| C4 model | The diagrams in these documents |

Deliberately not used: distributed-systems material (CAP, ACID/BASE, distributed locks); actors, queues and pub/sub; full CQRS, Event Sourcing and sagas; Feature-Sliced Design. The history is a log of choices, not Event Sourcing ([ADR-0009](adr.md#adr-0009-append-only-history-log-as-the-source-of-truth-for-preferences)), and CQS is not CQRS ([ADR-0010](adr.md#adr-0010-commandquery-separation-for-the-use-cases)).

## System context

C4 level 1: Link Router and what it works with.

```mermaid
flowchart LR
    user["<b>User</b><br/>[Person]<br/>Clicks links and picks<br/>the browser for each"]
    apps["<b>Other applications</b><br/>[Software System]<br/>Mail, chat, documents:<br/>where links are clicked"]
    os["<b>Operating system</b><br/>[Software System]<br/>Windows or Linux; opens<br/>links with the<br/>registered handler"]
    lr["<b>Link Router</b><br/>[Software System]<br/>Shows a popup; opens<br/>the link in the<br/>chosen browser"]
    browsers["<b>Web browsers</b><br/>[Software System]<br/>The installed browsers"]

    user -- "clicks a link" --> apps
    apps -- "asks to open an<br/>http/https link" --> os
    os -- "starts it with the link" --> lr
    user -- "chooses a browser" --> lr
    lr -- "starts the chosen one<br/>with the link" --> browsers
    lr -- "registers as the<br/>link handler; finds<br/>browsers and icons" --> os

    classDef person fill:#08427b,stroke:#052e56,color:#ffffff
    classDef system fill:#1168bd,stroke:#0b4884,color:#ffffff
    classDef external fill:#8c8c8c,stroke:#6b6b6b,color:#ffffff
    class user person
    class lr system
    class apps,os,browsers external
```

- Link Router is registered as the system's handler for `http`/`https` links. The operating system starts it once per click, with the link as its argument ([ADR-0006](adr.md#adr-0006-short-lived-process-per-link-click-no-resident-background-app)).
- It never opens a link itself and never uses the network: the chosen browser does, and everything Link Router stores stays on the machine.
- The user always makes the final choice; a browser is only pre-selected.

## Containers

C4 level 2: what has to run, or be present, for Link Router to work.

```mermaid
flowchart LR
    user["<b>User</b><br/>[Person]"]
    apps["<b>Other applications</b><br/>[Software System]"]
    os["<b>Operating system</b><br/>[Software System]"]
    subgraph boundary["Link Router [Software System]"]
        app["<b>Link Router app</b><br/>[Container: .NET 8,<br/>Avalonia]<br/>The popup, settings<br/>and dialogs; one short-<br/>lived process per click"]
        data[("<b>Data folder</b><br/>[Container: files]<br/>data/ next to the executable:<br/>browsers, history, exclude<br/>list, rules, icons")]
    end
    browsers["<b>Web browsers</b><br/>[Software System]"]

    user -- "clicks a link" --> apps
    apps -- "asks to open it" --> os
    os -- "starts it<br/>with the link" --> app
    user -- "chooses a browser,<br/>changes settings" --> app
    app -- "registers as the<br/>link handler; finds<br/>browsers and icons" --> os
    app -- "reads and writes<br/>(JSON, JSON Lines,<br/>text, PNG)" --> data
    app -- "starts the chosen<br/>browser with the link" --> browsers

    classDef person fill:#08427b,stroke:#052e56,color:#ffffff
    classDef container fill:#438dd5,stroke:#2e6295,color:#ffffff
    classDef external fill:#8c8c8c,stroke:#6b6b6b,color:#ffffff
    class user person
    class app,data container
    class apps,os,browsers external
    style boundary fill:none,stroke:#1168bd,stroke-dasharray:5 5
```

- **Link Router app:** a desktop application. Nothing stays running between clicks: each click starts a fresh process, which reads the data folder, shows the popup, starts the chosen browser and exits ([ADR-0006](adr.md#adr-0006-short-lived-process-per-link-click-no-resident-background-app)).
- **Data folder:** plain files next to the executable, not in the user profile ([ADR-0012](adr.md#adr-0012-local-json-files-next-to-the-executable)). The formats are in [data.md](data.md).
- The three projects (Core, Infrastructure, App) are **not** containers: they are compiled into the one application and only organise its code. They are described next.

## Hexagonal architecture

The code is split into three projects, plus tests ([ADR-0005](adr.md#adr-0005-hexagonal-architecture-ports--adapters-in-three-projects)). The diagram of their references is in [dependency_graph.md](dependency_graph.md#projects).

| Project | Contains | References |
|---|---|---|
| `LinkRouter.Core` | **Domain:** entities and pure domain rules. **Application:** use cases, ports, DTOs, input parsing | nothing |
| `LinkRouter.Infrastructure` | Adapters: storage, launching, file system, and the Windows and Linux implementations | Core |
| `LinkRouter.App` | Avalonia views, view models, the composition root | Core, Infrastructure |
| `LinkRouter.Core.Tests` | xUnit tests of Core, with hand-written fakes | Core |
| `LinkRouter.Infrastructure.Tests` | xUnit tests of the storage adapters and the desktop-entry code, on temporary files | Infrastructure |

- Dependencies point inward, and the project references enforce it at compile time: Core references nothing, so its code can't use an adapter even by accident.
- **Domain** depends on nothing else in Core. **Application** may use Domain.
- **Ports** are interfaces in `Core/Application/Ports`, all of them driven (outbound): storage, launching, detection, icons, the file system, link-handler registration, the default-apps settings. A port must earn its place: it exists only if its implementation differs per OS or storage technology, or if tests need a fake ([ADR-0005](adr.md#adr-0005-hexagonal-architecture-ports--adapters-in-three-projects)). There are no driving-port interfaces: the App calls the use-case classes directly.
- **Adapters** in Infrastructure implement the ports. The OS-specific ones come in a Windows and a Linux version, except `IDefaultAppsSettings`, which only Windows needs ([ADR-0035](adr.md#adr-0035-the-default-apps-settings-behind-their-own-port)); the composition root picks them for the running OS.
- **The App never touches domain types.** It calls use cases and gets DTOs back ([ADR-0007](adr.md#adr-0007-dtos-between-the-app-and-the-use-cases)). Two exceptions, on purpose: `LinkParser` (the link argument, the edited URL bar, a typed excluded site) and `BrowserNameInput` (the name checks in the browser dialogs). Both are pure, static input helpers in Application, neither a port nor a domain type; wrapping them in use cases would only add pass-throughs. The App also catches `StorageException`, the application layer's one exception (see [Errors](#errors)).

### Composition root

`CompositionRoot.Build(link)` is the one place that knows both ports and adapters ([ADR-0013](adr.md#adr-0013-manual-wiring-in-a-composition-root-no-di-container)). It creates the adapters for the running OS, the use cases, and the view models up to the popup's; the settings window's view models are created on demand through a function it passes to the popup. Constructors are called by hand, with no DI container: at this size the file is also a readable map of the app. File locations come from `AppPaths`. `App.axaml.cs` only parses the argument and opens the popup.

## Functional core, imperative shell

Every rule that decides something is a pure function in Core: no I/O, plain data in and out, unit-tested directly ([ADR-0008](adr.md#adr-0008-functional-core-browser-suggestion-as-a-pure-function)).

| Pure function | Decides |
|---|---|
| `Preselection.Decide` | Which browser to pre-select, and what decided it ([ADR-0029](adr.md#adr-0029-the-whole-pre-selection-is-one-pure-function)) |
| `LearnedPreference.SuggestBrowserId` | The majority of the domain's 5 recent choices ([ADR-0016](adr.md#adr-0016-suggestion-rule-a-majority-of-the-recent-choices)) |
| `HistoryTrim.KeepRecent` | Which history entries are kept ([ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain)) |
| `RuleParser`, `RuleEvaluator`, `GlobPattern` | Parsing the rules and matching a link against them ([ADR-0021](adr.md#adr-0021-a-rule-language-for-pre-selection-checked-before-the-learned-preference)) |
| `RuleChecker.Check` | Which lines of the rules are ignored, and why, for the settings window |
| `RuleRewriter.RenameBrowser` | Renaming a browser in the rules text ([ADR-0025](adr.md#adr-0025-renaming-a-browser-renames-it-in-the-rules)) |
| `BrowserIdentity` | Browser ids, and matching an executable to a configured browser ([ADR-0017](adr.md#adr-0017-browser-ids-are-given-once-browsers-are-matched-by-path-then-by-executable-name), [ADR-0027](adr.md#adr-0027-a-removed-browsers-id-isnt-given-again-while-the-history-holds-it)) |
| `DetectionPlan.Decide` | Which configured browsers detection updates, and which it adds ([ADR-0034](adr.md#adr-0034-what-detection-changes-is-one-pure-function-detecting-and-adding-are-separate-commands)) |
| `BrowserName` | Which names are valid or taken, cleaning a name, and numbering a detected browser's name that is taken |
| `SiteDomain.Normalize` | The one form in which the history, the exclude list and the rules compare a site's domain |
| `LinkParser` | Which links are accepted, and a link's domain and path |

A use case is the imperative shell around them: it loads data through ports, calls the pure functions, and saves or launches through ports.

### Pre-selection order

Rules first, then the exclude list, then the learned preference. This order exists in exactly one place, `Preselection.Decide`, which both the browser row (`SuggestBrowserQuery`) and recording a choice (`OpenLinkCommand`) use ([ADR-0021](adr.md#adr-0021-a-rule-language-for-pre-selection-checked-before-the-learned-preference), [ADR-0029](adr.md#adr-0029-the-whole-pre-selection-is-one-pure-function)). A choice for a link that the rules or the exclude list exclude from pre-selection isn't recorded ([ADR-0028](adr.md#adr-0028-choices-for-links-excluded-from-pre-selection-arent-recorded)).

### The history as a light event log

The learned preference is never stored. It is derived from a log of choices ("this domain was opened in this browser at this time") ([ADR-0009](adr.md#adr-0009-append-only-history-log-as-the-source-of-truth-for-preferences)). The log keeps only the 5 most recent choices per domain, the ones the suggestion looks at ([ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain)). It is a light event log, not Event Sourcing: only the preference is derived this way, while the browsers and the exclude list are stored as plain current state.

## Command/Query Separation

Each use case is one class, named `…Query` or `…Command` ([ADR-0010](adr.md#adr-0010-commandquery-separation-for-the-use-cases)). Queries return data and change nothing. Commands change state and return nothing, or only what the caller must know: a `bool` (launched, saved), or `EditBrowserOutcome` (whether the rules were renamed too). That is a deliberate small bend of CQS. It is not CQRS: there are no separate read and write models; queries and commands work on the same data through the same ports.

## MVVM

- Views (Avalonia XAML with code-behind) bind to view models. `ViewModelBase` implements change notification by hand; there is no MVVM library.
- **Parent view models create their children.** `PopupViewModel` creates the settings window's `SettingsViewModel`, through a function the composition root gives it. That one holds a view model per section of the window (browsers, rules, excluded sites, history, link handling), and the browsers section creates the add and edit dialogs' view models. The sections don't know each other; what spans two of them is in the parent: a rename that changes the rules, and checking the rules again when the browsers change (the browsers section raises an event).
- **View models call use cases themselves.** A button that does nothing else is bound to a view model's method in the XAML (`Command="{Binding RulesSection.Save}"`). Code-behind only opens and closes windows and file pickers, routes keys and the clicks that lead to those, and moves focus.
- **View models stay thin on purpose.** What is valid, what conflicts and what changed is decided in Core, where it is unit-tested. The UI isn't unit-tested ([ADR-0011](adr.md#adr-0011-unit-tests-on-core-with-hand-written-fakes)), so a rule kept in a view model would be an untested rule. View models keep display state only.

## Errors

- **Damaged data isn't an error.** Files are read as far as possible ([ADR-0015](adr.md#adr-0015-damaged-data-and-interrupted-writes-never-stop-links-from-opening)).
- **Data that can't be read or written right now is a `StorageException`** ([ADR-0032](adr.md#adr-0032-storage-failures-are-one-core-exception-handled-where-their-meaning-is-known)): one exception type in Core, thrown by the adapters of the browser list, the exclude list and the rules instead of .NET's file exceptions. The history port never throws: an unreadable history counts as empty, and a failed write is skipped.
- **A link click goes on without the data, where it can.** The use cases decide: if the rules or the exclude list can't be read, nothing is pre-selected and the choice isn't recorded. Without the browser list there is nothing to choose, so the popup opens with a warning.
- **In the settings window, a failure is shown.** The sections, the add and edit dialogs and the first-run detection save through `SaveAttempt`, which catches the exception; the view model then shows a warning. A dialog stays open and typed text is kept. A section whose data couldn't be read says so, and rules that couldn't be read can't be edited, since saving would replace them.

## Storage

Plain files in `data/` next to the executable ([ADR-0012](adr.md#adr-0012-local-json-files-next-to-the-executable)): a JSON array per list, JSON Lines for the history, the rules as plain text, PNG icons. The folder is created by the first write. Reads never change a file; rewrites are atomic; a damaged list is kept as a `.damaged` copy before it is overwritten ([ADR-0015](adr.md#adr-0015-damaged-data-and-interrupted-writes-never-stop-links-from-opening)). The history and the exclude list are behind separate ports ([ADR-0030](adr.md#adr-0030-the-history-and-the-exclude-list-behind-separate-ports)). Formats and details: [data.md](data.md).

## Testing

Core is unit-tested with xUnit and hand-written fakes, one per port, with no mocking library. The adapters that hold logic, storage and the reading of Linux desktop entries, are tested on temporary files ([ADR-0033](adr.md#adr-0033-unit-tests-for-the-adapters-that-hold-logic)). The other adapters and the UI aren't unit-tested ([ADR-0011](adr.md#adr-0011-unit-tests-on-core-with-hand-written-fakes)). Details: [development.md](development.md).

## Smaller decisions

Choices that shape the code but have no ADR:

- **No empty stubs or unused code.** Plans don't become empty classes or interfaces; a port and its adapters are added when they are built.
- **Feature folders inside the layers.** Domain, use cases and tests are grouped by feature: `Browsers`, `Links`, `Suggestion`, `Rules`, `ExcludedDomains`, `LinkHandling`. `Ports/` and `Dtos/` stay flat, so the hexagon's boundary reads as one list. Infrastructure is grouped by OS and concern, the App by Avalonia's usual folders. See [repository_map.md](repository_map.md).
- **One-line use cases are kept.** Some use cases only pass a call to a port. The App talks only to use cases, and a consistent boundary is worth a one-liner.
- **`ConfiguredBrowserDto` has the same fields as `Browser`.** It is the boundary, not the shape.
- **Similar code in two storage adapters stays.** The browser list and the exclude list both read "a JSON array, reporting damage"; the code is extracted only if a third copy appears.
- **No tests that only exercise a fake.** Pass-through use cases aren't unit-tested; their real behaviour is in the adapter.

## Diagram key

The diagrams in these documents follow the C4 model, drawn as ordinary Mermaid flowcharts. Each box names its element, its kind in brackets and, for containers and components, the technology or classes.

| Colour | Kind |
|---|---|
| Dark blue | Person |
| Blue | Link Router as a whole (software system) |
| Medium blue | Container: something that runs or is stored (the app, the data folder) |
| Light blue | Component: a part of the app's code (a view model, a use case, a port with its adapters) |
| Grey | Something outside Link Router |

A dashed frame is a boundary: what lies inside belongs to the named system or container. An arrow points from the element that acts or depends to the one it uses, and its label says how.
