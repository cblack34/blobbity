# Slice plan — Sound settings

## Strategic source

- **Active build pack:** The POC pack. This is player polish, tracked in #135.
- **Human approval:** Delegated for #135. The maintainer chose: a Sound button on setup, and the in-game Quit button becomes Menu, which holds the same sound rows plus Keep playing and Quit game. The maintainer confirms at PR review.
- **Final acceptance advanced:** None directly. Existing criteria must stay green.

## Outcome

The player sets how loud the game is, from setup or mid-game, and hears the result.
- An overall volume, then the music and the sound effects, each with an On | Off pair and a volume. Changes apply and save at once.
- A channel that is Off shows a gray bar and keeps its level. Moving its slider turns it on.
- Releasing the Sounds (or All sound) slider, or turning Sounds on, plays the place sound at the new level.
- Setup gets a Sound button. A game's Quit button becomes Menu, which opens the same panel with Keep playing and Quit game. Quit game still asks "Quit this game?".

## Scope

### In scope

- `SoundPanel`, `ReleaseRelay`, `Ui.Slider`, `Ui.Choice` (moved from setup), the Sound button, the Menu button, the text keys, play-mode tests and captures, the brand guide's Sound section.

### Out of scope

- A language choice, music track choice, or any other setting.
- Changes to `SoundSettings`, Rules or App.

## Strategic traceability

| Strategic requirement or criterion | How this slice advances it |
| --- | --- |
| Non-negotiable 1 | The player only; Rules and App are unchanged. |

## Architecture and contracts

- **Public contracts:** none. `SoundPanel` sits over both screens beside `RulesDeck`, owned by `TableView`. `SfxPlayer` plays the sample when the panel asks.
- **Data and migration considerations:** none; the levels are the saved `SoundSettings`.

## Verification

- `dotnet test rules/Blobbity.Rules.sln --configuration Release`
- `dotnet test app/Blobbity.App.sln --configuration Release`
- `unity test unity/Blobbity --mode PlayMode` on freshly built Release DLLs; `--filter CaptureTour` retakes `menu.png`, `setup-sound.png` and the captures the Menu button changed.
- Device checks, by the maintainer:
  - Sliders drag smoothly with a thumb and a tap on the track jumps the handle; the handle is easy to grab.
  - Sounds slider: lift your finger and hear the place sound at the new level; at 0 it is silent and the button reads Off or the bar is empty.
  - Turn Music Off during a game: the music stops; move its slider and it returns, button reads On.
  - All sound lowered to half: music and effects both drop.
  - Quit and reopen the app: the levels are as left.
  - Setup, then Sound, then Done; a tap outside the panel; Android Back all close it.
  - In a game: Menu, Keep playing; Menu, Quit game, Keep playing; Menu, Quit game, Quit returns to setup.

## Risks and stop conditions

- Each slider move saves to `PlayerPrefs` (`SoundSettings` saves on every set), so a drag writes many times. If a device shows a hitch, save when the finger lifts instead.
- The music is silent on setup, so the Music slider there is heard only in the next game.
- Menu is hidden once a game is won or ended, as Quit was, so sound can be changed from setup only after that.

## Delivery shape

- **Topology:** Direct PRs to `main`.
- **Human merge gate:** Only the human may physically merge any PR whose base is `main`. Agents must stop when it is ready.

### Direct PRs

- **Branch:** `feat/sound-settings`, cut from `origin/main`.

## Delivery record

Complete once when the final PR is ready for human merge.

- **Outcome:** see the PR linked from #135.
