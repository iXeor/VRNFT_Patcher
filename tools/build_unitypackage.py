#!/usr/bin/env python3
"""Build a .unitypackage from the VRNFT_Patcher repository without opening Unity.

Repository files mirror Assets/39milli/VRNFT_Patcher. No .meta files are committed; this
script assigns deterministic GUIDs from asset paths and generates the required
Unity metadata, including importer settings, inside the .unitypackage archive.
"""
from __future__ import annotations

import argparse
import gzip
import hashlib
import io
import os
import re
import tarfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSET_ROOT = "Assets/39milli/VRNFT_Patcher"
EXCLUDED_TOP = {".git", ".github", ".gitignore", ".gitattributes", "tools", "dist", "docs", "skills", "legacy", "LICENSE", "VERSION"}
EXCLUDED_SUFFIXES = {".meta", ".prefab", ".fbx", ".FBX", ".blend", ".vrm"}
GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.MULTILINE)


def guid_for(unity_path: str) -> str:
    return hashlib.sha1(unity_path.encode("utf-8")).hexdigest()[:32]


def make_meta(unity_path: str, is_dir: bool) -> bytes:
    guid = guid_for(unity_path)
    if is_dir:
        return ("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n"
                "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid).encode()
    ext = Path(unity_path).suffix
    if ext in (".png", ".jpg", ".jpeg"):
        tpl = (ROOT / "tools" / "TextureImporter.template.txt").read_text(encoding="utf-8")
        return tpl.replace("{GUID}", guid).encode("utf-8")
    if ext == ".cs":
        return ("fileFormatVersion: 2\nguid: %s\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n"
                "  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n"
                "  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid).encode()
    if ext in (".controller", ".anim", ".asset"):
        if ext == ".controller":
            main_id = 9100000
        elif ext == ".anim":
            main_id = 7400000
        else:
            main_id = 11400000
        return ("fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n"
                "  mainObjectFileID: %d\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % (guid, main_id)).encode()
    return ("fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n"
            "  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid).encode()


def add_entry(tar: tarfile.TarFile, guid: str, unity_path: str, meta: bytes | None, asset: bytes | None) -> None:
    # Unity's importer expects the GUID directory entry first, then asset / asset.meta / pathname.
    dinfo = tarfile.TarInfo(guid)
    dinfo.type = tarfile.DIRTYPE
    dinfo.mode = 0o755
    dinfo.mtime = 0
    tar.addfile(dinfo)
    if asset is not None:
        info = tarfile.TarInfo(f"{guid}/asset")
        info.size = len(asset); info.mode = 0o644; info.mtime = 0
        tar.addfile(info, io.BytesIO(asset))
    if meta is not None:
        info = tarfile.TarInfo(f"{guid}/asset.meta")
        info.size = len(meta); info.mode = 0o644; info.mtime = 0
        tar.addfile(info, io.BytesIO(meta))
    pathinfo = tarfile.TarInfo(f"{guid}/pathname")
    path_bytes = unity_path.encode("utf-8")
    pathinfo.size = len(path_bytes); pathinfo.mode = 0o644; pathinfo.mtime = 0
    tar.addfile(pathinfo, io.BytesIO(path_bytes))


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--output", required=True, help="Output .unitypackage path")
    args = ap.parse_args()
    out = Path(args.output)
    if not out.is_absolute():
        out = ROOT / out
    out.parent.mkdir(parents=True, exist_ok=True)

    entries: dict[str, tuple[Path, bool]] = {}
    for path in sorted(ROOT.rglob("*")):
        rel = path.relative_to(ROOT)
        if rel.parts and rel.parts[0] in EXCLUDED_TOP:
            continue
        if any(part.startswith(".git") for part in rel.parts):
            continue
        if path.suffix in EXCLUDED_SUFFIXES or path.suffix == ".meta":
            continue
        entries[rel.as_posix()] = (path, path.is_dir())

    with tarfile.open(out, "w:gz", format=tarfile.GNU_FORMAT) as tar:
        # Unity's package importer needs the intermediate parent folder entry as well.
        parent_root = ASSET_ROOT.rsplit("/", 1)[0]
        add_entry(tar, guid_for(parent_root), parent_root, make_meta(parent_root, True), None)
        add_entry(tar, guid_for(ASSET_ROOT), ASSET_ROOT, make_meta(ASSET_ROOT, True), None)
        for rel, (path, is_dir) in entries.items():
            unity_path = f"{ASSET_ROOT}/{rel}"
            guid = guid_for(unity_path)
            meta = make_meta(unity_path, is_dir)
            if is_dir:
                add_entry(tar, guid, unity_path, meta, None)
            else:
                add_entry(tar, guid, unity_path, meta, path.read_bytes())

        for source, unity_name in [(ROOT / "LICENSE", "LICENSE.md"), (ROOT / "VERSION", "VERSION.txt")]:
            if source.exists():
                unity_path = f"{ASSET_ROOT}/{unity_name}"
                add_entry(tar, guid_for(unity_path), unity_path, make_meta(unity_path, False), source.read_bytes())

    # Unity's package reader rejects tarfile's extra padding up to the 10 KiB
    # blocking-factor boundary. Keep only the standard two zero end blocks.
    with gzip.open(out, "rb") as f:
        payload = f.read()
    end = ((len(payload.rstrip(b"\0")) + 511) // 512) * 512 + 1024
    tmp = out.with_name(out.name + ".padfix")
    with open(tmp, "wb") as f, gzip.GzipFile(fileobj=f, mode="wb", filename="archtemp.tar", mtime=0) as gz:
        gz.write(payload[:end])
    os.replace(tmp, out)

    print(f"Built {out} ({out.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
