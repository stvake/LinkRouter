# Flows

The main features traced through the code, from the user's action to the files and processes it touches. Each step names the class and method that runs it. What each class is for is in [repository_map.md](repository_map.md); what depends on what, in [dependency_graph.md](dependency_graph.md).

An arrow (→) means "calls" or "leads to". Steps inside a use case run in Core; the ports they use are implemented in Infrastructure.

## 1. Opening the popup

Each click on a link starts a new process with the link as its first argument ([ADR-0006](adr.md#adr-0006-short-lived-process-per-link-click-no-resident-background-app)).

```mermaid
sequenceDiagram
   participant OS as Operating system
   participant App as App.axaml.cs
   participant Root as CompositionRoot
   participant VM as PopupViewModel
   participant Core as Core
   participant Window as PopupWindow

   OS->>App: start with the link
   App->>Core: LinkParser.Parse(argument)
   Core-->>App: link, or null
   alt an argument that isn't a valid link
      App->>App: Shutdown(): no window
   else a valid link, or no argument
      App->>Root: Build(link)
      Root->>Root: adapters and use cases for this OS
      Root->>VM: new PopupViewModel(link, …)
      VM->>Core: IsFirstRunQuery.Handle()
      Core-->>VM: first run or not
      VM->>Core: SuggestBrowserQuery.Handle(link)
      Core-->>VM: browsers, one marked as suggested
      Root-->>App: the view model
      App->>Window: new PopupWindow, with the view model
      Window->>Window: OnOpened: focus the row, first-run question if needed
   end
```

1. `Program.Main` → `App.OnFrameworkInitializationCompleted` → `LinkParser.Parse(first argument, now)`.
   - An argument that isn't a valid `http`/`https` link: the app shuts down without a window.
   - No argument: the link is null, and the popup opens with an empty URL bar.
2. `CompositionRoot.Build(link)` creates the adapters for the running OS, the use cases and the `PopupViewModel`.
3. The `PopupViewModel` constructor asks `IsFirstRunQuery` (does `browsers.json` exist?) and fills the browser row (flow 2).
4. `PopupWindow` is shown with the view model as its `DataContext`. `OnOpened` focuses the selected browser and, on a first run, asks how to set up browsers (flow 8).

## 2. The browser row and the pre-selection

1. `PopupViewModel.ReloadBrowsers` → `SuggestBrowserQuery.Handle(link)`.
2. The query loads the configured browsers (`IBrowserRepository.GetAll`).
3. If there is a link, it also loads the rules text (`IRuleStore.LoadRulesText` → `RuleParser.ParseRules`), the exclude list (`IExcludedDomainsStore.LoadExcludedDomains`) and the history (`IHistoryStore.LoadHistory`), and calls `Preselection.Decide`:
   1. `RuleEvaluator.FindMatch`: the first rule that matches the host and path and can be applied decides;
   2. otherwise, a domain on the exclude list gets no pre-selection;
   3. otherwise, `LearnedPreference.SuggestBrowserId`: the majority of the domain's 5 recent choices, or nothing.
   If the rules or the exclude list can't be read (`StorageException`), nothing is pre-selected ([ADR-0032](adr.md#adr-0032-storage-failures-are-one-core-exception-handled-where-their-meaning-is-known)). If the browser list can't be read, the view model shows an empty row and a warning.
4. The query returns a `BrowserDto` per configured browser, in the configured order, the decided one marked `IsSuggested`.
5. The view model selects the suggested browser, or the first one. The tiles show their icons through `IconPathToBitmapConverter`, or the name when there is no icon.

## 3. Choosing a browser and launching it

```mermaid
sequenceDiagram
   actor User
   participant Window as PopupWindow
   participant VM as PopupViewModel
   participant Command as OpenLinkCommand
   participant Pure as Core (pure functions)
   participant Stores as Storage ports
   participant Launcher as IBrowserLauncher

   User->>Window: Enter, or a click on a tile
   Window->>VM: ConfirmSelection()
   VM->>Pure: LinkParser.Parse(URL bar)
   Pure-->>VM: link
   Note over VM: No browser, an empty URL bar or an invalid link:<br/>a warning, and Handle isn't called
   VM->>Command: Handle(link, browser id)
   Command->>Stores: IBrowserRepository.GetAll()
   Stores-->>Command: configured browsers
   Command->>Launcher: TryLaunch(browser, URL)
   Launcher-->>Command: started or not
   alt the browser didn't start
      Command-->>VM: false
      VM-->>Window: false: a warning, the popup stays open
   else the browser started
      Command->>Stores: LoadHistory, LoadRulesText, LoadExcludedDomains
      Stores-->>Command: history, rules text, exclude list
      Command->>Pure: RuleParser.ParseRules, Preselection.Decide
      Pure-->>Command: the pre-selection (IsExcluded?)
      opt not excluded
         Command->>Pure: HistoryTrim.KeepRecent(history + new entry)
         Pure-->>Command: the entries to keep
         Command->>Stores: AppendHistoryEntry, or ReplaceHistory
      end
      Command-->>VM: true
      VM-->>Window: true
      Window->>Window: Close(): the app exits
   end
```

1. `PopupWindow.OnKeyDown` handles the keys: Left/Right → `MoveSelectionLeft`/`MoveSelectionRight`; Enter → `LaunchSelected`. A click on a tile → `OnBrowserListTapped` → selects it → `LaunchSelected`.
2. `LaunchSelected` → `PopupViewModel.ConfirmSelection`:
   - no browsers, an empty URL bar, or a URL bar that `LinkParser.Parse` rejects: a warning, nothing launched;
   - otherwise `OpenLinkCommand.Handle(link, browser id)`.
3. `OpenLinkCommand` looks the browser up among the configured ones (`IBrowserRepository.GetAll`) → `IBrowserLauncher.TryLaunch` (`ProcessBrowserLauncher`). If the browser is no longer configured, or didn't start, it returns false and nothing is recorded.
4. After a successful launch it loads the history, the rules and the exclude list, and calls `Preselection.Decide`. If the link is excluded from pre-selection (`IsExcluded`), nothing is recorded ([ADR-0028](adr.md#adr-0028-choices-for-links-excluded-from-pre-selection-arent-recorded)). Nor if the rules or the exclude list can't be read: the link may be excluded.
5. Otherwise the new entry is added and `HistoryTrim.KeepRecent` keeps the 5 most recent choices per domain. If nothing had to go: `IHistoryStore.AppendHistoryEntry`; else `ReplaceHistory` with what is kept ([ADR-0026](adr.md#adr-0026-the-history-keeps-only-the-recent-choices-per-domain)). A failed write is ignored: the browser is already open.
6. `ConfirmSelection` returns true → the window closes, and the process ends.

Other keys in the popup: Esc in the URL bar returns focus to the row, Esc elsewhere closes the popup; U focuses the URL bar; S opens the settings window (flow 6).

## 4. Detecting browsers

Started by the first-run question (`PopupViewModel.DetectBrowsers`) or by **Detect browsers** in the settings window (`BrowsersSectionViewModel.DetectBrowsers`), both through `SaveAttempt.Run`.

1. `DetectBrowsersCommand.Handle` gathers the configured browsers, the installed ones (`IBrowserAutoDetector.DetectInstalledBrowsers`: `WindowsBrowserAutoDetector` or `LinuxBrowserAutoDetector`), which configured programs are gone (`IFileSystem.FileExists`) and the ids in the history.
2. `DetectionPlan.Decide` decides, for each browser found (`BrowserIdentity.FindMatches` against the configured ones):
   - **same path:** the configured browser is updated (a fresh icon);
   - **otherwise, configured browsers with the same executable name whose executable is gone** have moved: the only one, or the only one among several with the detected name, gets the new path and a fresh icon, keeping its id and name ([ADR-0018](adr.md#adr-0018-re-detection-treats-a-browser-as-moved-only-if-its-executable-is-gone)); if none of several has that name, nothing changes;
   - **no such browser:** a new browser, with an id from `BrowserIdentity.NewId` (ids in the configured list and in the history are taken) and, if its name is taken, a number (`BrowserName.Unique`).
3. The command saves the changes (`BrowserSaving`): every added or updated browser gets its icon through `IIconExtractor.ExtractIcon`, then `IBrowserRepository.Add` or `Replace`.
4. The row or the list is reloaded and shows what was saved; a failed save shows a warning.

## 5. Adding a browser by hand

1. **Add…** in the settings window → `SettingsWindow.OnAddClick` → `ExecutablePicker.PickAsync` (the file picker).
2. `BrowsersSectionViewModel.CreateAddBrowser(path)` → `PreviewManualAddQuery.Handle(path)`: the configured browsers it matches (`BrowserIdentity.FindMatches`) and a suggested name (the name of the browser with the same path, else `IBrowserAutoDetector.KnownName`, else the file name).
3. `AddBrowserDialog` with an `AddBrowserViewModel`:
   - **same path** as a configured browser: only Cancel; the message points to Edit;
   - **same executable name only:** Update one of the matches, or Add as a separate browser;
   - **no match:** Add.

   A name another browser already has shows a warning (`BrowserNameInput.IsTaken`), as in the edit dialog.
4. `AddBrowserViewModel.Add` or `Update` → `SaveAttempt.Run` → `AddBrowserCommand.Handle(path, name, id to update)` → icon, then `IBrowserRepository.Add` or `Replace`. A failed save keeps the dialog open with a warning.
5. The dialog closes with `true` → `BrowsersSectionViewModel.Reload` (`ListBrowsersQuery`).

## 6. The settings window

1. The **Settings** button, the S key, or the first-run choice "Set up myself" → `PopupWindow.OpenSettings` → `PopupViewModel.CreateSettings` (the function from the composition root builds `SettingsViewModel` with its sections) → `SettingsWindow.ShowDialog`.
2. Each section view model loads its own data: `ListBrowsersQuery`, `GetRulesQuery`, `ListExcludedDomainsQuery`, `GetLinkHandlerStatusQuery`.
3. Every change is saved at once, except the rules, which have their own Save button (flow 11). Remove: `BrowsersSectionViewModel.RemoveSelected` → `SaveAttempt.Run(RemoveBrowserCommand)` → `Reload`.
4. When the window closes, the popup reloads its row (flow 2) and focuses it, so changed browsers, rules and history apply to the current link at once. If the window closed because Windows' default-apps settings were opened (flow 10), the popup closes too and the app ends.

## 7. The exclude list

1. Typing a site and Enter, or **Exclude** → `ExcludedSitesSectionViewModel.ExcludeNewDomain` → `LinkParser.ParseDomain`: a domain, a link or `www.`-prefixed text becomes a normalized domain; anything else shows a warning.
2. → `SaveAttempt.Run(SetDomainExcludedCommand)` → `IExcludedDomainsStore.SetDomainExcluded` → `Reload` (`ListExcludedDomainsQuery`).
3. **Remove** → `RemoveSelected` → the same command, with `excluded: false`.
4. A failed save shows a warning and keeps the typed text.

## 8. The first run

1. `PopupWindow.OnOpened` → `IsFirstRun` (no `browsers.json` yet) → `FirstRunDialog`.
2. **Find browsers** → `PopupViewModel.DetectBrowsers` (flow 4) → the row shows what was found.
3. **Set up myself** → the settings window (flow 6).
4. Esc closes the question without a choice; it is asked again on the next start.

## 9. Writing the data files

- `JsonBrowserRepository` and `JsonExcludedDomainsStore`: if the last read found damage, `SafeFile.BackUpDamaged` first; then `SafeFile.WriteAllTextAtomically`.
- `JsonHistoryStore`: a new entry is appended, on a new line even if the last one was cut off; trimming and clearing rewrite the file with `SafeFile.WriteAllTextAtomically`, with no backup. Its reads and writes never throw.
- `TextRuleStore`: `SafeFile.WriteAllTextAtomically` only.
- The data folder is created by the first write. In all but `JsonHistoryStore`, `StorageErrors.Wrap` turns a file error into a `StorageException`.

Formats and the reasons are in [data.md](data.md).

## 10. Registering as the link handler

**Windows:**
1. **Register this copy** → `SettingsWindow.OnRegisterClick` → `LinkHandlerViewModel.Register` → `RegisterLinkHandlerCommand` → `WindowsLinkHandlerRegistration.Register` (per-user registry keys).
2. The status is reloaded (`GetLinkHandlerStatusQuery`). Windows doesn't let an app make itself the default, so `OpenDefaultAppsSettingsCommand` → `WindowsDefaultAppsSettings.Open` opens Windows' default-apps page for Link Router.
3. `Register` returns true → the settings window closes with `true` → the popup closes and the app ends, so its windows, which stay on top, don't cover Windows Settings.
4. **Unregister** → `UnregisterLinkHandlerCommand` → the keys are deleted; the status is reloaded and the window stays open.

**Linux:**
1. **Register this copy** → `LinkHandlerViewModel.Register` → `RegisterLinkHandlerCommand` → `LinuxLinkHandlerRegistration.Register`: remembers the current default browser, writes `~/.local/share/applications/link-router.desktop`, and makes it the default for `http` and `https` with `xdg-mime`. If that fails, the entry is put back as it was.
2. The status is reloaded; the app is already the default, so the settings window stays open.
3. **Unregister** → `UnregisterLinkHandlerCommand` → gives links back to the remembered browser (if the app is still the default), then deletes the entry.

Details per OS are in [platforms.md](platforms.md).

## 11. Editing the rules

1. `RulesSectionViewModel` loads the text (`GetRulesQuery` → `IRuleStore.LoadRulesText`) into the rules box. If it can't be read, the box is empty and disabled (`CanEdit`), with a warning.
2. Editing enables **Save rules** (`HasUnsavedRules`) → `RulesSectionViewModel.Save` → `SaveAttempt.Run(SaveRulesCommand)` → `TextRuleStore.SaveRulesText` → `Reload`.
3. After every load, so also after a save: `RulesSectionViewModel.CheckSavedRules` → `CheckRulesQuery` → `RuleChecker.Check` with the configured browsers (`IBrowserRepository.GetAll`) → the ignored rules are listed under the button. The same when the browsers change: `BrowsersSectionViewModel.Reloaded` → `CheckSavedRules`, connected by `SettingsViewModel`.
4. A failed save shows a warning, and the edits stay in the box. Unsaved edits are lost when the window closes.
5. When the settings window closes, the popup's row is reloaded (flow 2), so the rules apply to the current link.

## 12. Editing a browser

1. Select a browser, **Edit…** → `SettingsWindow.OnEditClick` → `SettingsViewModel.CreateEditBrowser` → `BrowsersSectionViewModel.CreateEditBrowser` (told whether the rules box has unsaved edits) → `EditBrowserDialog` with an `EditBrowserViewModel`.
2. **Change…** → `ExecutablePicker.PickAsync` → `EditBrowserViewModel.ChangeProgram` → `ProgramInUseQuery.Handle` (`BrowserIdentity.OtherWithSamePath`): a program another browser has is refused.
3. **Save** → `EditBrowserViewModel.Save` → `SaveAttempt.Run` → `EditBrowserCommand.Handle(id, name, path)`:
   - refuses (`NotSaved`) if the browser is gone or another browser has the program;
   - takes the icon again only for a new program, keeping the old icon if none can be taken;
   - on a rename: `IRuleStore.LoadRulesText` → `RuleRewriter.RenameBrowser` → `SaveRulesText` if the text changed ([ADR-0025](adr.md#adr-0025-renaming-a-browser-renames-it-in-the-rules)) → `SavedAndRulesRenamed`;
   - last, `IBrowserRepository.Replace`, keeping the id (so the history) and the place in the list. The rules are saved first, so that saving again after a failure still finishes the rename.
4. Saved: the dialog closes with `true` → `SettingsViewModel.ReloadAfterEdit` → the browser list, and the rules box too if the rules were renamed, or may have been by an earlier attempt that failed. Not saved: the dialog stays open with a warning.

## 13. Clearing the history

1. **Clear history** → `HistorySectionViewModel.Clear` → `ClearHistoryCommand` → `IHistoryStore.ReplaceHistory` with no entries.
2. The section says "History cleared.", or that it couldn't be cleared.
3. When the settings window closes, the row is reloaded (flow 2) without the learned pre-selection.
