#!/usr/bin/env python3
"""Extract, slice, audit, and visualize 2D pixel-art assets for Fruited To Fight.

Reads Unity .meta files under Assets/FTF/Art/ (without modifying anything under Assets/),
cross-references GUIDs against .prefab, .anim, .controller, .asset, and .unity files,
slices multi-sprite sheets (converting Unity bottom-left Y to Pillow top-left Y),
generates labeled nearest-neighbor contact sheets, palette swatches, and asset_audit.json.
"""

from __future__ import annotations

import json
import math
import os
import re
import shutil
import sys
from collections import Counter, defaultdict
from pathlib import Path
from typing import Any

from PIL import Image, ImageDraw, ImageFont

REPO_ROOT = Path(__file__).resolve().parents[4]
ART_ROOT = REPO_ROOT / "Assets" / "FTF" / "Art"
ASSETS_ROOT = REPO_ROOT / "Assets"
SKILL_ROOT = REPO_ROOT / ".agents" / "skills" / "ftf-2d-pixel-art"
REF_ROOT = SKILL_ROOT / "references"
SLICED_ROOT = REF_ROOT / "sliced"
SHEETS_ROOT = REF_ROOT / "contact_sheets"
PALETTES_ROOT = REF_ROOT / "palettes"

IMAGE_EXTS = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".tga"}
PSD_EXTS = {".psd", ".ase", ".aseprite"}
REF_SCAN_EXTS = {
    ".prefab", ".anim", ".controller", ".overrideController",
    ".asset", ".unity", ".mat", ".spriteatlas", ".spriteatlasv2", ".shadergraph",
}
SCAN_EXCLUDE_DIRS = {"TextMesh Pro", "Plugins", "Obvious", "Ink", "NaughtyAttributes", "PrimeTween"}

FILTER_MODE_NAMES = {0: "Point", 1: "Bilinear", 2: "Trilinear"}
COMPRESSION_NAMES = {0: "Uncompressed", 1: "Normal", 2: "High", 3: "Low"}
SPRITE_MODE_NAMES = {0: "None", 1: "Single", 2: "Multiple", 3: "Polygon"}

GUID_RE = re.compile(r"guid:\s*([0-9a-fA-F]{32})")


def load_font(size: int = 12) -> ImageFont.ImageFont:
    candidates = [
        r"C:\Windows\Fonts\consola.ttf",
        r"C:\Windows\Fonts\arial.ttf",
        r"C:\Windows\Fonts\segoeui.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                pass
    return ImageFont.load_default()


def classify_asset(rel_to_art: str) -> tuple[str, str]:
    """Return (group, category) where group is 'canonical' or 'flagged'."""
    norm = rel_to_art.replace("\\", "/")
    parts = norm.split("/")

    if norm.startswith("2D Models/Icons blue/"):
        return "flagged", "icons_pack"
    if norm.startswith("2D Models/Powerup/Placeholders/"):
        return "flagged", "powerup_placeholders"
    if norm.startswith("UI/BossHealth/PlaceHolder/"):
        return "flagged", "ui_placeholder"
    if len(parts) >= 2 and parts[0] == "2D Models" and parts[1] in {"Fire", "Lightning", "Meteor", "Wisps", "Death"}:
        return "flagged", "vfx_packs"
    if norm.startswith("2D Models/Characters/"):
        return "canonical", "characters"
    if norm.startswith("2D Models/Enemies/"):
        return "canonical", "enemies"
    if norm.startswith("2D Models/Weapons/"):
        return "canonical", "weapons"
    if norm.startswith("2D Models/Map/") or (len(parts) == 2 and parts[0] == "2D Models"):
        return "canonical", "map_and_titles"
    if norm.startswith("UI/"):
        return "canonical", "ui"
    return "flagged", "other"


def parse_inline_dict(val: str) -> dict[str, float]:
    out: dict[str, float] = {}
    m = re.match(r"\{(.*)\}", val.strip())
    if not m:
        return out
    for item in m.group(1).split(","):
        if ":" in item:
            k, v = item.split(":", 1)
            try:
                out[k.strip()] = float(v.strip())
            except ValueError:
                pass
    return out


def parse_meta(meta_path: Path) -> dict[str, Any]:
    """Lightweight parser for Unity TextureImporter .meta YAML files."""
    data: dict[str, Any] = {
        "guid": None,
        "textureType": None,
        "spriteMode": None,
        "spriteModeName": "Unknown",
        "spritePixelsPerUnit": None,
        "spritePivot": None,
        "spriteBorder": None,
        "filterMode": None,
        "filterModeName": "Unknown",
        "textureCompression": None,
        "textureCompressionName": "Unknown",
        "maxTextureSize": None,
        "sprites": [],
        "metaExists": meta_path.exists(),
    }
    if not meta_path.exists():
        return data

    text = meta_path.read_text(encoding="utf-8", errors="replace")
    lines = text.splitlines()

    in_texture_importer = False
    ti_indent = -1
    in_sprites = False
    sprites_indent = -1
    current_sprite: dict[str, Any] | None = None
    sprite_entry_indent = -1
    in_rect = False
    rect_indent = -1
    in_sprite_sheet = False
    sprite_sheet_indent = -1
    in_platform_settings = False
    ps_indent = -1
    current_platform: dict[str, Any] | None = None
    platforms: list[dict[str, Any]] = []
    data["platformOverrides"] = []

    def finalize_sprite() -> None:
        nonlocal current_sprite, in_rect
        if current_sprite is not None:
            data["sprites"].append(current_sprite)
            current_sprite = None
        in_rect = False

    def finalize_platform() -> None:
        nonlocal current_platform
        if current_platform is not None:
            platforms.append(current_platform)
            current_platform = None

    for raw_line in lines:
        stripped = raw_line.strip()
        if not stripped or stripped.startswith("#"):
            continue
        indent = len(raw_line) - len(raw_line.lstrip(" "))

        if indent == 0:
            if stripped.startswith("guid:"):
                data["guid"] = stripped.split(":", 1)[1].strip()
                continue
            if stripped == "TextureImporter:":
                in_texture_importer = True
                ti_indent = indent
                continue
            if in_texture_importer:
                finalize_sprite()
                finalize_platform()
                in_texture_importer = False
                in_sprite_sheet = False
                in_sprites = False
                in_platform_settings = False

        if not in_texture_importer:
            continue

        # Direct TextureImporter fields (typically indent == ti_indent + 2)
        if indent == ti_indent + 2 and not stripped.startswith("-"):
            # Exiting nested sections
            if in_sprite_sheet and stripped != "spriteSheet:":
                finalize_sprite()
                in_sprite_sheet = False
                in_sprites = False
            if in_platform_settings and stripped != "platformSettings:":
                finalize_platform()
                in_platform_settings = False

            if stripped.startswith("textureType:") and data["textureType"] is None:
                try:
                    data["textureType"] = int(stripped.split(":", 1)[1].strip())
                except ValueError:
                    pass
            elif stripped.startswith("spriteMode:") and data["spriteMode"] is None:
                try:
                    sm = int(stripped.split(":", 1)[1].strip())
                    data["spriteMode"] = sm
                    data["spriteModeName"] = SPRITE_MODE_NAMES.get(sm, str(sm))
                except ValueError:
                    pass
            elif stripped.startswith(("spritePixelsToUnits:", "spritePixelsPerUnit:")) and data["spritePixelsPerUnit"] is None:
                try:
                    data["spritePixelsPerUnit"] = float(stripped.split(":", 1)[1].strip())
                except ValueError:
                    pass
            elif stripped.startswith("spritePivot:") and data["spritePivot"] is None:
                data["spritePivot"] = parse_inline_dict(stripped.split(":", 1)[1])
            elif stripped.startswith("spriteBorder:") and data["spriteBorder"] is None:
                data["spriteBorder"] = parse_inline_dict(stripped.split(":", 1)[1])
            elif stripped.startswith("maxTextureSize:") and data["maxTextureSize"] is None:
                try:
                    data["maxTextureSize"] = int(stripped.split(":", 1)[1].strip())
                except ValueError:
                    pass
            elif stripped == "spriteSheet:":
                in_sprite_sheet = True
                sprite_sheet_indent = indent
                in_sprites = False
            elif stripped == "platformSettings:":
                in_platform_settings = True
                ps_indent = indent
            continue

        # textureSettings.filterMode (indent == ti_indent + 4)
        if not in_sprite_sheet and not in_platform_settings:
            if stripped.startswith("filterMode:") and data["filterMode"] is None:
                try:
                    fm = int(stripped.split(":", 1)[1].strip())
                    data["filterMode"] = fm
                    data["filterModeName"] = FILTER_MODE_NAMES.get(fm, str(fm))
                except ValueError:
                    pass
            continue

        # platformSettings parsing (preferred source for compression & maxTextureSize)
        if in_platform_settings:
            if indent <= ps_indent and not stripped.startswith("-"):
                finalize_platform()
                in_platform_settings = False
                continue
            if stripped.startswith("- ") and indent <= ps_indent + 2:
                finalize_platform()
                current_platform = {}
                rest = stripped[2:].strip()
                if ":" in rest:
                    k, v = rest.split(":", 1)
                    current_platform[k.strip()] = v.strip()
                continue
            if current_platform is not None and indent == ps_indent + 2 and ":" in stripped:
                k, v = stripped.split(":", 1)
                current_platform[k.strip()] = v.strip()
            continue

        # spriteSheet -> sprites list parsing
        if in_sprite_sheet:
            if indent <= sprite_sheet_indent and not stripped.startswith("-"):
                finalize_sprite()
                in_sprite_sheet = False
                in_sprites = False
                continue
            if stripped == "sprites:":
                in_sprites = True
                sprites_indent = indent
                continue
            if stripped == "sprites: []":
                in_sprites = False
                continue
            if in_sprites:
                if indent <= sprites_indent and not stripped.startswith("-"):
                    finalize_sprite()
                    in_sprites = False
                    continue

                if stripped.startswith("- serializedVersion:") or (
                    stripped.startswith("- ") and indent <= sprites_indent + 2
                ):
                    finalize_sprite()
                    current_sprite = {
                        "name": "",
                        "rect": {"x": 0.0, "y": 0.0, "width": 0.0, "height": 0.0},
                        "alignment": 0,
                        "pivot": {"x": 0.5, "y": 0.5},
                        "border": {"x": 0.0, "y": 0.0, "z": 0.0, "w": 0.0},
                    }
                    sprite_entry_indent = indent
                    rest = stripped[2:].strip()
                    if rest.startswith("name:"):
                        current_sprite["name"] = rest.split(":", 1)[1].strip().strip("'\"")
                    continue

                if current_sprite is not None:
                    # Handle rect block OR inline rect dict
                    if stripped.startswith("rect:") and indent == sprite_entry_indent + 2:
                        after = stripped.split(":", 1)[1].strip()
                        if after.startswith("{"):
                            d = parse_inline_dict(after)
                            for k in ("x", "y", "width", "height"):
                                if k in d:
                                    current_sprite["rect"][k] = d[k]
                            in_rect = False
                        else:
                            in_rect = True
                            rect_indent = indent
                        continue
                    if in_rect:
                        if indent > rect_indent:
                            if ":" in stripped:
                                k, v = stripped.split(":", 1)
                                k = k.strip()
                                if k in {"x", "y", "width", "height"}:
                                    try:
                                        current_sprite["rect"][k] = float(v.strip())
                                    except ValueError:
                                        pass
                            continue
                        else:
                            in_rect = False

                    # Only match direct fields of the sprite entry (ignore nested bones[].name, etc.)
                    if indent == sprite_entry_indent + 2:
                        if stripped.startswith("name:"):
                            current_sprite["name"] = stripped.split(":", 1)[1].strip().strip("'\"")
                        elif stripped.startswith("alignment:"):
                            try:
                                current_sprite["alignment"] = int(stripped.split(":", 1)[1].strip())
                            except ValueError:
                                pass
                        elif stripped.startswith("pivot:"):
                            p = parse_inline_dict(stripped.split(":", 1)[1])
                            if p:
                                current_sprite["pivot"] = p
                        elif stripped.startswith("border:"):
                            b = parse_inline_dict(stripped.split(":", 1)[1])
                            if b:
                                current_sprite["border"] = b

    finalize_sprite()
    finalize_platform()

    # Apply DefaultTexturePlatform values & record any platform overrides
    for plat in platforms:
        if plat.get("buildTarget") == "DefaultTexturePlatform":
            if "textureCompression" in plat:
                try:
                    tc = int(plat["textureCompression"])
                    data["textureCompression"] = tc
                    data["textureCompressionName"] = COMPRESSION_NAMES.get(tc, str(tc))
                except ValueError:
                    pass
            if "maxTextureSize" in plat:
                try:
                    data["maxTextureSize"] = int(plat["maxTextureSize"])
                except ValueError:
                    pass
        elif plat.get("overridden") == "1":
            data["platformOverrides"].append(plat.get("buildTarget", "Unknown"))

    return data


def build_guid_usage_index() -> dict[str, list[str]]:
    usage: dict[str, set[str]] = defaultdict(set)
    for root, dirs, files in os.walk(ASSETS_ROOT):
        dirs[:] = [d for d in dirs if d not in SCAN_EXCLUDE_DIRS]
        for fname in files:
            ext = os.path.splitext(fname)[1]
            if ext not in REF_SCAN_EXTS:
                continue
            fpath = Path(root) / fname
            try:
                content = fpath.read_text(encoding="utf-8", errors="ignore")
            except OSError:
                continue
            rel = str(fpath.relative_to(REPO_ROOT)).replace("\\", "/")
            for guid in GUID_RE.findall(content):
                usage[guid.lower()].add(rel)
    return {k: sorted(v) for k, v in usage.items()}


def rgba_to_hex(rgba: tuple[int, int, int, int]) -> str:
    return f"#{rgba[0]:02X}{rgba[1]:02X}{rgba[2]:02X}"


def estimate_block_size(img: Image.Image) -> int:
    """Estimate native pixel block size via GCD of horizontal/vertical identical-color runs."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    if w > 512 or h > 512:
        # Sample down-checked region only; too large images are usually illustrations/renders
        return 1
    px = rgba.load()
    run_counts: Counter[int] = Counter()
    # Horizontal runs on non-transparent pixels
    for y in range(0, h, max(1, h // 64)):
        prev = None
        run = 0
        for x in range(w):
            c = px[x, y]
            if c[3] < 16:
                c = (0, 0, 0, 0)
            if c == prev:
                run += 1
            else:
                if prev is not None and prev[3] > 0 and run > 0:
                    run_counts[run] += 1
                prev = c
                run = 1
        if prev is not None and prev[3] > 0 and run > 0:
            run_counts[run] += 1

    # Vertical runs
    for x in range(0, w, max(1, w // 64)):
        prev = None
        run = 0
        for y in range(h):
            c = px[x, y]
            if c[3] < 16:
                c = (0, 0, 0, 0)
            if c == prev:
                run += 1
            else:
                if prev is not None and prev[3] > 0 and run > 0:
                    run_counts[run] += 1
                prev = c
                run = 1
        if prev is not None and prev[3] > 0 and run > 0:
            run_counts[run] += 1

    if not run_counts:
        return 1

    # Check divisibility by candidate block sizes (2..8); pick largest where >=90% of runs are exact multiples
    total = sum(run_counts.values())
    for k in range(8, 1, -1):
        matching = sum(cnt for length, cnt in run_counts.items() if length % k == 0)
        if matching / total >= 0.90:
            return k
    return 1


def analyze_image(img: Image.Image) -> dict[str, Any]:
    rgba = img.convert("RGBA")
    w, h = rgba.size
    alpha = rgba.getchannel("A")
    bbox = alpha.getbbox()
    trimmed_w = (bbox[2] - bbox[0]) if bbox else 0
    trimmed_h = (bbox[3] - bbox[1]) if bbox else 0

    color_counts: Counter[tuple[int, int, int, int]] = Counter()
    # For very large images (> 400K px), downsample 1/4x1/4 for palette stats and flag it
    total_px = w * h
    sampled = total_px > 400_000
    if sampled:
        small = rgba.resize((max(1, w // 4), max(1, h // 4)), Image.NEAREST)
        pixels = list(small.get_flattened_data() if hasattr(small, "get_flattened_data") else small.getdata())
    else:
        pixels = list(rgba.get_flattened_data() if hasattr(rgba, "get_flattened_data") else rgba.getdata())

    non_transparent_count = 0
    semi_transparent = 0
    rgb_counts: Counter[str] = Counter()
    for p in pixels:
        if p[3] == 0:
            continue
        non_transparent_count += 1
        if 0 < p[3] < 255:
            semi_transparent += 1
        color_counts[p] += 1
        rgb_counts[rgba_to_hex(p)] += 1

    top_colors = [
        {"hex": hx, "count": cnt, "pct": round(cnt / max(1, non_transparent_count) * 100.0, 2)}
        for hx, cnt in rgb_counts.most_common(12)
    ]

    return {
        "width": w,
        "height": h,
        "bbox": list(bbox) if bbox else None,
        "trimmed_w": trimmed_w,
        "trimmed_h": trimmed_h,
        "unique_rgba": len(color_counts),
        "unique_rgb": len(rgb_counts),
        "non_transparent_pixels": non_transparent_count,
        "opaque_pixels": non_transparent_count - semi_transparent,
        "semi_transparent_pixels": semi_transparent,
        "sampled": sampled,
        "has_alpha_fringe": semi_transparent > 0,
        "estimated_block_size": estimate_block_size(rgba),
        "top_colors": top_colors,
    }


def sanitize_filename(name: str) -> str:
    cleaned = re.sub(r'[<>:"/\\|?*]+', "_", name).strip()
    return cleaned or "slice"


def make_checkerboard(w: int, h: int, cell: int = 8) -> Image.Image:
    bg = Image.new("RGBA", (w, h), (78, 82, 90, 255))
    draw = ImageDraw.Draw(bg)
    alt = (98, 102, 112, 255)
    for y in range(0, h, cell):
        for x in range(0, w, cell):
            if ((x // cell) + (y // cell)) % 2 == 1:
                draw.rectangle([x, y, min(w, x + cell) - 1, min(h, y + cell) - 1], fill=alt)
    return bg


def pick_upscale(w: int, h: int, target_max: int = 160, max_scale: int = 8) -> float:
    m = max(w, h, 1)
    if m <= target_max:
        scale = min(max_scale, max(1, int(target_max // m)))
        return float(scale)
    return target_max / float(m)


def render_contact_sheet(
    title: str,
    subtitle: str,
    items: list[dict[str, Any]],
    out_path: Path,
    cell_max: int = 180,
    max_width: int = 2200,
    label_height: int = 62,
    padding: int = 14,
) -> None:
    if not items:
        return
    font_title = load_font(20)
    font_sub = load_font(12)
    font_label = load_font(11)
    font_badge = load_font(10)

    tile_w = cell_max + 20
    tile_h = cell_max + label_height + 12
    cols = max(1, (max_width - padding) // (tile_w + padding))
    cols = min(cols, len(items))
    rows = math.ceil(len(items) / cols)

    header_h = 62
    sheet_w = max(800, padding + cols * (tile_w + padding))
    sheet_h = header_h + padding + rows * (tile_h + padding)

    canvas = Image.new("RGBA", (sheet_w, sheet_h), (28, 30, 35, 255))
    draw = ImageDraw.Draw(canvas)

    draw.rectangle([0, 0, sheet_w, header_h], fill=(20, 22, 27, 255))
    draw.text((padding, 10), title, fill=(245, 240, 225, 255), font=font_title)
    draw.text((padding, 36), subtitle, fill=(175, 182, 196, 255), font=font_sub)

    for idx, item in enumerate(items):
        r = idx // cols
        c = idx % cols
        x0 = padding + c * (tile_w + padding)
        y0 = header_h + padding + r * (tile_h + padding)

        active = item.get("active", False)
        border_col = (76, 175, 80, 255) if active else (130, 130, 140, 255)
        draw.rectangle([x0, y0, x0 + tile_w, y0 + tile_h], fill=(42, 45, 52, 255), outline=border_col, width=2)

        # Image box
        img_box_x = x0 + 10
        img_box_y = y0 + 6
        checker = make_checkerboard(cell_max, cell_max, cell=8)
        src: Image.Image = item["image"].convert("RGBA")
        sw, sh = src.size
        scale = item.get("scale") or pick_upscale(sw, sh, target_max=cell_max - 8, max_scale=8)
        nw = max(1, int(round(sw * scale)))
        nh = max(1, int(round(sh * scale)))
        if nw > cell_max - 4 or nh > cell_max - 4:
            fit = min((cell_max - 4) / sw, (cell_max - 4) / sh)
            nw = max(1, int(round(sw * fit)))
            nh = max(1, int(round(sh * fit)))
            scale = fit
        resized = src.resize((nw, nh), Image.NEAREST)
        paste_x = (cell_max - nw) // 2
        paste_y = (cell_max - nh) // 2
        checker.alpha_composite(resized, (paste_x, paste_y))
        canvas.alpha_composite(checker, (img_box_x, img_box_y))

        # Status badge top-right inside image box
        badge_text = "ACTIVE" if active else ("PACK/PH" if item.get("flagged") else "UNUSED")
        badge_bg = (46, 125, 50, 235) if active else ((198, 120, 30, 235) if item.get("flagged") else (90, 90, 102, 235))
        bw = int(math.ceil(draw.textlength(badge_text, font=font_badge))) + 10
        bx = img_box_x + cell_max - bw - 2
        by = img_box_y + 2
        draw.rectangle([bx, by, bx + bw, by + 15], fill=badge_bg)
        draw.text((bx + 5, by + 2), badge_text, fill=(255, 255, 255, 255), font=font_badge)

        # Label lines
        ly = img_box_y + cell_max + 4
        for li, line in enumerate(item.get("lines", [])[:4]):
            color = (240, 240, 245, 255) if li == 0 else (188, 194, 205, 255)
            draw.text((x0 + 8, ly + li * 13), line[:34], fill=color, font=font_label)

    out_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out_path, "PNG")


def render_palette_sheet(category_palettes: dict[str, list[tuple[str, int]]], out_path: Path) -> None:
    font_title = load_font(20)
    font_cat = load_font(15)
    font_hex = load_font(10)

    swatches_per_row = 12
    swatch_w = 100
    swatch_h = 56
    gap = 10
    pad = 18
    header_h = 52
    cat_header_h = 30

    width = pad * 2 + swatches_per_row * swatch_w + (swatches_per_row - 1) * gap
    height = header_h + pad
    for colors in category_palettes.values():
        rows = math.ceil(max(1, len(colors)) / swatches_per_row)
        height += cat_header_h + rows * (swatch_h + 26 + gap) + 16

    canvas = Image.new("RGBA", (width, height), (24, 26, 31, 255))
    draw = ImageDraw.Draw(canvas)
    draw.rectangle([0, 0, width, header_h], fill=(16, 18, 22, 255))
    draw.text((pad, 13), "Fruited To Fight - Canonical Pixel Art Palette Swatches (Style Anchors & Active Canon)", fill=(245, 240, 225, 255), font=font_title)

    y = header_h + pad
    for cat, colors in category_palettes.items():
        draw.text((pad, y), f"{cat.upper()} ({len(colors)} swatches shown)", fill=(225, 210, 175, 255), font=font_cat)
        y += cat_header_h
        for i, (hx, cnt) in enumerate(colors):
            r = i // swatches_per_row
            c = i % swatches_per_row
            sx = pad + c * (swatch_w + gap)
            sy = y + r * (swatch_h + 26 + gap)
            rgb = (int(hx[1:3], 16), int(hx[3:5], 16), int(hx[5:7], 16), 255)
            draw.rectangle([sx, sy, sx + swatch_w, sy + swatch_h], fill=rgb, outline=(210, 210, 218, 180), width=1)
            draw.text((sx + 2, sy + swatch_h + 2), hx, fill=(235, 235, 240, 255), font=font_hex)
            draw.text((sx + 2, sy + swatch_h + 13), f"{cnt:,} px", fill=(160, 168, 180, 255), font=font_hex)
        rows = math.ceil(max(1, len(colors)) / swatches_per_row)
        y += rows * (swatch_h + 26 + gap) + 16

    out_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out_path, "PNG")


def main() -> int:
    if not ART_ROOT.exists():
        print(f"ERROR: Art root not found: {ART_ROOT}", file=sys.stderr)
        return 1

    # Ensure clean output dirs inside skill references (remove stale sliced PNGs)
    if SLICED_ROOT.exists():
        shutil.rmtree(SLICED_ROOT)
    for d in (SLICED_ROOT, SHEETS_ROOT, PALETTES_ROOT):
        d.mkdir(parents=True, exist_ok=True)

    print("Scanning GUID usage across Assets/...")
    guid_usage = build_guid_usage_index()
    print(f"Indexed {len(guid_usage)} referenced GUIDs.")

    assets: list[dict[str, Any]] = []
    psd_files: list[str] = []

    sheet_items: dict[str, list[dict[str, Any]]] = defaultdict(list)
    category_color_counters: dict[str, Counter[str]] = defaultdict(Counter)
    flagged_samples_by_bucket: dict[str, list[dict[str, Any]]] = defaultdict(list)

    for root, dirs, files in os.walk(ART_ROOT):
        dirs.sort()
        files.sort()
        for fname in files:
            fpath = Path(root) / fname
            ext = fpath.suffix.lower()
            rel_art = str(fpath.relative_to(ART_ROOT)).replace("\\", "/")
            rel_repo = str(fpath.relative_to(REPO_ROOT)).replace("\\", "/")

            if ext in PSD_EXTS:
                psd_files.append(rel_repo)
                continue
            if ext not in IMAGE_EXTS:
                continue

            group, category = classify_asset(rel_art)
            meta = parse_meta(Path(str(fpath) + ".meta"))
            guid = (meta["guid"] or "").lower()
            used_by = guid_usage.get(guid, []) if guid else []
            active = len(used_by) > 0

            with Image.open(fpath) as im:
                rgba = im.convert("RGBA")
                img_w, img_h = rgba.size
                img_stats = analyze_image(rgba)

                slices_out: list[dict[str, Any]] = []
                stem = sanitize_filename(fpath.stem)
                rel_parent = fpath.parent.relative_to(ART_ROOT).as_posix()
                folder_slug = sanitize_filename(rel_parent.replace("/", "_"))
                asset_folder_name = f"{folder_slug}__{stem}" if group == "canonical" else stem

                if group == "canonical":
                    dest_dir = SLICED_ROOT / category / asset_folder_name
                    dest_dir.mkdir(parents=True, exist_ok=True)

                    if meta["spriteMode"] == 2 and meta["sprites"]:
                        for s_idx, sp in enumerate(meta["sprites"]):
                            rx = int(round(sp["rect"]["x"]))
                            ry = int(round(sp["rect"]["y"]))
                            rw = int(round(sp["rect"]["width"]))
                            rh = int(round(sp["rect"]["height"]))
                            # Convert Unity bottom-left origin to Pillow top-left origin
                            left = max(0, min(img_w, rx))
                            right = max(left, min(img_w, rx + rw))
                            top = max(0, min(img_h, img_h - (ry + rh)))
                            bottom = max(top, min(img_h, img_h - ry))
                            if right <= left or bottom <= top:
                                print(f"WARNING: Empty slice skipped: {rel_art} [{sp['name']}]")
                                continue
                            cropped = rgba.crop((left, top, right, bottom))
                            s_name = sanitize_filename(sp["name"] or f"frame_{s_idx}")
                            s_file = dest_dir / f"{s_idx:02d}_{s_name}.png"
                            cropped.save(s_file, "PNG")
                            s_stats = analyze_image(cropped)
                            slices_out.append({
                                "index": s_idx,
                                "name": sp["name"],
                                "unity_rect": sp["rect"],
                                "crop_box_pil": [left, top, right, bottom],
                                "pivot": sp["pivot"],
                                "border": sp["border"],
                                "width": s_stats["width"],
                                "height": s_stats["height"],
                                "trimmed_w": s_stats["trimmed_w"],
                                "trimmed_h": s_stats["trimmed_h"],
                                "unique_rgb": s_stats["unique_rgb"],
                                "non_transparent_pixels": s_stats["non_transparent_pixels"],
                                "opaque_pixels": s_stats["opaque_pixels"],
                                "empty": s_stats["non_transparent_pixels"] == 0,
                                "file": str(s_file.relative_to(REPO_ROOT)).replace("\\", "/"),
                            })
                            # Add to contact sheet (limit huge sheets to first 12 frames if any)
                            if s_idx < 12:
                                border = sp["border"]
                                b_str = ""
                                if any(border.get(k, 0) for k in ("x", "y", "z", "w")):
                                    b_str = f" 9s:{int(border['x'])},{int(border['y'])},{int(border['z'])},{int(border['w'])}"
                                sheet_items[category].append({
                                    "image": cropped.copy(),
                                    "active": active,
                                    "lines": [
                                        f"{fpath.name}",
                                        f"[{s_idx}] {sp['name']}",
                                        f"{s_stats['width']}x{s_stats['height']} (trim {s_stats['trimmed_w']}x{s_stats['trimmed_h']})",
                                        f"PPU:{int(meta['spritePixelsPerUnit']) if meta['spritePixelsPerUnit'] is not None and float(meta['spritePixelsPerUnit']).is_integer() else meta['spritePixelsPerUnit']} {meta['filterModeName']}{b_str}",
                                    ],
                                })
                    else:
                        out_file = dest_dir / f"{stem}.png"
                        rgba.save(out_file, "PNG")
                        border = meta["spriteBorder"] or {}
                        b_str = ""
                        if any(border.get(k, 0) for k in ("x", "y", "z", "w")):
                            b_str = f" 9s:{int(border['x'])},{int(border['y'])},{int(border['z'])},{int(border['w'])}"
                        slices_out.append({
                            "index": 0,
                            "name": fpath.stem,
                            "unity_rect": {"x": 0, "y": 0, "width": img_w, "height": img_h},
                            "crop_box_pil": [0, 0, img_w, img_h],
                            "pivot": meta["spritePivot"],
                            "border": meta["spriteBorder"],
                            "width": img_w,
                            "height": img_h,
                            "trimmed_w": img_stats["trimmed_w"],
                            "trimmed_h": img_stats["trimmed_h"],
                            "unique_rgb": img_stats["unique_rgb"],
                            "non_transparent_pixels": img_stats["non_transparent_pixels"],
                            "opaque_pixels": img_stats["opaque_pixels"],
                            "empty": img_stats["non_transparent_pixels"] == 0,
                            "file": str(out_file.relative_to(REPO_ROOT)).replace("\\", "/"),
                        })
                        sheet_items[category].append({
                            "image": rgba.copy(),
                            "active": active,
                            "lines": [
                                f"{fpath.name}",
                                f"folder: {fpath.parent.name}",
                                f"{img_w}x{img_h} (blk:{img_stats['estimated_block_size']} c:{img_stats['unique_rgb']})",
                                f"PPU:{int(meta['spritePixelsPerUnit']) if meta['spritePixelsPerUnit'] is not None and float(meta['spritePixelsPerUnit']).is_integer() else meta['spritePixelsPerUnit']} {meta['filterModeName']}{b_str}",
                            ],
                        })

                    # Accumulate canonical palette counts using locked-in style canon anchors
                    # Characters: ONLY Corndalf + Mango Eurango (exclude legacy blonde boy, Orange, Hands)
                    # Weapons: PPU 32 pixel weapons (exclude 496x496 Slash arcs)
                    # UI: PPU 32 pixel UI (exclude painted CompleteLevel assets)
                    # Map: PPU 32 pixel tiles (exclude root painted splash/title screens)
                    include_in_palette = False
                    if category == "characters":
                        include_in_palette = any(k in rel_art for k in ("Corndalf.png", "EurangoTheMango_idle.png", "EurangoTheMango_running.png"))
                    elif category == "enemies":
                        include_in_palette = active
                    elif category == "weapons":
                        include_in_palette = "Weapons/Sword/Slash/" not in rel_art
                    elif category == "ui":
                        include_in_palette = "UI/CompleteLevel/" not in rel_art
                    elif category == "map_and_titles":
                        include_in_palette = rel_art.startswith("2D Models/Map/")
                    if include_in_palette:
                        for c_entry in img_stats["top_colors"]:
                            category_color_counters[category][c_entry["hex"]] += c_entry["count"]
                else:
                    # Collect representative samples for flagged sheet
                    if category == "vfx_packs":
                        bucket = rel_art.split("/")[1]  # Fire, Lightning, Meteor, Wisps, Death
                    else:
                        bucket = category
                    if len(flagged_samples_by_bucket[bucket]) < 3:
                        # If sheet has slices, show first slice so it's readable
                        sample_img = rgba.copy()
                        if meta["spriteMode"] == 2 and meta["sprites"]:
                            sp = meta["sprites"][0]
                            rx = int(round(sp["rect"]["x"]))
                            ry = int(round(sp["rect"]["y"]))
                            rw = int(round(sp["rect"]["width"]))
                            rh = int(round(sp["rect"]["height"]))
                            left, right = max(0, min(img_w, rx)), max(0, min(img_w, rx + rw))
                            top, bottom = max(0, min(img_h, img_h - (ry + rh))), max(0, min(img_h, img_h - ry))
                            if right > left and bottom > top:
                                sample_img = rgba.crop((left, top, right, bottom))
                        flagged_samples_by_bucket[bucket].append({
                            "image": sample_img,
                            "active": active,
                            "flagged": True,
                            "lines": [
                                f"[{bucket}] {fpath.name}",
                                f"parent: {fpath.parent.name}",
                                f"{img_w}x{img_h} (c:{img_stats['unique_rgb']})",
                                f"used_by: {len(used_by)} files",
                            ],
                        })

            assets.append({
                "path": rel_repo,
                "art_rel_path": rel_art,
                "group": group,
                "category": category,
                "active": active,
                "used_by": used_by,
                "meta": {k: v for k, v in meta.items() if k != "sprites"},
                "slice_count": len(meta["sprites"]) if meta["spriteMode"] == 2 else 1,
                "image": img_stats,
                "slices": slices_out,
            })

    # Render canonical contact sheets
    sheet_specs = [
        ("characters", "Characters & Hands", "Green border = ACTIVE (referenced by GUID). Gray = UNUSED legacy/draft. Checkerboard = transparency."),
        ("enemies", "Enemies (RotApple, RotCherry, RotOrange)", "All directional run sheets sliced via Unity .meta rects (Y-inverted)."),
        ("weapons", "Weapons, Projectiles & Slash VFX", "Includes inGame, UI, projectile, Slash 1-8, seed.png, and duplicate Sword/Staff/."),
        ("ui", "Canonical UI (Buttons, CompleteLevel, HealthBar, Icons, Panels)", "Excludes UI/BossHealth/PlaceHolder/. 9s = 9-slice border (L,B,R,T). Max 12 frames/sheet shown."),
        ("map_and_titles", "Map Assets & Root Title/Loading PNGs", "Downscaled/fitted with nearest-neighbor for overview. Max 12 frames/sheet shown."),
    ]
    generated_sheets: list[str] = []
    for cat, title, subtitle in sheet_specs:
        items = sheet_items.get(cat, [])
        if items:
            out_p = SHEETS_ROOT / f"{cat}.png"
            cell_max = 260 if cat == "map_and_titles" else 180
            render_contact_sheet(
                f"Fruited To Fight - {title} ({len(items)} frames)",
                subtitle,
                items,
                out_p,
                cell_max=cell_max,
            )
            generated_sheets.append(str(out_p.relative_to(REPO_ROOT)).replace("\\", "/"))

    flagged_items: list[dict[str, Any]] = []
    for bucket in sorted(flagged_samples_by_bucket.keys()):
        flagged_items.extend(flagged_samples_by_bucket[bucket])
    if flagged_items:
        out_p = SHEETS_ROOT / "flagged_packs_sample.png"
        render_contact_sheet(
            "Fruited To Fight - Flagged Placeholders & External/VFX Packs (Samples)",
            "Orange badge = PACK/PLACEHOLDER (not treated as primary style canon; replace or harmonize later).",
            flagged_items,
            out_p,
            cell_max=160,
        )
        generated_sheets.append(str(out_p.relative_to(REPO_ROOT)).replace("\\", "/"))

    # Render master palette sheet
    category_palettes = {
        cat: counter.most_common(24)
        for cat, counter in sorted(category_color_counters.items())
        if counter
    }
    palette_path = PALETTES_ROOT / "master_palette.png"
    render_palette_sheet(category_palettes, palette_path)

    # Save audit JSON
    audit_path = PALETTES_ROOT / "asset_audit.json"
    canonical_assets = [a for a in assets if a["group"] == "canonical"]
    flagged_assets = [a for a in assets if a["group"] == "flagged"]
    audit = {
        "summary": {
            "total_images": len(assets),
            "canonical_count": len(canonical_assets),
            "canonical_active_count": sum(1 for a in canonical_assets if a["active"]),
            "canonical_unused_count": sum(1 for a in canonical_assets if not a["active"]),
            "flagged_count": len(flagged_assets),
            "flagged_active_count": sum(1 for a in flagged_assets if a["active"]),
            "psd_files": psd_files,
            "generated_sheets": generated_sheets,
            "master_palette": str(palette_path.relative_to(REPO_ROOT)).replace("\\", "/"),
            "ppu_distribution_canonical": dict(Counter(str(a["meta"]["spritePixelsPerUnit"]) for a in canonical_assets)),
            "filter_distribution_canonical": dict(Counter(a["meta"]["filterModeName"] for a in canonical_assets)),
            "compression_distribution_canonical": dict(Counter(a["meta"]["textureCompressionName"] for a in canonical_assets)),
            "total_slices_exported": sum(len(a["slices"]) for a in canonical_assets),
            "empty_slices": sum(1 for a in canonical_assets for s in a["slices"] if s.get("empty")),
        },
        "canonical_assets": canonical_assets,
        "flagged_assets": flagged_assets,
    }
    audit_path.write_text(json.dumps(audit, indent=2), encoding="utf-8")

    s = audit["summary"]
    print("\n=== EXTRACTION SUMMARY ===")
    print(f"Total images scanned:      {s['total_images']}")
    print(f"Canonical assets:          {s['canonical_count']} ({s['canonical_active_count']} active, {s['canonical_unused_count']} unused)")
    print(f"Flagged assets:            {s['flagged_count']} ({s['flagged_active_count']} active)")
    print(f"PSD/Aseprite files noted:  {len(s['psd_files'])} -> {s['psd_files']}")
    print(f"Total canonical slices:    {s['total_slices_exported']} (empty: {s['empty_slices']})")
    print(f"Canonical PPU dist:        {s['ppu_distribution_canonical']}")
    print(f"Canonical Filter dist:     {s['filter_distribution_canonical']}")
    print(f"Canonical Compression:     {s['compression_distribution_canonical']}")
    print("\n=== CANONICAL ASSETS STATUS ===")
    for a in canonical_assets:
        status = "ACTIVE" if a["active"] else "UNUSED"
        print(
            f"  [{status:6}] {a['category']:14} | {a['art_rel_path']} | "
            f"{a['image']['width']}x{a['image']['height']} | slices={len(a['slices'])} | "
            f"PPU={a['meta']['spritePixelsPerUnit']} | {a['meta']['filterModeName']} | "
            f"{a['meta']['textureCompressionName']} | used_by={len(a['used_by'])}"
        )
    print("\n=== GENERATED SHEETS ===")
    for p in generated_sheets:
        print(f"  {p}")
    print(f"  {s['master_palette']}")
    print(f"  {str(audit_path.relative_to(REPO_ROOT)).replace(chr(92), '/')}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
