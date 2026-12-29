#!/usr/bin/env python3
"""Bridge script: Nano Banana (AI image output) -> local spritefusion-pixel-snapper -> Unity PPU 32 PNG."""

from __future__ import annotations

import argparse
from collections import Counter, deque
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image

PALETTE_PRESETS: dict[str, str] = {
    "ftf-db32": (
        "181425,000000,30190c,2b0d08,743f39,fcc938,feae34,e38626,"
        "fbf236,f7d538,68c0f7,639bff,5757a9,83ba2d,6eae27,54a524,"
        "e43b44,831320,d95763,ac3232,902828,4e1818,d29566,b86f50,"
        "a45b46,8b9bb4,686464,3f2832,cbdbfc,c0cbdc,5c6780,222034,"
        "8f563b,663931,99e550,37946e,ffe949,ffbc4e,f99b4e,b63c35,"
        "82211d,eec39a,d9a066,c28759,e8e4d8,dccfb7,aba59b,6abe30,"
        "5d9b22,4b692f,ffffff"
    ),
}


def resolve_snapper_binary(override: str | None) -> Path:
    """Find spritefusion-pixel-snapper executable."""
    if override:
        path = Path(override).expanduser().resolve()
        if not path.is_file():
            raise FileNotFoundError(f"Pixel Snapper binary not found at: {path}")
        return path

    found = shutil.which("spritefusion-pixel-snapper")
    if found:
        return Path(found)

    exe_name = "spritefusion-pixel-snapper.exe" if sys.platform == "win32" else "spritefusion-pixel-snapper"
    fallback = Path.home() / ".cargo" / "bin" / exe_name
    if fallback.is_file():
        return fallback

    raise FileNotFoundError(
        "Could not locate 'spritefusion-pixel-snapper' on PATH or at "
        f"'{fallback}'. Install it with 'cargo install spritefusion-pixel-snapper' "
        "or pass --snapper-bin."
    )


def parse_canvas(spec: str) -> tuple[int, int]:
    """Parse WxH canvas specification."""
    parts = spec.lower().split("x")
    if len(parts) != 2:
        raise ValueError(f"Invalid --canvas format '{spec}'. Expected WxH (e.g. 64x80).")
    try:
        width, height = int(parts[0]), int(parts[1])
    except ValueError as exc:
        raise ValueError(f"Invalid --canvas dimensions '{spec}'. Expected integers like 64x80.") from exc
    if width <= 0 or height <= 0:
        raise ValueError(f"--canvas dimensions must be positive, got {width}x{height}.")
    return width, height


def detect_corner_bg_color(arr: np.ndarray) -> tuple[int, int, int] | None:
    """Sample corner patches to find the dominant opaque background RGB color.

    Returns None if the border corners are predominantly transparent.
    """
    h, w, _ = arr.shape
    patch = max(1, min(4, h // 4 or 1, w // 4 or 1))
    corners = np.concatenate(
        [
            arr[:patch, :patch].reshape(-1, 4),
            arr[:patch, w - patch :].reshape(-1, 4),
            arr[h - patch :, :patch].reshape(-1, 4),
            arr[h - patch :, w - patch :].reshape(-1, 4),
        ],
        axis=0,
    )

    transparent_count = int(np.sum(corners[:, 3] < 128))
    if transparent_count >= len(corners) * 0.25:
        return None

    opaque = corners[corners[:, 3] >= 128][:, :3]
    if len(opaque) == 0:
        return None

    # Quantize slightly (buckets of 4) so minor compression/AI noise groups together.
    quantized = (opaque // 4) * 4
    counts = Counter(map(tuple, quantized.tolist()))
    dominant_bucket, _ = counts.most_common(1)[0]
    mask = np.all(quantized == np.array(dominant_bucket, dtype=np.uint8), axis=1)
    median_rgb = np.median(opaque[mask], axis=0).astype(int)
    return int(median_rgb[0]), int(median_rgb[1]), int(median_rgb[2])


def remove_border_background(
    img: Image.Image,
    tolerance: float,
    forced_color: tuple[int, int, int] | None = None,
    keep_alpha: bool = False,
) -> tuple[Image.Image, tuple[int, int, int] | None]:
    """Border-seeded 4-connected flood-fill background removal."""
    rgba = img.convert("RGBA")
    arr = np.array(rgba, dtype=np.uint8)
    h, w, _ = arr.shape

    bg_rgb = forced_color if forced_color is not None else detect_corner_bg_color(arr)
    if bg_rgb is None:
        if not keep_alpha:
            arr[..., 3] = np.where(arr[..., 3] >= 128, 255, 0).astype(np.uint8)
            arr[arr[..., 3] == 0] = (0, 0, 0, 0)
        return Image.fromarray(arr, mode="RGBA"), None

    diff = arr[..., :3].astype(np.float32) - np.array(bg_rgb, dtype=np.float32)
    dist_sq = np.sum(diff * diff, axis=2)
    tol_sq = float(tolerance) * float(tolerance)
    # A pixel is eligible for flood-fill if transparent (respecting keep_alpha) or within RGB tolerance.
    trans_mask = (arr[..., 3] == 0) if keep_alpha else (arr[..., 3] < 128)
    eligible = trans_mask | (dist_sq <= tol_sq)

    elig = eligible.ravel().tolist()
    vis = bytearray(h * w)
    queue: deque[int] = deque()

    def seed(idx: int) -> None:
        if elig[idx] and not vis[idx]:
            vis[idx] = 1
            queue.append(idx)

    bottom_row = (h - 1) * w
    for x in range(w):
        seed(x)
        if h > 1:
            seed(bottom_row + x)
    for y in range(1, h - 1):
        row = y * w
        seed(row)
        if w > 1:
            seed(row + w - 1)

    while queue:
        idx = queue.popleft()
        x = idx % w
        if idx >= w:
            up = idx - w
            if elig[up] and not vis[up]:
                vis[up] = 1
                queue.append(up)
        if idx + w < h * w:
            dn = idx + w
            if elig[dn] and not vis[dn]:
                vis[dn] = 1
                queue.append(dn)
        if x > 0:
            lt = idx - 1
            if elig[lt] and not vis[lt]:
                vis[lt] = 1
                queue.append(lt)
        if x + 1 < w:
            rt = idx + 1
            if elig[rt] and not vis[rt]:
                vis[rt] = 1
                queue.append(rt)

    visited = np.frombuffer(vis, dtype=np.uint8).reshape(h, w).astype(bool)
    if keep_alpha:
        arr[visited] = (0, 0, 0, 0)
        arr[(~visited) & (arr[..., 3] == 0)] = (0, 0, 0, 0)
    else:
        keep_mask = (~visited) & (arr[..., 3] >= 128)
        arr[keep_mask, 3] = 255
        arr[~keep_mask] = (0, 0, 0, 0)

    return Image.fromarray(arr, mode="RGBA"), bg_rgb


def defringe_border(
    img: Image.Image,
    bg_rgb: tuple[int, int, int],
    tolerance: float = 32.0,
    max_passes: int = 12,
    blend_threshold: float = 0.18,
    residual_max: float = 48.0,
) -> Image.Image:
    """Peel anti-aliased border pixels linearly blended with the solid background color."""
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    h, w, _ = arr.shape
    bg = np.array(bg_rgb, dtype=np.float32)
    direct_dist_sq = float(min(32.0, max(0.0, tolerance))) ** 2

    for _ in range(max_passes):
        transparent = arr[..., 3] == 0
        if not np.any(transparent):
            break

        # 4-connected neighbors of transparent pixels.
        adj = np.zeros((h, w), dtype=bool)
        adj[1:, :] |= transparent[:-1, :]
        adj[:-1, :] |= transparent[1:, :]
        adj[:, 1:] |= transparent[:, :-1]
        adj[:, :-1] |= transparent[:, 1:]
        border = adj & (~transparent)

        ys, xs = np.nonzero(border)
        if len(ys) == 0:
            break

        to_remove: list[tuple[int, int]] = []
        radius = 6
        for y, x in zip(ys.tolist(), xs.tolist()):
            p = arr[y, x, :3].astype(np.float32)
            diff_bg = p - bg
            if float(np.dot(diff_bg, diff_bg)) <= direct_dist_sq:
                to_remove.append((y, x))
                continue

            y0, y1 = max(0, y - radius), min(h, y + radius + 1)
            x0, x1 = max(0, x - radius), min(w, x + radius + 1)
            patch = arr[y0:y1, x0:x1]
            opaque_u8 = patch[patch[..., 3] >= 128][:, :3]
            if len(opaque_u8) == 0:
                continue

            opaque = opaque_u8.astype(np.float32)
            d_bg_sq = np.sum((opaque - bg) ** 2, axis=1)
            cutoff = np.percentile(d_bg_sq, 65)
            far_mask = d_bg_sq >= cutoff
            far_u8 = opaque_u8[far_mask]
            if len(far_u8) == 0:
                continue

            # Deduplicate with bit-packed 1D integer keys and cap at 24 samples.
            keys = (
                (far_u8[:, 0].astype(np.uint32) >> 3) << 10
            ) | ((far_u8[:, 1].astype(np.uint32) >> 3) << 5) | (
                far_u8[:, 2].astype(np.uint32) >> 3
            )
            _, idx = np.unique(keys, return_index=True)
            if len(idx) > 24:
                idx = idx[np.linspace(0, len(idx) - 1, 24, dtype=int)]
            fgs = far_u8[idx].astype(np.float32)

            v = bg - fgs  # (M, 3)
            vv = np.sum(v * v, axis=1)  # (M,)
            valid = vv >= 2500.0
            if not np.any(valid):
                continue
            fgs = fgs[valid]
            v = v[valid]
            vv = vv[valid]

            t = np.sum((p - fgs) * v, axis=1) / vv
            in_range = (t >= blend_threshold) & (t <= 1.05)
            if not np.any(in_range):
                continue
            t_clamped = np.clip(t[in_range], 0.0, 1.0)[:, None]
            proj = fgs[in_range] + t_clamped * v[in_range]
            residuals = np.linalg.norm(p - proj, axis=1)
            if float(np.min(residuals)) <= residual_max:
                to_remove.append((y, x))

        if not to_remove:
            break

        for y, x in to_remove:
            arr[y, x] = (0, 0, 0, 0)

    return Image.fromarray(arr, mode="RGBA")


def binarize_alpha(img: Image.Image) -> Image.Image:
    """Clamp alpha strictly to 0 or 255 and clear RGB on fully transparent pixels."""
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = np.where(arr[..., 3] >= 128, 255, 0).astype(np.uint8)
    arr[..., 3] = alpha
    arr[alpha == 0] = (0, 0, 0, 0)
    return Image.fromarray(arr, mode="RGBA")


def fit_to_canvas(
    img: Image.Image,
    canvas_w: int,
    canvas_h: int,
    margin: int,
    anchor: str,
    fit_scale: bool,
) -> Image.Image:
    """Trim transparent margins and place sprite cleanly on target WxH canvas using NEAREST."""
    if margin < 0:
        raise ValueError(f"--margin must be non-negative, got {margin}.")
    avail_w = canvas_w - 2 * margin
    avail_h = canvas_h - 2 * margin
    if avail_w <= 0 or avail_h <= 0:
        raise ValueError(
            f"--margin {margin} is too large for --canvas {canvas_w}x{canvas_h}."
        )

    rgba = img.convert("RGBA")
    bbox = rgba.getchannel("A").getbbox()
    if bbox is None:
        raise ValueError("Snapped image is completely transparent; nothing to place on canvas.")

    cropped = rgba.crop(bbox)
    cw, ch = cropped.size

    scale = min(avail_w / cw, avail_h / ch)
    if fit_scale or scale < 1.0:
        new_w = max(1, min(avail_w, int(round(cw * scale))))
        new_h = max(1, min(avail_h, int(round(ch * scale))))
        cropped = cropped.resize((new_w, new_h), Image.NEAREST)

    pw, ph = cropped.size
    canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    pos_x = (canvas_w - pw) // 2
    if anchor == "bottom":
        pos_y = canvas_h - margin - ph
    else:
        pos_y = (canvas_h - ph) // 2
    canvas.alpha_composite(cropped, (pos_x, pos_y))
    return canvas


def build_checkerboard_preview(img: Image.Image, scale: int = 6, tile: int = 8) -> Image.Image:
    """Upscale sprite with NEAREST onto a subtle checkerboard for visual inspection."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    pw, ph = w * scale, h * scale
    upscaled = rgba.resize((pw, ph), Image.NEAREST)

    checker = ((np.arange(ph)[:, None] // tile) + (np.arange(pw)[None, :] // tile)) & 1
    bg = np.where(checker[..., None] == 0, 212, 168).astype(np.uint8)
    bg_rgba = np.concatenate(
        [
            np.repeat(bg, 3, axis=2),
            np.full((ph, pw, 1), 255, dtype=np.uint8),
        ],
        axis=2,
    )
    backdrop = Image.fromarray(bg_rgba, mode="RGBA")
    return Image.alpha_composite(backdrop, upscaled)


def run_pixel_snapper(
    snapper_bin: Path,
    src_path: Path,
    dst_path: Path,
    colors: int,
    pixel_size: float | None,
    palette: str | None,
) -> None:
    """Invoke the native spritefusion-pixel-snapper CLI."""
    cmd = [str(snapper_bin), str(src_path), str(dst_path)]
    if palette is None:
        if colors <= 0:
            raise ValueError(f"--colors must be greater than 0, got {colors}.")
        cmd.append(str(colors))
    if pixel_size is not None:
        cmd.extend(["--pixel-size", str(pixel_size)])
    if palette is not None:
        cmd.extend(["--palette", palette])

    result = subprocess.run(
        cmd,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=120,
        check=False,
    )
    if result.returncode != 0:
        stderr = (result.stderr or "").strip()
        stdout = (result.stdout or "").strip()
        detail = stderr or stdout or f"exit code {result.returncode}"
        raise RuntimeError(f"spritefusion-pixel-snapper failed: {detail}")


def count_colors_and_alpha(img: Image.Image) -> tuple[int, list[int]]:
    """Return unique RGB color count (non-transparent pixels) and sorted alpha values."""
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha_vals = sorted(int(v) for v in np.unique(arr[..., 3]))
    visible = arr[arr[..., 3] > 0][:, :3]
    if len(visible) == 0:
        return 0, alpha_vals
    packed = (
        (visible[:, 0].astype(np.uint32) << 16)
        | (visible[:, 1].astype(np.uint32) << 8)
        | visible[:, 2].astype(np.uint32)
    )
    unique_rgb = int(np.unique(packed).size)
    return unique_rgb, alpha_vals


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Clean AI-generated pixel art via local spritefusion-pixel-snapper."
    )
    parser.add_argument("input", type=Path, help="Input image path (PNG/JPEG)")
    parser.add_argument("output", type=Path, help="Output snapped PNG path")
    parser.add_argument(
        "--colors",
        type=int,
        default=24,
        help="Number of k-means colors passed to Pixel Snapper (default: 24; omitted when --palette is set)",
    )
    parser.add_argument(
        "--pixel-size",
        type=float,
        default=None,
        help="Override auto-detected pixel size in Pixel Snapper",
    )
    parser.add_argument(
        "--palette",
        type=str,
        default=None,
        help="Comma-separated 6-digit hex palette passed to Pixel Snapper",
    )
    parser.add_argument(
        "--palette-preset",
        choices=sorted(PALETTE_PRESETS.keys()),
        default=None,
        help="Named palette preset (e.g. ftf-db32)",
    )
    parser.add_argument(
        "--remove-bg",
        action=argparse.BooleanOptionalAction,
        default=True,
        help="Border-seeded flood-fill background removal before snapping (default: enabled)",
    )
    parser.add_argument(
        "--post-remove-bg",
        action="store_true",
        default=False,
        help="Run a second border-seeded background cleanup pass after snapping",
    )
    parser.add_argument(
        "--bg-tolerance",
        type=float,
        default=32.0,
        help="RGB Euclidean distance tolerance for background flood-fill (default: 32)",
    )
    parser.add_argument(
        "--defringe",
        action=argparse.BooleanOptionalAction,
        default=True,
        help="Peel anti-aliased border halo pixels blended with the background color (default: enabled)",
    )
    parser.add_argument(
        "--canvas",
        type=str,
        default=None,
        help="Optional target canvas size WxH (e.g. 64x80, 48x48, 32x32)",
    )
    parser.add_argument(
        "--margin",
        type=int,
        default=2,
        help="Padding margin inside --canvas (default: 2)",
    )
    parser.add_argument(
        "--anchor",
        choices=("bottom", "center"),
        default=None,
        help="Vertical anchor inside --canvas (default: bottom for tall canvases, center otherwise)",
    )
    parser.add_argument(
        "--fit-scale",
        action="store_true",
        default=False,
        help="Scale sprite up or down with NEAREST to fill --canvas minus --margin",
    )
    parser.add_argument(
        "--keep-alpha",
        action="store_true",
        default=False,
        help="Keep semi-transparent alpha values instead of hard-binarizing to {0, 255}",
    )
    parser.add_argument(
        "--preview",
        type=Path,
        default=None,
        help="Optional path to save a 6x NEAREST checkerboard preview PNG",
    )
    parser.add_argument(
        "--snapper-bin",
        type=str,
        default=None,
        help="Override path to spritefusion-pixel-snapper executable",
    )
    return parser.parse_args(argv)


def normalize_palette(raw: str) -> str:
    """Strip whitespace and '#', and validate comma-separated 6-digit hex colors."""
    cleaned = "".join(raw.replace("#", "").split())
    if not cleaned:
        raise ValueError("--palette must contain at least one 6-digit hex color.")
    tokens = [tok for tok in cleaned.split(",") if tok]
    if not tokens:
        raise ValueError("--palette must contain at least one 6-digit hex color.")
    for tok in tokens:
        if len(tok) != 6:
            raise ValueError(f"Invalid hex color '{tok}' in --palette (expected 6 hex digits).")
        try:
            int(tok, 16)
        except ValueError as exc:
            raise ValueError(f"Invalid hex color '{tok}' in --palette.") from exc
    return ",".join(tokens)


def main(argv: list[str] | None = None) -> int:
    import math

    args = parse_args(argv)
    input_path = args.input.expanduser()
    output_path = args.output.expanduser()
    preview_path = args.preview.expanduser() if args.preview is not None else None

    if args.palette is not None and args.palette_preset is not None:
        print("Error: pass either --palette or --palette-preset, not both.", file=sys.stderr)
        return 2

    if not input_path.is_file():
        print(f"Error: input file not found: {input_path}", file=sys.stderr)
        return 1

    if output_path.is_dir():
        print(f"Error: output path is a directory: {output_path}", file=sys.stderr)
        return 1

    if preview_path is not None:
        if preview_path.is_dir():
            print(f"Error: preview path is a directory: {preview_path}", file=sys.stderr)
            return 1
        if preview_path.resolve() == output_path.resolve():
            print("Error: --preview path must be different from output path.", file=sys.stderr)
            return 2

    try:
        if args.colors <= 0:
            raise ValueError(f"--colors must be greater than 0, got {args.colors}.")
        if args.margin < 0:
            raise ValueError(f"--margin must be non-negative, got {args.margin}.")
        if args.bg_tolerance < 0 or not math.isfinite(args.bg_tolerance):
            raise ValueError(f"--bg-tolerance must be a finite non-negative number, got {args.bg_tolerance}.")
        if args.pixel_size is not None and (args.pixel_size <= 0 or not math.isfinite(args.pixel_size)):
            raise ValueError(f"--pixel-size must be a finite positive number, got {args.pixel_size}.")

        palette: str | None = None
        if args.palette is not None:
            palette = normalize_palette(args.palette)
        elif args.palette_preset is not None:
            palette = normalize_palette(PALETTE_PRESETS[args.palette_preset])

        snapper_bin = resolve_snapper_binary(args.snapper_bin)
        canvas_spec = parse_canvas(args.canvas) if args.canvas else None
        if canvas_spec is not None:
            cw, ch = canvas_spec
            if cw - 2 * args.margin <= 0 or ch - 2 * args.margin <= 0:
                raise ValueError(
                    f"--margin {args.margin} is too large for --canvas {cw}x{ch}."
                )

        with Image.open(input_path) as raw_img:
            input_size = raw_img.size
            working = raw_img.convert("RGBA")

        detected_bg: tuple[int, int, int] | None = None
        if args.remove_bg:
            working, detected_bg = remove_border_background(
                working, tolerance=args.bg_tolerance, keep_alpha=args.keep_alpha
            )
            if args.defringe and not args.keep_alpha and detected_bg is not None:
                working = defringe_border(working, detected_bg, tolerance=args.bg_tolerance)

        with tempfile.TemporaryDirectory(prefix="ftf_snap_", ignore_cleanup_errors=True) as tmp_dir:
            tmp_in = Path(tmp_dir) / "input.png"
            tmp_out = Path(tmp_dir) / "snapped.png"
            working.save(tmp_in, format="PNG")

            run_pixel_snapper(
                snapper_bin=snapper_bin,
                src_path=tmp_in,
                dst_path=tmp_out,
                colors=args.colors,
                pixel_size=args.pixel_size,
                palette=palette,
            )

            with Image.open(tmp_out) as snapped_raw:
                snapped = snapped_raw.convert("RGBA")
                snapped_size = snapped.size

        post_bg: tuple[int, int, int] | None = None
        if args.post_remove_bg:
            snapped, post_bg = remove_border_background(
                snapped,
                tolerance=args.bg_tolerance,
                forced_color=detected_bg,
                keep_alpha=args.keep_alpha,
            )

        if not args.keep_alpha:
            snapped = binarize_alpha(snapped)

        final_img = snapped
        if canvas_spec is not None:
            cw, ch = canvas_spec
            anchor = args.anchor or ("bottom" if ch > cw else "center")
            final_img = fit_to_canvas(
                final_img,
                canvas_w=cw,
                canvas_h=ch,
                margin=args.margin,
                anchor=anchor,
                fit_scale=args.fit_scale,
            )

        output_path.parent.mkdir(parents=True, exist_ok=True)
        final_img.save(output_path, format="PNG")

        if preview_path is not None:
            preview_path.parent.mkdir(parents=True, exist_ok=True)
            preview_img = build_checkerboard_preview(final_img, scale=6, tile=8)
            preview_img.save(preview_path, format="PNG")

        logged_bg = detected_bg if detected_bg is not None else post_bg
        unique_rgb, alpha_vals = count_colors_and_alpha(final_img)
        print(f"Input size:    {input_size[0]}x{input_size[1]}")
        if logged_bg is not None:
            print(f"Removed BG:    rgb{logged_bg} (tol={args.bg_tolerance})")
        print(f"Snapped size:  {snapped_size[0]}x{snapped_size[1]}")
        print(f"Final size:    {final_img.size[0]}x{final_img.size[1]}")
        print(f"Unique RGB:    {unique_rgb}")
        print(f"Alpha values:  {alpha_vals}")
        print(f"Output saved:  {output_path}")
        if preview_path is not None:
            print(f"Preview saved: {preview_path}")
        return 0
    except Exception as exc:
        print(f"Error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
