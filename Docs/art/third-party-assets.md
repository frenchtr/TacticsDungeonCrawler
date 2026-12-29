# Third-party assets

Suggested repo path: `Docs/art/third-party-assets.md`. Ticket: [TAC-111](https://frenchtr.atlassian.net/browse/TAC-111).

This file lists the third-party art in the Tactics Dungeon Crawler repo and art whose origin is not recorded, with the source, license, and credit terms for each. It records facts only. Travis decided to keep this list in the repo, keep the repo's visibility as it is, and not swap or remove any art.

Inventory taken from `main` at commit `744f327e` (Dec 28, 2026, 7:03 PM PT). Public pages were checked on Dec 28, 2026.

**How to read the entries**

- **Confirmed by repo**: a file in the repo states it.
- **Likely, unconfirmed**: found on a public page that matches the repo files, but no repo file states it.
- **Unknown**: not established by either.

## Summary

| Pack | Repo path | Files | Used by | License | Credit required | Credit shown in game |
| --- | --- | --- | --- | --- | --- | --- |
| 5000 Fantasy Icons | `Assets/ThirdParty/5000FantasyIcons/` | 6,292 PNG + 1 demo scene | HUD icons for Abilities, Items, Support Orbs, Passive Orbs, End Turn | Standard Unity Asset Store EULA (likely, unconfirmed) | None found in the EULA | No (none required, as far as found) |
| Corax Digital Art realistic human heroes | `Assets/ThirdParty/_coraxdigitalart-realistic-human-heroes/` | 501 PNG + 1 JPG + 1 readme | Character portraits | Custom terms in the pack readme (confirmed by repo) | Yes: "Corax Digital Art" and https://linktr.ee/coraxdigitalart | **No** |
| Shell SVG icons | `Assets/Runtime/Presentation/Shell/Icons/` | 19 SVG | `scroll.svg` on the Combat log toggle; the other 18 are not referenced | Unknown | Unknown | No |

No font files (TTF, OTF, or font assets) are in the repo. The HUD uses Unity's default UI Toolkit font, and `FloatingText.prefab` has no font assigned (`m_Font: {fileID: 0}`). No other third-party art was found: there are no model, animation, audio, or plugin binary files, and no image files outside the three sources above.

---

## 1. 5000 Fantasy Icons

| Field | Entry |
| --- | --- |
| Repo path | `Assets/ThirdParty/5000FantasyIcons/` (subfolders `ArmorIcons/`, `MedievalIcons/`, `ProfessionIcons/`, `SkillsIcons/`, `WeaponIcons/`, plus `Demo.unity`) |
| File count | 6,292 PNG and 1 demo scene (`Demo.unity`). All PNG files are stored in Git LFS. |
| Used for | HUD icons. 220 distinct icons from this pack are referenced, all from `Assets/Runtime/Content/`. `HudArtCatalog.asset` maps 368 icon entries to this pack: 67 ability icons, 93 support icons, 191 item icons, 17 passive icons, and the End Turn icon. Ability assets (38) and Item assets (191) also reference icons from this pack directly. `Demo.unity` is not referenced by the game. |
| Source / vendor | Unity Asset Store, publisher PONETI (likely, unconfirmed). The `.meta` files record `packageName: 5000 Fantasy Icons` and `productId: 163280` (confirmed by repo). The listing with that product ID is https://assetstore.unity.com/packages/2d/gui/icons/5000-fantasy-icons-163280 |
| Version | 2.0.0 (confirmed by repo: `packageVersion: 2.0.0` in the `.meta` files). The listing also shows 2.0.0 as its latest version. |
| License name | Standard Unity Asset Store EULA, Single Entity license (likely, unconfirmed: stated on the listing; no license file is in the repo). EULA text: https://unity.com/legal/as-terms (Appendix 1, last updated Dec 4, 2024). |
| Key terms | From the EULA: the asset may be embedded in an electronic application or digital media that has substantial original content beyond the assets, and distributed as part of that product. It may be modified for that use. It may not be distributed, sold, or sublicensed except as the EULA permits. It may not be used to train AI or machine learning models without consent. A Single Entity license covers one individual or entity. |
| Credit / attribution | No attribution requirement found in the EULA text. Not shown in game. |
| Redistribution limits | Under the EULA, the assets may be distributed only as embedded parts of a licensed product. The repo is public on GitHub and contains the source PNG files. Whether that counts as redistribution is an open question (see below). |
| AI-generated | The listing says "hand-painted" and "Not AI Generated!" (likely, unconfirmed). The repo does not say. |
| Unknown | Purchase or download record and the license holder; whether the license is Single Entity as the listing says; whether any provider-specific license applies; whether storing the source files in a public repo is allowed. |

## 2. Corax Digital Art realistic human heroes

| Field | Entry |
| --- | --- |
| Repo path | `Assets/ThirdParty/_coraxdigitalart-realistic-human-heroes/` |
| File count | 501 PNG, 1 JPG (`_coraxdigitalart-realistic-human-heroes.jpg`), and 1 readme (`_readme.txt`). There is also `_coraxdigitalart.png`. The images are stored in Git LFS. |
| Used for | Character portraits. 26 distinct portraits are referenced, all from `Assets/Runtime/Content/`: `HudArtCatalog.asset` has 29 portrait entries using these 26 images, and the 13 Character assets reference portraits directly. The JPG and `_coraxdigitalart.png` are not referenced. |
| Source / vendor | Corax Digital Art, itch.io: https://coraxdigitalart.itch.io/500-fantasy-character-portraits-realistic-human-heroes (likely, unconfirmed). The readme names Corax Digital Art and links https://linktr.ee/coraxdigitalart (confirmed by repo). The itch.io page lists the download `_coraxdigitalart-realistic-human-heroes.zip`, which matches the folder name. |
| Version | Unknown. No version is recorded in the repo. |
| License name | Custom terms from the creator, in `_readme.txt` (confirmed by repo). No standard license name is given. |
| Key terms | Quoted from `_readme.txt`: "All assets can be used personally and commercially. You can modify the asset. You CANNOT re-distribute the files, even the versions you modified. You CANNOT use these assets to sell as any form of NFT or art print." The pack is free to download. |
| Credit / attribution | Required. Quoted from `_readme.txt`: "Please credit me: include 'Corax Digital Art' and provide this link: https://linktr.ee/coraxdigitalart". **Not currently met**: no credit text was found in the game UI, scenes, or repo docs. |
| Redistribution limits | Redistribution of the files is forbidden, including modified versions. The repo is public on GitHub and contains the source files. Whether that counts as redistribution is an open question (see below). Travis decided not to change repo visibility. |
| AI-generated | Yes. Quoted from `_readme.txt`: "All assets have been generated using Midjourney." The itch.io page lists "AI Disclosure: AI Assisted, Graphics". |
| Unknown | Download date and version; where and how the credit should appear (for example, a credits screen or the store page); whether storing the files in a public repo is allowed under the no-redistribution term. |

## 3. Shell SVG icons (origin not recorded)

| Field | Entry |
| --- | --- |
| Repo path | `Assets/Runtime/Presentation/Shell/Icons/` |
| File count | 19 SVG: `bomb`, `crosshair`, `eye`, `fire`, `first-aid`, `ghost`, `hammer`, `hand-fist`, `heart`, `hourglass`, `knife`, `lightning`, `megaphone`, `scroll`, `shield-plus`, `shield`, `skull`, `snowflake`, `sword`. |
| Used for | Only `scroll.svg` is referenced, as the icon on the Combat log toggle (`CombatHud.uxml`, class `icon-scroll` in `CombatHud.uss`). The other 18 SVG files are not referenced by GUID from any file. Ability assets store an `iconId` string that matches these file names (for example `megaphone`, `ghost`, `heart`), but no code was found that loads an SVG by `iconId`. |
| Source / vendor | Unknown. The files have no license header, comment, or metadata naming a source. They were added in commit `615f1b8a` ("Add the UI Toolkit combat HUD and imported art that missed the last merge", Dec 18, 2026), which gives no source. |
| Comparison | All 19 are 24×24 outline icons with a white stroke of width 2. Their path data was compared with the matching icons in Lucide and Tabler Icons and does not match either; for example, the repo `bomb.svg` and `shield.svg` use different shapes. They may be original drawings or simplified versions of another set. No match was found. |
| Version | Unknown. |
| License name | Unknown. |
| Key terms | Unknown. |
| Credit / attribution | Unknown. |
| Redistribution limits | Unknown. |
| AI-generated | Unknown. |
| Unknown | Author or source library; license; attribution terms; redistribution terms; whether they were drawn for this project. |

---

## Open questions

1. **Corax credit.** The readme requires the credit "Corax Digital Art" with https://linktr.ee/coraxdigitalart, and it is not shown in game. Where should it go (for example, a credits screen, the Title screen, or a store page)?
2. **Public repo and redistribution.** The repo is public and contains the Corax source files, whose terms forbid redistribution, and the 5000 Fantasy Icons source files, which the Asset Store EULA allows only as embedded parts of a product. Travis decided not to change repo visibility. Does Travis want to confirm with each creator or license that keeping the files in a public repo is acceptable, or record the risk as accepted?
3. **5000 Fantasy Icons license.** Can the purchase or download record confirm the Asset Store EULA and the Single Entity license type?
4. **Shell SVG icons.** Who made them, or which library did they come from? Until that is known, their license, credit, and redistribution terms stay Unknown.
5. **Unused files.** 18 of the 19 SVGs, the Corax JPG and `_coraxdigitalart.png`, and `Demo.unity` are not referenced by the game. This is recorded for completeness only; no removal is proposed.
