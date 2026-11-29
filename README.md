# Temporal Field (Vintage Story 1.22.x)

Temporal idols that push creatures and projectiles away, and a gear-charged Metal Block that walls out creatures and stops rift spawns across whole chunks.

## Build
1. Install the .NET 10 SDK.
2. Set the `VINTAGE_STORY` environment variable to your game folder (the one containing `VintagestoryAPI.dll`).
3. Run `dotnet build -c Release`.
4. Copy `bin/Release/temporalfield_1.0.0.zip` into your `Mods` folder.

## Contents
| Block | What it does |
|---|---|
| **Wood Idol** (`temporalfield:woodidol`) | Pushes creatures out of a 6-block radius, deflects projectiles, blocks rift spawns in that radius. Sky-blue light. |
| **Metal Idol** (`temporalfield:metalidol`) | Same as the Wood Idol, with an 11-block radius. A twin-figure meteoric iron idol whose two temporal gears lurch against each other. |
| **Temporal Field Block** (`temporalfield:metalblock-*`) | Dormant until charged with temporal gears (see below). |

### Charging the Temporal Field Block
Hold an iron or better hammer in one hand and temporal gears in the other, then right-click the block. Each click adds one gear.

| Gears | Stage | Effect |
|---|---|---|
| 12 | 1 | Barrier 30 blocks across (15-block radius) that creatures can't cross into (no pushing). Rift spawns blocked in 3×3 chunks. |
| 24 | 2 | Rift spawns blocked in 5×5 chunks |
| 36 | 3 | Rift spawns blocked in 7×7 chunks |
| 48 | 4 | The block lights up (steady sky blue) |

Breaking the block drops it (dormant) plus every stored gear.

## Recipes
- **Wood Idol** (grid): firewood above and below a meteoric iron ingot, temporal gears to the left and right of it. Or 8 rusty gears in the centre in place of the ingot.
- **Idol Head** (anvil): smithed from 1 meteoric iron ingot.
- **Metal Idol** (grid): Idol Head on top, Wood Idol below it, temporal gears to either side of the Wood Idol.
- **Temporal Field Block** (grid):
  ```
  [Plate] [Idol] [Plate]
  [Idol]  [Rusty][Idol]
  [Rusty] [Idol] [Rusty]
  ```
  Plate = meteoric iron plate, Idol = Metal Idol, Rusty = rusty gear.

## Config (`ModConfig/temporalfield.json`, created on first run)
- **Idols:** `WoodIdol` / `MetalIdol` radius, vertical reach and spawn blocking, plus `MinPush` / `MaxPush`.
- **Field Block:** `BlockBarrierRadius` (15), `BlockBarrierVerticalRadius` (16), `GearsPerStage` (12), `BaseChunkRadius` (1), `BlockDeflectsProjectiles`, `ReturnGearsOnBreak`, `HammerCodes`.
- **Who gets pushed:** `Mode` is `All` (every creature except `IgnoreEntityCodes`) or `List` (only `RepelEntityCodes`). There are also `RepelPlayers` and `RepelProjectiles`.
- **Spawns:** `SpawnBlockEntityCodes` controls which spawns are stopped. It defaults to rift creatures only (drifters, locusts, bowtorn, shivers, bells), so wolves, foxes, bears and other animals still spawn.

## Notes
- All field logic runs on the server.
- Creatures already inside the barrier when it activates aren't removed. They just can't come back in once they leave.

## License
MIT. See LICENSE.

## AI disclosure
Written with the help of Claude (Anthropic's AI assistant), directed and tested by CanadianHarp85.
