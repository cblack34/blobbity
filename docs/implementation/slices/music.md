# Slice plan — Background music

## Strategic source

- **Active build pack:** The POC pack. This is player polish, tracked in #133.
- **Human approval:** Approved in session on 2026-12-26: two layered tracks that follow the game, quiet by default, played from a playlist file.
- **Final acceptance advanced:** None directly. Existing criteria must stay green.

## Outcome

The game plays background music from the moment it loads, the bed alone on the setup and resume screens, and it heats up as a game goes.
- Each track is three layers (bed, pulse, sparkle) that start together and stay in sync. The bed always plays, the pulse joins after the first claim, and the sparkle joins when any seat is one claim from winning.
- At a pass-and-play hand-off only the bed plays, about 6 dB lower. A win plays every layer, then fades out.
- Tracks play in the order of `Music/playlist.txt`, looping, with a random 5–13 seconds of silence between them.
- The music is quiet by default and fades out after 2 minutes with no input.
- When the player has other audio playing, such as their own music or a podcast, the game's music fades to silence and only theirs plays. iOS asks `AVAudioSession.secondaryAudioShouldBeSilencedHint` through a small native plugin every second. Android asks `AudioManager.isMusicActive()` every second while the game's music is silent, and once more just before a track starts, since it also counts the game's own; a track that starts under other audio stays silent to its end. The music's layers, timing and sync run on underneath. Sound effects (#134) are not gated.
- Adding a song is a folder of three `.ogg` files and one line in the playlist; swapping the set is editing that file.

## Why this slice is next

The game has no sound. Music is the cheapest way to make it feel finished, and the layers give the player a sense of how close the game is to ending.

## Scope

### In scope

- `MusicMix` (which layers a snapshot calls for), `Playlist` (the file's parser) and `MusicPlayer` (sources, fades, track order, idle).
- Three events on `TableSession` (`GameStarted`, `SnapshotRendered`, `SetupShown`) for the player to follow.
- The two tracks, their import settings, and the playlist file.
- A hook for the settings screen: a master volume and a mute.
- `OtherAudio` (the iOS plugin `Plugins/iOS/OtherAudio.mm` and the Android call) and `MusicPlayer`'s gate that keeps the music out of the player's other audio.
- A "Sound" section in the brand guide.

### Out of scope

- Sound effects (#134) and the settings screen (#135), including saving the volume.
- More tracks, and any date-based or seasonal choice of playlist.
- Any Rules or App change.

## Strategic traceability

| Strategic requirement or criterion | How this slice advances it |
| --- | --- |
| Non-negotiable 1 | The player only; Rules and App are unchanged. |
| Non-negotiable 4 | The music is original, made for this project. |

## Gates and dependencies

### Hard gates

- None.

### Sequencing recommendations

- The pure mix and playlist first, then the player, then the hook-up, then the import settings and a listen on a phone.

## Architecture and contracts

- **Affected seams:** Unity player only. `TableSession` gains `GameStarted`, `SnapshotRendered` and `SetupShown`; `MusicPlayer` sits beside it on the scene's Table object and subscribes.
- **Public contracts:** `MusicPlayer.MasterVolume` and `Muted` for #135 (superseded by `SoundSettings`; see Amendments).
- **Data and migration considerations:** none.

## High-level approach

Keep the choice of layers a pure function of the snapshot, and the `MonoBehaviour` thin. All three layers of a track run all the time, started together with `PlayScheduled`; the layers not yet earned sit at volume 0. The clips stream from disk, since the tracks are long.

## Verification

- `dotnet test rules/Blobbity.Rules.sln --configuration Release`
- `dotnet test app/Blobbity.App.sln --configuration Release`
- `unity test unity/Blobbity --mode PlayMode` on freshly copied Release DLLs.
- The maintainer's listen on a phone speaker: the silent switch, the user's own music, and the layers coming in. Verified on the maintainer's iPhone at 33f2aaf; not yet on Android.
- Device check with other audio: on iOS, start Apple Music or a podcast first, then open the game (it should stay silent), then start the audio mid-game (it should fade out in about a second) and stop it (it should fade back). Verified on the maintainer's iPhone at 33f2aaf. On Android, the same with a music app, where the change takes effect at the next track; not yet checked on a device.

## Risks and stop conditions

- Stop if the layers drift apart on a device.
- iOS `Mute Other Audio Sources` is documented as unreliable in some Unity versions; check on a device that the player's own music keeps playing.
- The other-audio check is unproven on Android. iOS only reports other apps' non-mixable audio (Apple Music, Spotify and podcasts do; a mixable app does not). On Android, `isMusicActive()` may briefly still count the game's own music just after `Stop()`, which would silence the next game's first track.

## Execution issues

Tracked in #133.

## Delivery shape

- **Topology:** Direct PRs to `main`.
- **Human merge gate:** Only the human may physically merge any PR whose base is `main`. Agents must stop when it is ready.

### Direct PRs

- **Branch:** `feat/layered-music`, cut from `origin/main` at `c09a855`.

## Amendments

- **2026-12-27:** `MusicPlayer.MasterVolume`, `Muted` and `DefaultMasterVolume` became `SoundSettings` (overall, music and sound-effect levels), and sound effects (#134) are counted as the game's own audio by the Android check. See `sound-effects.md`.
- **2026-12-26:** the track list is a data file, `Music/playlist.txt`, not code, so songs can be added or swapped without a C# change.

## Delivery record

Complete once when the final PR is ready for human merge. Do not use this section for WIP status.

- **Outcome:** The player plays the playlist's tracks as described above. `MusicMix.For(snapshot)` picks the layers, `MusicPlayer` runs three scheduled streaming sources and the fades, and the settings hook is `MasterVolume` (default 0.5) and `Muted`, since moved to `SoundSettings` (see Amendments).
- **Verification:** Rules 243, App 85, and `unity test unity/Blobbity --mode PlayMode` 127 passed, 0 failed, 16 capture-tour tests skipped as before. The new tests cover the mix and its sparkle threshold, the playlist parser, the missing-layer error, the import settings, three synced sources playing, the gap between tracks and the playlist wrap, the fades, the idle fade and presses as input, a win in the gap, during the start lead, after the idle fade and across a track boundary, stopping the music at the setup screen and after a win or an ended game, and keeping out of other audio (silent at game start, fading back when it stops, fading out when it starts mid-track, layers still earned underneath, Android's last answer holding while the music sounds, and other audio that starts just before a track still muting it).
- **Deviations:** none.
- **Unresolved gates or risks:** Sync after a pause, the silent switch, the phone speaker and the other-audio check were verified on the maintainer's iPhone at 33f2aaf. Nothing is verified on an Android device yet.
- **Refactor and handoff receipt:** In the PR body and on issue #133.
- **Final PR:** see the PR linked from issue #133.
