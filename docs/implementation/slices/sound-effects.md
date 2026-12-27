# Slice plan — Sound effects

## Strategic source

- **Active build pack:** The POC pack. This is player polish, tracked in #134.
- **Human approval:** Delegated for #134: seven sounds, one per moment that has something to see; one overall volume over the music and the effects; the settings screen (#135) comes later. The maintainer confirms at PR review.
- **Final acceptance advanced:** None directly. Existing criteria must stay green.

## Outcome

The game makes a short sound for each thing it shows.
- Place, stack (a tile placed on top), rotate (the drawn tile's quarter-turn), rotate power, bounce, claim and win. Several claims from one placement sound once, and a winning placement sounds the win only.
- A power splash, a reshuffle, idle and the menus are silent.
- The music ducks to about 70% while a sound effect plays (50 ms in, 300 ms out).
- Overall, music and sound-effect levels exist in code and are saved across launches. There is no screen for them yet.

## Why this slice is next

Music is in. The moves of the game still make no sound, and a move that makes none feels unfinished to a child.

## Scope

### In scope

- `SfxPlayer` on the Table object beside `MusicPlayer`, and the seven clips in `Resources/Sfx/`.
- `RecapPlayer.RecapItemStarted` and `TableSession.QuarterTurnsChanged`, the two triggers.
- `SoundSettings`: overall volume (`AudioListener.volume`), music volume and mute, sound-effect volume and mute, in `PlayerPrefs`. It replaces `MusicPlayer.MasterVolume` and `Muted`.
- The music's duck under an effect, and the Android other-audio gate counting our own effects.
- The effects in the brand guide's Sound section.

### Out of scope

- The settings screen (#135).
- Sounds for the power splash, reshuffles, menus or taps.
- Any Rules or App change.

## Strategic traceability

| Strategic requirement or criterion | How this slice advances it |
| --- | --- |
| Non-negotiable 1 | The player only; Rules and App are unchanged. |
| Non-negotiable 4 | The sounds are generated for this project. |

## Gates and dependencies

### Hard gates

- None.

### Sequencing recommendations

- Settings and the duck first, then the triggers, then the tests for each moment, then a listen on a phone.

## Architecture and contracts

- **One trigger per moment.** The App's recap holds what a human has not yet seen, and the acting player's own move is in it, replayed by `RecapPlayer`. So a move sounds as its recap item starts, for the acting player, an AI turn and the next human alike, and nowhere else. The one sound outside the recap is the spin, which is not a game event: it sounds when `TableSession.SetQuarterTurns` changes the table's turn. A refused action leaves no recap item and changes no turn, so it is silent.
- **Public contracts:** `SoundSettings.OverallVolume`, `MusicVolume`, `MusicMuted`, `SfxVolume` and `SfxMuted` for #135.
- **Data and migration considerations:** none.

## High-level approach

`SfxPlayer.NameFor` maps a recap item to a sound as a pure function; the `MonoBehaviour` plays it on a small pool of sources. The overall volume is `AudioListener.volume`, so neither player scales by it. `MusicPlayer.SfxStarted` ducks the music and marks our own audio as sounding for the Android gate.

## Verification

- `dotnet test rules/Blobbity.Rules.sln --configuration Release`
- `dotnet test app/Blobbity.App.sln --configuration Release`
- `unity test unity/Blobbity --mode PlayMode` on freshly built Release DLLs.
- Device checks, by the maintainer:
  - iPhone: with the silent switch on, no sound effect or music plays; with it off, both do. Sound effects use the same audio session as the music, which mixes with other audio.
  - Phone speaker: the effects are clear and louder than the music, and the claim and win do not clash with either track's key.
  - Android: start a game with a music app playing; the game's music stays silent, and an effect in the gap between tracks does not silence the next track.
  - Android: an effect that ends within a second of a track starting does not silence that track.
  - Spam the Spin button and tap through a long recap: the sounds overlap without a click or a cut.

## Risks and stop conditions

- Skipping through a recap starts the next item's sound while the last still plays. This is left as is.
- The strip's Turn button, which previews a rotate power's amount, is view-only and makes no sound.
- The Android gate is unproven on a device. It now treats a sounding effect as unknown, as it does the music.

## Execution issues

Tracked in #134.

## Delivery shape

- **Topology:** Direct PRs to `main`.
- **Human merge gate:** Only the human may physically merge any PR whose base is `main`. Agents must stop when it is ready.

### Direct PRs

- **Branch:** `feat/sound-effects`, cut from `origin/main`.

## Delivery record

Complete once when the final PR is ready for human merge. Do not use this section for WIP status.

- **Outcome:** PR #161. Seven sound effects play as each move shows, the music dips under them, and `SoundSettings` saves overall, music and sound-effect levels for #135.
- **Verification:** `dotnet test` Rules 243 and App 94 passed; Unity PlayMode passed with 0 failures (CaptureTour skipped). Device checks are listed above.
- **Deviations:** none.
- **Unresolved gates or risks:** the device checks above.
- **Refactor and handoff receipt:** In the PR body and on issue #134.
- **Final PR:** see the PR linked from issue #134.
