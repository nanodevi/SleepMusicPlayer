"""Build the tracked Unity package, checksum and VPM listing from the repository root."""
from hashlib import sha256
import json
from pathlib import Path
import subprocess
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
package = "com.nanodevi.sleep-music-player"
folder = root / "Packages" / package
manifest = json.loads((folder / "package.json").read_bytes())
version = manifest["version"]
out = root / "dist"
out.mkdir(exist_ok=True)
archive = out / f"{package}-{version}.zip"
url = f"https://github.com/nanodevi/SleepMusicPlayer/releases/download/v{version}/{archive.name}"
if manifest["name"] != package or manifest["url"] != url:
    raise SystemExit("Check package ID, version and release URL in package.json")

raw = subprocess.check_output(["git", "ls-files", "-z", "--", "."], cwd=folder)
names = sorted(raw.decode("utf-8").strip("\0").split("\0"))
if "package.json" not in names or "LICENSE" not in names:
    raise SystemExit("Missing package.json or LICENSE")
for name in names:
    if not name.endswith(".meta") and name + ".meta" not in names:
        raise SystemExit(f"Missing metadata for {name}")
    for parent in Path(name).parents:
        if parent != Path(".") and parent.as_posix() + ".meta" not in names:
            raise SystemExit(f"Missing folder metadata for {parent}")

with ZipFile(archive, "w") as z:
    for name in names:
        data = (folder / name).read_bytes()
        entry = ZipInfo(name)
        entry.create_system = 3
        entry.external_attr = 0o100644 << 16
        z.writestr(entry, data, compress_type=ZIP_DEFLATED, compresslevel=9)

digest = sha256(archive.read_bytes()).hexdigest()
archive.with_suffix(".zip.sha256").write_bytes(f"{digest}  {archive.name}\n".encode())
index = root / "docs" / "index.json"
index.parent.mkdir(exist_ok=True)
listing = json.loads(index.read_bytes()) if index.exists() else {
    "name": "nanodevi · SleepMusicPlayer",
    "id": "com.nanodevi.sleep-music-vpm",
    "url": "https://nanodevi.github.io/SleepMusicPlayer/index.json",
    "author": "nanodevi",
    "packages": {package: {"versions": {}}},
}
versions = listing["packages"][package]["versions"]
release = dict(manifest, zipSHA256=digest)
if version in versions and versions[version] != release:
    raise SystemExit("Existing listing entry differs. Bump the version before publishing changes.")
versions[version] = release
index.write_bytes((json.dumps(listing, ensure_ascii=False, indent=2) + "\n").encode())
print(f"{archive.name}  {len(names)} files  SHA256 {digest}")
