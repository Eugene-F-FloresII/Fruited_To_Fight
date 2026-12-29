#!/usr/bin/env python3
"""Generic Pre-Carbon Quantitative QA Validator for Horizontal Pixel-Art Sprite Strips.

Checks:
  - Exact frame slicing & dimensions
  - Optional strict Base-subset palette lock & pixel-for-pixel Base == F0 parity
  - Optional --max-colors cap across frames
  - Binary {0, 255} alpha, 0 orphans, 0 pinholes, 100% exterior outline seal, edge pad
  - Optional ground/airborne bounce targets (--ground-y, --air-frames, --air-y, --expected-top-y)
  - Optional body-height bounds (--min-height, --max-height)
  - Translation-invariant upper-body clone detector (dx, dy in -3..3)
  - Repeatable color-flash guards (--watch-color, --forbid-color-region)

Exit codes:
  0 = PASS (all invariants satisfied)
  1 = FAIL (one or more invariants violated)
  2 = Usage / input error
"""

from __future__ import annotations

import argparse
import sys
from collections import deque
from pathlib import Path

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


def _parse_csv_ints(val: str, name: str) -> list[int]:
    try:
        items = [int(p.strip()) for p in val.split(",") if p.strip() != ""]
    except ValueError as exc:
        raise ValueError(f"Invalid integer list for {name}: {val!r}") from exc
    if not items:
        raise ValueError(f"Empty integer list for {name}")
    return items


def _parse_watch_color(spec: str, fw: int, fh: int) -> tuple[tuple[int, int, int], int, int, int, int, int]:
    """Parse HEX:MIN_PX[:Y0:Y1[:X0:X1]] using half-open [Y0,Y1) and [X0,X1) bounds."""
    parts = [p.strip() for p in spec.split(":")]
    if len(parts) not in (2, 4, 6):
        raise ValueError(
            f"Invalid --watch-color {spec!r}; expected HEX:MIN_PX[:Y0:Y1[:X0:X1]]"
        )
    rgb = _parse_hex_rgb(parts[0])
    min_px = int(parts[1])
    if min_px <= 0:
        raise ValueError(f"--watch-color MIN_PX must be > 0, got {min_px} in {spec!r}")
    y0, y1 = (int(parts[2]), int(parts[3])) if len(parts) >= 4 else (0, fh)
    x0, x1 = (int(parts[4]), int(parts[5])) if len(parts) == 6 else (0, fw)
    y0, y1 = max(0, y0), min(fh, y1)
    x0, x1 = max(0, x0), min(fw, x1)
    if x0 >= x1 or y0 >= y1:
        raise ValueError(
            f"Empty or inverted --watch-color region in {spec!r} (clamped x=[{x0},{x1}), y=[{y0},{y1}))"
        )
    return (rgb, min_px, y0, y1, x0, x1)


def _parse_forbid_region(spec: str, fw: int, fh: int) -> tuple[tuple[int, int, int], int, int, int, int]:
    """Parse HEX:X0:Y0:X1:Y1 using half-open [X0,X1) and [Y0,Y1) bounds."""
    parts = [p.strip() for p in spec.split(":")]
    if len(parts) != 5:
        raise ValueError(
            f"Invalid --forbid-color-region {spec!r}; expected HEX:X0:Y0:X1:Y1"
        )
    rgb = _parse_hex_rgb(parts[0])
    x0, y0, x1, y1 = (int(parts[1]), int(parts[2]), int(parts[3]), int(parts[4]))
    x0, x1 = max(0, x0), min(fw, x1)
    y0, y1 = max(0, y0), min(fh, y1)
    if x0 >= x1 or y0 >= y1:
        raise ValueError(
            f"Empty or inverted --forbid-color-region in {spec!r} (clamped x=[{x0},{x1}), y=[{y0},{y1}))"
        )
    return (rgb, x0, y0, x1, y1)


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


def count_unsealed_outline(im: Image.Image, ink_rgb: tuple[int, int, int]) -> int:
    w, h = im.size
    px = im.load()
    unsealed = 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 0 and px[x, y][:3] != ink_rgb:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] == 0:
                        unsealed += 1
                        break
    return unsealed


def min_shifted_alpha_diff(
    a_im: Image.Image, b_im: Image.Image, clone_y_max: int, radius: int = 3
) -> tuple[int, tuple[int, int]]:
    fw, fh = a_im.size
    y_limit = min(fh, clone_y_max + 1)
    a = a_im.load()
    b = b_im.load()
    best = fw * y_limit + 1
    best_shift = (0, 0)
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            d = 0
            for y in range(0, y_limit):
                by = y + dy
                in_y = 0 <= by < fh
                for x in range(0, fw):
                    aa = a[x, y][3] > 0
                    bx = x + dx
                    ba = in_y and 0 <= bx < fw and b[bx, by][3] > 0
                    if aa != ba:
                        d += 1
            if d < best:
                best = d
                best_shift = (dx, dy)
    return best, best_shift


def build_parser() -> argparse.ArgumentParser:
    ap = argparse.ArgumentParser(
        description="Validate a horizontal pixel-art sprite strip against strict animation QA invariants."
    )
    ap.add_argument("strip_png", help="Horizontal sprite-sheet PNG to validate.")

    slice_grp = ap.add_mutually_exclusive_group(required=True)
    slice_grp.add_argument("--frame-width", type=int, help="Width of each uniform frame cell in pixels.")
    slice_grp.add_argument("--frames", type=int, help="Number of uniform frames in the horizontal strip.")

    ap.add_argument("--base", help="Approved Base PNG for strict palette-subset validation.")
    ap.add_argument("--check-f0-parity", action="store_true", help="Assert exact Base == F0 pixel parity (requires --base).")
    ap.add_argument("--max-colors", type=int, default=None, help="Optional max unique RGB cap across frames.")

    ap.add_argument("--ink", default="#181425", help="Expected 1px exterior outline ink hex (default: #181425).")
    ap.add_argument("--no-outline-check", action="store_true", help="Skip 100% exterior outline seal check.")
    ap.add_argument("--edge-pad", type=int, default=1, help="Minimum horizontal margin from canvas edges (default: 1).")

    ap.add_argument("--ground-y", type=int, default=None, help="Expected bottom opaque row y on grounded frames.")
    ap.add_argument("--air-frames", default=None, help="Comma-separated 0-based indices of airborne frames (e.g. 3,7).")
    ap.add_argument("--air-y", type=int, default=None, help="Expected bottom opaque row y on airborne frames.")
    ap.add_argument("--expected-top-y", default=None, help="Comma-separated expected top_y per frame (e.g. 4,5,4,3,4,5,4,3).")
    ap.add_argument("--min-height", type=int, default=None, help="Minimum opaque bounding-box height per frame.")
    ap.add_argument("--max-height", type=int, default=None, help="Maximum opaque bounding-box height per frame.")

    ap.add_argument(
        "--clone-y-max",
        type=int,
        default=None,
        help="Max y row (inclusive) for translation-invariant upper-body clone check (default: int(frame_h * 0.65)).",
    )
    ap.add_argument(
        "--min-clone-diff",
        type=int,
        default=0,
        help="Fail if any adjacent pair has min shifted alpha diff < N px (0 = report-only, default: 0).",
    )
    ap.add_argument("--no-loop-wrap", action="store_true", help="Skip F_last -> F0 wrap pair in clone check.")

    ap.add_argument(
        "--watch-color",
        action="append",
        default=[],
        help="Repeatable HEX:MIN_PX[:Y0:Y1[:X0:X1]] guard (half-open bounds [Y0,Y1), [X0,X1)).",
    )
    ap.add_argument(
        "--forbid-color-region",
        action="append",
        default=[],
        help="Repeatable HEX:X0:Y0:X1:Y1 guard asserting 0 pixels in [X0,X1) x [Y0,Y1).",
    )
    return ap


def main() -> int:
    ap = build_parser()
    args = ap.parse_args()

    strip_path = Path(args.strip_png)
    if not strip_path.exists():
        print(f"ERROR: Strip image not found: {strip_path}", file=sys.stderr)
        return 2

    if args.check_f0_parity and not args.base:
        print("ERROR: --check-f0-parity requires --base", file=sys.stderr)
        return 2

    if args.air_frames and args.air_y is None:
        print("ERROR: --air-frames requires --air-y", file=sys.stderr)
        return 2

    if args.air_y is not None and not args.air_frames:
        print("ERROR: --air-y requires --air-frames", file=sys.stderr)
        return 2

    sheet = Image.open(strip_path).convert("RGBA")
    sw, fh = sheet.size

    if args.frames is not None:
        if args.frames <= 0 or sw % args.frames != 0:
            print(f"ERROR: Sheet width {sw} is not evenly divisible by --frames {args.frames}", file=sys.stderr)
            return 2
        n_frames = args.frames
        fw = sw // n_frames
    else:
        if args.frame_width <= 0 or sw % args.frame_width != 0:
            print(f"ERROR: Sheet width {sw} is not evenly divisible by --frame-width {args.frame_width}", file=sys.stderr)
            return 2
        fw = args.frame_width
        n_frames = sw // fw

    try:
        ink_rgb = _parse_hex_rgb(args.ink)
        if args.ground_y is not None and not (0 <= args.ground_y < fh):
            raise ValueError(f"--ground-y {args.ground_y} out of range 0..{fh - 1}")
        if args.air_y is not None and not (0 <= args.air_y < fh):
            raise ValueError(f"--air-y {args.air_y} out of range 0..{fh - 1}")
        if (
            args.min_height is not None
            and args.max_height is not None
            and args.min_height > args.max_height
        ):
            raise ValueError(
                f"--min-height ({args.min_height}) > --max-height ({args.max_height})"
            )
        air_set = set(_parse_csv_ints(args.air_frames, "--air-frames")) if args.air_frames else set()
        for idx in sorted(air_set):
            if idx < 0 or idx >= n_frames:
                raise ValueError(f"--air-frames index {idx} out of range 0..{n_frames - 1}")

        expected_top = _parse_csv_ints(args.expected_top_y, "--expected-top-y") if args.expected_top_y else None
        if expected_top is not None and len(expected_top) != n_frames:
            raise ValueError(
                f"--expected-top-y length ({len(expected_top)}) != frame count ({n_frames})"
            )

        watch_guards = [_parse_watch_color(spec, fw, fh) for spec in args.watch_color]
        forbid_guards = [_parse_forbid_region(spec, fw, fh) for spec in args.forbid_color_region]
    except ValueError as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2

    frames = [sheet.crop((i * fw, 0, (i + 1) * fw, fh)) for i in range(n_frames)]
    clone_y_max = args.clone_y_max if args.clone_y_max is not None else int(fh * 0.65)
    clone_y_max = max(0, min(fh - 1, clone_y_max))

    failures: list[str] = []
    base_rgb: set[tuple[int, int, int]] | None = None
    if args.base:
        base_path = Path(args.base)
        if not base_path.exists():
            print(f"ERROR: Base image not found: {base_path}", file=sys.stderr)
            return 2
        base_im = Image.open(base_path).convert("RGBA")
        if base_im.size != (fw, fh):
            failures.append(f"Base size {base_im.size} != frame size {(fw, fh)}")
        base_data = _iter_rgba(base_im)
        base_rgb = {(r, g, b) for r, g, b, a in base_data if a > 0}
        if args.check_f0_parity and base_im.size == (fw, fh):
            if base_data != _iter_rgba(frames[0]):
                failures.append("Base != F0 exact pixel-for-pixel parity failed")

    print(f"=== VALIDATE {strip_path.name} ({sw}x{fh} | {n_frames} frames @ {fw}x{fh}) ===")
    if base_rgb is not None:
        parity_note = " | F0 parity checked" if args.check_f0_parity else ""
        print(f"  Base palette lock: {len(base_rgb)} RGBs{parity_note}")

    all_rgb: set[tuple[int, int, int]] = set()
    for i, fr in enumerate(frames):
        data = _iter_rgba(fr)
        semi = sum(1 for _, _, _, a in data if 0 < a < 255)
        cols = {(r, g, b) for r, g, b, a in data if a > 0}
        all_rgb |= cols
        px = fr.load()
        xs = [x for y in range(fh) for x in range(fw) if px[x, y][3] > 0]
        ys = [y for y in range(fh) for x in range(fw) if px[x, y][3] > 0]
        if not xs or not ys:
            failures.append(f"F{i}: frame is completely transparent")
            print(f"  F{i}: EMPTY")
            continue

        min_x, max_x = min(xs), max(xs)
        min_y, max_y = min(ys), max(ys)
        bh = max_y - min_y + 1
        orph = count_orphans(fr)
        pins = count_pinholes(fr)
        unsealed = 0 if args.no_outline_check else count_unsealed_outline(fr, ink_rgb)

        print(
            f"  F{i}: bbox=({min_x:2d},{min_y:2d})..({max_x:2d},{max_y:2d}) "
            f"h={bh:2d}px cols={len(cols):2d} semi={semi} orph={orph} pins={pins} unsealed={unsealed}"
        )

        if semi > 0:
            failures.append(f"F{i}: {semi} semi-transparent pixels (expected binary {{0,255}} alpha)")
        if orph > 0:
            failures.append(f"F{i}: {orph} detached orphan island(s)")
        if pins > 0:
            failures.append(f"F{i}: {pins} interior pinhole(s)")
        if not args.no_outline_check and unsealed > 0:
            failures.append(f"F{i}: {unsealed} unsealed exterior pixel(s) not bordered by {args.ink.upper()}")
        if min_x < args.edge_pad or max_x > fw - 1 - args.edge_pad:
            failures.append(
                f"F{i}: horizontal edge pad violated (x={min_x}..{max_x}, required {args.edge_pad}..{fw - 1 - args.edge_pad})"
            )

        if base_rgb is not None:
            bad = sorted(cols - base_rgb)
            if bad:
                failures.append(
                    f"F{i}: off-palette vs Base ({len(bad)}): {', '.join(_rgb_to_hex(c) for c in bad)}"
                )

        if i in air_set:
            if max_y != args.air_y:
                failures.append(f"F{i}: air bot_y={max_y} != expected {args.air_y}")
        elif args.ground_y is not None and max_y != args.ground_y:
            failures.append(f"F{i}: ground bot_y={max_y} != expected {args.ground_y}")

        if expected_top is not None and min_y != expected_top[i]:
            failures.append(f"F{i}: top_y={min_y} != expected {expected_top[i]}")
        if args.min_height is not None and bh < args.min_height:
            failures.append(f"F{i}: height={bh}px < min_height {args.min_height}px")
        if args.max_height is not None and bh > args.max_height:
            failures.append(f"F{i}: height={bh}px > max_height {args.max_height}px")

        for (w_rgb, min_px, y0, y1, x0, x1) in watch_guards:
            cnt = sum(
                1 for y in range(y0, y1) for x in range(x0, x1)
                if px[x, y][3] > 0 and px[x, y][:3] == w_rgb
            )
            if cnt < min_px:
                failures.append(
                    f"F{i}: watch-color {_rgb_to_hex(w_rgb)} count={cnt} < min {min_px} in x=[{x0},{x1}), y=[{y0},{y1})"
                )

        for (f_rgb, x0, y0, x1, y1) in forbid_guards:
            cnt = sum(
                1 for y in range(y0, y1) for x in range(x0, x1)
                if px[x, y][3] > 0 and px[x, y][:3] == f_rgb
            )
            if cnt > 0:
                failures.append(
                    f"F{i}: forbid-color-region {_rgb_to_hex(f_rgb)} found {cnt} px in x=[{x0},{x1}), y=[{y0},{y1})"
                )

    if args.max_colors is not None and len(all_rgb) > args.max_colors:
        failures.append(f"Total unique RGB count {len(all_rgb)} > max_colors {args.max_colors}")

    pair_count = n_frames if (not args.no_loop_wrap and n_frames > 1) else max(0, n_frames - 1)
    if pair_count > 0:
        print(f"  Translation-invariant upper-body diff (y=0..{clone_y_max}, dx/dy in -3..3):")
        for i in range(pair_count):
            j = (i + 1) % n_frames
            diff, (dx, dy) = min_shifted_alpha_diff(frames[i], frames[j], clone_y_max)
            tag = " [FAIL]" if (args.min_clone_diff > 0 and diff < args.min_clone_diff) else ""
            print(f"    F{i}->F{j}: min_shifted_alpha_diff={diff:3d}px (shift dx={dx:+d}, dy={dy:+d}){tag}")
            if args.min_clone_diff > 0 and diff < args.min_clone_diff:
                failures.append(
                    f"F{i}->F{j}: upper-body clone detected (min_shifted_alpha_diff={diff}px < {args.min_clone_diff}px at dx={dx:+d}, dy={dy:+d})"
                )

    print(f"  Total unique RGBs across strip: {len(all_rgb)}")
    if failures:
        print(f"FAIL ({len(failures)} issue(s)):")
        for f in failures:
            print(f"  - {f}")
        return 1

    print("PASS (all invariants satisfied)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
