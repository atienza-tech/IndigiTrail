#!/usr/bin/env python3
"""Generate IndigiTrail voice manifest and recording sheet from serialized Unity scenes.

Usage: python regenerate_voice_manifest.py "C:/IndigiTrail/Assets/Scenes" "C:/IndigiTrail/Assets/Resources/IndigiTrail/Voice"

Install PyYAML if needed: python -m pip install pyyaml
This script reads scene YAML; it does not modify .unity scenes or NPC conversations.
"""
from __future__ import annotations

import csv
import hashlib
import json
from pathlib import Path
import re
import sys
import unicodedata

try:
    import yaml
except ImportError:
    raise SystemExit("PyYAML is required: python -m pip install pyyaml")

PATTERN = re.compile(
    r"(?ms)^  m_EditorClassIdentifier: Assembly-CSharp::DialogueEditor.NPCConversation\n(.*?)(?=^--- !u!|\Z)"
)
JSON_PATTERN = re.compile(r"(?ms)^  json: (.*?)(?=^  saveVersion:)")


def normalize(value: str) -> str:
    return " ".join((value or "").split())


def safe_slug(value: str) -> str:
    value = unicodedata.normalize("NFKD", value).encode("ascii", "ignore").decode("ascii")
    return re.sub(r"[^a-z0-9]+", "_", value.lower()).strip("_")[:30] or "speaker"


def build(scene_directory: Path, output_directory: Path) -> None:
    scenes = sorted(scene_directory.rglob("*.unity"))
    if not scenes:
        raise SystemExit(f"No .unity files found in: {scene_directory}")

    records: list[dict[str, str]] = []
    seen: set[tuple[str, str, str]] = set()
    for scene in scenes:
        data = scene.read_text(encoding="utf-8-sig").replace("\r\n", "\n")
        for block in PATTERN.findall(data):
            match = JSON_PATTERN.search(block)
            if match is None:
                continue
            try:
                serialized = yaml.safe_load("json: " + match.group(1))["json"]
                speech_nodes = json.loads(serialized).get("SpeechNodes", [])
            except (ValueError, yaml.YAMLError, KeyError, TypeError) as exc:
                print(f"WARNING: Cannot parse NPCConversation in {scene.name}: {exc}")
                continue

            for speech in speech_nodes:
                spoken_text = normalize(speech.get("Text") or "")
                speaker = normalize(speech.get("Name") or "")
                if not spoken_text:
                    continue
                unique = (scene.stem.lower(), speaker.lower(), spoken_text)
                if unique in seen:
                    continue
                seen.add(unique)
                digest = hashlib.sha1("\u001f".join(unique).encode("utf-8")).hexdigest()[:12]
                file_basename = f"{safe_slug(speaker)}_{digest}"
                relative_clip = f"{scene.stem}/{file_basename}"
                records.append({
                    "scene": scene.stem,
                    "speaker": speaker,
                    "text": spoken_text,
                    "path": f"IndigiTrail/Voice/Clips/{relative_clip}",
                    "file": relative_clip + ".ogg",
                })

    output_directory.mkdir(parents=True, exist_ok=True)
    (output_directory / "voice_manifest.json").write_text(
        json.dumps({"entries": [{k: v for k, v in rec.items() if k != "file"} for rec in records]},
                   ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    with (output_directory / "voice_recording_sheet.csv").open(
        "w", encoding="utf-8-sig", newline=""
    ) as file:
        writer = csv.DictWriter(file, fieldnames=["scene", "speaker", "text", "file"])
        writer.writeheader()
        for rec in records:
            writer.writerow({key: rec[key] for key in writer.fieldnames})

    print(f"Found {len(records)} unique voice lines in {len(scenes)} scene files")
    print("Outputs:", output_directory / "voice_manifest.json",
          output_directory / "voice_recording_sheet.csv")
    print("Place clips under Assets/Resources/IndigiTrail/Voice/Clips/ using the 'file' column.")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("Usage: python regenerate_voice_manifest.py <Unity Assets/Scenes> <output folder>")
    build(Path(sys.argv[1]), Path(sys.argv[2]))
