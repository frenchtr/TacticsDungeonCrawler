# Audio Sourcing Options

**Status:** Draft research. The recommended route is pending Travis approval.
**Companions:** [Audio Direction](audio-direction.md), [Audio Cue Sheet](audio-cue-sheet.md).

No clips were downloaded for this research. License terms below were read from the linked pages on 2026-12-28 (PT). Every clip that is later sourced or made gets a license log row, per [Audio Direction](audio-direction.md#source-and-license-recording). **Any purchase needs Producer and Travis approval before it happens.**

## Routes

| Route | What it is | License terms | Cost | Fit for this game |
| --- | --- | --- | --- | --- |
| Kenney audio packs | Small curated packs, such as Interface Sounds, RPG Audio, Impact Sounds, and Music Jingles | CC0. Each pack page lists "CC0 License". CC0 lets anyone copy, modify, and use the work, even commercially, without permission ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | Free | Good for UI, impacts, footsteps, and short jingles. Limited music |
| Sonniss GDC Game Audio Bundles | Large yearly bundles of professional sound effects | Royalty-free, commercial use, no attribution, unlimited projects. Licensed for media production such as games only. Not to be resold or redistributed as sound effects. AI/ML training prohibited ([bundle page](https://sonniss.com/gameaudiogdc), [license v2.0](https://sonniss.com/gdc-bundle-license/)) | Free | Good for realistic impacts, foley, and ambience. Large downloads, and searching takes time |
| Freesound, CC0 only | Community sound library | Each sound has its own license: CC0, CC BY, or CC BY-NC. CC BY needs credit. CC BY-NC does not allow commercial use ([Freesound FAQ](https://freesound.org/help/faq/)) | Free | Useful for gaps. Use CC0 sounds only, and record each sound's own license from its page |
| Paid packs, such as Unity Asset Store audio | Commercial sound and music packs | Governed by the Asset Store EULA, or by a separate provider license where one is given ([Asset Store Terms and EULA](https://unity.com/legal/as-terms)). License type depends on the asset ([license types](https://support.unity.com/hc/en-us/articles/208601846-Asset-Store-licenses-Extension-Assets-Single-and-Multi-Entity)) | Paid, varies by pack. Not priced here | Better consistency for final audio. Needs purchase approval |
| Commissioned audio | A composer or sound designer makes clips for this game | Set by written agreement. Ownership or license must be stated in writing | Paid, varies. Not priced here | Best fit to an approved tonal direction. Slowest, and needs purchase approval |
| Procedural tools, sfxr and jsfxr | Generate simple retro sound effects | sfxr's tool license is MIT ([sfxr LICENSE.txt](https://github.com/grimfang4/sfxr/blob/master/sfxr/LICENSE.txt)). jsfxr states unrestricted commercial use for generated sounds ([jsfxr](https://sfxr.me/)) | Free | Fast placeholders, but the 8-bit sound clashes with a grounded fantasy tone |

Pack pages checked for Kenney: [Interface Sounds](https://kenney.nl/assets/interface-sounds), [RPG Audio](https://kenney.nl/assets/rpg-audio), [Impact Sounds](https://kenney.nl/assets/impact-sounds), [Music Jingles](https://kenney.nl/assets/music-jingles). Other Kenney audio packs are listed at [Kenney audio assets](https://kenney.nl/assets/category:Audio). Check each pack page for its license before use.

## Recommendation for a first placeholder pass

Use free CC0 and royalty-free libraries: Kenney first for UI and short SFX, Sonniss GDC bundles for impacts, foley, and ambience, and Freesound CC0 only for gaps. This covers the cue sheet without spending money, and the licenses are clear and recorded per file.

- Placeholder clips are temporary. Final audio follows the tonal direction once Travis approves it.
- Do not use Sonniss files for AI/ML training, as its license prohibits that.
- Procedural tools are a fallback for cues no library covers, and only if the retro sound is acceptable as a placeholder.
- Paid packs or commissioning wait for the approved tonal direction and for Producer and Travis approval.

## Open decisions

| # | Decision | Recommendation | Owner |
| --- | --- | --- | --- |
| S1 | Placeholder sourcing route | Free CC0 and royalty-free libraries, as above | Travis |
| S2 | Whether procedural placeholders are acceptable | Only as a fallback | Travis |
| S3 | Any purchase, paid pack or commission | None for the placeholder pass | Producer and Travis |
