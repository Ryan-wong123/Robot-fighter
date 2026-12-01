# Monetisation setup

M5-01 adds the ad service and an opt-in Android integration test. The Editor uses a fake. The game has no ad buttons at this stage. M5-04 adds the game’s Ad Privacy screen and consent gate. M5-02 adds the gameplay-facing placements and frequency cap.

## M5-01 LevelPlay dashboard and Unity setup

1. Set the final Android package name in **Edit → Project Settings → Player → Android → Other Settings → Identification → Package Name**. Register the same package name as an Android app in the LevelPlay dashboard.
2. Create one **Rewarded** and one **Interstitial** ad unit for that app. Copy the Android LevelPlay **App Key** and the two **Ad Unit IDs**.
3. Connect **Unity Ads** in LevelPlay's network setup and enable it on both ad units. Use automated setup if available. For manual setup, enter the Android Unity Ads Game ID and bidding placement IDs in the dashboard. Those identifiers serve a separate purpose from the LevelPlay IDs in step 2. Enable test delivery for your device before running ads. [Unity Ads network setup](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/unity-ads)
4. Open Unity and let Package Manager resolve **Ads Mediation 9.6.0**. If prompted, import Mobile Dependency Resolver. Open **Ads Mediation → Network Manager** and confirm the Unity Ads adapter is installed. [Unity package integration](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/package-integration)

## Local Android test configuration

Create `Assets/_Project/Resources/LevelPlayTest.local.json` with the three values from step 2. Git ignores the file and its Unity metadata. The IDs are client identifiers and are included in the development build. Keep dashboard credentials, API secrets, and account tokens outside the Unity project.

```json
{
  "appKey": "YOUR_ANDROID_LEVELPLAY_APP_KEY",
  "rewardedAdUnitId": "YOUR_LEVELPLAY_REWARDED_AD_UNIT_ID",
  "interstitialAdUnitId": "YOUR_LEVELPLAY_INTERSTITIAL_AD_UNIT_ID"
}
```

Moving the file out of Assets disables the test entry point. Release builds reject the test file.

## Verification

- **Editor:** Open **Window → General → Test Runner → EditMode** and run **AdServiceTests**. Expect three passes covering selection of the fake, the rewarded completion callback, and interstitial close without a reward. To run the same project verifier, close Unity, set `UNITY_PATH` to the installed `Unity.exe`, and run `python Tools/tasks/tick_tasks.py --complete M5-01` from the repository root.
- **Android:** In **File → Build Profiles**, select Android and tick **Development Build**. Build and Run on a test phone. With the local config present, the LevelPlay suite should open once after launch. It uses portrait orientation. Select **Unity Ads**, then load and show one rewarded and one interstitial test ad. Confirm the rewarded test completes and the interstitial closes cleanly. This checks the installed adapter and dashboard configuration using the SDK's own suite. [LevelPlay integration test suite](https://docs.unity.com/grow/levelplay/sdk/unity/integration-test-suite)
- **Normal launch:** Move the JSON and its generated `.meta` out of Assets, rebuild, and launch from Boot. Verify you can start and finish a match without any ad appearing.

## M5-04 Ad Privacy

The game collects a local choice, without a birth date. Players can continue without ads. An adult can confirm they are 18 or older and then separately allow personalized ads. The choice is stored with the existing save. Analytics remain disabled. Before launch, verify the final privacy notice and any required consent platform for the intended audiences and networks. [LevelPlay consent documentation](https://docs.unity.com/grow/levelplay/platform/legal-resources/ironsource-gdpr-compliance)

### Verify in Unity

1. Use a fresh test save and open **Boot**. Confirm **Ad Privacy** opens first and **Play without ads** goes to the main menu. Restart and confirm the choice persists.
2. Open **Settings → Ad Privacy**. Confirm **I am 18 or older** opens a separate opt-in step. Choose **Allow personalized ads**, restart, and confirm the prompt stays closed.
3. Reopen **Settings → Ad Privacy**, choose **Play without ads**, and restart. Confirm normal play remains available. The EditMode tests verify that the gate blocks ad operations before opt-in and again after withdrawal.
4. Run **ConsentServiceTests** and **SaveServiceTests** in EditMode. M5-02 will provide the gameplay buttons for testing actual ad delivery.
