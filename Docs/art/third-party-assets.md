# Third-party assets

Path: `Docs/art/third-party-assets.md`. Ticket: [TAC-111](https://frenchtr.atlassian.net/browse/TAC-111).

This file lists the third-party art in the Tactics Dungeon Crawler repo and art whose origin is not recorded, with the source, license, and credit terms for each. It records facts only. Travis decided to keep this list in the repo, keep the repo's visibility as it is, and not swap or remove any art.

**Scope:** third-party and unrecorded-origin art in the Unity project (images, icons, portraits, fonts, models, animation, VFX), inside or outside `Assets/ThirdParty/`. Package dependencies in `Packages/manifest.json`, such as UniTask and PrimeTween, are code libraries and are out of scope for this list.

Inventory taken from `main` at commit `744f327e` (Dec 28, 2026, 7:03 PM PT). Public pages were checked on Dec 28, 2026.

**How to read the entries**

- **Confirmed by repo**: a file in the repo states it.
- **Likely, unconfirmed**: found on a public page that matches the repo files, but no repo file states it.
- **Unknown**: not established by either.

## Summary

| Pack | Repo path | Files | Used by | License | Credit required | Credit shown in game |
| --- | --- | --- | --- | --- | --- | --- |
| 5000 Fantasy Icons | `Assets/ThirdParty/5000FantasyIcons/` | 6,292 PNG + 1 demo scene | HUD icons for Abilities, Items, Support Orbs, Passive Orbs, End Turn | Standard Unity Asset Store EULA (purchase and license confirmed by Travis, Dec 28, 2026) | None found in the EULA | No (none required, as far as found) |
| Corax Digital Art realistic human heroes | `Assets/ThirdParty/_coraxdigitalart-realistic-human-heroes/` | 501 PNG + 1 JPG + 1 readme | Character portraits | Custom terms in the pack readme (confirmed by repo) | Yes: "Corax Digital Art" and https://linktr.ee/coraxdigitalart | **No** |
| Shell SVG icons | `Assets/Runtime/Presentation/Shell/Icons/` | 19 SVG | `scroll.svg` on the Combat log toggle; the other 18 are not referenced | Unknown | Unknown | No |

No font files (TTF, OTF, or font assets) are in the repo. The HUD uses Unity's default UI Toolkit font, and `FloatingText.prefab` has no font assigned (`m_Font: {fileID: 0}`). No other third-party art was found: there are no model, animation, audio, or plugin binary files, and no image files outside the three sources above.

---

## 1. 5000 Fantasy Icons

| Field | Entry |
| --- | --- |
| Repo path | `Assets/ThirdParty/5000FantasyIcons/` (subfolders `ArmorIcons/`, `MedievalIcons/`, `ProfessionIcons/`, `SkillsIcons/`, `WeaponIcons/`, plus `Demo.unity`) |
| File count | 6,292 PNG and 1 demo scene (`Demo.unity`). All PNG files are stored in Git LFS. |
| Used for | HUD icons. 220 distinct icons from this pack are referenced, all from `Assets/Runtime/Content/`. `HudArtCatalog.asset` maps 369 icons to this pack: 368 list entries (67 ability, 93 support, 191 item, 17 passive) plus the separate End Turn icon field. Ability assets (38) and Item assets (191) also reference icons from this pack directly. `Demo.unity` is not referenced by the game. |
| Source / vendor | Unity Asset Store, publisher PONETI (purchase confirmed by Travis, Dec 28, 2026). The `.meta` files record `packageName: 5000 Fantasy Icons` and `productId: 163280` (confirmed by repo). The listing with that product ID is https://assetstore.unity.com/packages/2d/gui/icons/5000-fantasy-icons-163280 |
| Version | 2.0.0 (confirmed by repo: `packageVersion: 2.0.0` in the `.meta` files). The listing also shows 2.0.0 as its latest version. |
| License name | Standard Unity Asset Store EULA (purchase and license confirmed by Travis, Dec 28, 2026; no license file is in the repo). The listing states a Single Entity license. EULA text: https://unity.com/legal/as-terms (Appendix 1, last updated Dec 4, 2024). |
| Key terms | From the EULA: the asset may be embedded in an electronic application or digital media that has substantial original content beyond the assets, and distributed as part of that product. It may be modified for that use. It may not be distributed, sold, or sublicensed except as the EULA permits. It may not be used to train AI or machine learning models without consent. A Single Entity license covers one individual or entity. |
| Credit / attribution | No attribution requirement found in the EULA text. Not shown in game. |
| Redistribution limits | Under the EULA, the assets may be distributed only as embedded parts of a licensed product. The repo is public on GitHub and contains the source PNG files. Travis accepted this redistribution risk on record (Dec 28, 2026). |
| AI-generated | The listing says "hand-painted" and "Not AI Generated!" (likely, unconfirmed). The repo does not say. |
| Unknown | Whether any provider-specific license applies. |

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
| Redistribution limits | Redistribution of the files is forbidden, including modified versions. The repo is public on GitHub and contains the source files. Travis decided not to change repo visibility and accepted this redistribution risk on record (Dec 28, 2026). |
| AI-generated | Yes. Quoted from `_readme.txt`: "All assets have been generated using Midjourney." The itch.io page lists "AI Disclosure: AI Assisted, Graphics". |
| Unknown | Download date and version; where and how the credit should appear (deferred by Travis, Dec 28, 2026; still open). |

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

## Maintaining this list

**Who.** Art Lead owns this list. A `role:art` helper drafts the change, and Engineering commits it, routed through Producer. Anyone who adds, removes, or replaces third-party art tells Art Lead in the ticket.

**When.** Update the list in the same pull request as any change that:

- adds, removes, or replaces third-party, purchased, or generated art, or art whose origin is not recorded, inside or outside `Assets/ThirdParty/`;
- changes how a listed pack is used in a way that affects its license or credit terms, such as shipping it in a new product or showing it in a new place;
- confirms or changes a pack's source, license, version, or credit status.

Package dependencies in `Packages/manifest.json` stay out of scope.

**How.**

1. **Adding a pack:** add a row to the Summary table and a numbered section with every field used above: repo path, file count, used for, source / vendor (with URL), version, license name, key terms, credit / attribution, redistribution limits, AI-generated, and Unknown. Mark each fact as confirmed by repo, likely, unconfirmed, or Unknown; never guess. Keep the pack's own license or readme file in its folder.
2. **Removing a pack:** delete its Summary row and section, and note the removal, date, and ticket in Decisions.
3. **Changing a pack** (new version, new usage, files added or removed): update its file count, used-for, version, and Unknown fields.
4. **Unmet requirements** (for example, a missing credit): list them in Open questions with a ticket key when one exists.
5. **Stamp:** update the inventory commit and date at the top of this file, and link the ticket.
6. **Check:** before handoff, verify file counts and paths against the repo, and make sure binary files are covered by Git LFS (`.gitattributes`).

## Decisions (Dec 28, 2026, Travis)

- **Public repo and redistribution:** risk accepted on record for the Corax and 5000 Fantasy Icons source files. Repo visibility stays as is; no art is swapped or removed.
- **5000 Fantasy Icons:** purchase and license confirmed.
- **Shell SVG icons:** source unknown. [TAC-136](https://frenchtr.atlassian.net/browse/TAC-136) tracks replacing `scroll.svg` with a known-source asset and removing the 18 unused SVGs.

## Open questions

1. **Corax credit (deferred).** The readme requires the credit "Corax Digital Art" with https://linktr.ee/coraxdigitalart, and it is not shown in game. Where it goes (for example, a credits screen, the Title screen, or a store page) is deferred.
2. **Shell SVG icons.** Source unknown; their license, credit, and redistribution terms stay Unknown until they are replaced.
3. **Unused files.** The Corax JPG and `_coraxdigitalart.png`, and `Demo.unity`, are not referenced by the game. This is recorded for completeness only; no removal is proposed. The 18 unused SVGs are covered by TAC-136.
