[![main](https://github.com/frenchtr/TacticsDungeonCrawler/actions/workflows/ci.yml/badge.svg)](https://github.com/frenchtr/TacticsDungeonCrawler/actions/workflows/ci.yml)

# Tactics Dungeon Crawler

A Unity party tactics game. Recruited Characters form a Party, take Items and Abilities on an Adventure, and resolve Encounters on a Grid.

The current player build is version `0.1.0`. Open `Assets/Scenes/SampleScene.unity` to play the combat slice.

## Requirements

- Unity `6000.7.0f1`
- Git LFS
- .NET SDK 9 for lint

Images, audio, models, and other binary assets are stored with Git LFS. Install LFS before cloning, or pull the files after clone.

## Getting started

```bash
git lfs install
git clone https://github.com/frenchtr/TacticsDungeonCrawler.git
cd TacticsDungeonCrawler
git lfs pull
```

Open the project in Unity `6000.7.0f1`, then open `Assets/Scenes/SampleScene.unity` and enter Play Mode.

## Project layout

Runtime code lives under `Assets/Runtime/`, organized by architectural layer and then by feature:

```text
Assets/
├── Runtime/
│   ├── Domain/
│   ├── Application/
│   ├── Infrastructure/
│   └── Presentation/
├── Editor/
├── Scenes/
├── Settings/
├── Tests/
│   ├── EditMode/
│   └── PlayMode/
└── ThirdParty/
```

Keep prefabs and other Unity assets with the feature that owns them. Lint rejects top-level `Assets/Prefabs`, `Assets/Scripts`, and `Assets/Materials` folders.

## Lint

Lint checks formatting, C# file names, Unity `.meta` files, and folder layout. It does not need the Unity Editor.

```bash
bash Tools/Lint/lint.sh
```

## Tests

EditMode tests cover domain and combat rules. PlayMode tests cover Unity catalog assets.

From the Unity Test Runner, or with the Unity CLI:

```bash
unity test . --mode EditMode
unity test . --mode PlayMode
```

For Feature tickets, QA Lead's helpers write the Given–When–Then test plan on the TAC ticket during Plan. Engineering's Test Engineer writes and runs the automated tests during Implement. See [Testing Standards](Docs/rules/testing-standards.md) for the QA gate, tracks, verdicts, and CI checks.

## Continuous integration

GitHub Actions runs the [CI workflow](https://github.com/frenchtr/TacticsDungeonCrawler/actions/workflows/ci.yml) on pull requests that target `main`, and on manual dispatch. Pull requests that merge into an integration branch do not run CI. Merging that integration branch into `main` does. The jobs are:

- Lint
- Test - EditMode
- Test - PlayMode
- Build (StandaloneWindows64)

Playtest branches get a manually triggered CI run before QA's smoke test.

Pull requests that only change documentation or GitHub workflow files skip lint, tests, and the player build. Documentation is `Docs/`, `.scratch/`, `README.md`, `GLOSSARY.md`, `AGENTS.md`, and `.cursor/rules/`. Required checks still report success so those pull requests can merge. A QA verdict must cite the skip, and a skip never counts as a pass for code.

Unity jobs need repository secrets for a Unity license. See the comments at the top of `.github/workflows/ci.yml`.

## Documentation

| Document | Purpose |
| --- | --- |
| [GLOSSARY.md](GLOSSARY.md) | Domain language for Characters, Items, Combat, Encounters, and Adventures |
| [Docs/design/](Docs/design/README.md) | High-level game design, with deeper docs for settled mechanics |
| [Docs/rules/](Docs/rules/README.md) | Engineering, player experience, and developer experience rules |
| [Docs/adr/](Docs/adr/README.md) | Architecture decision records |
| [AGENTS.md](AGENTS.md) | Agent rules and pointers to issue tracking and domain docs |
| [Docs/agents/issue-tracker.md](Docs/agents/issue-tracker.md) | Jira TAC tracker. The TAC software factory is retired. |

Issues live in Jira project `TAC` on [frenchtr.atlassian.net](https://frenchtr.atlassian.net/jira/software/projects/TAC/boards/73). The TAC software factory is retired and superseded by the TAC bot studio. Work now flows through the studio's agents. Travis's Review is the only human gate before merge to `main`.
