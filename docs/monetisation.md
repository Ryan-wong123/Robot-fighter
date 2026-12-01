# Monetisation setup

For the release declarations, use the [Play Console worksheet](play_store_declarations.md) with the actual Android build and SDK configuration.

M5-01 adds the ad service and an opt-in Android integration test. The Editor uses a fake. M5-04 adds Ad Privacy. M5-02 adds the Results-screen bonus button and interstitial cap.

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
- **Normal launch:** Move the local test and gameplay JSON files and their generated `.meta` files out of Assets, then rebuild and launch from Boot. Verify you can start and finish a match without any ad appearing.

## M5-04 Ad Privacy

The game collects a local choice, without a birth date. Players can continue without ads. An adult can confirm they are 18 or older and then separately allow personalized ads. The choice is stored with the existing save. Usage Analytics has its own opt-in in Settings. Before launch, verify the final privacy notice and any required consent platform for the intended audiences and networks. [LevelPlay consent documentation](https://docs.unity.com/grow/levelplay/platform/legal-resources/ironsource-gdpr-compliance)

### Verify in Unity

1. Use a fresh test save and open **Boot**. Confirm **Ad Privacy** opens first and **Play without ads** goes to the main menu. Restart and confirm the choice persists.
2. Open **Settings → Ad Privacy**. Confirm **I am 18 or older** opens a separate opt-in step. Choose **Allow personalized ads**, restart, and confirm the prompt stays closed.
3. Reopen **Settings → Ad Privacy**, choose **Play without ads**, and restart. Confirm normal play remains available. The EditMode tests verify that the gate blocks ad operations before opt-in and again after withdrawal.
4. Run **ConsentServiceTests** and **SaveServiceTests** in EditMode. See the M5-02 gameplay ad setup below to verify delivery.

## M5-03 Google Play purchases

Open **Boot → Settings → Shop**. The two product definitions live under `Assets/_Project/Resources/StoreProducts`.

| Google Play product ID | Type | Delivery |
| --- | --- | --- |
| `coins_100` | Consumable one-time product | Credits 100 coins once for each verified purchase. |
| `remove_ads` | Non-consumable one-time product | Disables automatic interstitials. Optional rewarded ads still require ad consent. |

Set prices in Play Console. The Android shop displays the price returned by Google Play. The Editor shop uses a local fake and writes to the Editor save.

### Set up an Android test

1. Create and activate the two one-time products in the Play Console app that matches Unity's Android package name. Use the IDs above. Leave multi-quantity purchases disabled for these products. Set prices and make the products available to your test account. [Google Play one-time products](https://developer.android.com/google/play/billing/one-time-products)
2. Copy the app's **Google Play billing public key** (Base64 RSA verification key) into `Assets/_Project/Resources/GooglePlayBilling.local.txt` as plain text. Git ignores the file and its Unity metadata. This public key is bundled in Android builds. Keep service-account credentials and signing keys outside Assets.
3. Upload a signed AAB to a Play test track, enroll the Google account as a license tester, and install from Google Play with that account. Use Play's test payment methods. [Google Play Billing testing](https://developer.android.com/google/play/billing/test)

### Verify purchases and restore

- **Editor:** Open **Settings → Shop**. Buy **100 Coins**, confirm the balance increases by 100, buy **Remove Ads**, and confirm it displays **Owned**. Restart and confirm both values persist. Run `PurchaseServiceTests` in EditMode against a temporary save.
- **Android:** Confirm both products show local currency prices. Cancel a test purchase and confirm no benefit is delivered. Complete one coin purchase and confirm exactly 100 coins are delivered. Restart and run **Restore Purchases**. The consumed pack should add no coins.
- Buy **Remove Ads**, then reinstall with the same Play account and use **Restore Purchases** on a fresh local save. Confirm it returns to **Owned**. A restored coin purchase that was already consumed does not recreate a lost local coin balance.
- Receipt signature and app/product checks run locally before confirmation. A tamper-resistant cross-device wallet and refund reconciliation require store-backed entitlement and transaction tracking before a paid launch. [Unity IAP receipt validation](https://docs.unity.com/en-us/iap/receipt-validation)

## M5-06 Usage analytics and crash reporting

Usage analytics are off by default and independent of Ad Privacy. In **Boot → Settings → Usage Analytics**, an adult can allow analytics or turn them off. The saved choice controls the Unity Analytics SDK. Withdrawal stops new event collection immediately.

### Set up Unity Cloud

1. Link this project to your Unity Cloud project. In the Dashboard, enable Analytics in the environment you use to test. Create and enable the following events in **Analytics → Event Manager**. Set all listed parameters to **String**. [Create custom events](https://docs.unity.com/en-us/analytics/events/custom-event)

   | Event | Parameters |
   | --- | --- |
   | `wb_match_started` | `matchMode`, `arenaId` |
   | `wb_match_completed` | `matchMode`, `arenaId`, `matchOutcome` |

   `matchMode` is `quick_fight`, `arcade`, or `versus`. `arenaId` is the scene identifier. `matchOutcome` is `win`, `loss`, or `draw`. The app sends no player-entered text or receipt data in these custom events. Unity may send its standard events and SDK metadata when collection is enabled.

2. Enable **Diagnostics Data** for the Android test build under **File → Build Profiles → Diagnostics**. The repository defaults to Diagnostics off. Unity 6.3 Diagnostics collects native crashes, exceptions, and ANRs at the build level. The in-game analytics toggle controls Unity Analytics only. Review the build setting and disclosures before enabling Diagnostics for distribution. [Unity Diagnostics build settings](https://docs.unity.com/en-us/cloud/developer-data/configure-diagnostics-editor)

### Verify

1. In Unity, open the Analytics Debug Panel and start from Boot with a test save. Start and finish a match with **Usage Analytics** off. No Wobble Brawl match events should be recorded.
2. Opt in, wait for the Debug Panel to show Analytics is active, and play a full match. Expect one `wb_match_started` and one `wb_match_completed`. Quit a second match early and expect its start event only. Restart to check persistence. Turn analytics off and confirm subsequent matches produce no events. [Unity Analytics Debug Panel](https://docs.unity.com/en-us/analytics/sdks-and-apis/debugging)
3. On an Android development build with Diagnostics enabled, add the build define `WOBBLE_DIAGNOSTICS_TEST` and use **Settings → Usage Analytics → Log test exception**. Look for **Wobble Brawl diagnostics test exception** in the Unity Dashboard Diagnostics issues. Omit the define from distributed builds. This probe tests exception delivery without terminating the app. [Unity project Diagnostics](https://docs.unity.com/en-us/cloud/developer-data-framework/project-diagnostics)
4. Run `MatchTelemetryTests` and `SaveServiceTests` in EditMode.

## M5-02 Ads on the Results screen

With ads allowed, **Watch ad · Double coins** appears on a completed match's Results screen. Following reward confirmation, it adds a bonus equal to the coins actually awarded for that match. Closing a video is separate from reward confirmation. A late confirmation can still credit the original match after leaving Results. If a confirmed reward cannot be saved, the Results screen offers a save retry without another ad.

Automatic interstitials are eligible after **three eligible Results visits**, with **at least 120 seconds between attempts**. The cap is stored in the save. An eligible ad can show three seconds after Results opens, provided it is ready at that check. Leaving before the check, requesting the bonus first, opting out, or owning Remove Ads skips the interstitial. Rematch and Main Menu stay available while an ad is loading. They are disabled only for an accepted fullscreen ad until it closes or fails.

### Set up Android gameplay ads

1. In the Android LevelPlay app, create a Rewarded placement named `results_double_coins` and an Interstitial placement named `results_interstitial`. Assign them to the corresponding units configured for Unity Ads and enable test delivery for the device. [LevelPlay rewarded placements](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/migrate-rewarded-ad-unit-api)
2. Copy the same three-field JSON template from M5-01 into `Assets/_Project/Resources/LevelPlayGameplay.local.json` with the Android App Key and Ad Unit IDs. The file and its Unity metadata are ignored by Git. Those client identifiers are included in the build. Keep dashboard credentials and secrets out of Assets.
3. For the gameplay run, move `LevelPlayTest.local.json` and its meta out of Assets. That separate diagnostic config launches the SDK suite and takes precedence over the gameplay path in development builds. Gameplay ads require the local config and an adult opt-in in Ad Privacy.

### Verify

- **Editor:** Opt in in **Settings → Ad Privacy**, then finish a match. Click the bonus button and check the balance increases by the match's displayed coin award exactly once. The Editor adapter completes the ad immediately.
- **Editor tests:** Run `ResultsAdTests` and `AdServiceTests`. They cover late and duplicated reward callbacks, leaving Results early, the persistent interstitial cap, Remove Ads, and unavailable ads.
- **Android:** Complete the rewarded test video once and skip another before earning the reward. Verify the completed video grants one bonus and the skipped one grants zero. Verify purchase or restore of Remove Ads still permits the optional rewarded ad.
- **Android:** On an eligible third Results visit, wait on Results. Verify an available interstitial appears only there. Repeat inside the 120-second interval and leave Results early on another eligible match. Check that no interstitial appears during the next round. Test with ads declined and with no ad available.
