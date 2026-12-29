#!/usr/bin/env python3
"""Reusable Per-Link Snap & Surgical Hygiene Helper for Sequential Dual-Anchor Chaining.

Wraps sibling ``snap_pixel_art.py`` for a single generated animation frame or sprite,
applies strictly safe generic pixel hygiene (binary alpha, orphan speck removal,
optional 1px exterior ink seal, 4-enclosed pinhole fill, optional ground-line lock),
exports both the native clean frame and a nearest-neighbor scaled transparent anchor
PNG safe for Nano Banana Dual-Anchor chaining, and prints quantitative telemetry.

Usage:
  python snap_chain_link.py <raw_img> <out_prefix> --base-palette <base.png> --canvas 64x64 --ground-y 59
"""

from __future__ import annotations

import argparse
import os
import subprocess
import sys
from collections import deque
from pathlib import Path
from typing import Iterable

from PIL import Image


def _iter_rgba(im: Image.Image) -> list[tuple[int, int, int, int]]:
    """Pillow-compatible flattened RGBA pixel iterator."""
    if hasattr(im, "get_flattened_data"):
        return list(im.get_flattened_data())
    return list(im.getdata())


def _parse_hex_rgb(val: str) -> tuple[int, int, int]:
    h = val.strip()
    if h.startswith("#"):
        h = h[1:]
    if len(h) != 6:
        raise ValueError(f"Expected 6-digit hex color, got: {val!r}")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def _rgb_to_hex(rgb: tuple[int, int, int]) -> str:
    return f"#{rgb[0]:02X}{rgb[1]:02X}{rgb[2]:02X}"


def _parse_canvas(spec: str) -> tuple[int, int]:
    parts = spec.lower().split("x")
    if len(parts) != 2:
        raise ValueError(f"Invalid --canvas format {spec!r}; expected WxH (e.g. 64x64)")
    w, h = int(parts[0]), int(parts[1])
    if w <= 0 or h <= 0:
        raise ValueError(f"Canvas dimensions must be positive: {w}x{h}")
    return w, h


def _extract_palette_from_image(path: Path) -> list[tuple[int, int, int]]:
    if not path.exists():
        raise ValueError(f"--base-palette image not found: {path}")
    im = Image.open(path).convert("RGBA")
    cols = sorted({(r, g, b) for r, g, b, a in _iter_rgba(im) if a > 0})
    if not cols:
        raise ValueError(f"No opaque pixels found in --base-palette image: {path}")
    return cols


def binarize_alpha(im: Image.Image, threshold: int = 128) -> Image.Image:
    out = im.copy()
    w, h = out.size
    px = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= threshold else (0, 0, 0, 0)
    return out


def remove_orphans(im: Image.Image, max_size: int = 2) -> Image.Image:
    if max_size <= 0:
        return im.copy()
    out = im.copy()
    w, h = out.size
    px = out.load()
    seen = [[False] * w for _ in range(h)]
    comps: list[list[tuple[int, int]]] = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 0 and not seen[y][x]:
                q = deque([(x, y)])
                seen[y][x] = True
                cells: list[tuple[int, int]] = []
                while q:
                    cx, cy = q.popleft()
                    cells.append((cx, cy))
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny][3] > 0:
                            seen[ny][nx] = True
                            q.append((nx, ny))
                comps.append(cells)
    if not comps:
        return out
    comps.sort(key=len, reverse=True)
    for comp in comps[1:]:
        if len(comp) <= max_size:
            for cx, cy in comp:
                px[cx, cy] = (0, 0, 0, 0)
    return out


def fill_pinholes(im: Image.Image, ink_rgba: tuple[int, int, int, int]) -> Image.Image:
    out = im.copy()
    w, h = out.size
    px = out.load()
    fills: list[tuple[int, int, tuple[int, int, int, int]]] = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if px[x, y][3] == 0 and all(
                px[x + dx, y + dy][3] > 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
            ):
                nbrs = [px[x + dx, y + dy] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                non_ink = [c for c in nbrs if c[:3] != ink_rgba[:3]]
                fills.append((x, y, non_ink[0] if non_ink else ink_rgba))
    for x, y, color in fills:
        px[x, y] = color
    return out


def seal_outline(im: Image.Image, ink_rgba: tuple[int, int, int, int]) -> Image.Image:
    out = im.copy()
    w, h = out.size
    px = out.load()
    to_ink: set[tuple[int, int]] = set()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 0 and px[x, y][:3] != ink_rgba[:3]:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] == 0:
                        to_ink.add((nx, ny))
    for nx, ny in to_ink:
        px[nx, ny] = ink_rgba
    return out


def count_orphans(im: Image.Image) -> int:
    w, h = im.size
    px = im.load()
    seen = [[False] * w for _ in range(h)]
    comps = 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 0 and not seen[y][x]:
                comps += 1
                q = deque([(x, y)])
                seen[y][x] = True
                while q:
                    cx, cy = q.popleft()
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny][3] > 0:
                            seen[ny][nx] = True
                            q.append((nx, ny))
    return max(0, comps - 1)


def count_pinholes(im: Image.Image) -> int:
    w, h = im.size
    px = im.load()
    return sum(
        1
        for y in range(1, h - 1)
        for x in range(1, w - 1)
        if px[x, y][3] == 0
        and all(px[x + dx, y + dy][3] > 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
    )


def align_ground(im: Image.Image, ground_y: int) -> tuple[Image.Image, int, bool]:
    """Shift sprite vertically so bottom opaque row equals ``ground_y``.

    Returns ``(shifted_image, dy, clipped)``. Note that sealing runs before
    alignment, so if sealing added an ink row at ``ground_y + 1``, this shifts
    the sprite up by 1px and sets ``clipped=True`` if row 0 would be cropped.
    """
    w, h = im.size
    px = im.load()
    ys = [y for y in range(h) for x in range(w) if px[x, y][3] > 0]
    if not ys:
        return im, 0, False
    min_y, max_y = min(ys), max(ys)
    dy = ground_y - max_y
    if dy == 0:
        return im, 0, False
    clipped = (min_y + dy < 0) or (max_y + dy >= h)
    shifted = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    shifted.alpha_composite(im, (0, dy))
    return shifted, dy, clipped


def _format_hex_list(colors: Iterable[tuple[int, int, int]]) -> str:
    return ",".join(_rgb_to_hex(c) for c in colors)


def build_parser() -> argparse.ArgumentParser:
    ap = argparse.ArgumentParser(
        description="Snap a single animation chain link via snap_pixel_art.py and apply safe pixel hygiene."
    )
    ap.add_argument("raw_img", help="Input raw generated image (e.g., PNG/JPG on flat chroma BG).")
    ap.add_argument("out_prefix", help="Output path prefix (parent directory is created if missing).")

    pal_group = ap.add_mutually_exclusive_group()
    pal_group.add_argument(
        "--base-palette",
        help="Path to approved Base PNG; extracts its exact unique RGB hexes for strict palette lock.",
    )
    pal_group.add_argument(
        "--palette",
        help="Comma-separated hex palette passed directly to snap_pixel_art.py.",
    )
    pal_group.add_argument(
        "--palette-preset",
        help="Named palette preset passed directly to snap_pixel_art.py.",
    )

    ap.add_argument(
        "--colors",
        type=int,
        default=16,
        help="Color budget passed to snap_pixel_art.py when no explicit palette option is set (default: 16).",
    )
    ap.add_argument("--canvas", default="64x64", help="Target native canvas WxH (default: 64x64).")
    ap.add_argument(
        "--anchor",
        choices=["bottom", "center"],
        default="bottom",
        help="Canvas placement anchor passed to snap_pixel_art.py (default: bottom).",
    )
    ap.add_argument("--margin", type=int, default=4, help="Canvas margin passed to snap_pixel_art.py (default: 4).")
    ap.add_argument("--pixel-size", type=float, default=None, help="Optional explicit pixel-size override (float).")
    ap.add_argument("--fit-scale", action="store_true", help="Pass --fit-scale to snap_pixel_art.py.")

    ap.add_argument("--ink", default="#181425", help="Outline ink hex used for sealing & pinhole fallback (default: #181425).")
    ap.add_argument("--max-orphan", type=int, default=2, help="Remove 4-connected islands up to this pixel count (default: 2).")
    ap.add_argument("--no-seal", action="store_true", help="Skip 1px exterior outline sealing (runs before --ground-y).")
    ap.add_argument("--ground-y", type=int, default=None, help="Optional bottom opaque row lock within 0..H-1 (e.g., 59).")
    ap.add_argument("--scale", type=int, default=8, help="Nearest-neighbor scale for clean anchor export (default: 8).")
    ap.add_argument(
        "--snap-script",
        default=str(Path(__file__).resolve().parent / "snap_pixel_art.py"),
        help="Path to snap_pixel_art.py (default: sibling script).",
    )
    return ap


def main() -> int:
    ap = build_parser()
    args = ap.parse_args()

    raw_path = Path(args.raw_img)
    if not raw_path.exists():
        print(f"ERROR: Input image not found: {raw_path}", file=sys.stderr)
        return 2

    snap_script = Path(args.snap_script)
    if not snap_script.exists():
        print(f"ERROR: snap_pixel_art.py not found: {snap_script}", file=sys.stderr)
        return 2

    try:
        canvas_w, canvas_h = _parse_canvas(args.canvas)
        if args.scale < 1:
            raise ValueError(f"--scale must be >= 1, got {args.scale}")
        if args.ground_y is not None and not (0 <= args.ground_y < canvas_h):
            raise ValueError(f"--ground-y {args.ground_y} out of range 0..{canvas_h - 1}")
        ink_rgb = _parse_hex_rgb(args.ink)
        ink_rgba = ink_rgb + (255,)
        base_rgb_set: set[tuple[int, int, int]] | None = None
        base_hex_list: str | None = None
        if args.base_palette:
            base_cols = _extract_palette_from_image(Path(args.base_palette))
            base_rgb_set = set(base_cols)
            base_hex_list = _format_hex_list(base_cols)
    except ValueError as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2

    out_prefix = Path(args.out_prefix)
    out_prefix.parent.mkdir(parents=True, exist_ok=True)
    raw_snap = Path(f"{out_prefix}_rawsnap.png")
    prev_6x = Path(f"{out_prefix}_preview_6x.png")
    clean_path = Path(f"{out_prefix}_clean.png")
    clean_scaled = Path(f"{out_prefix}_clean_{args.scale}x.png")

    cmd = [
        sys.executable,
        str(snap_script),
        str(raw_path),
        str(raw_snap),
        "--canvas",
        f"{canvas_w}x{canvas_h}",
        "--anchor",
        args.anchor,
        "--margin",
        str(args.margin),
        "--post-remove-bg",
        "--preview",
        str(prev_6x),
    ]

    if base_hex_list is not None:
        cmd.extend(["--palette", base_hex_list])
    elif args.palette:
        cmd.extend(["--palette", args.palette])
    elif args.palette_preset:
        cmd.extend(["--palette-preset", args.palette_preset])
    else:
        cmd.extend(["--colors", str(args.colors)])

    if args.pixel_size is not None:
        cmd.extend(["--pixel-size", str(args.pixel_size)])
    if args.fit_scale:
        cmd.append("--fit-scale")

    res = subprocess.run(
        cmd,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=120,
    )
    if res.returncode != 0:
        if res.stdout:
            print(res.stdout)
        if res.stderr:
            print(res.stderr, file=sys.stderr)
        return res.returncode

    im = Image.open(raw_snap).convert("RGBA")
    im = binarize_alpha(im)
    im = remove_orphans(im, max_size=args.max_orphan)
    im = fill_pinholes(im, ink_rgba)
    if not args.no_seal:
        im = seal_outline(im, ink_rgba)

    ground_dy = 0
    ground_clipped = False
    if args.ground_y is not None:
        im, ground_dy, ground_clipped = align_ground(im, args.ground_y)

    w, h = im.size
    px = im.load()
    xs = [x for y in range(h) for x in range(w) if px[x, y][3] > 0]
    ys = [y for y in range(h) for x in range(w) if px[x, y][3] > 0]
    if not xs or not ys:
        print(f"ERROR: Cleaned frame is completely transparent (not saved): {clean_path}", file=sys.stderr)
        return 1

    im.save(clean_path)
    im.resize((w * args.scale, h * args.scale), Image.NEAREST).save(clean_scaled)

    data = _iter_rgba(im)
    unique_rgb = {(r, g, b) for r, g, b, a in data if a > 0}
    semi_alpha = sum(1 for _, _, _, a in data if 0 < a < 255)
    orphans = count_orphans(im)
    pinholes = count_pinholes(im)

    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    body_w = max_x - min_x + 1
    body_h = max_y - min_y + 1

    print(
        f"CLEAN {os.path.basename(clean_path)}: "
        f"bbox=({min_x},{min_y})..({max_x},{max_y}) WxH={body_w}x{body_h} "
        f"top_y={min_y} bot_y={max_y} height={body_h} "
        f"unique_rgb={len(unique_rgb)} semi_alpha={semi_alpha} "
        f"orphans={orphans} pinholes={pinholes}"
    )
    print(f"  clean_native: {clean_path}")
    print(f"  clean_{args.scale}x: {clean_scaled}")
    print(f"  preview_6x:   {prev_6x}")

    if ground_clipped:
        print(f"  WARN ground_align_clip: shifting dy={ground_dy:+d}px clipped vertical edge pixels")

    if base_rgb_set is not None:
        extra = sorted(unique_rgb - base_rgb_set)
        if extra:
            extra_hex = ", ".join(_rgb_to_hex(c) for c in extra)
            print(f"  WARN off_palette_vs_base ({len(extra)}): {extra_hex}")
        else:
            print(f"  palette_lock: OK (subset of {len(base_rgb_set)} Base RGBs)")

    expected_min_h = h - 2 * args.margin - 2
    if body_h < expected_min_h:
        print(
            f"  WARN height_shrink: height={body_h}px < {expected_min_h}px "
            f"(wide stride may have shrunk under --margin {args.margin}; consider re-snapping with --margin {max(0, args.margin - 1)})"
        )

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
