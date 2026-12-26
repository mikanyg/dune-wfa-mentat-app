# Harkonnen Mentat

Companion app for the Mahdi Solo Mode of *Dune: War for Arrakis*. The player runs House Atreides on the physical board; the app runs the Harkonnen automa. Blazor WebAssembly PWA (.NET 11), no server, state in localStorage. Live at https://thankful-hill-01b04ab03.3.azurestaticapps.net.

## Core design constraint

The app **cannot see the board**. It owns everything off the map (dice and Tactical cards in app-driven mode, Reinforcements, deck alternation, spice/Imperium/Bans, Supremacy, Leaders, phase flow). The player owns the map: each Harkonnen result is shown as a fallback chain ("do the first one that is possible") with this round's Target Sietch and Harvesting Sector filled in. Keep it at **one tap per Harkonnen turn** and **buttons only, never typed numbers**.

## Layout

- `src/Mahdi.Engine`: pure C#, no UI.
  - `Model/`: immutable `GameState` records, enums, `GameContent`.
  - `Events/GameEvents.cs`: polymorphic events (JSON `$type` discriminators). **Random and rule-derived outcomes are recorded in events**, so replay never depends on RNG or rule code.
  - `Commands/`: player intents. `Rules/CommandHandler.cs` validates and turns them into events (throws `CommandRejectedException`).
  - `GameReducer.cs`: pure `Apply(content, state, event)`. Supremacy triggers (Leader entry, Atreides Bene Gesserit reminders, victory), Regeneration Tank, Bans and notices live here.
  - `Game.cs`: history grouped per command; undo means dropping the last batch and replaying. RNG per command is `SeededRandomSource(seed, commandIndex)`, so an undone roll repeats.
  - `Rules/`: `TacticalDeck`, `DiceRules`, `LeaderRules`, `SpiceRules`.
  - `Guidance/GuidanceBuilder.cs`: all player-facing rules text (paraphrased, with rulebook page references).
  - `Content/*.json`: embedded game data (dice faces, Spice Must Flow table, Supremacy track, Tactical cards, Leaders, Bans). Fix data here, not in code.
  - `Modules/`: `ModuleCatalog` lists every expansion and optional module with its source (expansion, print-and-play, Exclusive Edition) and Mahdi Solo status (`Supported`, `ComingSoon` or `NotCompatible`); `GameCollection` is what the player owns, saved by enum name. A game keeps its own modules (`GameState.Modules`, optional `modules` list in the save; old saves load with none). To support another one: add its rules, guarded by `GameState.Modules`, and set its status to `Supported`; `NewGame` can then select it.
    - Ecological Testing Station cards (`Rules/StationDeck.cs`, `Content/station-cards.json`): app-driven, the app draws them (`DrawStationCard`) and lists the drawn ones; player-driven, the app only helps with a card the player picks by name. Never show the effects of undrawn cards at once (spoilers). After a switch from player-driven the app cannot know which cards are gone, so a drawn card can be replaced (`LastWasUsed`).
    - Old Man of the Desert (`Rules/OldManRules.cs`, `Guidance/OldManHelp.cs`): only on the board, so nothing is tracked. In a game with him there are no Atreides Bene Gesserit reminders, Setup and Desert Hazards get a step, and More events has a help tile (`OldManPanel`).
  - `Persistence/SaveData.cs`: save format `{version, diceMode, seed, history, modules?}`, source-generated JSON.
  - Play mode (`DiceMode`, names kept for saves): `AppRolls` is **app-driven** (the app rolls the dice and draws the Tactical cards), `Physical` is **player-driven** (the player rolls and draws, then taps the die face and the cards). Player-driven rounds start without cards (`RoundStarted` with null cards); `EnterHarvestCard` / `EnterTargetCard` record them (an ineligible Target card is discarded), and a destroyed Target is discarded (`TargetSietchDiscarded`) until the player enters the next one. `TacticalDeck.AwaitingHarvest` / `AwaitingTarget` drive the `TacticalCardPicker`.
- `src/Mahdi.App`: Blazor UI.
  - `Services/GameSession.cs` is the single source of truth: executes commands, saves after every change, raises `Changed`. When a save fails (browser storage full or blocked), `ShowSaveWarning` makes `NoticeList` warn the player.
  - `GameStore` wraps localStorage. `ThemeService` and `wwwroot/js/app.js` handle the theme, applied before Blazor starts.
  - `CollectionService` keeps the player's collection in localStorage (`mahdi.collection.v1`); nothing chosen means the base game. It only decides what `NewGame` shows, never a game in progress.
  - Pages: `Home`, `NewGame` (play mode: app-driven or player-driven; the modules the collection offers, as `ModuleRow`s; `?seed=` honoured only outside Production), `MyCollection` (`/collection`: edition, expansions and extras; each tap is saved), `GamePage` (switches on `Phase`), `Reference`.
  - Components: `WarTable`, `StateRail` (top to bottom: phase stepper, "Harkonnen Targets" map and legend (the heading or map opens `TacticalCardsSheet`, both Tactical cards in full, via `HelpTopic.TacticalCards`), Harkonnen dice, Reinforcements, Leaders, Imperium; collapses to an icon strip on short landscape screens), `EventSheet`, `BattleSheet` (start / round / result views; the open battle lives in `GameState.Battle`, minimised it shows as a battle bar), `FacePicker`, `GuidanceCard`, `SpicePanel`, `TacticalCards`, `SectorMap` (schematic board map oriented like the Tactical cards: Harvesting Sector filled, Target Sector hatched, a pin on the Target Sietch; used on the round-start cards, in the rail and as a thumbnail in the phone icon strip; geometry in the engine's `Model/BoardMap.cs`), `DieIcon` (original glyphs, no game art), `StationPanel` ("Testing Station taken" in the `EventSheet`) with `StationCardView` (our own card design, not the print-and-play art; CSS flip when a card is drawn, off with reduced motion).
  - Die roll animation (app-driven rolls only, 1.7 s): `WarTable` shows a 3D die built from six `DieIcon` sides with the result on the front; the CSS is under "Die roll animation" in `game.css`. `DieThrower` sets the CSS variables per throw: the distance to the left window edge (`mahdi.dieSpot` in `app.js`) and a random variation from `Random.Shared`, never the game's seeded RNG. The result and the Done button stay hidden until the die lands (`@onanimationend`, registered in `EventHandlers.cs` because Blazor does not know that event). Off with reduced motion, and not played on a reload or a Truthtrance result.
  - Rules help: `HelpService` opens a help sheet hosted by `MainLayout` (`HelpSheetHost`). `TermText` turns the first "Combat Power" in any guidance text into a link to `CombatPowerSheet`, whose content is `Guidance/CombatPowerHelp.cs` in the engine; the War Table quick actions also have a Combat Power button. The Desert Hazards card (`DesertHazardsCard`, built by `GuidanceBuilder.DesertHazards(state)`) links its Sandworm and Coriolis Storm sections to `DesertHazardSheet` (content in `Guidance/DesertHazardHelp.cs`, numbers in `Rules/HazardRules.cs`); the link passes the attack as the sheet's focus.
  - CSS: `wwwroot/css/app.css` (theme tokens for light "Desert Parchment" and dark "Arrakis Night", base styles, buttons, shell) and `wwwroot/css/game.css` (screens and responsive rules). Short landscape phones use `@media (max-height: 520px)` (a tap beside the open rail closes it; fixed elements at the left edge add `--safe-left` for the notch); narrow screens use `max-width: 760px` (during a game the header title shrinks to its ◆) and `max-width: 520px` (round above the phase, Supremacy as "4/10"); the phase label (`Guidance/PhaseLabel.cs`) sits in the centre of the header from `min-width: 1000px`: the full name ("Phase 1: Vehicle Placement (Harkonnen)") from 1500px, the short name ("1: Vehicles") below, and the stepper badge ("1") up to 520px. `PhaseStepper` at the top of the rail shows S, 1-4, E with the current phase filled (Harkonnen-only phases red, Atreides-only green).
- `tests/Mahdi.Engine.Tests`: NUnit unit tests.
- `tests/Mahdi.App.E2E`: Playwright + NUnit, WebKit, fixtures for "iPad Pro 11 landscape" and "iPhone 15 Pro landscape" (`DeviceTest`; shared helpers in `AppTest`). `HeaderLayoutTests` checks the header on small phones in both orientations (iPhone SE, Galaxy S8, iPhone 15 Pro) and on wide desktop windows ("Desktop WIDTHxHEIGHT" fixtures). `AppServer` publishes the app with `-p:WasmApplicationEnvironmentName=Test` to a new temp folder per run (deleted afterwards) and serves it with an index.html fallback.
- `docs/Rules`, `docs/Components`: rulebook PDFs and component photos. **Local only, git-ignored (copyrighted).** Use them to check rules; never commit them.

## Commands

```pwsh
dotnet run --project src/Mahdi.App                       # dev server (Blazor Gateway host, http://localhost:5275)
dotnet test tests/Mahdi.Engine.Tests                     # unit tests
pwsh tests/Mahdi.App.E2E/bin/Debug/net11.0/playwright.ps1 install webkit   # once, after building the E2E project
dotnet test tests/Mahdi.App.E2E                          # E2E (publishes the app itself, about 1 min)
dotnet test DuneMahdiSolo.slnx                           # everything
```

E2E screenshots go to `tests/Mahdi.App.E2E/bin/<config>/net11.0/screenshots/<device>/`. Set `MAHDI_E2E_SITE` to a published `wwwroot` folder to skip publishing.

## Conventions

- Tests: NUnit (not xUnit). New UI behaviour gets an E2E scenario; new rules get engine unit tests.
- Test method names (unit and E2E) follow `UnitOfWork_StateUnderTest_ExpectedBehavior`, PascalCase inside each part ([Roy Osherove, "Naming standards for unit tests"](https://osherove.com/blog/2005/4/3/naming-standards-for-unit-tests.html)): the method, class or feature tested (in E2E tests the screen or component, e.g. `BattleSheet`), the input or scenario, then what should happen. Example: `KillLeader_StartSpaceOccupied_BumpsTheLeaderThere`.
- Interactive elements carry `data-testid`; E2E tests select only by test id. Boolean ARIA state attributes go through `AriaBool(...)` (Blazor would otherwise render `true` as an empty value). State is exposed via attributes such as `data-phase`, `data-count` and `data-value`.
- Main action buttons stay sticky at the bottom (E2E asserts `ToBeInViewportAsync`).
- `TreatWarningsAsErrors` is on (see `Directory.Build.props`).
- Logging from .NET code goes through `ILogger<T>` injected in the constructor, with plain calls such as `logger.LogWarning(ex, "Could not read the theme")`: pass the exception so the stack trace is kept, and keep the message constant (no interpolation). Never write to the console with `Console.*`. Blazor WebAssembly sends `ILogger` output to the browser console. JavaScript in `wwwroot/js` keeps using `console.*`.
- Commit in natural phases (feature, then tests, then separate `Fix: ...` commits). Commit messages end with the Co-Authored-By attribution line.
- Shell heredocs containing larger C#/Razor/CSS content have failed in this environment's Bash tool; write files with the file tools instead.

## Rule interpretations (revisit if the player disagrees)

- With all Imperium markers on the top step and 7+ spice, the whole excess buys the Supremacy point (no Reserve).
- The app keeps tracking the Imperium markers (they drive Vehicles, set-aside dice and Bans). Cards can move markers during the round, so Spice Harvesting lets the player correct a marker (`SetImperiumMarker`) before the spending is worked out; a correction never activates a Ban by itself.
- Rabban's and Feyd-Rautha's specials are offered only when their figure is on the board.
- A killed Leader enters the Regeneration Tank on "Start here" and returns after 5 Harkonnen turns, with its card ready; Leaders on contiguous occupied spaces from "Start here" are bumped one space right (p. 27), in kill order, and a Leader bumped off space 1 leaves the tank.
- Truthtrance limits follow the solo text: 3 spent, or 2 for Deployment/House.
- Sector names use the compass names of the solo rulebook ("North-East Sector -- Gara Kulon"); the Tactical cards put the Atreides side to the South. A player suggested Top/Bottom/Left/Right; kept as is.
- Tactical card Sectors and Sietch pin positions were read from component photos (`Content/tactical-cards.json`, pins in `BoardMap` coordinates); Windgap and Hobars Gap are the Central cards.
- Deck alternation follows the top of the Harkonnen discard pile (next deck = the other deck; House Harkonnen when the pile is empty). Facedown draws into Reinforcements alternate within the draw but do not change the next deck; battle discards ask for the deck of the last discarded card. After a regular Mentat result the next deck stays the same (2 cards alternate); after the Hawat or Mohiam special it flips. The legacy `ReinforcementAdded` event (flips the deck) is kept only so old saves replay.
- Baron Harkonnen's special upgrades only the top House effect (3 Elite Units instead of 2); the solo House Action still applies both effects, so 1 Harvester and 1 Ornithopter are placed too (rulebook p. 40, reported by a player).
- Deployment names one Named Leader in reserve (Rabban/Feyd first); others are listed as "if you can, you choose".
- A Planning card can bring Feyd-Rautha into play before Supremacy 6 (More events: "Feyd-Rautha enters play", `BringLeaderIntoPlay`); Beast Rabban is removed at once (rulebook p. 32) and reaching step 6 later changes nothing. Only Feyd is offered for now; the command takes a `LeaderId` for other cards later (reported by players on BGG).
- Harkonnen Starting Deployment tokens are placed and revealed in the Settlements at setup as in a 2-player game, then pooled (pp. 37 and 42, confirmed by the game's developer on BGG).
- Ecological Testing Station cards: taking a station by ending a move there or by advancing after a battle gives the same choice, reveal the token or draw a card (the cards only say "moves into"; the player's ruling). Harkonnen Ambush is not a battle, so no Reinforcements cards are used.
- Old Man of the Desert: his Sector counts as Wormsign only for Atreides Sandriding, so the Harkonnens ignore it when they move. The Sandworm Nest station card has no effect when drawn while he is on the board (the player's rulings). Only the Atreides lose their Bene Gesserit tokens; the Harkonnen ones work as usual.

## Scope

The base game, plus the Ecological Testing Station cards (print-and-play) and the Old Man of the Desert (Exclusive Edition) as optional modules. The Spacing Guild and Desert War rulebooks state they are not compatible with Mahdi Solo; Smugglers lacks solo rules for parts of the automa (e.g. Thopter Battle). Players can record what they own under "My collection", and a new game shows Smugglers and Possible Futures (Exclusive Edition) as "Coming soon"; see `Modules/ModuleCatalog.cs`.

## Deployment

Pushing to `main` or opening a pull request triggers `.github/workflows/azure-static-web-apps.yml`. Two jobs run in parallel: `test` (unit tests, then E2E) and `sonarcloud` (SonarScanner for .NET with engine coverage, waiting for the quality gate via `sonar.qualitygate.wait=true`). `deploy` runs only after both pass: `dotnet publish`, then `Azure/static-web-apps-deploy` (pinned SHA, `publish/wwwroot`, `skip_app_build`). `main` deploys to production, pull requests to preview environments. Changes only to Markdown, `docs/` or `.claude/` skip the pipeline. Azure resources: Static Web App `harkonnen-mentat` (Free, West Europe) in resource group `rg-harkonnen-mentat`; the GitHub secret `AZURE_STATIC_WEB_APPS_API_TOKEN` holds its deploy token. `wwwroot/staticwebapp.config.json` holds the SPA fallback and cache headers (since .NET 11 `_framework/blazor.webassembly.js` is published without a fingerprint, so it is served `no-cache` while the rest of `_framework` is cached for 7 days).
