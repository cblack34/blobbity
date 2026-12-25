# Blobbity

Place tiles. Claim the shape.

The active strategic pack starts at [`docs/build-brief.md`](docs/build-brief.md). Agent instructions are in [`AGENTS.md`](AGENTS.md).

Source photographs of the physical game are not stored in this repository. Schematic stand-ins live in [`docs/diagrams/`](docs/diagrams/).

## Building for iPhone

The repo leaves the Apple signing team blank, so each machine sets its own. In Unity, open **Settings → External Tools → Xcode Default Settings**, turn on **Automatically Sign**, and enter your **Signing Team ID**. Your Team ID is on the Membership page at <https://developer.apple.com/account>.

Then switch the platform to iOS in **File → Build Profiles** and build to `unity/Blobbity/Build Profiles/iOS/Build`. The generated Xcode project signs automatically.

## Retaking the captures

After a visible change, retake every capture in `unity/Blobbity/Assets/Captures/` with the Unity Editor closed. The Release build copies the current Rules and App DLLs into the Unity package, which needs them:

```bash
dotnet build app/Blobbity.App.sln --configuration Release
unity test unity/Blobbity --mode PlayMode --filter CaptureTour
```

The tour is opt-in, so normal test runs skip it. Commit the PNGs that changed.
