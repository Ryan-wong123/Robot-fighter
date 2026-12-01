# M5-05 Google Play declarations

Draft for **Wobble Brawl** on Android. This audit covers the current M5 source on `codex/m5-monetisation` through commit `629e560`. It covers the intended ads-and-IAP build. Confirm the actual AAB, mediation networks, and track configuration before copying answers into **Play Console → App content**. The repository does not identify a linked Unity Cloud project or explicit Android package name. No declaration or rating certificate has been submitted.

## Resolve the target audience first

The PRD says **10+** in its audience and monetisation sections and also says the game is not aimed at children. Play Console uses age groups, not a custom 10+ cutoff. If ages 10–12 are in the intended audience, include **Ages 9–12** and the other groups the game genuinely targets. Review the resulting Families obligations. If the game is genuinely designed and marketed for older players, update the conflicting PRD statements and select the age groups that match that audience. Review any region-specific treatment of the selected groups. The **18+ ad and analytics opt-ins** govern those features and do not determine the store audience or rating. [Google Play target audiences](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en-419)

The current ad screen offers **I am 18 or older** with access to ad opt-in and a no-ads path. It has not been verified as a neutral age screen under Families requirements. For a mixed audience, review the screening flow and verify the final SDKs and network traffic for children and users of unknown age, including Advertising ID transmission and SDK startup behavior. Review Diagnostics and IAP SDK data paths independently of the Ads toggle. No Families status is claimed in this draft. [Google Play Families policy](https://support.google.com/googleplay/android-developer/answer/9893335) · [Families data practices](https://support.google.com/googleplay/android-developer/answer/11043825)

## Data safety draft

Data safety covers the combined behavior of distributed versions under the same package name, including SDKs, mediation partners, supported regions, and age groups. For the intended build with monetisation enabled, start with **Yes** for collection or sharing. Select collected/shared separately for each data type. The matrix lists candidate entries to reconcile against the final AAB and actual dashboard configuration. “Optional” here means a player can decline that flow at app level. A vendor may describe a field as required once its SDK is active. If a data type is collected in a separate unavoidable flow, assess that combined behavior for the final answer. [Google Play Data safety instructions](https://support.google.com/googleplay/android-developer/answer/10787469)

| Play Console data type | Source and draft answer | Purposes to review |
| --- | --- | --- |
| Approximate location | LevelPlay and Unity Ads disclose **collected and shared** in their ad flows. Unity Analytics also discloses approximate location collection. No game GPS feature was identified. Ads and usage analytics require separate opt-ins. | Advertising or marketing, analytics, fraud prevention/security, and app functionality where listed by the SDK |
| Personal information → User IDs | Unity Ads discloses personal identifiers as **collected and shared**. Unity Analytics identifies an installation. Review the Unity IAP disclosure for personal identifiers as well. The game has no player account or custom Analytics player ID. | App functionality and analytics where applicable |
| Device or other IDs | LevelPlay and Unity Ads disclose **collected and shared**. Check Unity Analytics installation identifiers, Unity IAP identifiers, and Diagnostics identifiers if enabled. Inspect the merged manifest and runtime handling for the Android Advertising ID. | Advertising or marketing, analytics, app functionality, and fraud prevention/security |
| App activity → App interactions and other actions | **Collected** for match-start and match-completion events when Analytics is allowed. Ads SDK disclosures also include **collected and shared** activity such as ad interactions or session activity. | Analytics for gameplay. Advertising or marketing, analytics, and fraud prevention/security for ad activity |
| Financial information → Purchase history | Unity IAP discloses **collected**, with no sharing for that product in its vendor table. The game offers an optional coin pack and Remove Ads. Google Play handles payment details. Check whether the installed IAP and Analytics packages also emit automatic transaction events and whether the shop fetch/restore can run before the player purchases. | App functionality for purchase and restore, plus analytics where enabled |
| App info and performance → Diagnostics, crash logs, other performance data | Review all three separately. Unity IAP discloses collection in these categories. LevelPlay and Unity Ads disclose diagnostics. Unity Analytics also discloses app diagnostics and performance data. Unity Ads and Unity Analytics disclose sharing for some of these types. Add Unity 6 Diagnostics disclosures if enabled in any distributed build. | App functionality, analytics, and the ad purposes applicable to the resolved vendor SDK |

The table uses the vendors' published disclosures. Check that the Unity Ads disclosure version matches the adapter and SDK in your resolved Android build. Check every enabled mediation source, including ironSource Ads if active, and any changes to Unity Cloud collection settings. [LevelPlay](https://docs.unity.com/en-us/grow/is-ads/legal-resources/google-data-safety-questionnaire) · [Unity Ads 4.21](https://docs.unity.com/en-us/ads-unity/4.21.0/privacy/developer-consent/disclosures/google-data-safety) · [Unity Analytics](https://docs.unity.com/en-us/analytics/privacy-and-consent/google-data-safety) · [Unity IAP](https://docs.unity.com/en-us/iap/privacy-and-consent/google-play-data-safety) · [Unity Diagnostics](https://docs.unity.com/en-us/cloud/developer-data/google-data-safety)

### Other Data safety answers

- **Data processed ephemerally:** The vendor data types above are generally disclosed as non-ephemeral. Do not mark a type ephemeral merely because the game sends it briefly or never stores it itself.
- **Data encrypted in transit:** The reviewed vendor disclosures report encrypted transport for their stated SDK paths. Confirm every enabled SDK and other endpoint before selecting **Yes** for the whole app.
- **Account creation:** **No** for the audited game. It has no app account or sign-in. The Google Play account used by billing is separate. Recheck if online accounts ship in a later version.
- **Data deletion:** Turning ads or analytics off stops future collection by that feature. It does not delete records already held by a vendor. The current app has no built-in deletion request. Confirm a working request and fulfillment route for every disclosed service before claiming that users can request data deletion. Verify actual retention periods and any billing retention or diagnostic limitations.
- **Game-managed data:** The local save holds preferences, coins, unlocks, consent choices, interstitial cap state, and hashed purchase delivery identifiers. The game does not upload this save directly. Check Android backup behavior in the release build. The adult opt-in flows store a choice rather than a birth date. No project feature was found that collects player voice recordings, contacts, photos, messages, or precise location. Recheck the merged manifest, resolved SDKs, and final contracts before selecting those answers.

## Content rating questionnaire draft

Select the game category, use the publisher's rating contact, and answer against actual content in the final build. Wording below describes the feature rather than predicting the certificate. Play generates territory-specific results. [Google Play content ratings](https://support.google.com/googleplay/android-developer/answer/9859655?hl=en)

| Topic | Draft answer for the audited content |
| --- | --- |
| Violence | **Yes.** Core gameplay repeatedly shows toy and fantasy fighters punching, kicking, using cartoon hazards or props, and falling in ragdoll KOs. The presentation is non-realistic. |
| Blood, gore, graphic injuries | **No** in the authored launch content reviewed. Madame Plush's revealed cotton represents toy stuffing. Review every boss move, effect, voice bark, and stage before submission. |
| Fear or frightening content | Review the boss reveal, face, audio, and camera effects against the exact question. The intended presentation is a playful jack-in-the-box and toy arena. |
| Profanity, sexual content, drugs, alcohol, tobacco | No such gameplay content was identified in the source review. Confirm the shipped audio, artwork, and text before answering. |
| Gambling or simulated gambling | **No** in the audited gameplay. Random arena pickups are free gameplay spawns. No wagering or cash-out is implemented. |
| Purchases of digital goods | **Yes** when the Play Billing products ship. The coin pack grants a fixed 100 coins, Remove Ads grants a fixed entitlement, and the documented fighter and arena unlocks have fixed costs. |
| Purchases with randomized rewards | **No** for the current catalog. Recheck if paid boxes, randomized bundles, or paid random rewards are added. |
| Player interaction, chat, and user-generated content | No online matchmaking, chat, public user-generated content, or sharing feature was identified in the audited M5 build. Re-evaluate if M6 features ship. |

## Play Console submission checklist

1. Confirm the final package name and AAB version, intended age groups, release countries, active ad networks and SDK versions, product IDs, Analytics and Diagnostics settings, and the merged Android manifest. The current project default has native Diagnostics turned off. A build profile can override it.
2. Under **App content**, declare **Contains ads** for any distributed version with the Results ad integration enabled. An opt-in, ad-free path, or Remove Ads SKU does not remove ad presence from that version. Check the Advertising ID declaration separately against the final build's actual use and merged manifest. [Play Console app content](https://support.google.com/googleplay/android-developer/answer/9859455?hl=en-EN) · [Advertising ID](https://support.google.com/googleplay/android-developer/answer/6048248?hl=en-EN)
3. Publish an accessible privacy policy and link it in Play Console and in the game. Before publication, supply the actual publisher identity, contact, provider disclosures, purposes, retention and deletion procedures, child-audience handling, and how to manage consent. The current repo does not contain a public policy URL or an in-game link to it. [Google Play User Data policy](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en)
4. Verify **M5-03** on a Play license tester account. Check the release-matched build with ads declined and allowed, analytics declined and allowed, and relevant billing and diagnostics paths. Reconcile those observations with the vendor declarations before saving the Data safety answers.
5. Enter the reconciled **Data safety**, **Content rating**, and **Target audience and content** answers. Review the public Data safety preview and the content rating results. Record the reviewed build, selected age groups, form status, and date in this document or a local launch record. Keep account details, billing tokens, and credentials out of Git.

## Owner review record

| Item | Status |
| --- | --- |
| Target age groups | Pending resolution of the PRD audience conflict |
| M5-03 Play purchase verification | Pending |
| Final AAB, SDK version and merged manifest | Pending |
| Public privacy policy and deletion request route | Pending |
| Data safety, content rating, target audience submission | Pending |
