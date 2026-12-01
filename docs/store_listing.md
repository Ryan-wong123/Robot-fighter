# M5-08 Google Play store listing

The English (United States) files are in [Art/StoreListing/en-US](../Art/StoreListing/en-US). Use the project's working display name **Wobble Brawl** for this draft.

| Play Console field | File or value |
| --- | --- |
| App name, short description, full description | [listing.json](../Art/StoreListing/en-US/listing.json) |
| App icon | [app-icon.png](../Art/StoreListing/en-US/app-icon.png), 512 × 512 RGBA PNG |
| Feature graphic | [feature-graphic.png](../Art/StoreListing/en-US/feature-graphic.png), 1024 × 500 RGB PNG |
| Phone screenshots | Selected gameplay frames, pending capture |

The icon uses a crop of Blobby from the existing [main-menu illustration](../Assets/_Project/Art/Menu/Resources/MainMenuArtwork.png). The feature graphic uses the same illustration with a new two-line title. The [original artwork prompt and references](prompts.md#m3-02--main-menu) are recorded with M3-02. The Windows layout renderer is [Render-StoreArt.ps1](../Tools/StoreListing/Render-StoreArt.ps1). The graphics are for the store listing.

## Capture phone screenshots

1. Open **Boot** in Unity and choose **Full HD (1920 × 1080)** in the Game view. Play from the actual menu so the player sees the same HUD, controls, lighting, items, and hazards as the Android game. Alternatively capture an Android build at native 16:9 resolution.
2. In Unity Play Mode, press **F8** with the Game view focused or select **Wobble Brawl → Store Listing → Capture Gameplay Frame**. Captures go to `Logs/StoreListing`, named by arena and UTC time. Take several frames and pick the clearest ones.
3. Copy at least three selected frames into `Art/StoreListing/en-US/Screenshots` as 16:9 RGB PNGs, at least 1920 × 1080. Keep the genuine HUD and scene. Select action with both fighters or a clear hazard. Avoid frames with debug overlays, development UI, cropped text, or any missing textures. If a PNG has alpha, export a lossless RGB PNG at the same resolution. No resize or compositing is needed. For example, `ffmpeg -i "<raw.png>" -frames:v 1 -pix_fmt rgb24 "<final.png>"`. [Google Play preview asset specs](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en)

| Suggested upload order | Gameplay to capture | Suggested alt text |
| --- | --- | --- |
| 1 | Bathtub Brawl, two fighters and the duck wave | Two toy fighters face off beside a giant rubber duck in a flooded bathtub arena. |
| 2 | Bouncy Castle Fair, a jump or clean airborne hit | A toy fighter jumps between padded towers in a brightly striped bouncy castle. |
| 3 | Toy Chest Showdown, Mr. Jack during Block Rain | A fighter faces Mr. Jack while toy blocks fall onto the chest arena. |
| 4, optional | Giant Sandbox, a pickup in play | Two fighters battle by a sandcastle and scattered toys in a giant sandbox. |

Adjust each alt text to describe the final frame. Google recommends three Full HD landscape gameplay screenshots for games to qualify for placements that use screenshots. [Google Play screenshot guidance](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en)

## Verify and add the listing

Run `python Tools/tasks/check_store_listing.py` from the repository root. It checks copy lengths and image dimensions, channels, counts and file sizes. Then in Play Console, open **Grow users → Store presence → Store listings**, select the English main listing, enter the copy and attach the assets in order. Review the listing preview before saving or submitting it. The owner controls listing submission. [Play Console listing setup](https://support.google.com/googleplay/android-developer/answer/9859152?hl=en)

After capture and visual review, run `python Tools/tasks/tick_tasks.py --complete M5-08`.
