# Blobbity brand guide

This guide is the source of truth for how Blobbity looks and sounds. The [board](board.html) ([PDF](board.pdf)) shows it applied. `unity/Blobbity/Assets/Scripts/SplatPalette.cs` holds the same colours for the player. When this guide changes, the board and `SplatPalette.cs` must change with it. `python3 docs/brand/check.py` fails when they do not match.

## Audience and promise

- **Audience:** 2–4 people around one phone, children included. A child must be able to follow their own secret card.
- **Promise:** splat the board and claim your secret blobbities. You learn it in one turn and play it in ten minutes.

## Principles

1. **Toy, not app.** Pieces look like chunky plastic toys: white faces, thick ink edges, hard shadows.
2. **One colour, one job.** A colour tells the player one thing. Two jobs for one colour need a named exception in this guide.
3. **Never colour alone.** Every game colour also carries a mark. Every power badge also carries a symbol.
4. **One plain sentence.** Each instruction is one short sentence.
5. **Our own.** Nothing comes from the physical game that inspired the rules. See [Originality](#originality).

## Colour

Each colour has one job. The **Code name** column is the `SplatPalette` field.

### Neutrals

| Name | Hex | Code name | Job |
| --- | --- | --- | --- |
| Ink | `#1d1d1b` | `Ink`, `CardEdge` | Every outline, hard shadow and line of text; a chosen setup option's fill |
| Paper | `#ffffff` | `Paper`, `CardFace` | Faces of cards, tiles, panels and plain buttons (Spin, Cancel, New setup, Menu, Keep playing, Quit game, Rules, Learn to play, Sound, Done, About, and the Close, Back and Next of the rules deck and About) |
| Page | `#f2f7ff` | `Background` | The table behind everything |
| Muted | `#4a5b6b` | `Muted` | Secondary text: notices, claim counts, empty states |
| Gray | `#adb5bd` | `Gray` | Spent or disabled: an unlit power slot on the bar, a button that cannot be pressed |

The dim behind a modal is near-black at 78% opacity (`Overlay`, RGB 0.11, 0.11, 0.11).

### Game colours

A game colour is a splat on a tile and on a blobbity card. Each splat carries its mark, upright, in the colour's deep shade.

| Name | Hex | Deep shade | Code names | Mark |
| --- | --- | --- | --- | --- |
| Red | `#e03131` | `#9a0110` | `Red`, `DeepRed` | Heart, outline |
| Blue | `#1c7ed6` | `#04508e` | `Blue`, `DeepBlue` | Triangle, outline |
| Green | `#2f9e44` | `#006a21` | `Green`, `DeepGreen` | Square, outline |
| Purple | `#9c36b5` | `#66007b` | `Purple`, `DeepPurple` | Star, outline |
| Wild | the four colours, one per quarter | each quarter's deep shade | — | Sparkle, filled |

The deep shade is the colour's OKLCH lightness minus 0.16, with chroma kept, so it reads as colour, not black.

### Seat colours

Each player is a critter in their seat's colour. The seat colour also fills that seat's score pips and rings the tile a recap shows them placing. A seat colour is never a game colour.

| Seat | Hex |
| --- | --- |
| Seat 1 | `#ffb703` |
| Seat 2 | `#fb8500` |
| Seat 3 | `#2ec4b6` |
| Seat 4 | `#ff70a6` |

Known limit: Seat 1 and Seat 2 nearly merge for red-green colour blindness (deuteranopia, protanopia). The seat name and position tell them apart.

### Action and power colours

| Name | Hex | Code name | Job |
| --- | --- | --- | --- |
| Go | `#8fe3a0` | `Go` | The way forward: Place, Start, Play again, Confirm a power; the lifted preview's ring |
| Sunny | `#ffd166` | `Sunny`, `RotateBadge` | The rotate power: its badge and the Turn button |
| Stack badge | `#8ecae6` | `StackBadge` | The stack power's badge |
| Stack ring | `#2f9bd8` | `StackRing` | A tile the drawn tile can cover |
| Bounce badge | `#d0bfff` | `BounceBadge` | The bounce power: its badge and the Bounce button |
| Target ring | `#4c3ccf` | `TargetRing` | A board tile a power can act on |
| Lesson ring | `#f72585` | `LessonRing` | In the tutorial only, the stack or target ring, drawn 16 units thick |

**Exceptions to one colour, one job,** chosen on 2026-12-25: Sunny also fills the hand-off cover's Confirm button and the recap banner. On 2026-12-26 it also became the app icon's background, which is not part of the game screen.

### Colour-blind check

Colours were checked with the Machado (2009) simulation at full severity for deuteranopia, protanopia and tritanopia, using CIE76 ΔE. Below about ΔE 10, two colours start to merge. A new colour must stay above ΔE 10 from every colour in this section in all four views, or differ by a symbol as well.

## Type

| Role | Font | Weight | Sizes (units) | Used for |
| --- | --- | --- | --- | --- |
| Display | Baloo 2 | ExtraBold | 76 heading, 64–80 titles, 36 buttons | Headings ("Seat 2’s turn!"), the winner, button captions |
| Names | Baloo 2 | SemiBold | 36–40 | Seat names, setup labels |
| Text | Atkinson Hyperlegible Next | Regular | 34 instruction, 28–30 notices and small text | Instructions, notices, labels, small text |

Both fonts are under the SIL Open Font License 1.1:

- Baloo 2: `art/fonts/Baloo2[wght].ttf`, licence `art/fonts/OFL.txt`.
- Atkinson Hyperlegible Next: `art/fonts/AtkinsonHyperlegibleNext[wght].ttf`, licence `art/fonts/AtkinsonHyperlegibleNext-OFL.txt`.

The player ships only Baloo 2 so far, so its text role is still set in Baloo 2 Regular.

## Shape

| Piece | Rule |
| --- | --- |
| Toy box (buttons, badges, cards) | 5-unit Ink outline, 8-unit hard Ink shadow down and right, no blur |
| Panel (setup, claims) | 8-unit Ink outline, 14-unit hard shadow; the seat bar's current-seat box uses a 7-unit outline |
| Corners | Rounded and chunky; round buttons for single actions (Spin) |
| Tile card | White face, Ink edge, hard shadow; a tile's tap target covers its whole 2 × 2 block |
| Legal spot | Dashed Ink square with a "+" |
| Ring | 8 units thick, just outside a tile's card; a ring highlights a tile, a tint never does |
| Tap size | At least 120 units on the 1080-unit reference width, about 44 pt on a phone |

Units are canvas units on a 1080-unit-wide portrait reference.

## Mascots

- The players are the Blobbity blobs: the project's splat with two googly eyes.
- A critter takes its seat colour, never a game colour, and never carries a mark.
- The app icon is a critter's face. See [Logo and app icon](#logo-and-app-icon).
- Critters are original art built from `art/splat.svg`.

Every blob, in the game and on the icon, is built the same way. In `art/splat.svg`'s 148 × 141 units:

| Part | Rule |
| --- | --- |
| Eyes | Centres at (55.4, 60) and (92.6, 60), radius 21.85 |
| Eye | An Ink rim, a white ball 0.74 of the eye's radius, and an Ink pupil half the ball |
| Pupil | Offset (4.6, 5.75) from the eye's centre, so the blob looks down and to the right |

In the table, y runs down. As fractions of a square slot's width, which `CritterPainter` uses: eye centres at x 0.374 and 0.626, 0.571 up from the bottom, radius 0.148. The 0.571 allows for the 148 × 141 splat sitting centred in a square slot.

### Expressions and views

The mascot sheet ([`mascot-sheet.png`](mascot-sheet.png), built by `art/mascot.py`) shows the blob's nine expressions and its three views, in Seat 3 teal. They are reference art: nothing in the game uses them yet, and the in-game critters keep the happy face with no mouth.

| Expression | Eyes | Mouth |
| --- | --- | --- |
| Happy | As built | A smile |
| Excited | 1.08 times the size, looking up | An open grin |
| Surprised | 1.12 times the size, small centred pupils | A small "o" |
| Joyful | Closed, as upturned arcs | An open grin |
| Sleepy | Lids level, halfway down | A small round mouth |
| Sad | Lids rising toward the middle | A frown |
| Determined | Lids falling toward the middle | A flat line |
| Cheeky | Looking to the side | A one-sided smirk |
| Wink | One eye closed as a downturned arc | A smile |

- **Lids** are the body colour, clipped to the white of the eye, with an Ink edge.
- **Mouths** sit 92 units down the splat, centred under the eyes.
- **The splat's edge** is never redrawn: every blob is `art/splat.svg` unchanged.
- **¾ views:** the body is 0.86 as wide, both eyes slide toward the near side, and the far eye is 0.86 the size.
- **Plush:** not designed yet. Generated outlines lost the splat's character, so a plush would be designed with a toy maker.

## Iconography

| Icon | Shape | Fill | Art |
| --- | --- | --- | --- |
| Rotate badge | A tile turned inside a clockwise arrow | Sunny | `art/power-rotate.svg` |
| Stack badge | Two tiles, one on top of the other | Stack badge | `art/power-stack.svg` |
| Bounce badge | A tile beside an up arrow | Bounce badge | `art/power-bounce.svg` |
| Power bar slot | The power's badge, lit or dimmed | The power's colour, or Gray at 40% | — |
| Unknown power | The power's initial | Gray | — |
| Colour marks | Heart, triangle, square, star, sparkle | See [Game colours](#game-colours) | `art/mark-*.svg` |

Every badge is a disc with an Ink rim. Each power icon shows one action done to small 2 × 2 tiles (white, Ink edge, their four cells marked): the tile the power acts on, plus, for stack, the drawn tile laid on top of it. The icons replaced a curved arrow, a plus and a minus, which looked like the inspiring game's and clashed with the legal spot's "+". A new power's icon follows the same rule: the tiles it acts on, one action, no "+".

The **power bar** is a fixed row of the Rotate, Stack and Bounce badges in the turn tray, under Spin. A power is lit (its own colour, full strength) while the drawn tile gives it and it is unused. Otherwise its badge is Gray and dimmed to 40%. The bar is display only: it takes no taps, and powers are still used from the board.

A power cell on a tile draws nothing, the same as a blank cell: a power's badge is never drawn on a tile, drawn or placed. A power tile's splash pops up from the power's cell, spins out to the middle of the table, then shrinks into the power's slot on the bar over about a second, and the slot lights as it lands. A splash that is skipped, fails to draw or never plays (instant play) leaves the slot lit at once.

## Do and don't

| Do | Don't |
| --- | --- |
| Draw every outline and shadow in Ink. | Use soft, blurred shadows or gradients. |
| Keep a mark on every game-colour splat. | Colour a critter with a game colour, or give it a mark. |
| Give each colour one job. | Tint a tile to highlight it; ring it instead. |
| Use one plain sentence per instruction. | Use anything from the physical game: name, art, characters. |

## Logo and app icon

The wordmark is "Blobbity" in Baloo 2 ExtraBold, drawn as outlines, with the first "o" replaced by the Blobbity blob, eyes and all. It was chosen on 2026-12-26.

| Version | Use | Master | PNG |
| --- | --- | --- | --- |
| Full colour | Light grounds: Page, Paper, Sunny | `art/wordmark.svg` | `docs/brand/logo/blobbity-wordmark.png` and `.svg` |
| Reversed | Dark grounds: white letters, teal blob | `art/wordmark-reversed.svg` | `docs/brand/logo/blobbity-wordmark-reversed.png` and `.svg` |
| One colour | One-ink print, stamps, embroidery: all Ink, the blob's eyes cut out | `art/wordmark-mono.svg` | `docs/brand/logo/blobbity-wordmark-mono.png` and `.svg` |

The logo package in `docs/brand/logo/` is what to hand out: each version as SVG, plus a 1600 px PNG with a transparent ground. `export.sh` copies the SVGs there from `art/`. The setup screen's title is the full-colour version.

- **Clear space:** keep a gap of at least half the wordmark's height on every side, free of other type, art and edges.
- **Minimum size:** 120 px wide on screen, or 30 mm in print. Below that the blob's eyes merge, so use the app icon instead.
- **Don't:** stretch it, recolour the blob, set the name in another font, add an outline or shadow, or put the full-colour version on a dark ground.

To change the wordmark, edit `art/wordmark.py`, then run it and `art/export.sh`.

The app icon is the Blobbity blob in Seat 3 teal (`#2ec4b6`), close up, on Sunny. It was chosen on 2026-12-26. Teal is rare among casual and board game icons, which lean yellow and orange. It is gender-neutral, and it stays apart from Seat 1 and Seat 2 for colour-blind players.

| Use | Art | Export |
| --- | --- | --- |
| Every iOS slot, and Android's round and legacy slots | `art/app-icon.svg`: square, opaque, no rounded corners | `Assets/Art/Icons/AppIcon.png`, 1024 × 1024, imported with no alpha |
| Android adaptive foreground | `art/app-icon-foreground.svg`: the blob drawn 0.94 × 72/108 the size; 72/108 frames it like iOS, and 0.94 keeps the eyes' outer edge about 26 dp from centre, inside the 66 dp safe zone | `Assets/Art/Icons/AppIconForeground.png`, 432 × 432 |
| Android adaptive background | `art/app-icon-background.svg`: flat Sunny | `Assets/Art/Icons/AppIconBackground.png`, 432 × 432 |
| Google Play listing | `art/app-icon.svg` | `docs/brand/play-store-icon.png`, 512 × 512 |

To change the icon, edit the SVGs, run `art/export.sh`, then `unity run unity/Blobbity -- -executeMethod AppIcons.Apply` with the Editor closed. The icon SVGs embed `art/splat.svg`'s path, and `export.sh` stops if the two differ. Not set yet: the desktop build's icon, and Android 13's themed monochrome layer, which the Unity version in use (6000.3) has no slot for.

The launch splash is the full-colour wordmark on Page, with no Unity logo, set in Player Settings > Splash Image (`Assets/Art/Resources/Wordmark.png`). The iOS launch screen and the Android 12+ system splash use the same Page colour and, on iOS, the wordmark, so the app opens without a black flash.

## Voice

- Name the seat, then say what to do: "Hand the device to Seat 2, then confirm." Only between human seats; a game with one human never shows it.
- Use one sentence per instruction, and keep it short.
- Use an exclamation mark only for a turn, a claim or a win: "Seat 2’s turn!", "Seat 1 wins!"
- Call the secret cards blobbities, and the game Blobbity.
- Every sentence the player reads lives in `unity/Blobbity/Assets/Resources/Text/en.txt`.

## Sound

Music brief for every track:

- Instrumental only: marimba, ukulele, pizzicato strings, glockenspiel, light brushed drums, soft bass.
- 90–108 BPM, or down to about 80 for a slow track.
- 2–3 minutes: a main part, a contrasting part, then a quieter return.
- Avoid shrill leads, harsh synths and catchy jingle hooks.
- MozartAI ignores its length setting, so ask for the length in the prompt.

Each track is three layers of the same length to the sample, so they play in sync. The music quietly follows the game:

| Layer | File | Instruments | Plays |
| --- | --- | --- | --- |
| Base | `bed.ogg` | bass, ukulele, strings, piano, keys | Always, from the moment the game loads |
| Rhythm | `pulse.ogg` | drums | After the first claim of the game |
| Sparkle | `sparkle.ogg` | marimba, glockenspiel, flute | When any seat is one claim from winning |

- The music starts as soon as the game loads, on the setup screen or the resume choice, with the base layer alone at its normal level. Starting a game keeps the track playing; the other layers come in as earned. Back at setup, after a win or a quit, the base layer starts again.
- At a pass-and-play hand-off only the base layer plays, about 6 dB lower. On a win every layer plays, then the music fades out.
- Layers fade over about 1.5 seconds, by volume only; tempo and pitch never change.
- Tracks play in playlist order with a random 5–13 seconds of silence between them. After 2 minutes with no input the music fades out.
- When the player has other audio playing, such as their own music or a podcast, the game's music fades to silence and only theirs plays; it fades back when theirs stops. This is checked every second. Android cannot tell the player's audio from the game's, so there it is not checked while the game's music or a sound effect sounds, and a track that starts under other audio stays silent until the next one.

| Track | Tempo and key | Length |
| --- | --- | --- |
| Sunny Splats (`sunny-splats`) | 100 BPM, C major | 1:48 |
| Tiptoe Toys (`tiptoe-toys`) | 92 BPM, G major | 2:05 |

To add a song, or swap the whole set:

1. Put `bed.ogg`, `pulse.ogg` and `sparkle.ogg` in `unity/Blobbity/Assets/Audio/Resources/Music/<track>/`.
2. In Unity, select each file and set Load Type to Streaming and Quality to 70% in the Inspector, then select Apply. Don't copy `.meta` files from another track: each one holds its asset's unique GUID.
3. Add `<track>` as a line in `Music/playlist.txt`. The list order is the play order, and it loops. Blank lines and lines starting with `#` are ignored.

To swap the set, edit `playlist.txt`. A missing layer logs an error naming the file.

### Sound effects

Eight short sounds, each with something to see: none for a reshuffle, idle or a menu (bar the sample in the sound settings). Warm, low-mid, round and cartoonish, like bubbles and toys; made with ElevenLabs `eleven_text_to_sound_v3` at prompt influence 0.7, then trimmed, loudness-matched with the claim and win loudest, and encoded with `oggenc -q 5`. The claim and win use only notes shared by C major and G major, the keys of the two tracks.

| Sound | File | Moment | Prompt |
| --- | --- | --- | --- |
| Place | `place.ogg` | A tile placed beside others | "Cartoon bubble pop, soft and round, playful mobile puzzle game UI sound, warm low-mid pitch" (0.6 s) |
| Rotate | `rotate.ogg` | The drawn tile, or a board tile selected for the rotate power, turned a quarter | "Cartoon quick swish, short and soft, playful mobile puzzle game UI turn sound, warm low-mid pitch" (0.5 s) |
| Stack | `stack.ogg` | A tile placed on top of another | "Cartoon soft squishy plop, a round bubble landing on top of another, playful mobile puzzle game UI sound, warm low pitch" (0.6 s) |
| Bounce | `bounce.ogg` | The bounce power lifts a tile | "Cartoon soft springy boing, a round bubble bouncing away, playful mobile puzzle game UI sound, warm low-mid pitch" (0.6 s) |
| Rotate power | `rotate-power.ogg` | The rotate power turns a board tile | "Cartoon wobbly spin, a round bubble twirling around with a soft wobble, playful mobile puzzle game UI sound, warm low-mid pitch" (0.7 s) |
| Claim | `claim.ogg` | A blobbity claimed; several claimed together sound once. Retuned -10 cents | "Warm cartoon marimba chime, three quick rising notes C E G in C major, cheerful mobile puzzle game reward sound, soft and round" (1.0 s) |
| Power reveal | `power-reveal.ogg` | A power tile's splash pops up, one for each splash. Placeholder, redone in #187 | "Cartoon magic sparkle twinkle, a soft quick rising shimmer of tiny chimes, playful mobile puzzle game power-up reveal sound, warm and gentle, not bright" (0.8 s requested, 0.47 s kept; generation `OLctDWnV3xmoGgOg5cZq` in flow `9Wvvf9dRgUHYQ2f7G7Cn`; mean -22 dB; mostly C and G, about 12% off the shared notes, mostly a faint F) |
| Win | `win.ogg` | The game won, in place of the claim | "Playful cartoon victory tune, bouncy pizzicato strings and soft toy horns playing a short happy melody that ends on a warm C major chord, gentle mobile puzzle game win jingle" (3.0 s) |

- Making the power reveal: ElevenLabs `creative_generate_in_flow`, node type `sfx`, `eleven_text_to_sound_v3`, prompt influence 0.7, 2 takes (the first, `ofCW6EVTQUQdy7I7kRcJ`, was mostly C#, so it was dropped). Processing as for the others: `silenceremove` at -50 dB, `areverse`, `silenceremove`, `areverse`; gain to the target mean; 5 ms fade in and 40 ms fade out; `alimiter` at 0.89; `oggenc -q 5`.
- A sound plays as the move it belongs to is shown, so a move sounds once for each player who watches it, and the player's own move sounds as their recap starts. The spin sounds when the table takes it, and the rotate power's turn button sounds it on each tap. A power splash sounds its reveal as it starts, so a tile with two powers sounds two.
- The files live in `unity/Blobbity/Assets/Audio/Resources/Sfx/`. They load fully into memory (Load Type Decompress On Load, Preload Audio Data on) since they are short and overlap. Don't copy `.meta` files from another asset.
- The levels are `SoundSettings`, saved across launches: an overall volume (default 1) for the music and sound effects together, then a volume and a mute for each. The music defaults to 0.5 and the sound effects to 1, so the effects sit above the music.

### Power voice

A friendly voice says a power's name as its splash pops up, so children who cannot read yet learn them. The reveal sounds first and the voice starts with it, overlapping.

| Power | File | Text | Generation |
| --- | --- | --- | --- |
| Rotate | `rotate.ogg` | "[excited] Rotate!" | `SKTWRrAGIHsfQCTWiIR6` (0.81 s) |
| Stack | `stack.ogg` | "[excited] Stack!" | `bFv0cCVTmEGmmFsYSZ6Y` (0.78 s) |
| Bounce | `bounce.ogg` | "[excited] Bounce!" | `pQU0ZKohstkG3AMrFUtI` (0.81 s) |

- The first recordings are placeholders, redone in #187. Made with ElevenLabs `creative_generate_speech`, model `eleven_v4`, 1 take each (26 credits with the power reveal), in the library voice "Monu N - Friendly Kids Storyteller" (`zlvqxeu0WzePzGSt6rzn`), a warm, cheerful, original children's storyteller. "Mister Mouse" and "Lulu Lollipop" were rejected because their descriptions say they resemble known characters.
- Processing as for the effects, each clip cut to start just before its word with ElevenLabs' word timings (0.22 s, 0.14 s and 0.22 s in), then gain to a -19 dB mean, the claim sound's level. Stack and bounce peak slightly above the claim sound (-2.4 and -3.2 dB against -3.1 dB); lower them 2 dB if they sound too loud next to it.
- In an ordinary game a power is named only the first time its splash shows in that game; later splashes sound only the reveal. In the tutorial every splash names its power. A new game, whether started from setup, Play again or Learn to play, forgets which powers were named. A power counts as named only once it has sounded, so one splashed while Sounds is Off is still named the first time it shows after Sounds is turned on.
- The voice is a sound effect: it follows the Sounds volume and mute, there is no separate switch, and it ducks the music like any other effect.
- The files live in `unity/Blobbity/Assets/Audio/Resources/Voice/en/`; the folder name is the language, so a translation can add its own recordings. They load as the effects do.

### Sound settings

- Setup's **Sound** button (beside Rules and Learn to play, in one row under Start) opens the panel, titled Sound, closed by Done. In a game the top-right button reads **Menu** and opens the same panel titled Menu, with Keep playing and Quit game; Quit game asks "Quit this game?" first. A tap on the dim or Escape closes it. A finished game hides Menu, as it hid Quit.
- Four rows: All sound (a slider), then Music and Sounds, each with an On | Off pair like setup's Human | Computer (the current state is solid ink with a paper caption, the other is paper; tapping the current one does nothing) and a slider, then Haptics, an On | Off pair with no slider. Changes apply and save at once; there is no Save button.
- A channel that is Off shows its bar in gray and keeps its level. Moving its slider up turns it on. Dragging a channel's slider to zero turns it Off, as a tap on Off does, and a saved volume of zero opens as Off. Tapping On at zero restores the level the channel had when the panel opened (not one from an earlier opening) or the finger last landed on the slider (so a drag down to zero restores the level from before the drag), or else the channel's default (0.5 for Music, 1 for Sounds), so On is never silent. All sound has no On | Off pair and is unchanged.
- Releasing the Sounds or All sound slider, or turning Sounds on, plays the place sound at the new level. This is the one sound a menu makes.
- Turning Haptics on gives one light tap. Haptics is its own switch: Sounds or All sound at zero does not silence it, and Haptics Off does not silence a sound.
- Sliders are an ink-rimmed pill filled in ink up to a round paper handle: 120 units tall to touch (about 44 pt), handle 100 units.
- While a sound effect plays the music ducks to 70%: down over about 50 ms, back over about 300 ms after the sound ends. A muted sound effect does not duck it.

### Haptics

- A light tap when a tile is placed or stacked, the drawn tile is turned, a board tile is turned for the rotate power, the rotate power turns a board tile, or the bounce power lifts a tile. A stronger tap for a claim, and three long buzzes of about 0.4 s, starting 0.6 s apart, for the win. Each fires with the sound of the same moment (`HapticsPlayer` reads `SfxPlayer.NameFor`), so a move taps once for each player who watches it, several claims from one placement tap once, and a win rolls in place of its claims. Power splashes and menus make no tap, bar the one the Haptics switch gives as it comes on.
- The switch is `Haptics.On`, saved in `PlayerPrefs` as `haptics.on` and on until turned off. Nothing is sent anywhere.
- iPhone: `UIImpactFeedbackGenerator`, light for a light tap and heavy for a strong one, and three system vibrations (`AudioServicesPlaySystemSound(kSystemSoundID_Vibrate)`, about 0.4 s each, fixed) at 0, 600 and 1200 ms (`dispatch_after`) for the win (`Assets/Plugins/iOS/Haptics.mm`). The system's own Haptics setting still applies, and an iPad has no Taptic Engine, so it does nothing there. Android: `Vibrator` with `VibrationEffect.EFFECT_TICK` and `EFFECT_HEAVY_CLICK` from Android 10 (API 29), a 15 ms or 40 ms one-shot from Android 8 (API 26), and a plain 15 ms or 40 ms buzz before that, down to the project's minimum of API 25. The win is three 400 ms full-amplitude buzzes 200 ms apart: `VibrationEffect.createWaveform` from API 26, `vibrate(long[], -1)` before that. The `VIBRATE` permission is a normal one, granted at install with no prompt, added by `Assets/Plugins/Android/BlobbityHaptics.androidlib`. The editor and desktop have no tap.
- Tests swap `Haptics.Device` to see which strength fired without hardware.

### About

- A plain paper **About** button sits in the top-right corner of the setup panel, beside the wordmark, 120 units tall. It opens a panel over a dimmed screen: the app name and version (`Application.version`), who made the game, the Baloo 2 font notice (SIL Open Font License 1.1; the full text ships in `Resources/Fonts/OFL.txt`), a **Privacy policy** button and Close, each 120 units tall. Privacy policy opens the published policy in the browser. Close, a tap on the dim, or Escape closes it.
- There is no music or sound-effect credit line: neither service asks for one on a paid plan. The terms and the plans the assets were made under are recorded in `docs/licences/`.

### Debug

- Development builds only (`Debug.isDebugBuild`, so never a store build): a plain paper **Debug** button in the top-left corner of the setup panel, mirroring About, opens a menu over a dimmed screen listing the debug screens, with Back. For now the one screen is **Haptics**, a button each for Light, Strong and Win that fires that tap on the device at once, whatever the Haptics switch says, with Back to the menu. A tap on the dim or Escape closes it. Store screenshots (`CaptureTour`) hide the button.

## Originality

Non-negotiable 4 in `AGENTS.md`: nothing from the physical game that inspired the rules ships in the repo or the player. That covers:

- its name, logo and wordmark;
- its farm characters, or anything that resembles them;
- photographs or scans of its cards, tiles or box;
- its card layouts, colour scheme and trade dress.

All art is drawn for this project in `art/`.

## Art pipeline

1. Draw or edit the SVG in `art/`.
2. Run `art/export.sh` (needs `rsvg-convert`) to write the PNG sprites into `unity/Blobbity/Assets/Art/Resources/`.
3. Commit the SVG and the PNGs together.
4. `art/fonts/instance.py` cuts the fixed Baloo 2 weights the player loads: Regular, SemiBold and ExtraBold. For another Baloo 2 weight, add it to the script's weight list, then run it. A different font, such as Atkinson Hyperlegible Next, needs its own step in the script before the player can load it.
5. After a colour change, update this guide, `SplatPalette.cs` and the board, then run `python3 docs/brand/build-board.py` and `python3 docs/brand/check.py`.
