# Development

Building, running and testing Link Router, and the conventions its history follows. How the code is organised is in [architecture.md](architecture.md); where things are, in [repository_map.md](repository_map.md).

## Requirements

- A .NET SDK that builds `net8.0` projects: .NET 8 or later. All projects target .NET 8.
- Avalonia 12.1.3 and the other packages come from NuGet on restore ([dependency_graph.md](dependency_graph.md#projects)).
- Any .NET IDE, or the `dotnet` command line. The author uses JetBrains Rider.

## Building and running

Open `LinkRouter.sln`. The startable project is `LinkRouter.App`.

- **With a link:** pass it as the program's first argument, for example `https://www.example.com`. The popup opens for that link.
- **Without an argument:** the popup opens with an empty URL bar; a link can be typed, and the settings window opened.
- **With an argument that isn't an `http`/`https` link:** the app exits without a window.

The app keeps its data in a `data/` folder next to the executable ([data.md](data.md)). For a debug build that is `src/LinkRouter.App/bin/Debug/net8.0/data/`.

- **Delete that folder** to start like a fresh install, with the first-run question.
- **Registering a debug build** as the link handler sends every clicked link to that build, until another copy is registered or it is unregistered. The settings window shows which copy is registered.

## Tests

`tests/LinkRouter.Core.Tests` holds xUnit tests of Core ([ADR-0011](adr.md#adr-0011-unit-tests-on-core-with-hand-written-fakes)), and `tests/LinkRouter.Infrastructure.Tests` those of the adapters that hold logic ([ADR-0033](adr.md#adr-0033-unit-tests-for-the-adapters-that-hold-logic)). Run them from the IDE or with `dotnet test`.

- **What is tested:**
  - in Core, the domain rules (pure functions, tested with plain data) and the use cases (tested with fakes);
  - in Infrastructure, the storage adapters (missing, damaged and locked files) and the reading of desktop entries. Each test gets its own temporary folder, and all of them run on Windows and Linux.
- **Fakes, not mocks:** `Fakes/` has one hand-written fake per port, keeping its data in memory; some can be told to fail (for example `FakeRuleStore.FailLoads`). There is no mocking library.
- **Core's tests are grouped by feature**, with the same feature names as Core: `Browsers/`, `Links/`, `Suggestion/`, `Rules/`, `ExcludedDomains/`, `LinkHandling/`, and `LinkParserTests.cs` at the root. Infrastructure's tests follow its folders: `Storage/`, `Linux/`.
- **Not unit-tested:**
  - the other adapters (registry, `xdg-mime`, icons, starting browsers, Windows detection) and the UI in App ([ADR-0011](adr.md#adr-0011-unit-tests-on-core-with-hand-written-fakes)); they are tested by hand, on Windows and on Linux;
  - use cases that only pass a call on to a port: a test of them would only exercise the fake.
- **A rule that decides something belongs in Core**, where it can be tested. A view model holds display state only ([architecture.md](architecture.md#mvvm)).

## Conventions

### Code

- **Namespaces follow the folders.** New code goes into the folder of its feature ([repository_map.md](repository_map.md#where-new-code-goes)).
- **No empty stubs or unused code.** A port and its adapters are added when they are built, and only if the port earns its place ([ADR-0005](adr.md#adr-0005-hexagonal-architecture-ports--adapters-in-three-projects)).
- **New dependencies are wired in `CompositionRoot`** by hand ([ADR-0013](adr.md#adr-0013-manual-wiring-in-a-composition-root-no-di-container)).
- **Use cases** are one class each, named `…Query` or `…Command` ([ADR-0010](adr.md#adr-0010-commandquery-separation-for-the-use-cases)).
- **Errors:** stored data that can't be read or written is a `StorageException`. On a link click, the use case goes on without the data where it can; a change the user makes is saved through `SaveAttempt`, which reports a failure ([architecture.md](architecture.md#errors)).

### Commits

- Every commit builds, and all tests pass.
- The subject is a short imperative sentence ("Add X", not "Added X"); an optional body explains a secondary change.
- An ADR is added in the same commit as the code it describes, and so is any change to these documents that the commit makes necessary ([README.md](README.md#keeping-the-documents-current)).

### ADRs

[adr.md](adr.md) holds every architecture decision.

- **Format:** a table of contents (number, title, status), then for each ADR its status, date, Context, Decision and Consequences, the consequences as (+) and (−) bullets. No introduction explaining what an ADR is.
- **Accepted ADRs aren't rewritten.** A changed decision gets a new ADR.
- **Amend or supersede:** a later ADR *amends* an earlier one only if it makes something in the earlier ADR's **Decision** section no longer true; adding to it or relying on it doesn't count. Then:
  - the earlier ADR's row in the table says `Accepted, amended by NNNN`;
  - its status line says `Accepted, amended by ADR-NNNN (what changed)`;
  - the newer ADR's status line says `Accepted, amends ADR-NNNN`.

  Only these status lines change, never the earlier text. An ADR that replaces another one whole would mark it `Superseded by`.
- **Style:** nothing addressed to the reader; the author is referred to in the third person.

## Publishing

Releases are self-contained ReadyToRun folders for `win-x64` and `linux-x64`, one zip per platform, attached to a GitHub release ([ADR-0031](adr.md#adr-0031-releases-are-self-contained-readytorun-folders-one-zip-per-platform)). Both are built on Windows, from the repository root:

```
dotnet publish src/LinkRouter.App -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o publish/LinkRouter-<version>-win-x64
dotnet publish src/LinkRouter.App -c Release -r linux-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o publish/LinkRouter-<version>-linux-x64
```

- **Trimming must stay off.** With trimming, .NET 8 disables the reflection-based `System.Text.Json` serialization that the storage adapters use.
- **Start-up time** is the main requirement: under about 1 second from a click to the popup, measured on a published build ([spec.md](spec.md#2-goals)). A self-contained `win-x64` Release build with ReadyToRun took about 0.75 s, timed by hand.
- **Test a copy** of each folder before zipping it: running the app creates `data/` next to it, which must not end up in the release.
- **Zip** each folder as a whole (`Compress-Archive -Path publish/LinkRouter-<version>-win-x64 -DestinationPath publish/LinkRouter-<version>-win-x64.zip`), so it unpacks into one folder. The `publish/` folder is ignored by git.
- **Linux:** the zip doesn't keep the execute permission, so `LinkRouter.App` needs `chmod +x` after unpacking. `Assets/link-router.png` is copied next to it by the build; the link-handler registration names it as the app's icon.
- **Where it runs:** the unpacked folder must be writable by the user, since `data/` is created next to the executable ([data.md](data.md#the-data-folder)).
- **The release** is tagged `v<version>` on GitHub, with the two zips attached.
