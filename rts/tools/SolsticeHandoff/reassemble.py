"""Rebuild and verify the packaged Solstice releases without touching Unity."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="new directory for the verified releases")
    out = parser.parse_args().output.resolve()
    if out.exists():
        parser.error("Choose a new output directory; existing files will not be replaced.")
    manifest = json.loads((ROOT / "bundles.json").read_text(encoding="utf-8"))
    out.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=out.parent) as tmp:
        staging = Path(tmp) / "packages"
        staging.mkdir()
        for name, spec in manifest.items():
            source = ROOT / "parts" / name
            target = staging / name
            with target.open("xb") as dest:
                for i in range(spec["count"]):
                    width = spec.get("block_size")
                    folder = source / f"block{i // width:02d}" if width else source
                    with (folder / f"part{i:04d}").open("rb") as src:
                        shutil.copyfileobj(src, dest)
            with target.open("rb") as stream:
                digest = hashlib.file_digest(stream, "sha256").hexdigest()
            if target.stat().st_size != spec["size"] or digest != spec["sha256"]:
                raise SystemExit(f"{name}: size or SHA-256 mismatch; no ZIPs were installed.")
            print(f"Verified {name}: {digest}")
        if out.exists():
            parser.error("Output directory appeared during verification; refusing to replace it.")
        staging.rename(out)

if __name__ == "__main__":
    main()
