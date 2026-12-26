# Review round 19: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `e50653d366d7480f061f4e403869b073f8df50c3`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Round 19, L01, package 22

HEAD e50653d3, scope 2bd6bd17..HEAD. Read completely: the diff, `MapOutline.cs`, `CampaignArt.cs`, `MapPainter.cs`, `MapStrip.cs`, `MapBody.cs`, `MapModel.cs`, `MapLayout.cs`, `MapSizes.cs`, `WorldMapScene.cs`. In part: `MapWindow.cs`, `RootCampaign.cs`, the HUD files, `StyleTheme.cs`, the judges in `campaign-window.cjs`, the window rows, the new tests.

#### Findings

None of P0 to P3.

#### 1. The line

- **Silhouette: right.** The three pictures have only alpha 0 and 255. So the limit of the game (0.5), of the judge (> 250) and of the C# test (> 127) give the same pixels: rim of 34 (camp), 44 (portal) and 59 (ruin) pixels.
- **Made once.** The constructor of `MapPainter` (line 45) asks for the three lines, and `CampaignArt` keeps them. Strip and large map share one `CampaignArt`, so the second painter finds them ready.
- **Thread and life.** `Outline` calls `RequireThread`. `RootCampaign.Dispose` frees the art after all views. The temporary images are disposed.
- **Missing picture.** An unknown part gives `CAMPAIGN_ART_PART`, an empty or compressed one `CAMPAIGN_ART_PIXELS`. Both come at the start and not in a `Draw` call.
- **Real start, without a window.** `campaign.headless.exploration` and `camp.headless.clock` passed at 52df7108 (run c203f515), so the constructor works in the engine. The second log has "8 ObjectDB instances were leaked"; the same row had 8 before the change (01:30 on the same day), so this is not new.
- **Hot-reload in the hub: not touched.** The hub does not use `CampaignArt` or `MapPainter`. `WorldMapScene.ProjectMinimap` shows the bare pictures as before, so no line can become stale there. The hub does not show the new line either.
- **Place.** Strip: camp y 702 to 715, portal and ruin y 701 to 715, inside 700 to 716. `Markers_WholeMapKnown_NeverOverlap` counts the line for both sizes. In the legend a portal takes 28 of 32 px of its row and ends 7 px before the text.
- **Same look.** All three places call `Mark`. Both canvases use the Nearest filter.

#### 2. The judge

The draw record holds no marker rectangles or textures. It holds the markers (kind, ID, X) and the controls; the judge computes the pixels from them. I painted the new look on the recorded pictures, with the arithmetic of the C# code (float32, round half to even), and ran the real `markersOf`.

| Picture | Camp with line (x, y, w, h) | Portal or ruin with line |
| --- | --- | --- |
| `campaign-map-strip` | 633, 702, 15, 13 | 821, 701, 17, 14 |
| `campaign-map-open` | 625, 252, 30, 26 | 813, 250, 34, 28 |
| `campaign-portal-ruin` | 633, 702, 15, 13 | 821, 701, 17, 14 |
| `expanded-map` | 625, 388, 30, 26 | 813, 386, 34, 28 |

- The judge computes x 822 for the portal on the strip and the game draws 821: JavaScript rounds 798.5 up, C# rounds to even. The judge allows 1 px, and this difference is older than the package.
- `campaign.solo.map` (strip, open map), `campaign.solo.portal` (ruin) and `campaign.lan.night` (together, apart, map) pass in all recorded runs.
- `campaign.solo.expanded` does not call `markersOf`. Its map pictures would pass too.
- All pictures: 306 pass, 21 fail. The failures I could list are pictures under a dimming menu or tint, and the large map of a spectator. They fail at `border-left`, which this package did not change, and no row judges their markers.
- Without the line, 284 of the 306 fail, as they should. In the other 22 I assume that player tokens cover the camp; I did not open each one.
- Not proved: the real renderer. The composed pictures assume that `AtlasTexture.GetImage` returns the region and that a whole-number scale stays exact. `RigLibrary.Smooth` already uses `GetImage` in the game, but on whole sheets.

#### 3. Colours

- **UI-03: right.** Both labels get the same call with the same condition, for a spectator too. When the warning ends, the sign is hidden and loses the colour. Warning colour on the plate: 8.44 to 10.63.
- **UI-04: right.** `SelfModulate` darkens the fill and the border, because `Box` draws both on its own canvas item. It no longer reaches the texts. Contrast of the name: 4.14 over black, 3.50 over white; before 1.83 and 1.55. With arrows the name is `QuietLabel` again and the box is white. The box alone differs little from a normal one (1.09 to 1.16), but the missing icon and value and the darker name also mark it.
- **Damage tint.** The code of the tint is unchanged. I did not calculate the contrast under it.
- **Theme.** The HUD has one theme, from `StyleTheme.Build`, and `DisabledLabel` is there with its base type, font and size. The hub shows no HUD and does not use this theme.

#### 4. Tests, names, limits, documentation

- From reading: the two HUD tests and the contrast test look for source text that did not exist before the repair, and the C# test needs `MapOutline`. I did not run them against the old code.
- `campaign-window.test.cjs`: 180 of 180 pass.
- `MapViewTests`: 36 of 36 pass (DLL built at 16:19). `ArchitectureRuleTests` and `NamespaceRuleTests`: no result of my own. I stopped them after about 7 minutes, so that they do not lock the build output. `basic.strict-build` and `basic.repository` passed at 52df7108.
- The changed game files are far below 500 lines, and no method that I read is near 60 lines.
- The numbers in `08-UI-SPEC.md` agree with my calculation (3.97, 12.66, 6.54, 4.14, 3.50).

#### Suggestions, not blocking

1. `MapPainter.cs:107` grows the place by `sizes.Picture`, and `CampaignArt` makes the picture larger by `MapOutline.Thickness`. They agree only while the thickness is 1. `sizes.Picture * MapOutline.Thickness` would say it.
2. `HudPaneActions.cs:232`: in `Tile`, `Name` is the label and `Title` the string, but the node of the label is called "Title". `TitleLabel` would be clearer.
3. `08-UI-SPEC.md:135` names U-114, which is not yet in `08-DECISIONS.md`. The text waits in `.local/temp/package22/decision.md`.

Left in this folder: `compose.cjs`, the script for section 2.
