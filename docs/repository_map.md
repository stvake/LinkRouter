# Repository map

Where everything is: each folder and file in one line, saying what it is. How the pieces work together is in [architecture.md](architecture.md) and [dependency_graph.md](dependency_graph.md); what calls what, in [flows.md](flows.md).

## Top level

```
LinkRouter.sln                 the solution: the three projects and the tests
README.md                      what Link Router does and how to use it, with screenshots, and a pointer to these documents
.gitignore                     build outputs, IDE files, OS files
docs/                          these documents and the ADRs
src/
  LinkRouter.Core/             domain and application: pure, references nothing
  LinkRouter.Infrastructure/   adapters for storage, launching, Windows and Linux
  LinkRouter.App/              the Avalonia app: views, view models, composition root
tests/
  LinkRouter.Core.Tests/       unit tests of Core
  LinkRouter.Infrastructure.Tests/  unit tests of the storage adapters and the desktop-entry code
```

## `docs/`

```
README.md                      index of the documents
spec.md                        what the app does
architecture.md                how the code is organised, and why
dependency_graph.md            what depends on what
repository_map.md              this file
flows.md                       the main features traced through the code
data.md                        the data folder and its file formats
rule_language.md               the rule language
platforms.md                   Windows and Linux specifics
development.md                 building, running, testing, conventions
adr.md                         the architecture decision records
images/                        the screenshots in the top-level README
```

## `src/LinkRouter.Core/`

Namespaces follow the folders (`LinkRouter.Core.Domain.Browsers`, `LinkRouter.Core.Application.UseCases.Rules`, …).

```
Domain/                              entities and pure domain rules; depend on nothing else
  Browsers/
    Browser.cs                       a configured browser: id, name, executable path, icon path
    DetectedBrowser.cs               a browser found by detection, before it has an id
    BrowserIdentity.cs               browser ids, and matching an executable to configured browsers
    DetectionPlan.cs                 what detection adds and updates
    BrowserName.cs                   valid, same and taken names; cleaning and numbering a name
  Links/
    SiteDomain.cs                    a site's domain in its normalized form: lowercase, no www., readable letters
  Suggestion/
    LinkOpenedEvent.cs               one history entry: domain, browser id, time
    LearnedPreference.cs             the majority of a domain's 5 recent choices
    HistoryTrim.cs                   keeps the 5 most recent choices per domain
    Preselection.cs                  the pre-selection order: rules, exclude list, learned preference
  Rules/
    Rule.cs                          the rule syntax tree: conditions and actions
    RuleTokenizer.cs                 a rule line → tokens
    RuleParser.cs                    rules text → rules (recursive-descent parser over the tokens)
    RuleSyntaxException.cs           a rule line that doesn't parse: what is wrong, and the column
    GlobPattern.cs                   matching a host or path against a pattern with *
    RuleEvaluator.cs                 the first rule that matches a link and can be applied
    RuleChecker.cs                   the lines of the rules that are ignored, and why
    RuleRewriter.cs                  renaming a browser in the rules text
Application/                         use cases, ports, DTOs, input parsing; may use Domain
  LinkParser.cs                      which links are accepted; a link's domain and path; a typed site → domain
  BrowserNameInput.cs                the browser-name checks, for the dialogs
  StorageException.cs                stored data that can't be read or written right now
  Dtos/
    LinkDto.cs                       a parsed link: raw URL, domain, path, click time
    BrowserDto.cs                    a browser in the popup's row, with "is suggested"
    ConfiguredBrowserDto.cs          a configured browser, for the settings window
    ManualAddPreviewDto.cs           what adding an executable by hand would match
    RuleProblemDto.cs                a line of the rules that is ignored, and why
    EditBrowserOutcome.cs            not saved / saved / saved and renamed in the rules
    LinkHandlerStatusDto.cs          registered: this copy, another copy, or none
  Ports/
    IBrowserRepository.cs            the configured browsers
    IHistoryStore.cs                 the history of choices
    IExcludedDomainsStore.cs         the exclude list
    IRuleStore.cs                    the rules text
    IBrowserLauncher.cs              starting a browser with a link
    IBrowserAutoDetector.cs          finding installed browsers; names of known ones
    IIconExtractor.cs                taking a browser's icon
    IFileSystem.cs                   whether a file exists
    ILinkHandlerRegistration.cs      registering as the system's link handler
    IDefaultAppsSettings.cs          opening the system's default-apps settings (Windows only)
  UseCases/                          one class per use case, a query or a command
    Suggestion/
      SuggestBrowserQuery.cs         the popup's browser row, with the pre-selected browser
      OpenLinkCommand.cs             launch the chosen browser, then record the choice
      ClearHistoryCommand.cs         delete the whole history
    Browsers/
      DetectBrowsersCommand.cs       find installed browsers; add the new ones, update the others
      AddBrowserCommand.cs           add an executable picked by hand, or update a browser with it
      PreviewManualAddQuery.cs       before adding by hand: the matches and a suggested name
      EditBrowserCommand.cs          change a browser's name or program
      ProgramInUseQuery.cs           which other browser already has this program
      ListBrowsersQuery.cs           the configured browsers, for the settings window
      RemoveBrowserCommand.cs        remove a browser
      IsFirstRunQuery.cs             whether a browser list was ever saved
      BrowserSaving.cs               taking a browser's icon and saving it, for detecting and adding
      BrowserMapping.cs              a domain browser → ConfiguredBrowserDto, for these queries
    Rules/
      GetRulesQuery.cs               the rules text
      CheckRulesQuery.cs             which lines of the rules are ignored, and why
      SaveRulesCommand.cs            save the rules text
    ExcludedDomains/
      ListExcludedDomainsQuery.cs    the exclude list, sorted
      SetDomainExcludedCommand.cs    add a domain to the exclude list, or remove it
    LinkHandling/
      GetLinkHandlerStatusQuery.cs   which copy, if any, is registered
      RegisterLinkHandlerCommand.cs  register this copy
      UnregisterLinkHandlerCommand.cs  remove the registration
      OpenDefaultAppsSettingsCommand.cs  open Windows' default-apps settings
```

## `src/LinkRouter.Infrastructure/`

```
Storage/
  JsonBrowserRepository.cs           browsers.json
  JsonHistoryStore.cs                history.jsonl; never throws
  JsonExcludedDomainsStore.cs        excluded-domains.json
  TextRuleStore.cs                   rules.txt
  SafeFile.cs                        atomic writes and .damaged copies
  StorageErrors.cs                   file errors → Core's StorageException
  IconFile.cs                        the icons/<id>.png naming
Launching/
  ProcessBrowserLauncher.cs          starts a browser with the link (both OSes)
FileSystem/
  LocalFileSystem.cs                 whether a file exists (both OSes)
Windows/
  WindowsBrowserAutoDetector.cs      well-known install locations
  WindowsIconExtractor.cs            the icon of the executable, as a PNG
  WindowsLinkHandlerRegistration.cs  per-user registry keys
  WindowsDefaultAppsSettings.cs      opens Windows' default-apps settings
Linux/
  XdgDirectories.cs                  the XDG data folders: the user's own, then the system's
  DesktopEntry.cs                    reads .desktop files from those folders
  DesktopEntryCommand.cs             the program a desktop entry runs for a link
  LinuxBrowserAutoDetector.cs        browsers from desktop entries
  IconTheme.cs                       finds a browser's PNG in the hicolor icon theme
  LinuxIconExtractor.cs              copies that PNG into the data folder
  ExternalProgram.cs                 runs a command-line tool and reads its output
  LinuxLinkHandlerRegistration.cs    a desktop entry for the app + xdg-mime
```

## `src/LinkRouter.App/`

```
Program.cs                           entry point (Avalonia's)
App.axaml                            theme, the shared window icon, the section frame style
App.axaml.cs                         parses the link argument and opens the popup
CompositionRoot.cs                   wires adapters, use cases and view models
AppPaths.cs                          where the data folder and the app's icon are
Assets/
  link-router.svg                    the app icon's source
  link-router.ico                    the app icon (executable and windows)
  link-router.png                    the app icon for Linux's desktop entry
Converters/
  IconPathToBitmapConverter.cs       a browser's icon path → an image
ViewModels/
  ViewModelBase.cs                   hand-written change notification
  SaveAttempt.cs                     runs a save and reports whether it failed
  PopupViewModel.cs                  the popup
  SettingsViewModel.cs               the settings window: holds its sections
  BrowsersSectionViewModel.cs        Settings: the browser list
  RulesSectionViewModel.cs           Settings: the rules
  ExcludedSitesSectionViewModel.cs   Settings: the exclude list
  HistorySectionViewModel.cs         Settings: clearing the history
  LinkHandlerViewModel.cs            Settings: registration as the link handler
  AddBrowserViewModel.cs             the add dialog
  EditBrowserViewModel.cs            the edit dialog
Views/                               each window as .axaml + .axaml.cs (code-behind)
  PopupWindow                        the popup: URL bar, browser row, keys
  SettingsWindow                     the settings window
  AddBrowserDialog                   adding a browser by hand
  EditBrowserDialog                  editing a browser
  FirstRunDialog                     the first-run question
  HelpWindow                         the help text
  ExecutablePicker.cs                the file picker for an executable
LinkRouter.App.csproj                also copies link-router.png next to the program
app.manifest                         the Windows application manifest
```

## `tests/LinkRouter.Core.Tests/`

Grouped by feature, the same feature names as in Core; a feature's domain tests and use-case tests sit together.

```
LinkParserTests.cs                   at the root, like LinkParser
Browsers/                            identity, names, detecting, adding, editing, listing, the add preview
Links/                               a site's normalized domain
Suggestion/                          pre-selection, learned preference, trimming, suggest and record
Rules/                               glob patterns, parser, evaluator, checker, rewriter
ExcludedDomains/                     the exclude list query
LinkHandling/                        the registration status
Fakes/                               one hand-written fake per port
```

## `tests/LinkRouter.Infrastructure.Tests/`

Grouped by Infrastructure's folders. The tests use real files in a temporary folder.

```
TempFolderTests.cs                   base class: a temporary folder per test, and locking a file
Storage/                             the four storage adapters; StorageTests.cs is their base class
Linux/                               reading desktop entries, and the program an entry runs
```

## Where new code goes

- **A domain rule** (pure: decides something from plain data) goes into `Core/Domain/<Feature>/`, with its tests in `tests/LinkRouter.Core.Tests/<Feature>/`.
- **A use case** goes into `Core/Application/UseCases/<Feature>/`, named `…Query` or `…Command`.
- **A new feature folder** uses the same name in `Domain/`, `UseCases/` and the tests. The existing ones are `Browsers`, `Links` (only in `Domain/`), `Suggestion`, `Rules`, `ExcludedDomains` and `LinkHandling`.
- **A port** goes into `Core/Application/Ports/`, which stays flat, and only when it earns its place ([ADR-0005](adr.md#adr-0005-hexagonal-architecture-ports--adapters-in-three-projects)). Its adapters go into Infrastructure, by OS or concern (`Storage/`, `Windows/`, `Linux/`, …), and its fake into `tests/LinkRouter.Core.Tests/Fakes/`. An adapter that holds logic of its own gets tests in `tests/LinkRouter.Infrastructure.Tests/` ([ADR-0033](adr.md#adr-0033-unit-tests-for-the-adapters-that-hold-logic)). The composition root wires it.
- **A DTO** goes into `Core/Application/Dtos/`, which stays flat.
- **A window** is a view in `App/Views/`, with its view model in `App/ViewModels/` if it has state. A new section of the settings window is one more section view model, held by `SettingsViewModel`.
