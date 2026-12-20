# Dependency graph

What depends on what in Link Router's code, from the projects down to the classes of each feature. Why the code is split this way is in [architecture.md](architecture.md); where each file is, in [repository_map.md](repository_map.md); the order of the calls, in [flows.md](flows.md).

In every diagram an arrow points from the element that depends on, calls or creates something to the element it uses. The component diagrams follow C4 level 3 and its colours ([diagram key](architecture.md#diagram-key)).

## Projects

```mermaid
flowchart BT
    core["<b>LinkRouter.Core</b><br/>Domain + Application"]
    infra["<b>LinkRouter.Infrastructure</b><br/>Adapters"]
    app["<b>LinkRouter.App</b><br/>Avalonia UI, composition root"]
    tests["<b>LinkRouter.Core.Tests</b><br/>xUnit, hand-written fakes"]
    infraTests["<b>LinkRouter.Infrastructure.Tests</b><br/>xUnit, temporary files"]

    infra --> core
    app --> core
    tests --> core
    infraTests --> infra
    app --> infra
```

| Project | Target | Packages |
|---|---|---|
| `LinkRouter.Core` | `net8.0` | none |
| `LinkRouter.Infrastructure` | `net8.0` | `System.Drawing.Common` (Windows icons only) |
| `LinkRouter.App` | `net8.0` | Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter |
| `LinkRouter.Core.Tests` | `net8.0` | xUnit |
| `LinkRouter.Infrastructure.Tests` | `net8.0` | xUnit |

Core references nothing, so the compiler keeps it free of OS, storage and UI code. Core's tests reference Core only, so they can't reach a real adapter.

## Layers

Inside the projects: the dependency rule of the hexagonal architecture.

```mermaid
flowchart LR
    subgraph appProject["LinkRouter.App"]
        views["<b>Views</b><br/>XAML + code-behind"]
        viewModels["<b>View models</b>"]
        root["<b>Composition root</b>"]
    end
    subgraph coreProject["LinkRouter.Core"]
        useCases["<b>Use cases</b><br/>+ DTOs, input parsing"]
        domain["<b>Domain</b><br/>entities, pure rules"]
        ports["<b>Ports</b><br/>interfaces"]
    end
    subgraph infraProject["LinkRouter.Infrastructure"]
        adapters["<b>Adapters</b>"]
    end

    views -- "bind to" --> viewModels
    viewModels -- "call; get DTOs" --> useCases
    useCases --> domain
    useCases --> ports
    adapters -. "implement" .-> ports
    root -- "creates" --> viewModels
    root -- "creates" --> useCases
    root -- "creates" --> adapters
```

- Domain depends on nothing. Use cases use the domain and the ports, never an adapter.
- View models call use cases and work with DTOs, never with domain types. The exceptions are the static input helpers `LinkParser` and `BrowserNameInput`, in Application next to the use cases ([architecture.md](architecture.md#hexagonal-architecture)).
- Only the composition root knows the adapters.

## Ports and adapters

Each port in `Core/Application/Ports`, with the classes that implement it.

| Port | Windows | Linux | Fake in the tests |
|---|---|---|---|
| `IBrowserRepository` | `JsonBrowserRepository` | same | `FakeBrowserRepository` |
| `IHistoryStore` | `JsonHistoryStore` | same | `FakeHistoryStore` |
| `IExcludedDomainsStore` | `JsonExcludedDomainsStore` | same | `FakeExcludedDomainsStore` |
| `IRuleStore` | `TextRuleStore` | same | `FakeRuleStore` |
| `IBrowserLauncher` | `ProcessBrowserLauncher` | same | `FakeBrowserLauncher` |
| `IFileSystem` | `LocalFileSystem` | same | `FakeFileSystem` |
| `IBrowserAutoDetector` | `WindowsBrowserAutoDetector` | `LinuxBrowserAutoDetector` | `FakeBrowserAutoDetector` |
| `IIconExtractor` | `WindowsIconExtractor` | `LinuxIconExtractor` | `FakeIconExtractor` |
| `ILinkHandlerRegistration` | `WindowsLinkHandlerRegistration` | `LinuxLinkHandlerRegistration` | `FakeLinkHandlerRegistration` |
| `IDefaultAppsSettings` | `WindowsDefaultAppsSettings` | none: registering makes the app the default | none |

Helpers inside Infrastructure, used by adapters only:

| Helper | Used by |
|---|---|
| `SafeFile` (atomic writes, `.damaged` copies) | the four storage adapters, `LinuxLinkHandlerRegistration` |
| `StorageErrors` (file errors → Core's `StorageException`) | the storage adapters, except `JsonHistoryStore` |
| `IconFile` (the `icons/<id>.png` naming) | both icon extractors |
| `XdgDirectories` (the XDG data folders) | `DesktopEntry`, `IconTheme`, `LinuxLinkHandlerRegistration` |
| `DesktopEntry` (reading `.desktop` files) | `LinuxBrowserAutoDetector`, `LinuxIconExtractor` |
| `DesktopEntryCommand` (the program a desktop entry runs) | `LinuxBrowserAutoDetector`, `LinuxIconExtractor` |
| `IconTheme` (finding a PNG in the icon theme) | `LinuxIconExtractor` |
| `ExternalProgram` (running `xdg-mime` and `update-desktop-database`) | `LinuxLinkHandlerRegistration` |

## Components

C4 level 3, one diagram per feature (two for adding browsers). As in C4, a component is functionality behind an interface, so a port and its adapters are drawn as one box: the interface first, then the classes behind it.

### Popup: suggestion and choice

```mermaid
flowchart LR
    popup["<b>PopupViewModel</b><br/>[Component: view model]"]
    suggest["<b>SuggestBrowserQuery</b><br/>[Component: use case]<br/>The browser row and<br/>the pre-selected browser"]
    record["<b>OpenLinkCommand</b><br/>[Component: use case]<br/>Launches, then<br/>records the choice"]
    decide["<b>Pre-selection</b><br/>[Component: pure domain]<br/>Preselection, RuleParser,<br/>RuleEvaluator, LearnedPreference"]
    trim["<b>History trim</b><br/>[Component: pure domain]<br/>HistoryTrim"]
    subgraph stores["Storage [Components: port + adapter]"]
        browserStore["<b>Browser list</b><br/>IBrowserRepository<br/>JsonBrowserRepository"]
        ruleStore["<b>Rules</b><br/>IRuleStore<br/>TextRuleStore"]
        excludedStore["<b>Exclude list</b><br/>IExcludedDomainsStore<br/>JsonExcludedDomainsStore"]
        historyStore["<b>History</b><br/>IHistoryStore<br/>JsonHistoryStore"]
    end
    launcher["<b>Browser launcher</b><br/>[Component]<br/>IBrowserLauncher<br/>ProcessBrowserLauncher"]
    data[("<b>Data folder</b><br/>[Container]")]
    browsers["<b>Web browsers</b><br/>[Software System]"]

    popup -- "fills the row" --> suggest
    popup -- "Enter or a click" --> record
    suggest --> decide
    record --> decide
    record --> trim
    suggest -- "reads all four" --> stores
    record -- "reads all four;<br/>writes the history" --> stores
    record -- "launches" --> launcher
    stores --> data
    launcher -- "starts the browser<br/>with the link" --> browsers

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    classDef container fill:#438dd5,stroke:#2e6295,color:#ffffff
    classDef external fill:#8c8c8c,stroke:#6b6b6b,color:#ffffff
    class popup,suggest,record,decide,trim,browserStore,ruleStore,excludedStore,historyStore,launcher component
    class data container
    class browsers external
```

- Both use cases call the same `Preselection.Decide`. `OpenLinkCommand` uses it to skip recording a link that is excluded from pre-selection.
- On opening, the popup also asks `IsFirstRunQuery` (does a saved browser list exist?), and its first-run prompt can run `DetectBrowsersCommand` (next diagram).

### Adding browsers

Detecting browsers and adding one by hand are two commands. Both take the icon and save the browser through the same helper, `BrowserSaving`, and read the ids in the history, so that a new browser never gets an id the history still holds ([ADR-0034](adr.md#adr-0034-what-detection-changes-is-one-pure-function-detecting-and-adding-are-separate-commands)).

**Detecting:**

```mermaid
flowchart LR
    section["<b>BrowsersSectionViewModel</b><br/>[Component: view model]<br/>Detect browsers"]
    popup["<b>PopupViewModel</b><br/>[Component: view model]<br/>The first-run prompt"]
    detect["<b>DetectBrowsersCommand</b><br/>[Component: use case]"]
    detector["<b>Browser detector</b><br/>IBrowserAutoDetector<br/>WindowsBrowserAutoDetector<br/>LinuxBrowserAutoDetector"]
    fileSystem["<b>File system</b><br/>IFileSystem<br/>LocalFileSystem"]
    historyStore["<b>History</b><br/>IHistoryStore<br/>JsonHistoryStore"]
    plan["<b>Detection plan</b><br/>[Component: pure domain]<br/>DetectionPlan,<br/>BrowserIdentity, BrowserName"]
    icons["<b>Icon extractor</b><br/>IIconExtractor<br/>WindowsIconExtractor<br/>LinuxIconExtractor"]
    browserStore["<b>Browser list</b><br/>IBrowserRepository<br/>JsonBrowserRepository"]

    section --> detect
    popup --> detect
    detect -- "finds browsers" --> detector
    detect -- "is a program gone?" --> fileSystem
    detect -- "ids still in use" --> historyStore
    detect -- "what to add or update?" --> plan
    detect -- "takes icons" --> icons
    detect -- "reads, saves" --> browserStore

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    class section,popup,detect,detector,fileSystem,historyStore,plan,icons,browserStore component
```

**Adding by hand:**

```mermaid
flowchart LR
    section["<b>BrowsersSectionViewModel</b><br/>[Component: view model]<br/>Add…"]
    addVm["<b>AddBrowserViewModel</b><br/>[Component: view model]<br/>The add dialog"]
    preview["<b>PreviewManualAddQuery</b><br/>[Component: use case]<br/>Matches and a<br/>suggested name"]
    add["<b>AddBrowserCommand</b><br/>[Component: use case]"]
    detector["<b>Browser detector</b><br/>IBrowserAutoDetector<br/>WindowsBrowserAutoDetector<br/>LinuxBrowserAutoDetector"]
    identity["<b>Browser identity</b><br/>[Component: pure domain]<br/>BrowserIdentity, BrowserName"]
    browserStore["<b>Browser list</b><br/>IBrowserRepository<br/>JsonBrowserRepository"]
    historyStore["<b>History</b><br/>IHistoryStore<br/>JsonHistoryStore"]
    icons["<b>Icon extractor</b><br/>IIconExtractor<br/>WindowsIconExtractor<br/>LinuxIconExtractor"]

    section -- "before the dialog" --> preview
    addVm -- "Add or Update" --> add
    preview -- "a known name?" --> detector
    preview --> identity
    preview --> browserStore
    add --> identity
    add --> browserStore
    add -- "ids still in use" --> historyStore
    add -- "takes the icon" --> icons

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    class section,addVm,preview,add,detector,identity,browserStore,historyStore,icons component
```

`PreviewManualAddQuery` looks for configured browsers that match the picked executable, and asks the detector for the name of a well-known browser.

### Editing, listing and removing browsers

```mermaid
flowchart LR
    section["<b>BrowsersSectionViewModel</b><br/>[Component: view model]<br/>The list, Remove"]
    editVm["<b>EditBrowserViewModel</b><br/>[Component: view model]<br/>The edit dialog"]
    list["<b>ListBrowsersQuery</b><br/>[Component: use case]"]
    remove["<b>RemoveBrowserCommand</b><br/>[Component: use case]"]
    inUse["<b>ProgramInUseQuery</b><br/>[Component: use case]"]
    edit["<b>EditBrowserCommand</b><br/>[Component: use case]"]
    domain["<b>Browsers and rules</b><br/>[Component: pure domain]<br/>BrowserIdentity, BrowserName,<br/>RuleRewriter"]
    browserStore["<b>Browser list</b><br/>IBrowserRepository<br/>JsonBrowserRepository"]
    icons["<b>Icon extractor</b><br/>IIconExtractor<br/>WindowsIconExtractor<br/>LinuxIconExtractor"]
    ruleStore["<b>Rules</b><br/>IRuleStore<br/>TextRuleStore"]

    section --> list
    section --> remove
    editVm -- "Change…" --> inUse
    editVm -- "Save" --> edit
    inUse --> domain
    edit --> domain
    list --> browserStore
    remove --> browserStore
    inUse --> browserStore
    edit --> browserStore
    edit -- "new program only" --> icons
    edit -- "on a rename" --> ruleStore

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    class section,editVm,list,remove,inUse,edit,domain,browserStore,icons,ruleStore component
```

### Rules, excluded sites and history

Three sections of the settings window, each with its own use cases and store.

```mermaid
flowchart LR
    rulesVm["<b>RulesSectionViewModel</b><br/>[Component: view model]"]
    getRules["<b>GetRulesQuery</b><br/>[Component: use case]"]
    saveRules["<b>SaveRulesCommand</b><br/>[Component: use case]"]
    checkRules["<b>CheckRulesQuery</b><br/>[Component: use case]<br/>The ignored rules"]
    checker["<b>Rule checker</b><br/>[Component: pure domain]<br/>RuleChecker"]
    browserStore["<b>Browser list</b><br/>IBrowserRepository<br/>JsonBrowserRepository"]
    ruleStore["<b>Rules</b><br/>IRuleStore<br/>TextRuleStore"]

    excludedVm["<b>ExcludedSitesSectionViewModel</b><br/>[Component: view model]"]
    parser["<b>LinkParser</b><br/>[Component: input helper]<br/>ParseDomain"]
    listExcluded["<b>ListExcludedDomainsQuery</b><br/>[Component: use case]"]
    setExcluded["<b>SetDomainExcludedCommand</b><br/>[Component: use case]"]
    excludedStore["<b>Exclude list</b><br/>IExcludedDomainsStore<br/>JsonExcludedDomainsStore"]

    historyVm["<b>HistorySectionViewModel</b><br/>[Component: view model]"]
    clear["<b>ClearHistoryCommand</b><br/>[Component: use case]"]
    historyStore["<b>History</b><br/>IHistoryStore<br/>JsonHistoryStore"]

    rulesVm --> getRules --> ruleStore
    rulesVm -- "Save rules" --> saveRules --> ruleStore
    rulesVm -- "which are ignored?" --> checkRules --> checker
    checkRules -- "browser names" --> browserStore
    excludedVm -- "a typed site" --> parser
    excludedVm --> listExcluded --> excludedStore
    excludedVm -- "Exclude, Remove" --> setExcluded --> excludedStore
    historyVm -- "Clear history" --> clear --> historyStore

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    class rulesVm,getRules,saveRules,checkRules,checker,browserStore,ruleStore,excludedVm,parser,listExcluded,setExcluded,excludedStore,historyVm,clear,historyStore component
```

### Link handling

```mermaid
flowchart LR
    linkVm["<b>LinkHandlerViewModel</b><br/>[Component: view model]"]
    status["<b>GetLinkHandlerStatusQuery</b><br/>[Component: use case]<br/>This copy, another copy,<br/>or not registered"]
    register["<b>RegisterLinkHandlerCommand</b><br/>[Component: use case]"]
    unregister["<b>UnregisterLinkHandlerCommand</b><br/>[Component: use case]"]
    openApps["<b>OpenDefaultAppsSettingsCommand</b><br/>[Component: use case]<br/>exists on Windows only"]
    registration["<b>Link-handler registration</b><br/>[Component]<br/>ILinkHandlerRegistration<br/>WindowsLinkHandlerRegistration<br/>LinuxLinkHandlerRegistration"]
    settings["<b>Default-apps settings</b><br/>[Component]<br/>IDefaultAppsSettings<br/>WindowsDefaultAppsSettings"]
    os["<b>Operating system</b><br/>[Software System]<br/>Windows: registry,<br/>default apps<br/>Linux: desktop entry,<br/>xdg-mime"]

    linkVm --> status
    linkVm --> register
    linkVm --> unregister
    linkVm --> openApps
    status --> registration
    register --> registration
    unregister --> registration
    openApps --> settings
    registration --> os
    settings --> os

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    classDef external fill:#8c8c8c,stroke:#6b6b6b,color:#ffffff
    class linkVm,status,register,unregister,openApps,registration,settings component
    class os external
```

The status and register use cases also get the running executable's path from the composition root. If .NET doesn't know that path, which is rare, the settings window gets no `LinkHandlerViewModel` and hides the section.

On Linux there is no adapter for `IDefaultAppsSettings`, so the composition root creates no `OpenDefaultAppsSettingsCommand`, and the view model leaves the "Open Windows default apps" button out ([ADR-0035](adr.md#adr-0035-the-default-apps-settings-behind-their-own-port)).

## View models and views

Which view model leads to which. The composition root builds `PopupViewModel` and gives it a function that builds `SettingsViewModel`, with its sections, when Settings opens. The browsers section creates the dialogs' view models.

```mermaid
flowchart TB
    popup["<b>PopupViewModel</b>"]
    settings["<b>SettingsViewModel</b>"]
    browsersSection["<b>BrowsersSectionViewModel</b>"]
    rulesSection["<b>RulesSectionViewModel</b>"]
    excludedSection["<b>ExcludedSitesSectionViewModel</b>"]
    historySection["<b>HistorySectionViewModel</b>"]
    linkHandler["<b>LinkHandlerViewModel</b>"]
    addVm["<b>AddBrowserViewModel</b>"]
    editVm["<b>EditBrowserViewModel</b>"]

    popup -- "when Settings opens" --> settings
    settings --> browsersSection
    settings --> rulesSection
    settings --> excludedSection
    settings --> historySection
    settings -- "only if the OS<br/>has a registration" --> linkHandler
    browsersSection -- "Add…" --> addVm
    browsersSection -- "Edit…" --> editVm

    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000000
    class popup,settings,browsersSection,rulesSection,excludedSection,historySection,linkHandler,addVm,editVm component
```

The section view models don't know each other. What spans two of them is in `SettingsViewModel`: reloading the rules after a rename changed them, and checking them again when the browsers change (the event `BrowsersSectionViewModel.Reloaded`).

| View | View model |
|---|---|
| `PopupWindow` | `PopupViewModel` |
| `SettingsWindow` | `SettingsViewModel` and its sections |
| `AddBrowserDialog` | `AddBrowserViewModel` |
| `EditBrowserDialog` | `EditBrowserViewModel` |
| `FirstRunDialog` | none: static content |
| `HelpWindow` | none: static content |

Shared by the views: `ExecutablePicker` (the file picker for Add… in Settings and Change… in the edit dialog) and `IconPathToBitmapConverter` (a browser's stored icon path to an image).
