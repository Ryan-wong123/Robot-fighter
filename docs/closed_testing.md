# M5-09 Closed test on Google Play

**Status:** Preparation only. No build has been uploaded, no testers have been invited, and the test window has not started.

Use the closed test to verify actual Play installs and collect feedback on the Android release candidate. The tracker requires [Results ads, purchases, and the low-end performance pass](task.md) before M5-09 is marked complete. Use a development build and, where useful, an internal Play test to collect the earlier verification for those prerequisites. [Google Play testing tracks](https://support.google.com/googleplay/android-developer/answer/9845334)

## Prepare the Play build

1. Confirm the app's final Android package name before the first upload. The repository currently has no explicit Android application ID. Use the same ID in Unity, Play Console, LevelPlay, and billing. Set a version code higher than any previous upload under that ID.
2. Resolve the audience and finish the applicable App content and listing setup. Use the [declarations worksheet](play_store_declarations.md) and [store listing guide](store_listing.md). Check the Dashboard for any remaining app setup or account requirements.
3. Confirm M5-02 ads, M5-03 purchases, and M5-07 performance using their linked checks. For an ads-enabled test, use the gameplay config and authorized test delivery. Exclude the local LevelPlay integration-test config and performance and exception probes from the distributed build. Check which Analytics and Diagnostics settings the AAB enables.
4. Build an Android App Bundle in Unity with release signing and the upload key for this app. Keep the upload key, passwords, and bundle outside Git. Record the AAB's version code and Git revision. CI-04 is the separate signing-workflow verification for M5-10. [Android App Bundles and Play App Signing](https://developer.android.com/studio/publish/app-signing)

## Create the closed track

1. In **Play Console → Test and release → Testing → Closed testing**, select an existing closed track or create one. Select the intended availability, the tester email list or Google Group, and the feedback contact. Keep tester identities in Play Console or your approved feedback tool.
2. Create a release, upload the signed AAB, and enter the test notes below. Review and roll out to the closed track. Wait until Play reports that the release is available to testers.
3. Copy the track's opt-in link. Share it with the invited testers once the build is available. They should use the invited Google account to opt in and install or update from Google Play. The opt-in count comes from Play Console, independently of the invitation count.
4. Check the app Dashboard for the production access requirement. For personal developer accounts created after **13 November 2023** to which Google's requirement applies, Play requires **at least 12 testers continuously opted in for the preceding 14 days** when applying for production access. Follow the requirement displayed for this account. Keep feedback and retest evidence for the application. [Google Play testing requirements for new personal accounts](https://support.google.com/googleplay/android-developer/answer/14151465)

### Release notes

> Play the Android closed test of Wobble Brawl. This build includes Quick Fight, Arcade Ladder, and unlockable fighters and arenas. Please report install or launch problems, controls that feel unresponsive, and issues with matches, settings, or saved progress.

### Tester invitation draft

> Hi! I’m testing Wobble Brawl, a slapstick Android fighting game. To join, open [opt-in link] with the Google account I invited, tap **Become a tester**, and install Wobble Brawl from Google Play. Please finish one Quick Fight and start an Arcade Ladder run. If anything breaks or feels unclear, send your phone model, Android version, what you did, and what happened to [feedback channel]. Skip paid purchases unless I’ve explicitly set up your account for a billing test. If Play requires a continuous test period for this release, please stay opted in until I confirm it’s complete. Thanks for helping test the game.

## Test checklist

| Scenario | Expected result |
| --- | --- |
| Install and update from Play | The invited account opts in, installs the correct version, and reaches Boot. A Play-delivered update with the same package name retains game progress and settings. |
| Quick Fight and controls | Move, jump, block, attack and use a pickup with touch controls. Complete a match, including a KO, pause/resume and rematch. Check a small-screen device for clipped buttons or warnings. |
| Arcade and boss | Continue between stages, retry after a loss, and complete the Toy Chest Showdown finale. Confirm Mr. Jack's second phase and the return from Results. |
| Save and privacy | Change settings, earn coins, unlock content, and restart. Confirm the changes persist. Decline ads and analytics on a clean install. Verify that enabling and withdrawing either choice does not change the other. |
| Results ads | On an authorized ad test device, use the optional rewarded placement. Confirm the bonus is applied once after completion, early exit grants zero, and eligible interstitials respect Results timing and the cap. |
| Purchases and restore | On an authorized **license tester** account, use test payment methods. Verify cancellation, one-time coin delivery, Remove Ads, and restoration on a fresh save with the same Play account. Closed-track membership alone does not make purchases free. |
| Low-end and stability | Follow the [performance pass](performance.md) for the baseline and warm runs. Report hitching, crashes, ANRs, and persistent overheating with the associated build and scenario. |

### Feedback format

Use the build or version code, device model, Android version, arena or screen, steps, expected result, actual result, and frequency. Include an optional screenshot or recording with personal details removed. Keep feedback submissions private. In the local launch record, summarize reported issues, fixes, and the build on which each fix was retested.

## Record completion

After retesting, save an owner-reviewed summary to `Logs/PlayTesting/M5-09.json`. Use actual Play Console results and test observations. The verifier checks the local evidence record. It does not query Play Console or certify production access. Keep individual tester details outside the record.

```json
{
  "track": "closed track name",
  "version_code": 1,
  "build_revision": "Git commit for the tested AAB",
  "install_from_play_verified": true,
  "passed_scenarios": ["install_update", "quick_fight", "arcade", "save_privacy", "results_ads", "billing_restore", "low_end_stability"],
  "open_release_blockers": 0,
  "feedback_summary": "Summarize feedback, changes made, and retests on the final closed build.",
  "personal_account_gate_applies": true,
  "play_console_gate_met": true,
  "continuously_opted_in_testers": 12,
  "continuous_days": 14
}
```

The values in the example illustrate the format. Mark `personal_account_gate_applies` false only after checking the account's requirements in Play Console. If Play's minimum cohort rule applies, record the continuous count and duration shown by Play rather than estimating from invites.

```powershell
python Tools/tasks/tick_tasks.py --complete M5-09
```

When the tracker has accepted the closed test, hand the tested build evidence and issue summary to M5-10. Follow the account's production-access flow in Play Console where required.
