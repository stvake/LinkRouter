# Rule language

Rules let the user choose which browser is pre-selected for a link, by its host and path, before Link Router's learned preference is consulted. They are written in the settings window, one per line, and stored as plain text in `data/rules.txt` ([data.md](data.md)). Why there is a language at all is in [ADR-0021](adr.md#adr-0021-a-rule-language-for-pre-selection-checked-before-the-learned-preference).

## Examples

```
# a comment: from # to the end of the line
host(github.com) and path(/my-org/*) -> "Google Chrome"
host(*youtu*be*) -> exclude
host(*reddit.com) and not path(/r/programming/*) -> "Mozilla Firefox"
(host(docs.google.com) or host(drive.google.com)) and not path(/a/*) -> "Microsoft Edge"
```

- Links to the `my-org` repositories on GitHub: Chrome is pre-selected.
- Links to YouTube (`youtube.com`, `m.youtube.com`, `youtu.be`, …): nothing is pre-selected, whatever was learned.
- Reddit, except one sub-reddit: Firefox.
- Two Google hosts, except paths under `/a/`: Edge.

## Grammar

One rule per line. Blank lines and comments are skipped.

```
rule      := condition "->" action
action    := "exclude" | "Browser name"
condition := and-expr ("or" and-expr)*
and-expr  := unary ("and" unary)*
unary     := "not" unary | atom
atom      := host(pattern) | path(pattern) | "(" condition ")"
```

- `not` binds tightest, then `and`, then `or`: `a or b and not c` means `a or (b and (not c))`. Parentheses change the grouping.
- `-> "Browser name"` pre-selects the configured browser with that display name. `-> exclude` pre-selects nothing.
- Keywords (`host`, `path`, `and`, `or`, `not`, `exclude`) ignore case.
- `#` starts a comment that runs to the end of the line.

## What is matched

| Condition | Matches against |
|---|---|
| `host(pattern)` | The link's host: lowercase, without a leading `www.` (the same domain the history and the exclude list use). A leading `www.` in the pattern is dropped too, so `host(www.github.com)` and `host(github.com)` are the same. An international domain can be written in either spelling: `host(приклад.укр)` and `host(xn--80aikifvh.xn--j1amh)` are the same. |
| `path(pattern)` | The link's path: without the query (`?…`) or the fragment (`#…`), with `%`-escapes decoded; `/` when the link has none. |

**Patterns** are globs:

- `*` stands for any characters, dots and `/` included, or none. Every other character stands for itself, `?` and `.` included.
- Case is ignored.
- The **whole** host or path must match. `host(youtube.com)` doesn't match `m.youtube.com`; `host(*youtube.com)` does, but it also matches `notyoutube.com`. For a domain and its sub-domains, write `host(youtube.com) or host(*.youtube.com)`.
- `path(/my-org/*)` matches `/my-org/` and `/my-org/repo/issues`, but not `/my-org` itself.

## How rules are applied

1. Rules are checked from the top. **The first rule that matches the link and can be applied decides.**
2. A rule that names a browser no configured browser has, or a name several configured browsers share, can't be applied: it is skipped, and the next rule is tried. Names are compared ignoring case.
3. If no rule decides, the **exclude list** is checked (exact domain), and then the **learned preference** (the majority of the domain's recent choices).

So a rule that names a browser wins even for a domain on the exclude list, and `-> exclude` wins over everything learned. The whole order is one pure function, `Preselection.Decide` ([ADR-0029](adr.md#adr-0029-the-whole-pre-selection-is-one-pure-function)).

A rule only **pre-selects** a browser; it never opens one. The user still confirms with Enter or a click.

**What gets recorded in the history:** a choice for a link whose rule pre-selects a browser is recorded as usual. A choice for a link a `-> exclude` rule matches isn't, since it could never be used ([ADR-0028](adr.md#adr-0028-choices-for-links-excluded-from-pre-selection-arent-recorded)).

## Invalid lines

A line that isn't a valid rule is **ignored** and **kept** in the text as written: the other rules still apply, and links still open. The settings window lists the ignored lines under the rules box, one problem per line of the rules, since the parser stops at a line's first mistake. It also lists valid rules that can't be applied, because no configured browser has their browser name, or several have it:

```
2 rules are ignored:
Line 2, column 12: expected a browser name in quotes, or "exclude"
Line 5: no browser is called "Opera"
```

The rules are checked when the settings window opens, when they are saved, and when the browsers change; not while typing.

Typical mistakes:

| Line | Why it is invalid |
|---|---|
| `host(github.com) "Google Chrome"` | no `->` |
| `host(github.com) -> Google Chrome` | the browser name isn't in quotes |
| `github.com -> "Google Chrome"` | a condition needs `host(…)` or `path(…)` |
| `host() -> exclude` | an empty pattern |
| `host(github.com) and -> exclude` | `and` without a condition after it |
| `host(github.com) -> "Google Chrome" exclude` | something after the action |

The parser reports the problem and its column (`RuleSyntaxException`). When a link is opened, `RuleParser.ParseRules` skips the line; the settings window gets the problem from `RuleChecker`.

## Details and edge cases

- **A pattern runs to the first `)`**, so a pattern can't contain `)`. Spaces around a pattern are ignored; spaces between `host` or `path` and `(` are allowed.
- **International domains** are compared in readable letters, so a pattern with part of the other spelling, like `host(xn--*)`, matches nothing. Write `host(*.укр)`.
- **`#` inside a pattern** is part of the pattern; it starts a comment only between other parts of the rule.
- **Browser names** are written in double quotes and can't contain `"`; the settings window doesn't accept such a name for a browser. Spaces at the ends of a quoted name are ignored. `-> "exclude"` names a browser called *exclude*; `-> exclude` is the keyword.
- **Line endings:** Windows (`\r\n`) and Unix (`\n`) line endings both work.
- **Renaming a browser** with Edit in the settings window renames it in the rules ([ADR-0025](adr.md#adr-0025-renaming-a-browser-renames-it-in-the-rules)): in every valid rule that pre-selects the old name (ignoring case), only the quoted name changes; comments, other rules, invalid lines, spacing and line endings stay as written. If another browser had the same old name, the rules are left alone: which browser they meant is unknown. Saving a rename replaces unsaved edits in the rules box, and the edit dialog says so beforehand.

## Implementation

All of it is pure code in `Core/Domain/Rules/`, unit-tested in `tests/LinkRouter.Core.Tests/Rules/`:

| Class | Role |
|---|---|
| `Rule` | the syntax tree: `Rule(When, Action)`; conditions `HostIs`, `PathIs`, `And`, `Or`, `Not`; actions `PreselectBrowser`, `Exclude` |
| `RuleTokenizer` | `Tokenize(line)`: cuts a line into tokens (`host(…)`, `and`, `->`, a quoted name, …), without checking their order |
| `RuleParser` | a recursive-descent parser over the tokens, with one method per grammar rule; `ParseRules(text)` skips invalid lines |
| `RuleSyntaxException` | a line that doesn't parse: what is wrong, and the 1-based column |
| `GlobPattern` | `IsMatch(pattern, value)`: the glob as an anchored, case-insensitive regular expression |
| `RuleEvaluator` | `FindMatch(rules, host, path, configured browsers)`: walks each condition's tree; resolves the name to a browser id |
| `RuleChecker` | `Check(text, configured browsers)`: the lines that are ignored, and why; uses `RuleParser`'s and `RuleEvaluator`'s own functions, so it reports exactly what they skip |
| `RuleRewriter` | `RenameBrowser(text, old name, new name)`: reuses the tokenizer and parser, so it changes exactly the names the evaluator reads |

The rules text is read through the `IRuleStore` port (`TextRuleStore`), and parsed each time a link is opened.
