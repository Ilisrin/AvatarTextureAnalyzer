"""Build the Unity package from the explicit runtime allowlist. Python 3.9+."""
from pathlib import Path
import gzip
import io
import re
import tarfile

ROOT = Path(__file__).resolve().parents[1]
FOLDER = Path("Assets/RavenStudio/AvatarTextureAnalyzer")
FILES = [
    ".", "Editor", "README.txt", "LICENSE.txt",
    "Editor/RavenStudio.AvatarTextureAnalyzer.Editor.asmdef",
    "Editor/TextureBudget.cs", "Editor/TextureScan.cs", "Editor/AvatarTextureWindow.cs",
]
OUTPUT = ROOT / "dist/RavenStudio_AvatarTextureAnalyzer_0.1.0.unitypackage"


def write_member(archive, path, content):
    entry = tarfile.TarInfo(path)
    entry.size = len(content)
    entry.mode = 0o644
    entry.mtime = 0
    archive.addfile(entry, io.BytesIO(content))


def build():
    members = {}
    guids = set()
    for name in FILES:
        relative = FOLDER / name
        asset = ROOT / relative
        if not asset.exists() or ROOT not in asset.resolve().parents:
            raise ValueError(relative)
        meta = Path(str(asset) + ".meta").read_bytes()
        guid = re.search(rb"^guid: ([0-9a-f]{32})\s*$", meta, re.M).group(1).decode()
        if guid in guids:
            raise ValueError("Duplicate GUID: " + guid)
        guids.add(guid)
        members[guid + "/pathname"] = relative.as_posix().encode()
        members[guid + "/asset.meta"] = meta
        if asset.is_file():
            members[guid + "/asset"] = asset.read_bytes()
        elif b"folderAsset: yes" not in meta:
            raise ValueError("Missing folder metadata")
    OUTPUT.parent.mkdir(exist_ok=True)
    with OUTPUT.open("wb") as out, gzip.GzipFile(filename="", fileobj=out, mode="wb", mtime=0) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.USTAR_FORMAT) as package:
            for guid in sorted(guids):
                folder = tarfile.TarInfo(guid + "/")
                folder.type = tarfile.DIRTYPE
                folder.mode = 0o755
                package.addfile(folder)
                for suffix in ("/asset", "/asset.meta", "/pathname"):
                    key = guid + suffix
                    if key in members:
                        write_member(package, key, members[key])
    with tarfile.open(OUTPUT, "r:gz") as package:
        stored = {m.name: package.extractfile(m).read() for m in package if m.isfile()}
        if stored != members:
            raise ValueError("Archive verification failed")
    print(f"{OUTPUT.name}: verified {len(guids)} entries")


if __name__ == "__main__":
    build()
