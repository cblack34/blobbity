# Store privacy answers

Copy these into the consoles by hand. Policy URL for both: <https://cblack34.github.io/blobbity-site/privacy.html>.

The game has no network code. Checked on 2026-12-28:

- No `UnityWebRequest`, `WWW`, `HttpClient`, `Socket`, `Application.OpenURL` or `System.Net` in `unity/Blobbity/Assets` or `packages/`.
- `com.unity.modules.unityanalytics` removed from `Packages/manifest.json`; `ProjectSettings/UnityConnectSettings.asset` has analytics, crash reporting, performance reporting, insights, ads and purchasing off; `submitAnalytics` is 0 in `ProjectSettings.asset`.
- No other package in `manifest.json` collects or sends data; `ForceInternetPermission` is 0.
- The only `Application.OpenURL` will be the About screen's user-tapped link to the policy page, which sends no app data. It arrives with #212; the policy link is not in the app until then, so recheck this list and the link after #212 merges.
- Local storage is only `PlayerPrefs` (volume, computer level) and `game.txt` / `stats.txt` under `Application.persistentDataPath`. No `allowBackup` setting or custom `AndroidManifest.xml` exists, so Android Auto Backup is at its default (on), and iOS device and iCloud backups include the same files. The app never transmits them; the phone's own backup, under the player's own Apple or Google account, may copy them. The developer never receives that copy. Backups stay on.

## Apple: App Privacy

| Question | Answer | Why |
| --- | --- | --- |
| Do you or your third-party partners collect data from this app? | No, we do not collect data from this app | The checks above found no network path. Apple: "Collect" refers to transmitting data off the device in a way that allows you and/or your third-party partners to access it ([App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/)). A system backup under the player's own account is not that. |
| Resulting label | Data Not Collected | Follows from the answer above. |
| Tracking | Does not track | No analytics, ads or identifiers. |
| Privacy Policy URL | the URL above | |

## Google Play: Data safety

| Question | Answer | Why |
| --- | --- | --- |
| Does your app collect or share any of the required user data types? | No | No network code or data-collecting SDK. Google: "Collect" means transmitting data from your app off a user's device ([Data safety help](https://support.google.com/googleplay/android-developer/answer/10787469)). That page does not mention Android Auto Backup, so confirm Google's wording when filling in the form. |
| Is all of the user data collected by your app encrypted in transit? | Not applicable (no data collected) | The form skips it when nothing is collected. |
| Do you provide a way for users to request that their data be deleted? | Not applicable (no data collected) | No accounts. Uninstalling removes the saves from the device; a system backup under the player's own account may keep a copy until they delete it there. |
| Account creation | The app does not allow account creation | There are no accounts. |
| Data deletion URL | Not required | No accounts. |
| Privacy policy URL | the URL above | |
