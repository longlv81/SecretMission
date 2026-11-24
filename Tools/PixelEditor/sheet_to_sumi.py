#!/usr/bin/env python3
"""Turn a sprite sheet (PNG, optionally with its Unity .meta) into a Sumi Pixel project (.sumi.json).

Frames come from the .meta sprite rects when present (Unity rects are measured from the bottom-left),
otherwise from --frame WxH cells read left to right, top to bottom. Frame durations can come from a
manifest JSON ({"frames":[{"ms":..}]}) or --ms.

    python3 Tools/PixelEditor/sheet_to_sumi.py Player_Ninja_Idle.png -o Player_Ninja_Idle.sumi.json
"""
from __future__ import annotations

import argparse
import base64
import io
import json
import re
from pathlib import Path

from PIL import Image


def meta_rects(meta: Path, sheet_h: int):
    text = meta.read_text(encoding="utf-8")
    rects = []
    for m in re.finditer(r"name: (\S+)\s+rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)", text):
        x, y, w, h = map(int, m.groups()[1:])
        rects.append((x, sheet_h - y - h, w, h))
    return rects


def png_data_url(img: Image.Image) -> str:
    buf = io.BytesIO()
    img.save(buf, "PNG")
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode()


def convert(sheet: Path, frame: tuple[int, int] | None, ms: list[int] | int, palette: list[str] | None, name: str | None) -> dict:
    img = Image.open(sheet).convert("RGBA")
    meta = sheet.with_name(sheet.name + ".meta")
    rects = meta_rects(meta, img.height) if meta.exists() and frame is None else []
    if not rects:
        fw, fh = frame or (img.height, img.height)
        rects = [(c * fw, r * fh, fw, fh) for r in range(img.height // fh) for c in range(img.width // fw)]
    cels = [img.crop((x, y, x + w, y + h)) for x, y, w, h in rects]
    while len(cels) > 1 and cels[-1].getbbox() is None:
        cels.pop()
    w, h = cels[0].size
    if not palette:
        colours = {}
        for c in cels:
            for count, px in c.getcolors(1 << 16) or []:
                if px[3]:
                    colours[px] = colours.get(px, 0) + count
        top = sorted(colours, key=colours.get, reverse=True)[:64]
        palette = ["#%02x%02x%02x" % p[:3] + ("" if p[3] == 255 else "%02x" % p[3]) for p in top]
    durs = ms if isinstance(ms, list) else [ms] * len(cels)
    return {
        "app": "sumi-pixel", "version": 1, "name": name or sheet.stem, "w": w, "h": h, "palette": palette,
        "layers": [{"name": name or sheet.stem, "visible": True, "opacity": 1}],
        "frames": [{"dur": durs[i] if i < len(durs) else durs[-1], "cels": [png_data_url(c)]} for i, c in enumerate(cels)],
    }


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("sheet", type=Path)
    ap.add_argument("-o", "--out", type=Path)
    ap.add_argument("--frame", help="cell size WxH; default: rects from the .meta, else square cells")
    ap.add_argument("--ms", type=int, default=100, help="duration of every frame")
    ap.add_argument("--manifest", type=Path, help="JSON with frames[].ms (e.g. a .frames.json export)")
    a = ap.parse_args()
    frame = tuple(map(int, a.frame.lower().split("x"))) if a.frame else None
    ms: list[int] | int = a.ms
    if a.manifest:
        ms = [f["ms"] for f in json.loads(a.manifest.read_text())["frames"]]
    doc = convert(a.sheet, frame, ms, None, None)
    out = a.out or a.sheet.with_suffix(".sumi.json")
    out.write_text(json.dumps(doc), encoding="utf-8")
    print(f"{out}: {len(doc['frames'])} frames of {doc['w']}x{doc['h']}")


if __name__ == "__main__":
    main()
