# Link Router documentation

Documents for anyone working on Link Router's code. Each one answers one kind of question and links to the others instead of repeating them.

| Document | Answers |
|---|---|
| [spec.md](spec.md) | What the app does: the popup, browser management, pre-selection, storage, errors, system integration |
| [architecture.md](architecture.md) | How the code is organised, and why: the course topics, the system context and containers, the patterns |
| [dependency_graph.md](dependency_graph.md) | What depends on what: projects, layers, ports and adapters, the components of each feature |
| [repository_map.md](repository_map.md) | Where things are: each folder and file in a line, and where new code goes |
| [flows.md](flows.md) | What calls what: the main features traced across the layers |
| [data.md](data.md) | The data folder: file formats with examples, damaged files, atomic writes |
| [rule_language.md](rule_language.md) | The rule language: grammar, matching, examples, edge cases |
| [platforms.md](platforms.md) | Windows and Linux: detection, icons, link-handler registration, known limitations |
| [development.md](development.md) | Building, running and testing; publishing; commit and ADR conventions |
| [adr.md](adr.md) | Why: the architecture decision records |

## Where to start

- **New to the project:** read [spec.md](spec.md), then [architecture.md](architecture.md).
- **Changing code:** find it in [repository_map.md](repository_map.md), then see what it touches in [dependency_graph.md](dependency_graph.md) and [flows.md](flows.md).
- **Questioning a decision:** read its record in [adr.md](adr.md).

## Keeping the documents current

A commit that changes what a document describes (a renamed or moved class, a changed file format or behaviour) updates that document in the same commit, just as an ADR is added in the same commit as its code. Accepted ADRs are not rewritten: a changed decision gets a new ADR.
