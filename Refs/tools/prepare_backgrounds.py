#!/usr/bin/env python3
"""Repro-скрипт: GPT-исходники из Refs/generated_src -> фоны UGUI 1920x1080 RGB PNG.

Берёт:
    Refs/generated_src/settings_background_gpt.webp
    Refs/generated_src/end_game_background_gpt.webp
и перезаписывает ими:
    Assets/Electrobastion/UI/Images/settings_background.png
    Assets/Electrobastion/UI/Images/end_game_background.png

Cover-ресайз (LANCZOS) до 1920x1080, RGB без альфы. Файлы .meta не трогаются,
поэтому GUID и настройки импорта в Unity сохраняются.

Первый запуск дополнительно сохраняет оригиналы-плейсхолдеры в Refs/before/
(если их там ещё нет).

Запуск из любой директории:
    python Refs/tools/prepare_backgrounds.py           # конвертировать и проверить
    python Refs/tools/prepare_backgrounds.py --check   # только проверить текущие файлы
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]  # корень git-репозитория Electrobastion
SRC_DIR = ROOT / "Refs" / "generated_src"
DST_DIR = ROOT / "Assets" / "Electrobastion" / "UI" / "Images"
BEFORE_DIR = ROOT / "Refs" / "before"

TARGET_SIZE = (1920, 1080)
TARGET_MODE = "RGB"

# (исходник GPT, имя итогового фона в Assets)
JOBS = [
    ("settings_background_gpt.webp", "settings_background.png"),
    ("end_game_background_gpt.webp", "end_game_background.png"),
]


def cover_resize(im: Image.Image, size: tuple[int, int]) -> Image.Image:
    """Масштабирует с сохранением пропорций под полное покрытие size (без полей)."""
    tw, th = size
    sw, sh = im.size
    scale = max(tw / sw, th / sh)
    nw, nh = max(tw, round(sw * scale)), max(th, round(sh * scale))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    left = (nw - tw) // 2
    top = (nh - th) // 2
    return resized.crop((left, top, left + tw, top + th))


def describe(path: Path) -> str:
    with Image.open(path) as im:
        fmt, size, mode = im.format, im.size, im.mode
    return f"{fmt} {size[0]}x{size[1]} {mode} {path.stat().st_size} bytes"


def check(dst: Path) -> bool:
    ok = True
    if not dst.exists():
        print(f"  FAIL: нет файла {dst.relative_to(ROOT)}")
        return False
    with Image.open(dst) as im:
        im.verify()  # целостность потока
    with Image.open(dst) as im:
        if im.format != "PNG":
            print(f"  FAIL: {dst.name}: формат {im.format}, ожидался PNG")
            ok = False
        if im.size != TARGET_SIZE:
            print(f"  FAIL: {dst.name}: размер {im.size}, ожидался {TARGET_SIZE}")
            ok = False
        if im.mode != TARGET_MODE:
            print(f"  FAIL: {dst.name}: режим {im.mode}, ожидался {TARGET_MODE}")
            ok = False
    if ok:
        print(f"  OK: {dst.relative_to(ROOT).as_posix()} -> {describe(dst)}")
    return ok


def convert(src: Path, dst: Path) -> None:
    if not src.exists():
        raise FileNotFoundError(f"нет исходника: {src}")
    # Плейсхолдер сохраняем один раз, до первой перезаписи.
    BEFORE_DIR.mkdir(parents=True, exist_ok=True)
    backup = BEFORE_DIR / dst.name
    if not backup.exists() and dst.exists():
        backup.write_bytes(dst.read_bytes())
        print(f"  сохранён плейсхолдер: {backup.relative_to(ROOT).as_posix()}")
    with Image.open(src) as im:
        im.load()
        out = cover_resize(im.convert(TARGET_MODE), TARGET_SIZE)
    tmp = dst.with_suffix(".png.tmp")
    out.save(tmp, format="PNG", optimize=True)
    tmp.replace(dst)  # атомарная замена, .meta рядом не трогается
    print(f"  {src.name} ({im.size[0]}x{im.size[1]} {im.mode}) -> {dst.relative_to(ROOT).as_posix()}")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--check", action="store_true", help="только проверить итоговые файлы")
    args = ap.parse_args()

    ok = True
    for src_name, dst_name in JOBS:
        src = SRC_DIR / src_name
        dst = DST_DIR / dst_name
        if not args.check:
            print(f"[convert] {dst_name}")
            convert(src, dst)
        print(f"[check] {dst_name}")
        ok &= check(dst)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
