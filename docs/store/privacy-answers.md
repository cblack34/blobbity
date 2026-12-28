# Store privacy answers

Copy these into the consoles by hand. Policy URL for both: <https://cblack34.github.io/blobbity-site/privacy.html>.

The game has no network code. Checked on 2026-12-28:

- No `UnityWebRequest`, `WWW`, `HttpClient`, `Socket`, `Application.OpenURL` or `System.Net` in `unity/Blobbity/Assets` or `packages/`.
- `com.unity.modules.unityanalytics` removed from `Packages/manifest.json`; `ProjectSettings/UnityConnectSettings.asset` has analytics, crash reporting, performance reporting, insights, ads and purchasing off; `submitAnalytics` is 0 in `ProjectSettings.asset`.
- No other package in `manifest.json` collects or sends data; `ForceInternetPermission` is 0.
- Local storage is only `PlayerPrefs` (volume, computer level) and `game.txt` / `stats.txt` under `Application.persistentDataPath`.

## Apple: App Privacy

| Question | Answer | Why |
| --- | --- | --- |
| Do you or your third-party partners collect data from this app? | No, we do not collect data from this app | The checks above found no network path. |
| Resulting label | Data Not Collected | Follows from the answer above. |
| Tracking | Does not track | No analytics, ads or identifiers. |
| Privacy Policy URL | the URL above | |

## Google Play: Data safety

| Question | Answer | Why |
| --- | --- | --- |
| Does your app collect or share any of the required user data types? | No | No network code or data-collecting SDK. |
| Is all of the user data collected by your app encrypted in transit? | Not applicable (no data collected) | The form skips it when nothing is collected. |
| Do you provide a way for users to request that their data be deleted? | Not applicable (no data collected) | No accounts. Uninstalling removes the on-device saves. |
| Account creation | The app does not allow account creation | There are no accounts. |
| Data deletion URL | Not required | No accounts. |
| Privacy policy URL | the URL above | |
