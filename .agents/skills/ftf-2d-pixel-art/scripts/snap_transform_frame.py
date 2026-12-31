#!/usr/bin/env python3
"""Snap and hygienically clean a single multi-component transformation or VFX frame.

Reusable, path-agnostic companion to ``snap_pixel_art.py`` designed for
elemental weapon transformations (e.g., 96x96), universal 2-color impact frames,
and decoupled hollow shockwave rings.

Key capabilities:
  - Resolves sibling ``snap_pixel_art.py`` relative to this script (no hardcoded paths)
  - Built-in locked palette presets: base15, fire15, thunder15, union_fire25 (alias union25),
    union_thunder24 (alias union_thunder25), shock_fire8 (alias shock8), shock_thunder8, bw2
  - Custom ``--palette-csv`` override for future elements (Ice, Weakness, Death, etc.)
  - Border-seeded 4-connected #FF00FF flood-fill (safe for purple/amethyst gems)
  - Optional ``--hollow-magenta`` flag strictly for closed hollow rings with zero purple hues
  - Multi-component preservation (8-connected orphan check + thin-VFX seal safeguard)
  - Safe per-preset default ``--seal`` (never silently injects off-palette ink hexes)
  - 4-connected majority-neighbor pinhole fill excluding all active seal inks
  - Exports native PNG, clean transparent 8x anchor PNG, and 6x checkerboard preview PNG
"""

from __future__ import annotations

import argparse
from collections import Counter, deque
import math
from pathlib import Path
import re
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image

SNAP_SCRIPT = Path(__file__).resolve().parent / "snap_pixel_art.py"
HEX_RE = re.compile(r"^[0-9A-Fa-f]{6}$")
DEFAULT_MAGENTA_TOL = 95.0

BASE_PALETTE = [
    "#181425", "#FFFFFF", "#C78BFF", "#8844B8", "#4B216E",
    "#C0CBDC", "#8B9BB4", "#5C6780", "#C28759", "#8F563B",
    "#663931", "#6ABE30", "#54A524", "#37946E", "#265C42",
]
FIRE_PALETTE = [
    "#181425", "#FFFFFF", "#C28759", "#8F563B", "#663931",
    "#45241C", "#5C4352", "#3F2832", "#82211D", "#B63C35",
    "#FFFDDF", "#FFE949", "#FFBC4E", "#F99B4E", "#E43B44",
]
THUNDER_PALETTE = [
    "#181425", "#FFFFFF", "#C28759", "#8F563B", "#663931",
    "#434D6E", "#2A2F4A", "#265C42", "#1B3B3C", "#22407A",
    "#3B7DD8", "#FFFDE0", "#FBF236", "#E8C33D", "#B88628",
]
SHOCK_FIRE_PALETTE = [
    "#FFFFFF", "#FFFDDF", "#FFE949", "#FFBC4E",
    "#F99B4E", "#E43B44", "#B63C35", "#82211D",
]
SHOCK_THUNDER_PALETTE = [
    "#FFFFFF", "#FFFDE0", "#FBF236", "#E8C33D",
    "#B88628", "#3B7DD8", "#22407A", "#181425",
]
BW2_PALETTE = ["#181425", "#FFFFFF"]

UNION_FIRE_PALETTE = list(dict.fromkeys(BASE_PALETTE + FIRE_PALETTE))        # 25 unique RGB
UNION_THUNDER_PALETTE = list(dict.fromkeys(BASE_PALETTE + THUNDER_PALETTE))  # 24 unique RGB (#265C42 shared)

PALETTES: dict[str, list[str]] = {
    "base15": BASE_PALETTE,
    "fire15": FIRE_PALETTE,
    "thunder15": THUNDER_PALETTE,
    "union_fire25": UNION_FIRE_PALETTE,
    "union25": UNION_FIRE_PALETTE,
    "union_thunder24": UNION_THUNDER_PALETTE,
    "union_thunder25": UNION_THUNDER_PALETTE,  # backward-compatible alias
    "shock_fire8": SHOCK_FIRE_PALETTE,
    "shock8": SHOCK_FIRE_PALETTE,
    "shock_thunder8": SHOCK_THUNDER_PALETTE,
    "bw2": BW2_PALETTE,
}

FIRE_HOT = {"#FFFDDF", "#FFE949", "#FFBC4E", "#F99B4E", "#E43B44", "#B63C35", "#82211D"}
THUNDER_HOT = {"#FFFDE0", "#FBF236", "#E8C33D", "#B88628", "#3B7DD8", "#22407A"}
THUNDER_PRESETS = {"thunder15", "union_thunder24", "union_thunder25", "shock_thunder8"}
SHOCK_PRESETS = {"shock_fire8", "shock8", "shock_thunder8"}
PURPLE_BEARING_PRESETS = {"base15", "union_fire25", "union25", "union_thunder24", "union_thunder25"}
FIRE_SPLIT_PRESETS = {"fire15", "union_fire25", "union25"}


def hex_to_rgb(h: str) -> tuple[int, int, int]:
    cleaned = h.strip().lstrip("#")
    if not HEX_RE.match(cleaned):
        raise ValueError(f"Invalid hex color '{h}'. Expected 6 hex digits (e.g. #181425).")
    return (int(cleaned[0:2], 16), int(cleaned[2:4], 16), int(cleaned[4:6], 16))


def rgb_to_hex(rgb: tuple[int, int, int]) -> str:
    return f"#{rgb[0]:02X}{rgb[1]:02X}{rgb[2]:02X}"


def parse_palette_csv(csv_spec: str) -> list[str]:
    items = [part.strip() for part in csv_spec.split(",") if part.strip()]
    if not items:
        raise ValueError("--palette-csv must contain at least one 6-digit hex color.")
    normalized: list[str] = []
    seen: set[str] = set()
    for item in items:
        hx = rgb_to_hex(hex_to_rgb(item))
        if hx not in seen:
            seen.add(hx)
            normalized.append(hx)
    return normalized


def validate_out_name(out_name: str) -> str:
    if not out_name or out_name in {".", ".."} or "/" in out_name or "\\" in out_name or ":" in out_name:
        raise ValueError(f"Invalid out_name '{out_name}'. Must be a single filename segment without path separators.")
    return out_name


def default_seal_for_preset(preset: str | None) -> str:
    if preset is None:
        return "none"
    if preset in SHOCK_PRESETS:
        return "shock"
    if preset in FIRE_SPLIT_PRESETS or preset in {"thunder15", "union_thunder24", "union_thunder25"}:
        return "split"
    return "base"


def nearest_palette_rgb(
    rgb: tuple[int, int, int],
    pal_rgbs: list[tuple[int, int, int]],
) -> tuple[int, int, int]:
    r, g, b = rgb
    best = pal_rgbs[0]
    best_d = 10**12
    for pr, pg, pb in pal_rgbs:
        dr, dg, db = r - pr, g - pg, b - pb
        # Weighted RGB distance approximating perceptual luminance sensitivity.
        d = dr * dr * 2 + dg * dg * 4 + db * db * 3
        if d < best_d:
            best_d = d
            best = (pr, pg, pb)
    return best


def quantize_to_palette(im: Image.Image, hex_pal: list[str]) -> Image.Image:
    pal_rgbs = [hex_to_rgb(h) for h in hex_pal]
    pal_set = set(pal_rgbs)
    out = im.copy().convert("RGBA")
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a < 128:
                px[x, y] = (0, 0, 0, 0)
            else:
                if (r, g, b) not in pal_set:
                    r, g, b = nearest_palette_rgb((r, g, b), pal_rgbs)
                px[x, y] = (r, g, b, 255)
    return out


def remove_magenta_bg(
    im: Image.Image,
    tol: float = DEFAULT_MAGENTA_TOL,
    hollow: bool = False,
) -> Image.Image:
    """Remove flat #FF00FF magenta BG via border-seeded 4-connected flood-fill.

    Never erases interior purple/amethyst gems or enclosed highlights.
    Pass ``hollow=True`` strictly for closed hollow rings/auras containing zero purple hues;
    reuses the exact same ``magenta_like`` predicate so compressed interior magenta clears cleanly.
    """
    arr = np.array(im.convert("RGBA"), dtype=np.uint8)
    h, w, _ = arr.shape
    rf = arr[..., 0].astype(np.float32)
    gf = arr[..., 1].astype(np.float32)
    bf = arr[..., 2].astype(np.float32)
    dist = np.sqrt((rf - 255.0) ** 2 + gf**2 + (bf - 255.0) ** 2)
    magenta_like = (dist <= tol) | (
        (rf > 185) & (bf > 185) & (gf < 95) & (np.abs(rf - bf) < 60)
    )
    elig = magenta_like.ravel().tolist()
    vis = bytearray(h * w)
    q: deque[int] = deque()

    def seed(idx: int) -> None:
        if elig[idx] and not vis[idx]:
            vis[idx] = 1
            q.append(idx)

    for x in range(w):
        seed(x)
        if h > 1:
            seed((h - 1) * w + x)
    for y in range(1, h - 1):
        seed(y * w)
        if w > 1:
            seed(y * w + (w - 1))

    while q:
        idx = q.popleft()
        x = idx % w
        if idx >= w:
            up = idx - w
            if elig[up] and not vis[up]:
                vis[up] = 1
                q.append(up)
        if idx + w < h * w:
            dn = idx + w
            if elig[dn] and not vis[dn]:
                vis[dn] = 1
                q.append(dn)
        if x > 0:
            lt = idx - 1
            if elig[lt] and not vis[lt]:
                vis[lt] = 1
                q.append(lt)
        if x + 1 < w:
            rt = idx + 1
            if elig[rt] and not vis[rt]:
                vis[rt] = 1
                q.append(rt)

    visited = np.frombuffer(vis, dtype=np.uint8).reshape(h, w).astype(bool)
    if hollow:
        visited = visited | magenta_like
    arr[visited] = (0, 0, 0, 0)
    return Image.fromarray(arr, mode="RGBA")


def _connected_components_8(im: Image.Image) -> list[list[tuple[int, int]]]:
    w, h = im.size
    px = im.load()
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
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            if dx == 0 and dy == 0:
                                continue
                            nx, ny = cx + dx, cy + dy
                            if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny][3] > 0:
                                seen[ny][nx] = True
                                q.append((nx, ny))
                comps.append(cells)
    return comps


def remove_orphans(im: Image.Image, max_size: int) -> Image.Image:
    """Remove tiny 8-connected specks (size <= max_size), preserving diagonal spark tips."""
    if max_size <= 0:
        return im.copy()
    out = im.copy()
    px = out.load()
    for comp in _connected_components_8(out):
        if len(comp) <= max_size:
            for cx, cy in comp:
                px[cx, cy] = (0, 0, 0, 0)
    return out


def fill_pinholes(
    im: Image.Image,
    valid_inks: set[tuple[int, int, int]],
    fallback_rgb: tuple[int, int, int],
) -> Image.Image:
    """Fill 4-enclosed 1px interior holes using the most frequent non-ink neighbor."""
    out = im.copy()
    w, h = out.size
    px = out.load()
    fills: list[tuple[int, int, tuple[int, int, int, int]]] = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if px[x, y][3] == 0 and all(
                px[x + dx, y + dy][3] > 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
            ):
                nbrs = [px[x + dx, y + dy][:3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                non_ink = [c for c in nbrs if c not in valid_inks]
                if non_ink:
                    chosen = Counter(non_ink).most_common(1)[0][0]
                else:
                    chosen = fallback_rgb
                fills.append((x, y, chosen + (255,)))
    for x, y, c in fills:
        px[x, y] = c
    return out


def seal_outline(
    im: Image.Image,
    mode: str,
    dark_ink_hex: str,
    hot_ink_hex: str,
    hot_ink2_hex: str,
    hot_colors_hex: set[str],
    min_seal_component: int = 12,
) -> Image.Image:
    """Seal unsealed exterior pixels bordering transparent space.

    Small/thin detached VFX components (size < ``min_seal_component``, e.g., tiny sparks,
    shards, or 4-point star-wisps) are skipped so sealing never crushes their bright cores
    into solid outline ink.
    """
    if mode == "none":
        return im.copy()

    out = im.copy()
    w, h = out.size
    px = out.load()
    dark_ink = hex_to_rgb(dark_ink_hex)
    hot_ink = hex_to_rgb(hot_ink_hex)
    hot_ink2 = hex_to_rgb(hot_ink2_hex)
    hot_fill_rgbs = {hex_to_rgb(c) for c in hot_colors_hex}

    if mode == "base":
        valid_inks = {dark_ink}
    elif mode == "shock":
        valid_inks = {hot_ink, hot_ink2}
    else:  # split
        valid_inks = {dark_ink, hot_ink, hot_ink2}

    protected_small: set[tuple[int, int]] = set()
    if min_seal_component > 0:
        for comp in _connected_components_8(out):
            if len(comp) < min_seal_component:
                protected_small.update(comp)

    to_paint: list[tuple[int, int, tuple[int, int, int, int]]] = []
    for y in range(h):
        for x in range(w):
            if (x, y) in protected_small:
                continue
            if px[x, y][3] > 0 and px[x, y][:3] not in valid_inks:
                touches_trans = False
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if nx < 0 or nx >= w or ny < 0 or ny >= h or px[nx, ny][3] == 0:
                        touches_trans = True
                        break
                if touches_trans:
                    if mode == "base":
                        to_paint.append((x, y, dark_ink + (255,)))
                    elif mode == "shock":
                        to_paint.append((x, y, hot_ink + (255,)))
                    else:
                        ink_rgb = hot_ink if px[x, y][:3] in hot_fill_rgbs else dark_ink
                        to_paint.append((x, y, ink_rgb + (255,)))
    for x, y, c in to_paint:
        px[x, y] = c
    return out


def count_components(im: Image.Image) -> list[int]:
    sizes = [len(c) for c in _connected_components_8(im)]
    sizes.sort(reverse=True)
    return sizes


def make_checker_preview(im: Image.Image, scale: int = 6, tile: int = 8) -> Image.Image:
    w, h = im.size
    pw, ph = w * scale, h * scale
    up = im.resize((pw, ph), Image.NEAREST)
    checker = ((np.arange(ph)[:, None] // tile) + (np.arange(pw)[None, :] // tile)) & 1
    bg = np.where(checker[..., None] == 0, 212, 168).astype(np.uint8)
    bg_rgba = np.concatenate(
        [np.repeat(bg, 3, axis=2), np.full((ph, pw, 1), 255, dtype=np.uint8)],
        axis=2,
    )
    return Image.alpha_composite(Image.fromarray(bg_rgba, mode="RGBA"), up)


def resize_nearest_preserve_aspect(im: Image.Image, canvas: int) -> Image.Image:
    w, h = im.size
    if w == h:
        return im.resize((canvas, canvas), Image.NEAREST)
    scale = canvas / float(max(w, h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    resized = im.resize((nw, nh), Image.NEAREST)
    out = Image.new("RGBA", (canvas, canvas), (0, 0, 0, 0))
    out.alpha_composite(resized, ((canvas - nw) // 2, (canvas - nh) // 2))
    return out


def build_arg_parser() -> argparse.ArgumentParser:
    ap = argparse.ArgumentParser(
        description="Snap & hygienically clean a multi-component transformation or VFX frame."
    )
    ap.add_argument("raw_img", type=Path, help="Input raw image path (typically #FF00FF BG)")
    ap.add_argument("out_name", help="Output filename prefix without path separators (e.g. f1, s0)")
    ap.add_argument("--out-dir", type=Path, default=Path("."), help="Output directory (default: .)")
    pal_group = ap.add_mutually_exclusive_group(required=True)
    pal_group.add_argument(
        "--palette",
        choices=sorted(PALETTES.keys()),
        help="Built-in locked palette preset",
    )
    pal_group.add_argument(
        "--palette-csv",
        help="Comma-separated 6-digit hex palette override for future elements (e.g. Ice, Weakness)",
    )
    ap.add_argument(
        "--seal",
        choices=["base", "split", "shock", "none"],
        default=None,
        help="Exterior outline seal mode (default: per-preset safe mode; 'none' for --palette-csv)",
    )
    ap.add_argument(
        "--dark-ink",
        default="#181425",
        help="Structural dark outline hex for --seal base/split (default: #181425)",
    )
    ap.add_argument(
        "--hot-ink",
        default=None,
        help="Primary elemental hot-ink hex (auto-set for built-in presets; required with --palette-csv if sealing)",
    )
    ap.add_argument(
        "--hot-ink2",
        default=None,
        help="Secondary elemental hot-ink hex (auto-set for built-in presets)",
    )
    ap.add_argument(
        "--hot-colors",
        default=None,
        help="Comma-separated hex colors treated as hot fills during --seal split",
    )
    ap.add_argument(
        "--min-seal-component",
        type=int,
        default=12,
        help="Skip outline sealing on tiny detached VFX components below this pixel count (default: 12; 0 seals all)",
    )
    ap.add_argument("--canvas", type=int, default=96, help="Square output canvas size (default: 96)")
    ap.add_argument("--margin", type=int, default=4, help="Snapper margin (default: 4)")
    ap.add_argument(
        "--anchor",
        choices=["center", "bottom"],
        default="center",
        help="Placement anchor for snapper (default: center)",
    )
    ap.add_argument("--fit-scale", action="store_true", help="Pass --fit-scale to snap_pixel_art.py")
    ap.add_argument("--pixel-size", type=float, default=None, help="Pass --pixel-size to snap_pixel_art.py")
    ap.add_argument(
        "--max-orphan",
        type=int,
        default=1,
        help="Max 8-connected component size treated as orphan speck (default: 1; 0 disables)",
    )
    ap.add_argument(
        "--direct-grid",
        action="store_true",
        help="Sample raw image directly onto target NxN grid (aspect-preserving) without snapper crop/resize",
    )
    ap.add_argument(
        "--hollow-magenta",
        action="store_true",
        help="Also clear enclosed #FF00FF pockets (STRICTLY for hollow rings with zero purple hues)",
    )
    ap.add_argument(
        "--magenta-tol",
        type=float,
        default=DEFAULT_MAGENTA_TOL,
        help=f"Euclidean RGB distance tolerance for magenta BG removal (default: {DEFAULT_MAGENTA_TOL})",
    )
    return ap


def resolve_seal_inks(
    args: argparse.Namespace,
    hex_pal: list[str],
    seal_mode: str,
) -> tuple[str, str, str, set[str]]:
    pal_set = set(hex_pal)
    dark_ink_hex = rgb_to_hex(hex_to_rgb(args.dark_ink))

    if args.palette is not None:
        is_thunder = args.palette in THUNDER_PRESETS
        default_hot = "#22407A" if is_thunder else "#82211D"
        default_hot2 = "#3B7DD8" if is_thunder else "#B63C35"
        default_hot_colors = set(THUNDER_HOT) if is_thunder else set(FIRE_HOT)
    else:
        default_hot = ""
        default_hot2 = ""
        default_hot_colors = set()

    if args.hot_ink is not None:
        hot_ink_hex = rgb_to_hex(hex_to_rgb(args.hot_ink))
    elif default_hot:
        hot_ink_hex = default_hot
    elif seal_mode in {"split", "shock"}:
        raise ValueError("--hot-ink is required when using --palette-csv with --seal split or shock.")
    else:
        hot_ink_hex = dark_ink_hex

    if args.hot_ink2 is not None:
        hot_ink2_hex = rgb_to_hex(hex_to_rgb(args.hot_ink2))
    elif default_hot2:
        hot_ink2_hex = default_hot2
    else:
        hot_ink2_hex = hot_ink_hex

    if args.hot_colors is not None:
        hot_colors_hex = set(parse_palette_csv(args.hot_colors))
    else:
        hot_colors_hex = default_hot_colors

    # Enforce strict palette subset so --seal never silently injects off-palette colors.
    required_inks: list[tuple[str, str]] = []
    if seal_mode in {"base", "split"}:
        required_inks.append(("--dark-ink", dark_ink_hex))
    if seal_mode in {"split", "shock"}:
        required_inks.append(("--hot-ink", hot_ink_hex))
        if args.hot_ink2 is not None or hot_ink2_hex in pal_set:
            required_inks.append(("--hot-ink2", hot_ink2_hex))
    for flag, hx in required_inks:
        if hx not in pal_set:
            raise ValueError(
                f"Seal color {flag}={hx} is not in the active palette ({len(hex_pal)} colors). "
                "Choose a matching --seal mode or supply in-palette ink hex(es)."
            )

    return dark_ink_hex, hot_ink_hex, hot_ink2_hex, hot_colors_hex


def main() -> int:
    try:
        args = build_arg_parser().parse_args()
        validate_out_name(args.out_name)

        if args.canvas <= 0:
            raise ValueError(f"--canvas must be positive, got {args.canvas}.")
        if args.margin < 0:
            raise ValueError(f"--margin must be >= 0, got {args.margin}.")
        if not args.direct_grid and 2 * args.margin >= args.canvas:
            raise ValueError(f"--margin must be < canvas/2 ({args.canvas / 2:.1f}), got {args.margin}.")
        if args.max_orphan < 0:
            raise ValueError(f"--max-orphan must be >= 0, got {args.max_orphan}.")
        if args.min_seal_component < 0:
            raise ValueError(f"--min-seal-component must be >= 0, got {args.min_seal_component}.")
        if args.magenta_tol < 0 or not math.isfinite(args.magenta_tol):
            raise ValueError(f"--magenta-tol must be finite and >= 0, got {args.magenta_tol}.")
        if args.pixel_size is not None and (args.pixel_size <= 0 or not math.isfinite(args.pixel_size)):
            raise ValueError(f"--pixel-size must be finite and > 0, got {args.pixel_size}.")
        if not args.raw_img.is_file():
            raise FileNotFoundError(f"Input image not found: {args.raw_img}")

        hex_pal = parse_palette_csv(args.palette_csv) if args.palette_csv is not None else PALETTES[args.palette]
        seal_mode = args.seal if args.seal is not None else default_seal_for_preset(args.palette)
        dark_ink_hex, hot_ink_hex, hot_ink2_hex, hot_colors_hex = resolve_seal_inks(args, hex_pal, seal_mode)

        if args.hollow_magenta and args.palette in PURPLE_BEARING_PRESETS:
            print(
                f"WARNING: --hollow-magenta used with purple-bearing preset '{args.palette}'; "
                "interior purple/amethyst pixels near #FF00FF may be erased.",
                file=sys.stderr,
            )

        pal_csv = ",".join(c.lstrip("#") for c in hex_pal)

        if args.direct_grid:
            if args.margin != 4 or args.anchor != "center" or args.fit_scale or args.pixel_size is not None:
                print(
                    "WARNING: --margin, --anchor, --fit-scale, and --pixel-size are ignored with --direct-grid.",
                    file=sys.stderr,
                )
            with Image.open(args.raw_img) as src_im:
                raw = src_im.convert("RGBA")
            no_bg = remove_magenta_bg(raw, tol=args.magenta_tol, hollow=args.hollow_magenta)
            im = quantize_to_palette(resize_nearest_preserve_aspect(no_bg, args.canvas), hex_pal)
        else:
            if not SNAP_SCRIPT.is_file():
                raise FileNotFoundError(f"Sibling snap_pixel_art.py not found at: {SNAP_SCRIPT}")

            with Image.open(args.raw_img) as src_im:
                raw = src_im.convert("RGBA")
            no_bg = remove_magenta_bg(raw, tol=args.magenta_tol, hollow=args.hollow_magenta)

            with tempfile.TemporaryDirectory(prefix="snap_tf_", ignore_cleanup_errors=True) as tmp_dir_str:
                tmp_dir = Path(tmp_dir_str)
                tmp_in = tmp_dir / f"{args.out_name}_nobg_in.png"
                tmp_snap = tmp_dir / f"{args.out_name}_rawsnap.png"
                no_bg.save(tmp_in)

                cmd = [
                    sys.executable,
                    str(SNAP_SCRIPT),
                    str(tmp_in),
                    str(tmp_snap),
                    "--palette",
                    pal_csv,
                    "--canvas",
                    f"{args.canvas}x{args.canvas}",
                    "--anchor",
                    args.anchor,
                    "--margin",
                    str(args.margin),
                    "--no-remove-bg",
                ]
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
                    timeout=180,
                )
                if res.returncode != 0:
                    if res.stdout:
                        print(res.stdout, end="")
                    if res.stderr:
                        print(res.stderr, end="", file=sys.stderr)
                    return res.returncode
                if res.stdout.strip():
                    print(res.stdout.strip())
                with Image.open(tmp_snap) as snap_im:
                    im = quantize_to_palette(snap_im.convert("RGBA"), hex_pal)

        if args.max_orphan > 0:
            im = remove_orphans(im, args.max_orphan)

        dark_rgb = hex_to_rgb(dark_ink_hex)
        hot_rgb = hex_to_rgb(hot_ink_hex)
        hot2_rgb = hex_to_rgb(hot_ink2_hex)
        if seal_mode == "base":
            valid_inks = {dark_rgb}
            fallback_rgb = dark_rgb
        elif seal_mode == "shock":
            valid_inks = {hot_rgb, hot2_rgb}
            fallback_rgb = hot_rgb
        elif seal_mode == "split":
            valid_inks = {dark_rgb, hot_rgb, hot2_rgb}
            fallback_rgb = dark_rgb
        else:
            valid_inks = set()
            fallback_rgb = dark_rgb

        im = fill_pinholes(im, valid_inks, fallback_rgb)
        im = seal_outline(
            im,
            seal_mode,
            dark_ink_hex,
            hot_ink_hex,
            hot_ink2_hex,
            hot_colors_hex,
            min_seal_component=args.min_seal_component,
        )

        # Single-pass telemetry scan + empty-frame / off-palette guards.
        px = im.load()
        min_x = im.width
        max_x = -1
        min_y = im.height
        max_y = -1
        opaque_count = 0
        cols: set[str] = set()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = px[x, y]
                if a > 0:
                    opaque_count += 1
                    if x < min_x:
                        min_x = x
                    if x > max_x:
                        max_x = x
                    if y < min_y:
                        min_y = y
                    if y > max_y:
                        max_y = y
                    cols.add(rgb_to_hex((r, g, b)))

        if opaque_count == 0:
            print(f"ERROR: OUT {args.out_name} is EMPTY (0 opaque pixels).", file=sys.stderr)
            return 1

        off_palette = sorted(cols - set(hex_pal))
        if off_palette:
            print(f"ERROR: Off-palette pixels detected after sealing: {off_palette}", file=sys.stderr)
            return 1

        args.out_dir.mkdir(parents=True, exist_ok=True)
        prev_path = args.out_dir / f"{args.out_name}_preview_6x.png"
        clean_path = args.out_dir / f"{args.out_name}_{args.canvas}x{args.canvas}.png"
        clean_8x_path = args.out_dir / f"{args.out_name}_clean_8x.png"
        im.save(clean_path)
        im.resize((args.canvas * 8, args.canvas * 8), Image.NEAREST).save(clean_8x_path)
        make_checker_preview(im, scale=6).save(prev_path)

        comps = count_components(im)
        print(
            f"OUT {args.out_name}: bbox=({min_x},{min_y})..({max_x},{max_y}) "
            f"size={max_x - min_x + 1}x{max_y - min_y + 1} "
            f"px={opaque_count} cols={len(cols)} comps={comps[:10]} seal={seal_mode}"
        )
        print("  off_palette: []")
        return 0
    except (ValueError, FileNotFoundError) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2
    except (OSError, subprocess.TimeoutExpired) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
