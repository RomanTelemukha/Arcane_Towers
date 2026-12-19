# Arcane Towers — Project Architecture

Single-player real-time tactics game (2D, URP, Unity 6). All game code lives in `Assets/_Project`, namespace `ArcaneTowers`.

## Folder structure

```
Assets/_Project/
├── Scripts/
│   ├── Core/        GameManager, Team, AutoDestroy
│   ├── Energy/      EnergySystem
│   ├── Cards/       CardData (base SO), CardSystem (deck / hand / queue)
│   ├── Units/       UnitData (SO + troop card), Unit, UnitMovement, UnitCombat
│   ├── Spells/      SpellData (SO + spell card: Fireball / Heal)
│   ├── Buildings/   Tower (side towers + fortress)
│   ├── Combat/      Health, TargetTypes, TargetFinder, Projectile
│   ├── Arena/       Arena (halves, bounds), Lane (waypoints)
│   ├── Player/      PlayerController (input)
│   ├── AI/          AIController
│   ├── UI/          UIManager, CardView, HealthBar
│   └── Audio/       AudioManager
├── Data/            Units/, Spells/  -> card ScriptableObject assets
├── Prefabs/         Units/, Buildings/, Projectiles/, VFX/, UI/
├── Art/             Sprites/, Animations/
├── Audio/           Music/, SFX/
└── Scenes/
```

## Components (section 9 of the assignment)

| Component | Script | Responsibility |
|---|---|---|
| GameManager | `Core/GameManager.cs` | 4-min timer, final minute flag, win/lose/draw, restart |
| EnergySystem | `Energy/EnergySystem.cs` | max 10, start 5, +1 / 2 s (+1 / 1 s in last minute) |
| CardSystem | `Cards/CardSystem.cs` | 6-card deck, 4 in hand, 2 queued, cycle on play |
| Unit / UnitData | `Units/Unit.cs`, `Units/UnitData.cs` | unit behaviour loop / stats in ScriptableObject |
| UnitMovement | `Units/UnitMovement.cs` | lane waypoints, move to target |
| UnitCombat | `Units/UnitCombat.cs` | target search (valid targets only) and attack |
| Tower | `Buildings/Tower.cs` | auto-defense, nearest ground/air enemy in range |
| AIController | `AI/AIController.cs` | computer player, same energy/deck rules |
| UIManager | `UI/UIManager.cs` | timer, energy, cards, result screen + Restart |

Supporting: `Health` (HP/damage for everything), `TargetFinder` (nearest target / area search), `Projectile` (ranged shots), `Arena` + `Lane` (layout), `PlayerController` (input), `AudioManager` (music + SFX), `HealthBar` (world-space HP).

```mermaid
flowchart LR
    PC[PlayerController] --> CS1[CardSystem Player]
    AI[AIController] --> CS2[CardSystem Enemy]
    CS1 --> E1[EnergySystem]
    CS2 --> E2[EnergySystem]
    CS1 & CS2 -->|Play| CD[CardData]
    CD --> UD[UnitData -> spawns Unit]
    CD --> SD[SpellData -> area effect]
    UD --> U[Unit]
    U --> UM[UnitMovement]
    U --> UC[UnitCombat]
    UC & T[Tower] --> TF[TargetFinder] --> H[Health]
    T -->|AnyDestroyed| GM[GameManager]
    GM -->|MatchEnded| UI[UIManager]
    GM -->|MatchEnded| AM[AudioManager]
```

## Key rules in code

- **Valid targets** — `UnitData.CanTarget` flags (`Ground`, `Air`, `Buildings`); every entity has a `Health.Kind` (`Ground`, `Air`, `Building`).
- **Unit loop** (`Unit.Update`): nearest valid enemy in detection range → attack if in range → otherwise move to it → no enemy: follow lane to the enemy side tower, then to the fortress.
- **Placement** — troops on own half only (`Arena.CanDeploy`, player half is below `riverY`); spells anywhere in arena bounds.
- **End of match** — fortress destroyed ends instantly; on timeout: more destroyed towers → more total HP → draw.

## Suggested card values (starting point for balancing)

| Card | Asset type | Cost | HP | Damage | Cooldown | Attack range | Detect | Speed | Targets |
|---|---|---|---|---|---|---|---|---|---|
| Warrior | UnitData | 3 | 700 | 90 | 1.1 | 0.4 | 4 | 1.2 | Ground, Buildings |
| Archer | UnitData | 3 | 300 | 60 | 1.0 | 4.5 | 5.5 | 1.2 | Ground, Air, Buildings (projectile) |
| Golem | UnitData | 5 | 2500 | 150 | 1.5 | 0.5 | 6 | 0.8 | Buildings |
| Drone | UnitData (Is Flying) | 4 | 250 | 70 | 1.0 | 1.5 | 4 | 1.8 | Ground, Buildings |
| Fireball | SpellData (Damage) | 4 | — | 350 | — | radius 2 | — | — | enemies in area |
| Heal | SpellData (Heal) | 3 | — | +400 | — | radius 2.5 | — | — | own troops in area |

Towers: side tower 1500 HP (range 6, dmg 50, cd 0.8), fortress 3000 HP (`Type = Fortress`, range 7, dmg 70, cd 1.0).

## Scene setup (Battle scene)

1. **Managers** object: `GameManager`, `AudioManager` (+2 AudioSources), `Arena` (set bounds / riverY, assign lanes).
2. **Lanes**: `LeftLane` and `RightLane` with `Lane` — child waypoints ordered player → enemy (last ones at the enemy side tower), plus a player and enemy spawn point.
3. **Buildings**: 6 tower prefabs (`Health` + `Tower` + `HealthBar`), 3 per team: Fortress + 2 side towers.
4. **Player** object: `EnergySystem` + `CardSystem` (Team = Player, 6 cards) + `PlayerController`.
5. **Enemy** object: `EnergySystem` + `CardSystem` (Team = Enemy, 6 cards) + `AIController`.
6. **Canvas** + EventSystem (Input System UI module): `UIManager`, 4 `CardView` buttons, timer, energy bar, result panel with Restart.
7. **Unit prefabs**: `Unit` + `Health` + `UnitMovement` + `UnitCombat` + `SpriteRenderer` + `Animator` (params: `IsMoving` bool, `Attack` trigger) + `HealthBar`.
8. Add the scene to *Build Profiles* so Restart (scene reload) works.
