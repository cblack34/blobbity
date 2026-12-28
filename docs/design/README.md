# Design reference

The brand guide, [`docs/brand/guide.md`](../brand/guide.md), is the source of truth for colours, type and shapes. This page records the table screen's direction.

`splat-party.png` (source `splat-party.svg`) is the target look for the table screen on a portrait phone, chosen by the maintainer on 2026-10-12 from several directions. It is a reference, not a pixel spec: the redesign slices under #44 build toward it and may adjust details found on the device.

What it fixes as direction:

- Players are splat critters with googly eyes, coloured by seat order (yellow, orange, teal, pink), never one of the four game colours. Each shows its name and four score pips that fill with that player's splat.
- The current player's critter sits in a highlighted box, and a heading names whose turn it is, with one plain line saying what to do.
- The board takes the middle of the screen. The turn tray at the bottom holds the drawn tile, one Spin button, and the secret blobbities. A power bar under Spin lights the drawn tile's power while a use is left; a power is used by tapping a ringed board tile.
- There is no claims row; tapping a player opens their claimed blobbities.
- Look: big faint splats and drips in the background, toy-like tiles with thick outlines and hard shadows, dashed "+" squares for legal placements, and a chunky, friendly typeface. The mock-up uses fonts installed on the maintainer's Mac. The shipped player bundles only Baloo 2, which is under the SIL Open Font License 1.1, so it can ship inside the app. The license sits next to the font files in `art/fonts/OFL.txt` and `unity/Blobbity/Assets/Art/Resources/Fonts/OFL.txt`.

The critters are original artwork built from the project's own splat, not characters from the physical game.

Each game colour's splat carries a symbol, so the colours can be told apart without seeing them: a heart on red, a triangle on blue, a square on green, a star on purple, drawn as outlines in a deeper shade of the splat's colour, and a filled four-point sparkle on the wild, cut into the four quarters' deep shades. The symbol sits upright on the middle of the splat's body, whatever way the splat is turned, on the board, the drawn tile, and the blobbity cards. Critters and seat pips use the same splat but never get a symbol. The deep shades and the body's centre are recorded in `SplatPalette` and `CellPainter`; the art is `art/mark-*.svg`, and the code calls these marks, to keep them apart from the rules' power symbols.
