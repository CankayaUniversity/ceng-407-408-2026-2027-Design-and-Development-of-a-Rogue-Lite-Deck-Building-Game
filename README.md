![Corpanimente](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/wiki/assets/corpanimente-banner.png)

# Corpanimente

**Design and Development of a Rogue-Lite Deck-Building Game**  
Çankaya University · Department of Computer Engineering · CENG 407/408 · 2026–2027

[Project Wiki](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/wiki/Home) · [Vision & Scope](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/wiki/Product-Vision-%26-Scope) · [Architecture](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/wiki/System-Architecture-%26-Design-Decisions) · [Project Plan](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/wiki/Project-Plan)

Corpanimente is an offline, single-player 2D rogue-lite deck-building game for PC. In a dream world, you guide three parts of one person through combat. **Soul, Body, and Mind** each have their own cards and health bar. If any one of them reaches zero health, the run ends.

## How combat works

Turns advance automatically. You decide which cards to place by reading the enemies’ next actions and counting how many turns remain before they act.

All three characters share nine slots, three each for **Attack**, **Defense**, and **Functional** cards. Every card keeps its original owner. You can commit two attack slots to Soul, for example, leaving only one for Body or Mind.

Defeat every enemy while keeping all three characters alive. If the last enemy and a character fall on the same turn, the battle ends in defeat.

## Play the battle prototype

The [playable prototype](https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game/pull/77) contains a single battle against two enemies. It uses temporary encounter data and placeholder enemy sprites. Open the battle scene directly in the Unity Editor.

1. Install Unity **6000.3.28f1** through Unity Hub. The project records its editor version in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. Clone the repository.

   ```sh
   git clone https://github.com/CankayaUniversity/ceng-407-408-2026-2027-Design-and-Development-of-a-Rogue-Lite-Deck-Building-Game.git Corpanimente
   ```

3. In Unity Hub, add the cloned `Corpanimente` folder containing `Assets`, `Packages`, and `ProjectSettings`. Open it and let Unity finish importing the assets.
4. In the Project window, open [Battle.unity](Assets/_Project/Scenes/Main/Battle.unity) under `Assets/_Project/Scenes/Main` and press **Play**.

### Try your first turn

Pause and check the enemy countdowns. Drag an attack card into an attack slot, then use step mode to advance one turn at a time. Watch the enemy’s health and the countdown after each step. Once a character takes damage, try a healing card and check which health bar changes. You can resume automatic turns at normal speed or **2×**.

## Planned demo features

The following features are part of the demo design. The current prototype starts with an empty draw pile and a test hand limited to two attack, two defense, and five functional cards.

- **Starting deck.** A prebuilt deck of about 20 cards gives each character an attack card and a defense card in the opening hand.
- **Hand limits.** The hand holds up to three attack, three defense, and five functional cards. Drawing costs nothing and has no per-turn limit while space remains. Players can discard functional cards and reshuffle the discard pile when the draw pile runs out.
- **Armor.** Defense cards add armor to their owner. For example, Body’s armor reduces Body damage dealt to Body. Multiple defense cards belonging to the same character stack.
- **Battle screen.** The revised layout places the shared slots above the hand, with the draw pile on the left and the discard pile on the right.
- **Navigation.** A main menu and battle result buttons will let players replay the encounter or return to the menu.

## Project structure

| Location | Responsibility |
| --- | --- |
| [Rules](Assets/_Project/Scripts/Rules) | Pure C# combat rules, commands, turn resolution, and battle outcomes |
| [App](Assets/_Project/Scripts/App) | Creates the battle from scene data and connects it to the views |
| [Presentation](Assets/_Project/Scripts/Presentation) | Displays cards, health bars, enemies, and controls, and forwards player input |
| [Scenes](Assets/_Project/Scenes) | Main battle scene and individual test scenes |
| [Tests](Assets/_Project/Tests) | Automated tests for game rules and data |

### Configure and test a battle

To try a different starting hand, encounter, or maximum health value, select the object with the `BattleTestHarness` component in the battle scene and edit its Inspector fields before pressing **Play**. The prototype encounter and healing cards live in [BattleData](Assets/_Project/Scenes/Test/Haktan/BattleData).

To run the automated tests, open **Window → General → Test Runner**, select **EditMode**, and click **Run All**.

## Team

**Project advisor** · [Murat Saran](https://github.com/msaran1923)

| Team member | Role | Main contributions |
| --- | --- | --- |
| [Azime Düzgün](https://github.com/AzimeDuzgun) | Developer | Health bar UI, card effects, placement and removal commands, Unity tests, GitHub Wiki, and Gantt chart |
| [Ayşen Baştürk](https://github.com/Aysen-b) | Developer and artist | Enemy and encounter definitions, turn clock, battle controls, UI pixel art, and data tests |
| [Doğa Deniz Türker](https://github.com/dgdnz) | Artist and developer | Character and UI pixel art, sprites, functional card duration, seeded randomness, battle result types, and UML diagrams |
| [Haktan Gür](https://github.com/haktangur) | Project manager and developer | Project planning, architecture, Unity setup, card and battle systems, targeting, drag and drop, and code review |
| [Mert Emin Yıldız](https://github.com/yildizMertEmin) | Developer | Turn system, shared slots, enemy behaviour, victory and defeat checks, and battle result screen |

All five team members contributed equally to the project reports.
