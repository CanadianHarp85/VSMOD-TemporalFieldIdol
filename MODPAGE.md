# Temporal Field

**For Vintage Story 1.22.x** · Universal (install on the server and on every client)

Keep the wilds and the rifts at bay. Inspired by the Interdiction Torch from Minecraft's Equivalent Exchange.

## Wood Idol
A temporal idol on a firewood shaft. Creatures that come within **6 blocks** are pushed back out, harder the closer they get. Arrows, spears and thrown stones flying in are turned away. Rift creatures won't spawn inside its field. Gives off a steady, unflickering sky-blue light and never burns out.

## Metal Idol
Crown a Wood Idol with a smithed meteoric iron **Idol Head** and the field grows to **11 blocks**. Two temporal gears sit in its crown, spinning against each other and twitching as they fight, which is what drives the field.

## Temporal Field Block
Four Metal Idols bound in meteoric iron. It starts **dormant**. To charge it, hold an iron or better hammer in one hand and temporal gears in the other, then right-click it:

- **12 gears:** a **barrier 30 blocks across** (15 in every direction) rises that creatures can't cross. Instead of pushing, it simply turns them back at the edge. Rift spawns stop across a **3×3 chunk** area.
- **24 gears:** rift spawns stop across **5×5 chunks**.
- **36 gears:** rift spawns stop across **7×7 chunks**.
- **48 gears:** the block blazes with steady sky-blue light.

Break it and you get the block back along with every gear you put in.

## Recipes
- **Wood Idol:** firewood above and below a meteoric iron ingot, temporal gears on either side (or 8 rusty gears in place of the ingot)
- **Idol Head:** smith 1 meteoric iron ingot on the anvil
- **Metal Idol:** Idol Head on top, Wood Idol below, temporal gears on either side
- **Temporal Field Block:** meteoric iron plates top-left and top-right, four Metal Idols in a diamond, rusty gears in the remaining slots

## Good to know
- Only **rift creatures** are stopped from spawning. Wolves, foxes, bears and other animals spawn as normal.
- Players are never pushed or blocked.
- Everything is configurable in `ModConfig/temporalfield.json`: radii, push strength, gears per stage, chunk range, ignore lists and more.
- All field logic runs on the server, so it adds no client load.

## AI disclosure
This mod's code, assets and description were written with the help of Claude (Anthropic's AI assistant), directed and tested by the author.

Source: https://github.com/CanadianHarp85/VSMOD-TemporalFieldIdol · MIT License
