#!/usr/bin/env python3
"""Загрузка open-source PBR-текстур (CC0) с Poly Haven в Refs/pbr/<asset_id>/.

Для каждого ассета качает карты в 1k JPG (Diffuse, nor_gl, Rough, AO, Displacement —
что есть у ассета), проверяет размер/формат через Pillow, пишет рядом SOURCE.md
с метаданными из API (id, название, автор, лицензия, URL, дата, карты, sha256).

Запуск:
    python Refs/tools/fetch_pbr.py            # скачать недостающее и обновить SOURCE.md
    python Refs/tools/fetch_pbr.py --force    # перекачать заново
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import sys
import urllib.request
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PBR_DIR = ROOT / "Refs" / "pbr"
API = "https://polyhaven.com/a/"
ASSETS = {
    # asset_id: карты в порядке вывода (имя в API -> суффикс имени файла)
    "metal_plate": ["Diffuse", "nor_gl", "Rough", "AO", "Displacement"],
    "blue_metal_plate": ["Diffuse", "nor_gl", "Rough", "AO"],
}
RESOLUTION = "1k"
FILE_FORMAT = "jpg"
HEADERS = {"User-Agent": "ElectrobastionVisualRefs/1.0 (educational project)"}
LICENSE = "CC0 1.0 (public domain) — https://polyhaven.com/license"


def fetch_json(url: str) -> dict:
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)


def fetch_bytes(url: str) -> bytes:
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=180) as r:
        return r.read()


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def download_asset(asset_id: str, maps: list[str], force: bool) -> dict:
    out_dir = PBR_DIR / asset_id
    out_dir.mkdir(parents=True, exist_ok=True)
    info = fetch_json(f"https://api.polyhaven.com/info/{asset_id}")
    files = fetch_json(f"https://api.polyhaven.com/files/{asset_id}")
    rows = []
    for m in maps:
        node = files.get(m, {}).get(RESOLUTION, {}).get(FILE_FORMAT)
        if not node or "url" not in node:
            print(f"  ! {asset_id}: карта {m} в {RESOLUTION}/{FILE_FORMAT} недоступна, пропуск")
            continue
        name = node["url"].rsplit("/", 1)[-1]
        dst = out_dir / name
        if force or not dst.exists() or dst.stat().st_size != node.get("size"):
            dst.write_bytes(fetch_bytes(node["url"]))
        with Image.open(dst) as im:
            fmt, size, mode = im.format, im.size, im.mode
            im.verify()
        ok = dst.stat().st_size == node.get("size")
        print(f"  {name}: {fmt} {size[0]}x{size[1]} {mode} {dst.stat().st_size} bytes {'OK' if ok else 'SIZE MISMATCH'}")
        rows.append({
            "map": m, "file": name, "url": node["url"], "format": fmt,
            "width": size[0], "height": size[1], "mode": mode,
            "bytes": dst.stat().st_size, "sha256": sha256(dst),
        })
    meta = {
        "id": asset_id,
        "name": info.get("name"),
        "authors": ", ".join(info.get("authors", {}).keys()),
        "license": LICENSE,
        "page": API + asset_id,
        "downloaded": dt.date.today().isoformat(),
        "resolution": RESOLUTION,
        "format": FILE_FORMAT,
        "maps": rows,
    }
    (out_dir / "source.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    lines = [
        f"# {meta['name']} (`{asset_id}`)",
        "",
        f"- **Источник:** Poly Haven — {meta['page']}",
        f"- **Название:** {meta['name']}",
        f"- **Автор:** {meta['authors']}",
        f"- **Лицензия:** {LICENSE}",
        f"- **Дата загрузки:** {meta['downloaded']}",
        f"- **Набор:** {RESOLUTION}, {FILE_FORMAT.upper()}, {len(rows)} карт, {sum(r['bytes'] for r in rows) / 1e6:.2f} МБ",
        "",
        "## Карты",
        "",
        "| Карта | Файл | Размер | Байт | SHA-256 (12) |",
        "|---|---|---|---|---|",
    ]
    for r in rows:
        lines.append(f"| {r['map']} | `{r['file']}` | {r['width']}×{r['height']} {r['format']} | {r['bytes']} | `{r['sha256'][:12]}` |")
    lines += [
        "",
        "## Как использовать",
        "",
        "- `nor_gl` — normal map в OpenGL-конвенции (Y+), подходит для Unity/Blender/Godot.",
        "- В Unity импортировать normal map с Texture Type = Normal map; `Rough` — в Smoothness (инверсия).",
        "- Если в проекте появится 3D/URP-материал для башни или панели, эти карты — готовый тайлящийся PBR-сет.",
        "",
    ]
    (out_dir / "SOURCE.md").write_text("\n".join(lines), encoding="utf-8")
    return meta


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()
    total = 0
    for asset_id, maps in ASSETS.items():
        print(f"[{asset_id}]")
        meta = download_asset(asset_id, maps, args.force)
        total += sum(r["bytes"] for r in meta["maps"])
    print(f"total: {total} bytes ({total / 1e6:.2f} MB)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
