# HUD review and fact checks

These checks apply to HUD, shell, fact-finding, and content work. Green CI is not enough to call a HUD or shell pull request review-ready. CI never reads HUD glyphs.

## HUD and shell review-ready

Before calling a HUD or shell pull request review-ready, capture one readable Title from a launched player and record whether labels are present.

Until Unity Editor Software Terms are accepted and Editor Game view can open, treat a Linux player capture as incomplete for HUD Travis plays in the Editor, and say that limit in the review-ready note.

When a Play UI diagnosis ends with no fix, keep one open caveat on the next HUD-facing pull request: capture Title labels on a launched player before review-ready.

Before a screenshot is used as portrait evidence, confirm Git LFS textures are readable on the VM, or say the capture cannot judge portraits.

## Fact checks

Fact checks about current work name `origin/main` and the open pull request head. A missing file on the local checkout is unknown until those refs are read.

## Skirmish spawns

If a content pass adds enemies meant for existing Skirmishes, assert those encounter spawn lists include the new ids. If the spawn change is later work, keep that caveat on the pull request and do not change encounter design.
