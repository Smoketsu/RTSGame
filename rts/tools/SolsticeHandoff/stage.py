"""Stage available Solstice releases in a new directory. Never modifies a Unity tree."""
import argparse
import csv
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import shutil
import tempfile
import wave
import zipfile

ROOT = Path(__file__).resolve().parent
CATALOG = json.loads((ROOT / "packages.json").read_text(encoding="utf8"))
FIELD = "Solstice-Battlefield-Audio-Unity.zip"
CLASSIC = "Solstice-Classic-Alerts-Unity-V2.zip"


def verify_audio(root, field):
    manifest = "Reference/Manifest.csv" if field else "Verification/masters.csv"
    expected = 512 if field else 5
    found = set()
    with (root / manifest).open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            relative = row["file"] if field else "Assets/Resources/SolsticeField/Alerts/" + row["name"]
            file = (root / relative).resolve()
            if not file.is_relative_to(root.resolve()) or file in found:
                raise ValueError("Invalid or repeated manifest entry " + relative)
            data = file.read_bytes()
            if hashlib.sha256(data).hexdigest() != row["sha256"]:
                raise ValueError("Checksum mismatch " + relative)
            with wave.open(io.BytesIO(data), "rb") as audio:
                if (audio.getframerate(), audio.getsampwidth(), audio.getnchannels()) != (48000, 2, int(row["channels"])):
                    raise ValueError("Audio format mismatch " + relative)
            found.add(file)
    if len(found) != expected or found != {p.resolve() for p in root.rglob("*.wav")}:
        raise ValueError(f"Expected exactly {expected} WAVs in {root}")
    print(f"{root.name}: verified {len(found)} WAV files")


def unpack(archive, dest):
    with zipfile.ZipFile(archive) as z:
        for entry in z.infolist():
            p = PurePosixPath(entry.filename)
            if p.is_absolute() or ".." in p.parts or "\\" in entry.filename or ":" in entry.filename:
                raise ValueError("Unsafe package path " + entry.filename)
            if entry.is_dir():
                continue
            target = dest.joinpath(*p.parts)
            target.parent.mkdir(parents=True, exist_ok=True)
            with z.open(entry) as source, target.open("xb") as output:
                shutil.copyfileobj(source, output)
    if archive.name in (FIELD, CLASSIC):
        field = archive.name == FIELD
        marker = "Reference/Manifest.csv" if field else "Verification/masters.csv"
        matches = list(dest.rglob(marker))
        if len(matches) != 1:
            raise ValueError("Missing or ambiguous manifest " + archive.name)
        verify_audio(matches[0].parent.parent, field)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("downloads", type=Path, help="Directory containing the original release files")
    parser.add_argument("output", type=Path, help="New staging directory outside the Unity project")
    args = parser.parse_args()
    out = args.output.resolve()
    if out.exists() or out.is_relative_to(ROOT.parents[1]) or any(
        (parent / "rts/src/Game/Assets").is_dir() for parent in out.parents
    ):
        parser.error("Use a new folder outside the repository.")
    if not args.downloads.is_dir():
        parser.error("Downloads folder does not exist.")
    out.parent.mkdir(parents=True, exist_ok=True)
    present = [name for name in CATALOG if (args.downloads / name).is_file()]
    if not present:
        parser.error("No matching packages. See packages.json for exact filenames.")
    with tempfile.TemporaryDirectory(dir=out.parent) as temp:
        staging = Path(temp) / "releases"
        staging.mkdir()
        hashes = []
        for name in present:
            file = args.downloads / name
            if file.stat().st_size != CATALOG[name]:
                raise ValueError(f"Unexpected release size for {name}. Check the version before using it.")
            with file.open("rb") as src:
                hashes.append(hashlib.file_digest(src, "sha256").hexdigest() + "  " + name)
            if file.suffix == ".zip":
                unpack(file, staging / file.stem)
            else:
                shutil.copyfile(file, staging / name)
        (staging / "source-sha256.txt").write_text("\n".join(hashes) + "\n", encoding="utf8")
        missing = [name for name in CATALOG if name not in present]
        (staging / "not-supplied.txt").write_text("\n".join(missing) + "\n", encoding="utf8")
        staging.rename(out)
    print(f"Staged {len(present)} releases under {out}. No files installed.")
    print("See not-supplied.txt for optional and missing releases.")


if __name__ == "__main__":
    main()
