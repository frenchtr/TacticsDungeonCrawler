#!/usr/bin/env python3
"""Decode-check retained TAC-104 Attack and Move recording bundles."""

from __future__ import annotations

import json
import math
import subprocess
import sys
from pathlib import Path


REQUIRED_SUFFIXES = (
    ".webm",
    ".start.snapshot.json",
    ".settled.snapshot.json",
    ".command-log.json",
    ".bundle.json",
)


def fail(reason: str) -> None:
    print(reason, file=sys.stderr)
    raise SystemExit(1)


def ebml_doctype(path: Path) -> str:
    data = path.read_bytes()
    if len(data) < 8 or data[:4] != b"\x1a\x45\xdf\xa3":
        return ""
    if b"webm" in data[:128]:
        return "webm"
    if b"matroska" in data[:128]:
        return "matroska"
    return ""


def decode_frames(path: Path) -> tuple[str, int]:
    probe = subprocess.run(
        [
            "ffprobe",
            "-v",
            "error",
            "-count_frames",
            "-select_streams",
            "v:0",
            "-show_entries",
            "stream=codec_name,nb_read_frames",
            "-of",
            "json",
            str(path),
        ],
        capture_output=True,
        text=True,
        check=False,
    )
    if probe.returncode != 0:
        fail(f"ffprobe could not decode {path.name}.")
    payload = json.loads(probe.stdout)
    stream = payload["streams"][0]
    codec = stream.get("codec_name", "")
    frames = int(stream.get("nb_read_frames") or 0)
    decode = subprocess.run(
        ["ffmpeg", "-v", "error", "-xerror", "-i", str(path), "-f", "null", "-"],
        capture_output=True,
        text=True,
        check=False,
    )
    if decode.returncode != 0:
        fail(f"ffmpeg could not fully decode {path.name}.")
    return codec, frames


def validate_bundle(folder: Path, decode: bool) -> tuple[str, int, float]:
    beat = folder.name
    if not beat.startswith("combat-") or beat.count("-") < 2:
        fail(f"{beat} is not a combat-<action>-<n> bundle.")
    files = [path.name for path in folder.iterdir() if path.is_file()]
    expected = [beat + suffix for suffix in REQUIRED_SUFFIXES]
    if sorted(files) != sorted(expected):
        fail(f"{beat} must contain exactly the five bundle files.")
    bundle = json.loads((folder / f"{beat}.bundle.json").read_text())
    if bundle.get("complete") is not True:
        fail(f"{beat} bundle JSON is incomplete.")
    start = json.loads((folder / f"{beat}.start.snapshot.json").read_text())
    settled = json.loads((folder / f"{beat}.settled.snapshot.json").read_text())
    for snapshot in (start, settled):
        for field in ("beat", "seed", "isBusy", "currentSide", "round", "outcome", "characters"):
            if field not in snapshot:
                fail(f"{beat} snapshot is missing {field}.")
    json.loads((folder / f"{beat}.command-log.json").read_text())
    clip = folder / f"{beat}.webm"
    if not clip.exists() or clip.stat().st_size <= 0:
        fail(f"{beat} clip is missing or empty.")
    if ebml_doctype(clip) != "webm":
        fail(f"{beat} clip container is not WebM.")
    duration = float(bundle.get("durationSeconds") or 0)
    frames = 0
    if decode:
        codec, frames = decode_frames(clip)
        if codec != "vp8":
            fail(f"{beat} clip codec is not VP8.")
        if frames <= 0:
            fail(f"{beat} clip decoded no frames.")
        expected_frames = max(1, int(round(duration * 30)))
        if abs(frames - expected_frames) > 1:
            fail(f"{beat} decoded frame count {frames} is not consistent with duration {duration}.")
    action = "attack" if "-attack-" in beat else "move"
    return action, frames, duration


def main() -> None:
    if len(sys.argv) != 2:
        fail("Usage: validate_recording_bundles.py <retain-root>")
    root = Path(sys.argv[1])
    if not root.is_dir():
        fail("Current-run recording folder is missing.")
    attacks: list[int] = []
    moves: list[int] = []
    for folder in sorted(path for path in root.iterdir() if path.is_dir()):
        action, frames, _duration = validate_bundle(folder, True)
        if action == "attack":
            attacks.append(frames)
        elif action == "move":
            moves.append(frames)
    if not attacks:
        fail("Current-run Attack recording bundle is missing.")
    if not moves:
        fail("Current-run Move recording bundle is missing.")
    if max(attacks) <= min(attacks) and len(attacks) > 1:
        fail("Longer Attack recordings must decode more frames than shorter ones.")
    if max(moves) <= min(moves) and len(moves) > 1:
        fail("Longer Move recordings must decode more frames than shorter ones.")
    print(f"Validated {len(attacks)} Attack and {len(moves)} Move bundles.")


if __name__ == "__main__":
    main()
