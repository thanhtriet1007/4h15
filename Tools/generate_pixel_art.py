"""
4h15 — Artisan Pixel Art Asset Generator (Mekong Delta x East Asian Folklore)
Generates crisp, palette-coherent 16-bit pixel art sprites, parallax backgrounds,
modular/story NPC portraits, tactile lottery tickets, underworld tools, and UI frames.
"""
import math
import os
import random
from PIL import Image, ImageDraw

ROOT = r"d:\Something\4h15"
RES_SPRITES = os.path.join(ROOT, "Assets", "Resources", "Sprites")
DOCS_ART = os.path.join(ROOT, "Docs", "Art")

# --- MEKONG 32 PALETTE ---
P = {
    "outline": (24, 17, 22, 255),
    "black": (14, 10, 14, 255),
    "wood_dark": (43, 26, 20, 255),
    "wood_mid": (78, 47, 34, 255),
    "wood_light": (122, 78, 54, 255),
    "wood_hi": (168, 114, 79, 255),
    "lacquer_dark": (92, 16, 22, 255),
    "lacquer_red": (176, 32, 38, 255),
    "lacquer_hi": (234, 68, 62, 255),
    "gold_dark": (158, 104, 24, 255),
    "gold": (224, 168, 48, 255),
    "gold_hi": (255, 228, 122, 255),
    "paper_shadow": (182, 152, 106, 255),
    "paper": (236, 218, 176, 255),
    "paper_hi": (250, 240, 214, 255),
    "ink": (46, 36, 32, 255),
    "river_deep": (24, 46, 44, 255),
    "river_mid": (42, 76, 67, 255),
    "river_light": (72, 112, 92, 255),
    "leaf_dark": (34, 62, 42, 255),
    "leaf_mid": (62, 104, 58, 255),
    "leaf_hi": (106, 148, 82, 255),
    "lotus_pink": (224, 118, 148, 255),
    "lotus_hi": (250, 178, 196, 255),
    "hyacinth_purple": (142, 106, 178, 255),
    "skin_shadow": (166, 108, 78, 255),
    "skin": (214, 158, 120, 255),
    "skin_hi": (240, 194, 156, 255),
    "skin_tan_s": (132, 82, 56, 255),
    "skin_tan": (176, 118, 82, 255),
    "skin_pale": (188, 206, 198, 255),
    "occult_dark": (12, 28, 30, 255),
    "occult_mid": (26, 82, 76, 255),
    "occult_glow": (68, 236, 184, 255),
    "uv_dark": (66, 24, 116, 255),
    "uv_glow": (168, 92, 255, 255),
    "police_green_d": (34, 58, 38, 255),
    "police_green": (58, 94, 60, 255),
    "police_blue": (42, 112, 214, 255),
    "cream": (244, 236, 220, 255),
    "gray_d": (56, 54, 62, 255),
    "gray_m": (110, 110, 122, 255),
    "gray_l": (182, 186, 196, 255),
    "steel_hi": (232, 238, 246, 255),
    "sunset_top": (54, 30, 66, 255),
    "sunset_mid": (148, 52, 62, 255),
    "sunset_low": (224, 108, 58, 255),
    "sunset_gold": (248, 178, 84, 255),
    "sunset_sun": (255, 240, 166, 255),
    "morning_top": (84, 134, 152, 255),
    "morning_mid": (146, 188, 186, 255),
    "morning_low": (228, 224, 188, 255),
    "noon_top": (58, 124, 178, 255),
    "noon_mid": (118, 184, 216, 255),
    "noon_low": (204, 232, 230, 255),
    "night_top": (14, 18, 34, 255),
    "night_mid": (24, 38, 56, 255),
    "night_low": (34, 64, 72, 255),
    "trans": (0, 0, 0, 0),
}

BAYER4 = [
    [0, 8, 2, 10],
    [12, 4, 14, 6],
    [3, 11, 1, 9],
    [15, 7, 13, 5],
]


def ensure_dir(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)


def save_img(img, rel_path, base=RES_SPRITES):
    full = os.path.join(base, rel_path)
    ensure_dir(full)
    img.save(full, "PNG")
    return full


def lerp_col(c1, c2, t):
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(4))


def draw_dither_gradient(img, x0, y0, x1, y1, stops):
    """Draw ordered Bayer 4x4 dithered vertical gradient through color stops."""
    px = img.load()
    h = max(1, y1 - y0)
    n = len(stops) - 1
    for y in range(y0, y1):
        t = (y - y0) / float(h)
        seg = min(n - 1, int(t * n))
        local_t = (t * n) - seg
        c_a, c_b = stops[seg], stops[seg + 1]
        for x in range(x0, x1):
            thresh = (BAYER4[y & 3][x & 3] + 0.5) / 16.0
            px[x, y] = c_b if local_t > thresh else c_a


def draw_palm(draw, bx, by, height, lean, col, hi_col=None):
    """Draw a pixel-art Mekong coconut palm silhouette."""
    pts = []
    for i in range(height):
        f = i / float(max(1, height - 1))
        cx = int(bx + lean * (f ** 1.6))
        cy = by - i
        w = 3 if f < 0.25 else (2 if f < 0.7 else 1)
        draw.rectangle([cx - w // 2, cy, cx + w // 2, cy], fill=col)
        pts.append((cx, cy))
    tx, ty = pts[-1]
    # Fronds
    fronds = [(-18, -4, 6), (-14, -10, 4), (-7, -13, 3), (7, -13, 3), (15, -9, 4), (19, -3, 6), (-12, 3, 5), (13, 4, 5)]
    for dx, dy, droop in fronds:
        steps = 12
        for s in range(1, steps + 1):
            t = s / float(steps)
            fx = int(tx + dx * t)
            fy = int(ty + dy * t + droop * (t ** 2))
            draw.rectangle([fx, fy, fx + 1, fy + 1], fill=hi_col if (hi_col and s < 5) else col)
            if s % 2 == 0 and s > 2:
                draw.line([(fx, fy), (fx, fy + 2 + int(t * 2))], fill=col)


def draw_stilt_hut(draw, x, y, w, h, sil_col, roof_col, glow_col=None):
    """Draw a Mekong Delta riverside stilt hut (nhà sàn)."""
    # Stilts in water
    for sx in (x + 2, x + w // 2, x + w - 3):
        draw.line([(sx, y + h), (sx, y + h + 8)], fill=sil_col)
    # Body
    draw.rectangle([x + 2, y + h // 2, x + w - 3, y + h], fill=sil_col)
    # Pitched palm-thatch roof
    for ry in range(h // 2 + 2):
        expand = int((ry / float(max(1, h // 2))) * 4)
        draw.line([(x + w // 2 - (w // 2 - 2) * ry // max(1, h // 2) - expand // 2, y + ry),
                   (x + w // 2 + (w // 2 - 2) * ry // max(1, h // 2) + expand // 2, y + ry)], fill=roof_col)
    # Tiny warm lit window
    if glow_col:
        draw.rectangle([x + w // 2 - 2, y + h // 2 + 3, x + w // 2 + 1, y + h // 2 + 6], fill=glow_col)


def generate_river_backgrounds():
    w, h = 480, 144
    horizon = 76
    configs = [
        (
            "bg_morning.png",
            [P["morning_top"], P["morning_mid"], P["morning_low"]],
            [P["morning_mid"], P["river_light"], P["river_mid"], P["river_deep"]],
            (360, 56, 12, P["paper_hi"], P["morning_low"]),
            (38, 68, 58, 255),
            (54, 92, 68, 255),
            P["gold_hi"],
            False,
        ),
        (
            "bg_noon.png",
            [P["noon_top"], P["noon_mid"], P["noon_low"]],
            [P["noon_mid"], P["river_light"], P["river_mid"], P["river_deep"]],
            (250, 26, 11, P["paper_hi"], P["noon_low"]),
            (32, 64, 44, 255),
            (58, 102, 62, 255),
            None,
            False,
        ),
        (
            "bg_sunset_415.png",
            [P["sunset_top"], P["sunset_mid"], P["sunset_low"], P["sunset_gold"]],
            [P["sunset_low"], (142, 62, 56, 255), (76, 48, 56, 255), (36, 30, 42, 255)],
            (240, 68, 19, P["sunset_sun"], P["sunset_gold"]),
            (38, 24, 34, 255),
            (66, 32, 42, 255),
            P["gold_hi"],
            False,
        ),
        (
            "bg_night_occult.png",
            [P["night_top"], P["night_mid"], P["night_low"]],
            [P["night_mid"], P["occult_dark"], (16, 42, 44, 255), (10, 20, 24, 255)],
            (352, 34, 13, P["occult_glow"], (160, 240, 224, 255)),
            (14, 24, 28, 255),
            (22, 44, 46, 255),
            P["occult_glow"],
            True,
        ),
    ]

    rng = random.Random(415)
    for fname, sky_stops, water_stops, sun_cfg, bank_d, bank_l, win_glow, is_night in configs:
        img = Image.new("RGBA", (w, h), P["black"])
        draw = ImageDraw.Draw(img)
        draw_dither_gradient(img, 0, 0, w, horizon, sky_stops)
        draw_dither_gradient(img, 0, horizon, w, h, water_stops)

        # Stars or clouds
        if is_night:
            for _ in range(42):
                sx, sy = rng.randint(4, w - 4), rng.randint(4, horizon - 18)
                draw.point((sx, sy), fill=P["paper_hi"] if rng.random() > 0.3 else P["occult_glow"])
        else:
            # Multi-puff organic pixel-art clouds
            cloud_col = P["sunset_gold"] if "sunset" in fname else P["paper_hi"]
            cloud_sh = P["sunset_mid"] if "sunset" in fname else P["morning_mid"]
            for cx, cy, cw in [(72, 24, 52), (195, 19, 68), (336, 26, 56), (425, 20, 44)]:
                # Bottom shadow band
                draw.ellipse([cx - cw // 2, cy - 3, cx + cw // 2, cy + 7], fill=cloud_sh)
                # Three organic overlapping puffs
                draw.ellipse([cx - cw // 2 + 2, cy - 7, cx - 2, cy + 4], fill=cloud_col)
                draw.ellipse([cx - cw // 4, cy - 11, cx + cw // 4, cy + 3], fill=cloud_col)
                draw.ellipse([cx + 2, cy - 7, cx + cw // 2 - 2, cy + 4], fill=cloud_col)
                # Rim highlight along top of center puff
                draw.line([(cx - cw // 6, cy - 10), (cx + cw // 6, cy - 10)], fill=P["sunset_sun"] if "sunset" in fname else P["cream"])

        # Sun / Moon disc + halo
        sx, sy, sr, scol, shalo = sun_cfg
        draw.ellipse([sx - sr - 5, sy - sr - 5, sx + sr + 5, sy + sr + 5], fill=shalo)
        draw.ellipse([sx - sr, sy - sr, sx + sr, sy + sr], fill=scol)

        # Distant mangrove treeline (rừng bần / dừa nước)
        for x in range(0, w, 4):
            bh = 8 + int(6 * math.sin(x * 0.045) + 4 * math.cos(x * 0.13))
            if 175 < x < 305:  # open river bend in center
                bh = max(3, bh - 7)
            draw.rectangle([x, horizon - bh, x + 4, horizon + 1], fill=bank_d)
            if bh > 7:
                draw.rectangle([x + 1, horizon - bh, x + 3, horizon - bh + 2], fill=bank_l)

        # Mekong Palms & Stilt Huts on both banks
        draw_palm(draw, 34, horizon + 2, 46, 12, bank_d, bank_l)
        draw_palm(draw, 62, horizon + 1, 36, -8, bank_d, bank_l)
        draw_palm(draw, 418, horizon + 2, 44, -12, bank_d, bank_l)
        draw_palm(draw, 448, horizon + 2, 38, 8, bank_d, bank_l)
        draw_stilt_hut(draw, 84, horizon - 14, 28, 16, bank_d, bank_l, win_glow)
        draw_stilt_hut(draw, 120, horizon - 11, 22, 13, bank_d, bank_l, win_glow)
        draw_stilt_hut(draw, 366, horizon - 13, 26, 15, bank_d, bank_l, win_glow)

        # Shimmering sun/moon water reflection path
        for ry in range(horizon + 2, h - 2, 2):
            dist = (ry - horizon) / float(h - horizon)
            half_w = int(sr * (0.7 + dist * 2.2))
            jitter = int(math.sin(ry * 0.7) * 5)
            seg_col = scol if (ry % 4 == 0) else shalo
            draw.line([(sx - half_w + jitter, ry), (sx + half_w + jitter, ry)], fill=seg_col)

        # Gentle river ripple highlights
        rip_col = P["sunset_gold"] if "sunset" in fname else (P["occult_glow"] if is_night else P["paper_hi"])
        for _ in range(55):
            rx = rng.randint(10, w - 30)
            ry = rng.randint(horizon + 6, h - 6)
            rw = rng.randint(6, 22)
            draw.line([(rx, ry), (rx + rw, ry)], fill=lerp_col(water_stops[-2], rip_col, 0.35))

        # Foreground wooden ferry dock railing posts along bottom-left/right
        for px_pos in (16, 68, 412, 462):
            draw.rectangle([px_pos - 4, h - 24, px_pos + 4, h], fill=P["wood_dark"])
            draw.rectangle([px_pos - 2, h - 23, px_pos + 1, h], fill=P["wood_mid"])
        draw.rectangle([0, h - 10, 92, h - 6], fill=P["wood_dark"])
        draw.rectangle([388, h - 10, w, h - 6], fill=P["wood_dark"])

        # Occult ghostly mist streaks at night
        if is_night:
            for my in range(horizon + 10, h - 12, 14):
                for mx in range(0, w, 3):
                    if (mx + my) % 9 < 4:
                        draw.point((mx, my), fill=(42, 128, 112, 160))

        save_img(img, os.path.join("Backgrounds", fname))


def generate_boats_and_weather():
    # 1. Sampan (Xuồng tam bản) 96x40
    img = Image.new("RGBA", (96, 40), P["trans"])
    d = ImageDraw.Draw(img)
    # Water wake
    d.line([(6, 34), (90, 34)], fill=(214, 232, 224, 180))
    d.line([(16, 36), (80, 36)], fill=(180, 210, 200, 140))
    # Wooden curved hull
    d.polygon([(8, 24), (22, 33), (74, 33), (90, 22), (72, 26), (24, 26)], fill=P["wood_dark"], outline=P["outline"])
    d.line([(22, 28), (74, 28)], fill=P["wood_mid"])
    d.line([(24, 30), (72, 30)], fill=P["wood_light"])
    # Rower with Nón lá
    d.rectangle([58, 15, 66, 26], fill=P["wood_dark"])
    d.rectangle([59, 16, 65, 25], fill=(64, 52, 72, 255))  # áo bà ba
    d.polygon([(52, 15), (62, 6), (72, 15)], fill=P["paper"], outline=P["outline"])
    d.line([(62, 7), (62, 14)], fill=P["paper_shadow"])
    # Oar
    d.line([(60, 22), (44, 35)], fill=P["wood_hi"], width=2)
    # Cargo basket (nải chuối / trái cây)
    d.ellipse([30, 19, 46, 27], fill=P["gold"], outline=P["outline"])
    save_img(img, os.path.join("Backgrounds", "boat_sampan.png"))

    # 2. Police Motorboat (Vỏ lãi Công An) 112x44
    img = Image.new("RGBA", (112, 44), P["trans"])
    d = ImageDraw.Draw(img)
    # Fast white foam spray!
    for i in range(0, 36, 3):
        d.line([(2 + i, 37 - (i % 4)), (14 + i, 37)], fill=P["steel_hi"])
    d.line([(18, 38), (104, 38)], fill=P["cream"])
    # Long fiberglass composite hull (blue/white)
    d.polygon([(14, 28), (26, 37), (96, 37), (108, 26), (92, 28), (24, 28)], fill=P["cream"], outline=P["outline"])
    d.polygon([(20, 32), (98, 32), (96, 36), (26, 36)], fill=P["police_blue"])
    d.line([(30, 30), (96, 30)], fill=P["lacquer_red"])
    # Officers + siren beacon
    d.rectangle([42, 16, 52, 28], fill=P["police_green"], outline=P["outline"])
    d.rectangle([42, 12, 52, 16], fill=P["police_green_d"])
    d.rectangle([68, 16, 78, 28], fill=P["police_green"], outline=P["outline"])
    d.rectangle([68, 12, 78, 16], fill=P["police_green_d"])
    # Flashing red/blue strobe bar
    d.rectangle([55, 11, 61, 16], fill=P["lacquer_hi"])
    d.rectangle([61, 11, 66, 16], fill=P["police_blue"])
    d.rectangle([53, 9, 68, 18], outline=(255, 120, 120, 140))
    save_img(img, os.path.join("Backgrounds", "boat_police.png"))

    # 3. Ghost Boat (Ghe Ma) 104x48
    img = Image.new("RGBA", (104, 48), P["trans"])
    d = ImageDraw.Draw(img)
    # Eerie jade mist beneath boat
    for rx in range(8, 96, 2):
        d.line([(rx, 39 + (rx % 3)), (rx, 43)], fill=(68, 236, 184, 110))
    d.polygon([(10, 28), (22, 39), (82, 39), (96, 25), (78, 30), (26, 30)], fill=P["occult_dark"], outline=P["occult_mid"])
    # Hooded silhouette
    d.polygon([(52, 12), (44, 30), (62, 30)], fill=P["black"], outline=P["occult_mid"])
    d.point((50, 19), fill=P["occult_glow"])
    d.point((54, 19), fill=P["occult_glow"])
    # Hanging ghostly bamboo lantern pole at bow
    d.line([(82, 30), (88, 10)], fill=P["occult_mid"], width=2)
    d.line([(88, 10), (94, 12)], fill=P["occult_mid"])
    d.ellipse([86, 12, 100, 26], fill=(68, 236, 184, 70))
    d.rectangle([90, 14, 96, 22], fill=P["occult_glow"], outline=P["occult_dark"])
    save_img(img, os.path.join("Backgrounds", "boat_ghost.png"))

    # 4. Water Hyacinth Cluster (Lục bình) 48x18
    img = Image.new("RGBA", (48, 18), P["trans"])
    d = ImageDraw.Draw(img)
    for cx, cy, r in [(10, 12, 6), (20, 11, 7), (31, 12, 7), (39, 13, 5)]:
        d.ellipse([cx - r, cy - r // 2, cx + r, cy + r // 2], fill=P["leaf_dark"])
        d.ellipse([cx - r + 2, cy - r // 2, cx + r - 1, cy + r // 2 - 1], fill=P["leaf_mid"])
        d.point((cx, cy - 2), fill=P["leaf_hi"])
    # Tiny purple flowers
    for fx, fy in [(18, 6), (29, 7), (36, 8)]:
        d.rectangle([fx - 1, fy - 2, fx + 1, fy + 1], fill=P["hyacinth_purple"])
        d.point((fx, fy - 2), fill=P["lotus_hi"])
    save_img(img, os.path.join("Backgrounds", "hyacinth_cluster.png"))

    # 5. Rain Overlay 480x144
    img = Image.new("RGBA", (480, 144), P["trans"])
    d = ImageDraw.Draw(img)
    rng = random.Random(999)
    for _ in range(180):
        x = rng.randint(0, 479)
        y = rng.randint(0, 136)
        l = rng.randint(6, 14)
        d.line([(x, y), (x - l // 3, y + l)], fill=(200, 225, 235, 135))
    save_img(img, os.path.join("Backgrounds", "rain_overlay.png"))


def generate_kiosk_and_props():
    # 1. Kiosk Frame & Wooden Counter (480x270)
    img = Image.new("RGBA", (480, 270), P["trans"])
    d = ImageDraw.Draw(img)
    # Corrugated tin roof overhang at very top (0..22) — clean full-width roof beam
    # (The red-and-gold signboard plaque is rendered as a symmetric 9-slice UI element so it never overlaps HUD plaques!)
    d.rectangle([0, 0, 480, 18], fill=P["wood_dark"])
    for x in range(0, 480, 12):
        d.rectangle([x, 0, x + 5, 16], fill=P["gray_d"])
        d.rectangle([x + 6, 0, x + 10, 15], fill=P["wood_dark"])
    d.line([(0, 18), (480, 18)], fill=P["outline"])

    # Side wooden pillars framing the river window (y: 18..146)
    for x0, x1 in [(0, 24), (456, 480)]:
        d.rectangle([x0, 18, x1, 146], fill=P["wood_mid"], outline=P["outline"])
        for gx in range(x0 + 4, x1 - 2, 6):
            d.line([(gx, 19), (gx, 145)], fill=P["wood_dark"])

    # Wooden Counter Desk Surface (y: 144..270)
    d.rectangle([0, 144, 480, 154], fill=P["wood_hi"], outline=P["outline"])
    d.rectangle([0, 154, 480, 270], fill=P["wood_mid"])
    # Horizontal planks with grain & subtle nails
    for py in range(162, 270, 18):
        d.line([(0, py), (480, py)], fill=P["wood_dark"])
        d.line([(0, py + 1), (480, py + 1)], fill=P["wood_light"])
    # Perspective side bevels & mat area in center
    d.rectangle([120, 162, 360, 250], fill=(64, 38, 28, 255), outline=P["wood_dark"])
    d.rectangle([123, 165, 357, 247], outline=P["wood_light"])
    save_img(img, os.path.join("Props", "kiosk_frame.png"))

    # 2. Ông Địa - Thần Tài Altar (72x80) - 4 States!
    for state in ("normal", "blessed", "warning", "cursed"):
        img = Image.new("RGBA", (72, 80), P["trans"])
        d = ImageDraw.Draw(img)
        # Shrine wooden roof & red lacquer cabinet
        shrine_red = P["lacquer_red"] if state != "cursed" else (64, 24, 28, 255)
        gold_c = P["gold"] if state != "cursed" else P["gray_m"]
        # Glow behind altar
        if state == "blessed":
            d.ellipse([4, 4, 68, 74], fill=(255, 220, 100, 75))
        elif state == "cursed":
            d.ellipse([4, 4, 68, 74], fill=(40, 180, 140, 60))

        # Roof eaves (Á Đông curved pagoda eaves)
        d.polygon([(4, 18), (14, 8), (58, 8), (68, 18)], fill=shrine_red, outline=P["outline"])
        d.line([(12, 10), (60, 10)], fill=gold_c)
        d.rectangle([10, 18, 62, 68], fill=P["lacquer_dark"], outline=P["outline"])
        # Columns
        d.rectangle([10, 18, 15, 68], fill=shrine_red, outline=P["outline"])
        d.rectangle([57, 18, 62, 68], fill=shrine_red, outline=P["outline"])
        d.line([(12, 22), (12, 64)], fill=gold_c)
        d.line([(59, 22), (59, 64)], fill=gold_c)
        # Red tablet background with gold calligraphy squiggles
        d.rectangle([18, 22, 54, 48], fill=shrine_red, outline=gold_c)
        for cy in range(26, 44, 4):
            d.line([(26, cy), (30, cy)], fill=gold_c)
            d.line([(42, cy), (46, cy)], fill=gold_c)
            d.line([(34, cy - 1), (38, cy + 1)], fill=P["gold_hi"] if state != "cursed" else P["gray_l"])

        # Two figurines: Ông Địa (left, round belly, fan) & Thần Tài (right, red robe, beard)
        # Ông Địa
        d.ellipse([19, 44, 33, 58], fill=P["skin"], outline=P["outline"])
        d.ellipse([21, 36, 31, 46], fill=P["skin_hi"], outline=P["outline"])
        d.rectangle([20, 36, 32, 39], fill=P["paper"])  # khăn vấn
        d.point((24, 40), fill=P["ink"])
        d.point((28, 40), fill=P["ink"])
        # Thần Tài
        d.rectangle([40, 44, 52, 58], fill=P["lacquer_hi"] if state != "cursed" else P["gray_d"], outline=P["outline"])
        d.ellipse([41, 36, 51, 45], fill=P["skin_hi"], outline=P["outline"])
        d.polygon([(42, 43), (46, 50), (50, 43)], fill=P["cream"])  # white beard
        d.rectangle([40, 34, 52, 37], fill=gold_c)  # official hat

        # Red đèn cà na bulbs on left & right
        bulb_col = P["lacquer_hi"] if state in ("normal", "blessed") else ((120, 40, 40, 255) if state == "warning" else P["occult_glow"])
        for bx in (17, 55):
            d.ellipse([bx - 2, 52, bx + 2, 58], fill=bulb_col)
            if state in ("normal", "blessed"):
                d.point((bx, 54), fill=P["gold_hi"])

        # Incense bowl in front
        d.rectangle([29, 59, 43, 68], fill=P["gold_dark"], outline=P["outline"])
        d.line([(31, 61), (41, 61)], fill=P["gold_hi"])
        # Incense sticks & smoke
        if state == "normal":
            for ix in (33, 36, 39):
                d.line([(ix, 59), (ix, 49)], fill=P["lacquer_red"])
                d.point((ix, 48), fill=P["gold_hi"])
            for sy in range(30, 47, 3):
                d.point((36 + int(math.sin(sy) * 2), sy), fill=(235, 235, 240, 170))
        elif state == "blessed":
            # Iconic curled lucky incense ash (tàn nhang cuốn tròn!)
            for ix in (33, 36, 39):
                d.line([(ix, 59), (ix, 49)], fill=P["lacquer_red"])
            d.arc([31, 42, 41, 51], 0, 290, fill=P["gold_hi"])
            d.point((36, 46), fill=P["lacquer_hi"])
            for sp in [(28, 34), (44, 32), (36, 26)]:
                d.point(sp, fill=P["gold_hi"])
        elif state == "warning":
            # Snapped / extinguished incense sticks!
            d.line([(33, 59), (32, 53)], fill=P["gray_m"])
            d.line([(36, 59), (40, 54)], fill=P["gray_m"])
            d.line([(39, 59), (39, 52)], fill=P["gray_d"])
        elif state == "cursed":
            # Crack across shrine + jade ghost mist
            d.line([(20, 20), (34, 38), (28, 56)], fill=P["black"])
            for sy in range(28, 58, 3):
                d.point((36 + int(math.cos(sy) * 4), sy), fill=P["occult_glow"])

        # Base table + tiny banana & coffee offering
        d.rectangle([6, 68, 66, 76], fill=P["wood_dark"], outline=P["outline"])
        d.ellipse([10, 62, 22, 68], fill=P["gold"])  # bananas
        d.rectangle([50, 61, 57, 68], fill=P["cream"], outline=P["outline"])  # iced coffee
        d.rectangle([51, 63, 56, 67], fill=P["wood_mid"])
        save_img(img, os.path.join("Props", f"altar_{state}.png"))

    # 3. Radio 16:15 (64x44) idle & broadcast
    for active in (False, True):
        img = Image.new("RGBA", (64, 44), P["trans"])
        d = ImageDraw.Draw(img)
        # Antenna
        d.line([(54, 12), (62, 1)], fill=P["gray_l"])
        # Handle
        d.rectangle([12, 4, 52, 10], outline=P["wood_dark"], width=2)
        # Body
        d.rectangle([6, 10, 58, 40], fill=P["wood_mid"], outline=P["outline"])
        d.rectangle([8, 12, 56, 38], outline=P["wood_light"])
        # Left speaker grille
        d.rectangle([11, 16, 32, 35], fill=P["wood_dark"], outline=P["outline"])
        for gy in range(18, 34, 3):
            d.line([(13, gy), (30, gy)], fill=P["gray_m"])
        # Right tuning dial & cassette deck
        d.rectangle([36, 15, 53, 22], fill=P["paper"], outline=P["outline"])
        d.line([(38, 18), (51, 18)], fill=P["ink"])
        d.line([(44, 15), (44, 22)], fill=P["lacquer_hi"])  # red needle!
        d.rectangle([36, 25, 53, 35], fill=P["gray_d"], outline=P["outline"])
        d.ellipse([39, 28, 43, 32], fill=P["cream"])
        d.ellipse([46, 28, 50, 32], fill=P["cream"])
        if active:
            # Broadcast sound waves & glowing LED!
            d.point((37, 13), fill=P["lacquer_hi"])
            d.arc([0, 14, 12, 34], 120, 240, fill=P["gold_hi"])
            d.arc([52, 2, 63, 16], 300, 60, fill=P["gold_hi"])
        save_img(img, os.path.join("Props", "radio_broadcast.png" if active else "radio_idle.png"))

    # 4. Calendar Bloc (36x48)
    img = Image.new("RGBA", (36, 48), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([3, 2, 33, 46], fill=P["lacquer_red"], outline=P["outline"])
    d.rectangle([5, 4, 31, 16], fill=P["lacquer_dark"], outline=P["gold"])
    d.rectangle([13, 7, 23, 13], fill=P["gold_hi"])
    d.rectangle([6, 18, 30, 43], fill=P["paper_hi"], outline=P["outline"])
    d.line([(6, 20), (30, 20)], fill=P["lacquer_red"])
    save_img(img, os.path.join("Props", "calendar_bloc.png"))

    # 5. Six Distinct Mekong Station Lottery Tickets (160x80)
    station_palettes = [
        ("TD", P["gold"], P["lacquer_red"], P["paper_hi"]),        # Tây Đô
        ("SH", P["lotus_pink"], P["leaf_mid"], P["paper_hi"]),     # Sen Hồng
        ("XD", P["river_light"], P["leaf_dark"], P["paper_hi"]),   # Xứ Dừa
        ("MD", P["wood_hi"], P["wood_dark"], P["paper"]),          # Mũi Đước
        ("CL", P["police_blue"], P["lacquer_red"], P["paper_hi"]), # Cửu Long
        ("TS", P["hyacinth_purple"], P["gold_dark"], P["paper_hi"]),# Thất Sơn
    ]
    for code, primary, accent, bg_col in station_palettes:
        img = Image.new("RGBA", (160, 80), P["trans"])
        d = ImageDraw.Draw(img)
        # Main ticket rectangle with perforated edges
        d.rectangle([2, 2, 157, 77], fill=bg_col, outline=P["outline"])
        # Serrated perforation notches left & right
        for py in range(6, 75, 6):
            d.rectangle([2, py, 3, py + 2], fill=P["trans"])
            d.rectangle([156, py, 157, py + 2], fill=P["trans"])
        # Ornate East Asian double border
        d.rectangle([6, 6, 153, 73], outline=accent)
        d.rectangle([8, 8, 151, 71], outline=primary)
        # Header banner band
        d.rectangle([9, 9, 150, 25], fill=primary)
        d.line([(9, 25), (150, 25)], fill=accent)
        # Left decorative Mekong lotus emblem
        d.ellipse([13, 30, 41, 66], fill=lerp_col(bg_col, primary, 0.35), outline=accent)
        # Pixel lotus petals
        d.polygon([(27, 35), (23, 49), (31, 49)], fill=accent)
        d.polygon([(20, 41), (18, 50), (25, 50)], fill=primary)
        d.polygon([(34, 41), (29, 50), (36, 50)], fill=primary)
        d.ellipse([21, 50, 33, 55], fill=P["leaf_mid"])
        d.line([(16, 57), (38, 57)], fill=primary)
        d.line([(19, 61), (35, 61)], fill=accent)
        # Clean, high-contrast bright paper number box (no noisy dots behind digits!)
        d.rectangle([45, 30, 148, 66], fill=(255, 253, 246, 255), outline=accent)
        d.rectangle([46, 31, 147, 65], outline=lerp_col(bg_col, primary, 0.28))
        # Corner ornaments
        for cx, cy in [(9, 9), (146, 9), (9, 66), (146, 66)]:
            d.rectangle([cx, cy, cx + 4, cy + 4], fill=accent)
        save_img(img, os.path.join("Props", f"ticket_{code}.png"))

    # Ticket Inspection Overlays (High-Contrast Scraped, Glued, Rain Stain, UV Security Watermark)
    # 1. Scrape mark (40x36) — crisp dark-crimson razor scratches + white chalky torn pulp (never obscures digit!)
    img = Image.new("RGBA", (40, 36), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([2, 2, 37, 33], outline=(210, 42, 42, 230), width=2)
    for sy in range(5, 31, 4):
        d.line([(5, sy), (34, sy + (1 if sy % 8 == 1 else -1))], fill=(255, 245, 220, 175))
        d.line([(6, sy + 1), (33, sy + 1)], fill=(195, 36, 36, 215))
    # Jagged paper fuzz on edges
    for fx in (4, 12, 24, 32):
        d.point((fx, 4), fill=(255, 255, 255, 240))
        d.point((fx + 1, 31), fill=(255, 255, 255, 240))
    save_img(img, os.path.join("Props", "tamper_scrape.png"))

    # 2. Glued seam (40x36) — glossy amber glue rim + cut-paper double seam (keeps digit readable!)
    img = Image.new("RGBA", (40, 36), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([2, 2, 37, 33], outline=(185, 118, 28, 245), width=2)
    d.rectangle([4, 4, 35, 31], outline=(255, 224, 120, 210), width=1)
    # Glue beads along corners
    for cx, cy in [(3, 3), (33, 3), (3, 29), (33, 29)]:
        d.rectangle([cx, cy, cx + 3, cy + 3], fill=(240, 190, 75, 220))
    d.line([(3, 34), (36, 34)], fill=(110, 58, 18, 240))
    save_img(img, os.path.join("Props", "tamper_glue.png"))

    # 3. Harmless rainwater stain (48x32) — subtle tea/raindrop ring for Week 2+ legit worn tickets
    img = Image.new("RGBA", (48, 32), P["trans"])
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 42, 28], fill=(186, 158, 118, 55), outline=(156, 126, 86, 95))
    d.ellipse([10, 8, 36, 24], outline=(168, 140, 98, 70))
    save_img(img, os.path.join("Props", "ticket_stain.png"))

    # 4. Vivid Fluorescent UV Watermark (160x80) — glowing cyan-violet Mekong lotus + security fiber strips!
    img = Image.new("RGBA", (160, 80), P["trans"])
    d = ImageDraw.Draw(img)
    # Glowing security lotus seal in center-right
    d.ellipse([60, 18, 102, 62], fill=(68, 236, 184, 45), outline=(92, 248, 210, 250), width=2)
    d.ellipse([64, 22, 98, 58], outline=(185, 128, 255, 240), width=1)
    d.polygon([(81, 22), (71, 46), (91, 46)], fill=(68, 236, 184, 90), outline=(140, 255, 225, 255))
    d.polygon([(68, 34), (66, 48), (77, 48)], outline=(185, 128, 255, 255))
    d.polygon([(94, 34), (85, 48), (96, 48)], outline=(185, 128, 255, 255))
    # Horizontal fluorescent security fiber dashes top & bottom
    for px in range(16, 144, 10):
        d.rectangle([px, 14, px + 5, 16], fill=(92, 248, 210, 245))
        d.rectangle([px, 65, px + 5, 67], fill=(185, 128, 255, 245))
    # Vertical UV thread
    for py in range(18, 64, 4):
        d.rectangle([126, py, 128, py + 2], fill=(92, 248, 210, 250))
    save_img(img, os.path.join("Props", "ticket_uv_watermark.png"))

    # 5. Spatial UV Spotlight Beam (96x96) — quantized 16-bit Bayer-dithered violet-cyan radial spotlight!
    img = Image.new("RGBA", (96, 96), P["trans"])
    px_u = img.load()
    for yy in range(96):
        for xx in range(96):
            dx = (xx - 48) / 46.0
            dy = (yy - 48) / 46.0
            dist = math.sqrt(dx * dx + dy * dy)
            if dist <= 1.0:
                fall = (1.0 - dist) ** 1.4
                bayer = (BAYER4[yy & 3][xx & 3] + 0.5) / 16.0
                if fall > bayer * 0.72:
                    if dist < 0.42:
                        px_u[xx, yy] = (188, 198, 255, 130)
                    elif dist < 0.72:
                        px_u[xx, yy] = (168, 128, 255, 92)
                    else:
                        px_u[xx, yy] = (146, 86, 240, 56)
    save_img(img, os.path.join("Props", "uv_beam_glow.png"))

    # 6. Crystal-Clear Centered Loupe Ring (96x96) — optical center EXACTLY at (48,48), handle bottom-right!
    img = Image.new("RGBA", (96, 96), P["trans"])
    d = ImageDraw.Draw(img)
    # Wooden handle extending cleanly from bottom-right rim (never blocks center!)
    d.line([(68, 68), (90, 90)], fill=P["wood_dark"], width=10)
    d.line([(69, 69), (88, 88)], fill=P["wood_hi"], width=5)
    # Brass magnifying ring centered at (48,48), radius 28 -> clear glass center!
    d.ellipse([18, 18, 78, 78], fill=(220, 248, 255, 24), outline=P["outline"], width=3)
    d.ellipse([21, 21, 75, 75], outline=P["gold"], width=4)
    d.ellipse([24, 24, 72, 72], outline=P["gold_hi"], width=1)
    # Subtle glass glint arc + tiny precision reticle ticks on cardinal rim
    d.arc([28, 28, 68, 68], 205, 255, fill=(255, 255, 255, 190), width=2)
    for rx, ry, rx2, ry2 in [(48, 22, 48, 27), (48, 69, 48, 74), (22, 48, 27, 48), (69, 48, 74, 48)]:
        d.line([(rx, ry), (rx2, ry2)], fill=P["gold_hi"])
    save_img(img, os.path.join("Props", "loupe_ring.png"))

    # 7. Spatial UV Overlays for 500k Polymer Banknote (128x64)
    # Real 500k under UV: bright cyan security thread + glowing green-cyan "500" seal in polymer window!
    img = Image.new("RGBA", (128, 64), P["trans"])
    d = ImageDraw.Draw(img)
    # Vertical fluorescent polymer security thread at x=58..61
    for py in range(6, 58, 4):
        d.rectangle([58, py, 61, py + 2], fill=(80, 255, 215, 255))
    # Glowing fluorescent lotus & seal in right polymer window (x=90..118, y=14..50)
    d.rectangle([88, 12, 118, 52], fill=(64, 242, 200, 55), outline=(92, 255, 225, 255), width=2)
    d.ellipse([95, 20, 111, 44], outline=(195, 145, 255, 255), width=2)
    d.polygon([(103, 22), (98, 36), (108, 36)], fill=(120, 255, 230, 220))
    # Glowing micro-fibers across bill
    for fx, fy in [(18, 16), (34, 44), (46, 22), (74, 48), (80, 18)]:
        d.line([(fx, fy), (fx + 5, fy - 2)], fill=(92, 255, 225, 240))
    save_img(img, os.path.join("Props", "bill_500k_uv_real.png"))

    # Fake 500k under UV: NO security thread, blotchy optical-brightener paper glare, dead opaque smudged window!
    img = Image.new("RGBA", (128, 64), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([6, 6, 122, 58], fill=(225, 70, 145, 78), outline=(255, 90, 135, 195), width=2)
    # Diegetic bleached brightener blotches & smudged opaque polymer window (zero UI-style X!)
    for bx, by, bw, bh in [(18, 14, 24, 14), (48, 24, 18, 20), (68, 12, 16, 12), (26, 38, 22, 12)]:
        d.ellipse([bx, by, bx + bw, by + bh], fill=(242, 108, 168, 92))
    d.rectangle([88, 12, 118, 52], fill=(28, 16, 26, 195), outline=(140, 74, 96, 210), width=2)
    for sy in range(16, 48, 6):
        d.line([(92, sy), (114, sy + 2)], fill=(72, 42, 58, 180))
    save_img(img, os.path.join("Props", "bill_500k_uv_fake.png"))

    # 8. Tools & Books (Legacy icon references kept crisp)
    # Magnifying Glass (64x64)
    img = Image.new("RGBA", (64, 64), P["trans"])
    d = ImageDraw.Draw(img)
    d.line([(40, 40), (58, 58)], fill=P["wood_dark"], width=8)
    d.line([(41, 41), (56, 56)], fill=P["wood_hi"], width=4)
    d.ellipse([6, 6, 46, 46], fill=(200, 238, 244, 90), outline=P["outline"], width=2)
    d.ellipse([8, 8, 44, 44], outline=P["gold"], width=3)
    d.ellipse([10, 10, 42, 42], outline=P["gold_hi"], width=1)
    d.arc([14, 14, 34, 34], 200, 260, fill=P["steel_hi"], width=2)
    save_img(img, os.path.join("Props", "tool_magnifier.png"))

    # UV Lamp (64x48) — flashlight body cleanly right of beam tip
    img = Image.new("RGBA", (64, 48), P["trans"])
    d = ImageDraw.Draw(img)
    d.polygon([(0, 8), (24, 18), (24, 30), (0, 40)], fill=(158, 84, 255, 115))
    d.rectangle([24, 15, 36, 33], fill=P["gray_d"], outline=P["outline"])
    d.rectangle([36, 18, 60, 30], fill=P["gray_m"], outline=P["outline"])
    d.rectangle([25, 17, 29, 31], fill=P["uv_glow"])
    d.rectangle([42, 16, 48, 19], fill=P["lacquer_hi"])
    save_img(img, os.path.join("Props", "tool_uv_lamp.png"))

    # Razor Blade (Dao lam) (56x36)
    img = Image.new("RGBA", (56, 36), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([4, 6, 52, 30], fill=P["gray_l"], outline=P["outline"])
    d.line([(6, 8), (50, 8)], fill=P["steel_hi"])
    d.line([(6, 28), (50, 28)], fill=P["steel_hi"])
    # Iconic center slot of double-edge razor blade
    d.rectangle([16, 16, 40, 20], fill=P["wood_dark"], outline=P["gray_d"])
    d.rectangle([24, 13, 32, 23], fill=P["wood_dark"])
    save_img(img, os.path.join("Props", "tool_razor.png"))

    # Glue Bottle (Hồ dán) (36x48)
    img = Image.new("RGBA", (36, 48), P["trans"])
    d = ImageDraw.Draw(img)
    d.polygon([(14, 4), (22, 4), (24, 14), (12, 14)], fill=P["lacquer_red"], outline=P["outline"])
    d.rectangle([8, 14, 28, 44], fill=P["paper_hi"], outline=P["outline"])
    d.rectangle([10, 22, 26, 36], fill=P["gold"], outline=P["lacquer_red"])
    save_img(img, os.path.join("Props", "tool_glue.png"))

    # Dream Book (Sổ Mơ) (64x56)
    img = Image.new("RGBA", (64, 56), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([6, 4, 58, 52], fill=P["lacquer_dark"], outline=P["outline"])
    d.rectangle([8, 6, 15, 50], fill=P["wood_dark"])  # stitched spine
    for sy in range(10, 48, 8):
        d.line([(8, sy), (15, sy)], fill=P["gold"])
    d.rectangle([22, 10, 48, 44], fill=P["paper"], outline=P["gold"])
    for cy in range(16, 40, 6):
        d.line([(28, cy), (42, cy)], fill=P["lacquer_red"])
    save_img(img, os.path.join("Props", "book_dream.png"))

    # Lô Đề Notebook (Vở ô ly) (64x56)
    img = Image.new("RGBA", (64, 56), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([6, 4, 58, 52], fill=P["police_blue"], outline=P["outline"])
    d.rectangle([16, 12, 48, 28], fill=P["cream"], outline=P["outline"])
    d.line([(20, 18), (44, 18)], fill=P["ink"])
    d.line([(20, 23), (38, 23)], fill=P["lacquer_red"])
    # Red rubber band holding contraband book shut
    d.line([(6, 36), (58, 36)], fill=P["lacquer_hi"], width=2)
    save_img(img, os.path.join("Props", "book_lode.png"))

    # Vietnamese Banknote & Ghost Money (72x36)
    for is_ghost in (False, True):
        img = Image.new("RGBA", (72, 36), P["trans"])
        d = ImageDraw.Draw(img)
        bg = P["paper"] if is_ghost else (84, 152, 118, 255)
        bd = P["occult_mid"] if is_ghost else (38, 88, 64, 255)
        d.rectangle([2, 2, 69, 33], fill=bg, outline=P["outline"])
        d.rectangle([5, 5, 66, 30], outline=bd)
        d.ellipse([24, 8, 48, 28], fill=P["occult_glow"] if is_ghost else P["paper_hi"], outline=bd)
        if is_ghost:
            # Eerie skull/seal mark for Tiền Âm Phủ
            d.rectangle([32, 13, 40, 21], fill=P["occult_dark"])
            d.point((34, 16), fill=P["occult_glow"])
            d.point((38, 16), fill=P["occult_glow"])
        else:
            d.rectangle([10, 10, 18, 16], fill=P["gold_hi"])
            d.rectangle([54, 20, 62, 26], fill=P["gold_hi"])
        save_img(img, os.path.join("Props", "money_ghost.png" if is_ghost else "money_vnd.png"))

    # Stamps & Icons (48x48)
    for name, col in [("stamp_approved.png", P["leaf_hi"]), ("stamp_fake.png", P["lacquer_hi"]), ("badge_police.png", P["gold"])]:
        img = Image.new("RGBA", (48, 48), P["trans"])
        d = ImageDraw.Draw(img)
        d.ellipse([4, 4, 44, 44], fill=lerp_col(col, P["black"], 0.6), outline=col, width=3)
        if "approved" in name:
            d.line([(14, 25), (21, 33), (35, 16)], fill=col, width=4)
        elif "fake" in name:
            d.line([(15, 15), (33, 33)], fill=col, width=4)
            d.line([(33, 15), (15, 33)], fill=col, width=4)
        else:
            d.polygon([(24, 10), (28, 20), (38, 20), (30, 27), (33, 37), (24, 31), (15, 37), (18, 27), (10, 20), (20, 20)], fill=col)
        save_img(img, os.path.join("Props", name))

    # 7. New Gritty Street Event & Roguelite Props!
    # 500k Real vs Fake Polymer Banknote (96x48)
    for is_fake in (False, True):
        img = Image.new("RGBA", (96, 48), P["trans"])
        d = ImageDraw.Draw(img)
        bg = (96, 132, 152, 255) if is_fake else (44, 138, 178, 255)
        bd = (68, 86, 98, 255) if is_fake else (22, 82, 122, 255)
        d.rectangle([2, 2, 93, 45], fill=bg, outline=P["outline"])
        d.rectangle([5, 5, 90, 42], outline=bd)
        # Clear polymer window (real has crisp glowing cyan/gold strip; fake looks smudged opaque!)
        if not is_fake:
            d.rectangle([70, 9, 85, 38], fill=(160, 232, 248, 220), outline=P["gold_hi"])
            d.line([(46, 5), (46, 42)], fill=P["gold_hi"], width=2)  # security thread!
            d.ellipse([12, 11, 36, 36], fill=(120, 196, 222, 255), outline=P["gold"])
        else:
            d.rectangle([70, 9, 85, 38], fill=(128, 140, 144, 255), outline=P["gray_d"])
            d.ellipse([12, 11, 36, 36], fill=(112, 134, 144, 255), outline=P["gray_d"])
            # Subtle red ink smudge visible on closer UV look
            d.rectangle([44, 18, 52, 28], fill=(168, 72, 72, 180))
        d.rectangle([48, 15, 66, 23], fill=P["paper_hi"])
        save_img(img, os.path.join("Props", "money_500k_fake.png" if is_fake else "money_500k_real.png"))

    # 18K Gold Wedding Ring on red pouch (48x48)
    img = Image.new("RGBA", (48, 48), P["trans"])
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([6, 26, 42, 44], radius=5, fill=P["lacquer_dark"], outline=P["outline"])
    d.ellipse([12, 8, 36, 32], outline=P["outline"], width=6)
    d.ellipse([13, 9, 35, 31], outline=P["gold"], width=4)
    d.arc([14, 10, 34, 30], 200, 320, fill=P["gold_hi"], width=2)
    d.point((16, 12), fill=P["steel_hi"])
    save_img(img, os.path.join("Props", "wedding_ring.png"))

    # Sneaky Thief Hand grabbing tickets (72x56)
    img = Image.new("RGBA", (72, 56), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([0, 22, 24, 42], fill=P["black"], outline=P["outline"])  # dark sleeve
    d.ellipse([18, 18, 46, 44], fill=P["skin_tan"], outline=P["outline"])  # palm
    for fy in (14, 22, 30, 38):
        d.rectangle([38, fy, 66, fy + 6], fill=P["skin_tan"], outline=P["outline"])
        d.rectangle([60, fy + 1, 65, fy + 5], fill=P["skin"])
    save_img(img, os.path.join("Props", "thief_hand.png"))

    # Vietnamese Oil Lamp (Đèn Dầu Hột Vịt) (48x64)
    img = Image.new("RGBA", (48, 64), P["trans"])
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 44, 44], fill=(255, 200, 80, 65))  # warm glow
    d.ellipse([14, 6, 34, 36], fill=(240, 232, 210, 110), outline=P["steel_hi"])  # glass chimney
    d.polygon([(24, 15), (20, 28), (28, 28)], fill=P["sunset_low"])
    d.polygon([(24, 19), (22, 28), (26, 28)], fill=P["gold_hi"])
    d.rectangle([16, 34, 32, 40], fill=P["gold_dark"], outline=P["outline"])
    d.ellipse([10, 38, 38, 60], fill=P["river_light"], outline=P["outline"])
    d.rectangle([12, 56, 36, 61], fill=P["wood_dark"], outline=P["outline"])
    save_img(img, os.path.join("Props", "oil_lamp.png"))

    # Morning Newspaper (Tin Xóm Sông) (64x56)
    img = Image.new("RGBA", (64, 56), P["trans"])
    d = ImageDraw.Draw(img)
    d.rectangle([4, 4, 60, 52], fill=P["paper"], outline=P["outline"])
    d.rectangle([8, 8, 56, 18], fill=P["lacquer_red"])
    d.rectangle([8, 22, 32, 38], fill=P["wood_mid"], outline=P["ink"])
    for ly in range(22, 48, 5):
        sx = 36 if ly < 40 else 8
        d.line([(sx, ly), (56, ly)], fill=P["ink"])
    save_img(img, os.path.join("Props", "newspaper_morning.png"))

    # East Asian Relic Amulet Charm (48x48)
    img = Image.new("RGBA", (48, 48), P["trans"])
    d = ImageDraw.Draw(img)
    d.line([(24, 2), (24, 10)], fill=P["lacquer_hi"], width=2)
    d.polygon([(12, 10), (36, 10), (40, 16), (40, 36), (34, 44), (14, 44), (8, 36), (8, 16)], fill=P["lacquer_red"], outline=P["gold_hi"])
    d.rectangle([14, 15, 34, 38], outline=P["gold"])
    d.ellipse([19, 21, 29, 31], fill=P["gold_hi"], outline=P["lacquer_dark"])
    save_img(img, os.path.join("Props", "relic_charm.png"))


def draw_npc_portrait(filename, skin, skin_s, shirt, shirt_s, hair, hat=None, accessory=None, mood="normal", ghostly=False):
    """Craft an expressive 72x84 16-bit Pixel Art portrait of a Mekong Delta character."""
    w, h = 72, 84
    img = Image.new("RGBA", (w, h), P["trans"])
    d = ImageDraw.Draw(img)

    if ghostly:
        d.ellipse([6, 8, 66, 78], fill=(38, 168, 134, 55))

    # Shoulders & Mekong shirt (Áo bà ba / Uniform / Sơ mi)
    d.polygon([(8, 84), (14, 54), (58, 54), (64, 84)], fill=shirt, outline=P["outline"])
    d.polygon([(14, 55), (24, 84), (8, 84)], fill=shirt_s)
    # Center buttons / collar
    d.line([(36, 55), (36, 83)], fill=P["outline"])
    for by in (62, 70, 78):
        d.point((34, by), fill=P["cream"])

    # Khăn rằn Nam Bộ (iconic Mekong checkered scarf!)
    if accessory == "khan_ran":
        d.polygon([(22, 52), (50, 52), (46, 63), (26, 63)], fill=P["cream"], outline=P["outline"])
        for kx in range(25, 47, 4):
            for ky in range(54, 62, 4):
                d.rectangle([kx, ky, kx + 1, ky + 1], fill=P["ink"])
    elif accessory == "gold_chain":
        d.arc([24, 52, 48, 66], 0, 180, fill=P["gold_hi"], width=2)
    elif accessory == "tie_epaulette":
        d.rectangle([16, 54, 24, 58], fill=P["lacquer_red"], outline=P["gold"])
        d.rectangle([48, 54, 56, 58], fill=P["lacquer_red"], outline=P["gold"])
        d.polygon([(33, 55), (39, 55), (37, 74), (35, 74)], fill=P["police_green_d"])

    # Neck
    d.rectangle([30, 46, 42, 56], fill=skin_s, outline=P["outline"])
    # Head
    d.ellipse([21, 18, 51, 50], fill=skin, outline=P["outline"])
    # Cheek shading
    d.arc([22, 20, 49, 49], 100, 210, fill=skin_s, width=2)

    # Hair
    if hair:
        d.pieslice([20, 16, 52, 40], 180, 360, fill=hair, outline=P["outline"])
        d.rectangle([20, 24, 24, 38], fill=hair)
        d.rectangle([48, 24, 52, 38], fill=hair)

    # Facial features
    if ghostly:
        # Deep shadowed face with eerie glowing jade eyes
        d.ellipse([22, 22, 50, 48], fill=P["black"])
        d.rectangle([28, 32, 32, 35], fill=P["occult_glow"])
        d.rectangle([40, 32, 44, 35], fill=P["occult_glow"])
    else:
        # Eyes
        d.rectangle([28, 32, 31, 35], fill=P["ink"])
        d.rectangle([41, 32, 44, 35], fill=P["ink"])
        d.point((28, 32), fill=P["cream"])
        d.point((41, 32), fill=P["cream"])
        # Eyebrows based on mood
        brow_c = hair if hair else P["ink"]
        if mood == "stern":
            d.line([(26, 28), (32, 30)], fill=brow_c, width=2)
            d.line([(46, 28), (40, 30)], fill=brow_c, width=2)
        elif mood == "sly":
            d.line([(26, 29), (32, 28)], fill=brow_c, width=2)
            d.line([(40, 29), (46, 27)], fill=brow_c, width=2)
        elif mood == "worried":
            d.line([(26, 30), (32, 28)], fill=brow_c)
            d.line([(40, 28), (46, 30)], fill=brow_c)
        else:
            d.line([(27, 28), (32, 28)], fill=brow_c)
            d.line([(40, 28), (45, 28)], fill=brow_c)

        # Glasses / Sunglasses
        if accessory == "round_glasses":
            d.ellipse([25, 29, 34, 38], fill=(32, 26, 38, 220), outline=P["gold"])
            d.ellipse([38, 29, 47, 38], fill=(32, 26, 38, 220), outline=P["gold"])
            d.line([(34, 33), (38, 33)], fill=P["gold"])
        elif accessory == "old_glasses":
            d.rectangle([25, 30, 34, 37], fill=(220, 240, 245, 110), outline=P["wood_dark"])
            d.rectangle([38, 30, 47, 37], fill=(220, 240, 245, 110), outline=P["wood_dark"])
            d.line([(34, 33), (38, 33)], fill=P["wood_dark"])
        elif accessory == "shades":
            d.rectangle([25, 30, 35, 36], fill=P["black"], outline=P["gray_l"])
            d.rectangle([37, 30, 47, 36], fill=P["black"], outline=P["gray_l"])
            d.line([(27, 31), (30, 31)], fill=P["steel_hi"])
            d.line([(39, 31), (42, 31)], fill=P["steel_hi"])

        # Mouth
        if mood == "smile":
            d.arc([31, 39, 41, 45], 10, 170, fill=P["ink"], width=1)
        elif mood == "sly":
            d.line([(32, 42), (41, 40)], fill=P["ink"])
        elif mood == "stern":
            d.line([(32, 43), (40, 43)], fill=P["ink"])
        else:
            d.line([(33, 42), (39, 42)], fill=P["ink"])

        if accessory == "scar":
            d.line([(44, 36), (47, 43)], fill=P["lacquer_red"])
        if accessory == "mustache":
            d.line([(31, 39), (41, 39)], fill=P["ink"], width=2)

    # Hats (Nón lá, Mũ lưỡi trai, Kê-pi, Khăn rằn trán)
    if hat == "non_la":
        d.polygon([(4, 26), (36, 4), (68, 26)], fill=P["paper"], outline=P["outline"])
        for hx in range(14, 60, 8):
            d.line([(36, 5), (hx, 25)], fill=P["paper_shadow"])
        d.line([(6, 25), (66, 25)], fill=P["wood_light"])
    elif hat == "non_la_ghost":
        d.polygon([(4, 29), (36, 6), (68, 29)], fill=P["occult_dark"], outline=P["occult_mid"])
        d.line([(6, 28), (66, 28)], fill=P["occult_glow"])
    elif hat == "cap":
        d.pieslice([19, 12, 53, 30], 180, 360, fill=P["police_blue"], outline=P["outline"])
        d.rectangle([20, 21, 58, 25], fill=P["wood_dark"], outline=P["outline"])
    elif hat == "kepi":
        d.polygon([(16, 13), (56, 13), (52, 23), (20, 23)], fill=P["police_green"], outline=P["outline"])
        d.rectangle([20, 20, 52, 24], fill=P["lacquer_red"])
        d.rectangle([18, 23, 54, 26], fill=P["black"])
        d.rectangle([34, 15, 38, 19], fill=P["gold_hi"])  # star badge
    elif hat == "headband":
        d.rectangle([20, 20, 52, 25], fill=P["cream"], outline=P["outline"])
        for hx in range(22, 50, 4):
            d.rectangle([hx, 21, hx + 1, 23], fill=P["ink"])

    save_img(img, os.path.join("NPC", filename))


def generate_all_npcs():
    draw_npc_portrait("npc_coba.png", P["skin_tan"], P["skin_tan_s"], P["wood_mid"], P["wood_dark"], P["gray_m"], hat="non_la", accessory="khan_ran", mood="worried")
    draw_npc_portrait("npc_ti.png", P["skin"], P["skin_shadow"], P["river_light"], P["river_mid"], P["ink"], hat="cap", mood="smile")
    draw_npc_portrait("npc_chusau.png", P["skin_tan"], P["skin_tan_s"], P["gray_d"], P["black"], P["ink"], hat="headband", accessory="khan_ran", mood="smile")
    draw_npc_portrait("npc_baydaolam.png", P["skin"], P["skin_shadow"], P["lacquer_dark"], P["wood_dark"], P["ink"], accessory="round_glasses", mood="sly")
    draw_npc_portrait("npc_anhhai.png", P["skin_tan"], P["skin_tan_s"], P["black"], P["gray_d"], P["ink"], accessory="gold_chain", mood="stern")
    draw_npc_portrait("npc_trunguy.png", P["skin"], P["skin_shadow"], P["police_green"], P["police_green_d"], P["ink"], hat="kepi", accessory="tie_epaulette", mood="stern")
    draw_npc_portrait("npc_undercover.png", P["skin_hi"], P["skin"], P["cream"], P["gray_l"], P["ink"], accessory="shades", mood="stern")
    draw_npc_portrait("npc_ongtu.png", P["skin_tan"], P["skin_tan_s"], P["paper"], P["paper_shadow"], P["cream"], accessory="old_glasses", mood="smile")
    draw_npc_portrait("npc_utmap.png", P["skin_hi"], P["skin"], P["gold_dark"], P["wood_mid"], P["ink"], accessory="mustache", mood="sly")
    draw_npc_portrait("npc_ghema.png", P["skin_pale"], P["occult_mid"], P["occult_dark"], P["black"], None, hat="non_la_ghost", ghostly=True)
    draw_npc_portrait("npc_villager_f.png", P["skin"], P["skin_shadow"], P["hyacinth_purple"], P["sunset_top"], P["ink"], mood="smile")
    draw_npc_portrait("npc_villager_m.png", P["skin_tan"], P["skin_tan_s"], P["leaf_mid"], P["leaf_dark"], P["ink"], hat="non_la", mood="normal")

    # 15 Legally Safe Viral Parody VIP Cameos (distinct 72x84 16-bit silhouettes & iconic props!)
    generate_viral_cameo_portraits()


def _base_cameo_canvas(skin, skin_s, shirt, shirt_s, bg_tint=None):
    img = Image.new("RGBA", (72, 84), P["trans"])
    d = ImageDraw.Draw(img)
    if bg_tint:
        d.ellipse([6, 8, 66, 78], fill=bg_tint)
    # Shoulders
    d.polygon([(8, 84), (14, 54), (58, 54), (64, 84)], fill=shirt, outline=P["outline"])
    d.polygon([(14, 55), (24, 84), (8, 84)], fill=shirt_s)
    # Neck & head
    d.rectangle([30, 46, 42, 56], fill=skin_s, outline=P["outline"])
    d.ellipse([21, 18, 51, 50], fill=skin, outline=P["outline"])
    d.arc([22, 20, 49, 49], 100, 210, fill=skin_s, width=2)
    return img, d


def _draw_face(d, mood="smile", brow_c=None, glasses=None, beard=None, blush=False):
    bc = brow_c if brow_c else P["ink"]
    # Eyes
    d.rectangle([28, 32, 31, 35], fill=P["ink"])
    d.rectangle([41, 32, 44, 35], fill=P["ink"])
    d.point((28, 32), fill=P["cream"])
    d.point((41, 32), fill=P["cream"])
    if blush:
        d.rectangle([24, 37, 27, 39], fill=(235, 145, 145, 180))
        d.rectangle([45, 37, 48, 39], fill=(235, 145, 145, 180))
    # Brows
    if mood == "stern":
        d.line([(26, 28), (32, 30)], fill=bc, width=2)
        d.line([(46, 28), (40, 30)], fill=bc, width=2)
    elif mood == "sly":
        d.line([(26, 29), (32, 27)], fill=bc, width=2)
        d.line([(40, 29), (46, 27)], fill=bc, width=2)
    elif mood == "relieved":
        d.line([(26, 30), (32, 28)], fill=bc)
        d.line([(40, 28), (46, 30)], fill=bc)
    else:
        d.line([(27, 28), (32, 28)], fill=bc)
        d.line([(40, 28), (45, 28)], fill=bc)
    # Beard / stubble
    if beard == "full":
        d.arc([23, 32, 49, 49], 20, 160, fill=P["wood_dark"], width=3)
        d.line([(31, 39), (41, 39)], fill=P["wood_dark"], width=2)
    elif beard == "goatee":
        d.rectangle([33, 45, 39, 48], fill=P["ink"])
    # Mouth
    if mood == "smile":
        d.arc([31, 39, 41, 45], 10, 170, fill=P["ink"], width=1)
    elif mood == "big_grin":
        d.pieslice([30, 39, 42, 46], 0, 180, fill=P["cream"], outline=P["ink"])
    elif mood == "sly":
        d.line([(32, 42), (41, 40)], fill=P["ink"])
    else:
        d.line([(32, 42), (40, 42)], fill=P["ink"])
    # Glasses
    if glasses == "gold_round":
        d.ellipse([24, 29, 34, 39], outline=P["gold_hi"], width=2)
        d.ellipse([38, 29, 48, 39], outline=P["gold_hi"], width=2)
        d.line([(34, 33), (38, 33)], fill=P["gold_hi"])
    elif glasses == "square":
        d.rectangle([25, 30, 34, 37], outline=P["ink"], width=2)
        d.rectangle([38, 30, 47, 37], outline=P["ink"], width=2)
        d.line([(34, 33), (38, 33)], fill=P["ink"])
    elif glasses == "shades":
        d.rectangle([24, 30, 35, 36], fill=P["black"], outline=P["gray_l"])
        d.rectangle([37, 30, 48, 36], fill=P["black"], outline=P["gray_l"])
        d.line([(26, 31), (30, 31)], fill=P["steel_hi"])
        d.line([(39, 31), (43, 31)], fill=P["steel_hi"])


def generate_viral_cameo_portraits():
    # 1. Tộc Trưởng Bến Đò — dark tee, red-LED gaming headset, mic boom, khô bò jar
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (34, 38, 46, 255), P["black"], (200, 48, 48, 32))
    d.pieslice([20, 16, 52, 36], 180, 360, fill=P["ink"], outline=P["outline"])
    d.arc([16, 12, 56, 44], 180, 360, fill=(44, 48, 56, 255), width=4)  # headset band
    d.rectangle([15, 28, 22, 41], fill=(32, 34, 40, 255), outline=P["outline"])
    d.rectangle([50, 28, 57, 41], fill=(32, 34, 40, 255), outline=P["outline"])
    d.rectangle([17, 31, 19, 38], fill=P["lacquer_hi"])  # red LED glow!
    d.rectangle([53, 31, 55, 38], fill=P["lacquer_hi"])
    _draw_face(d, mood="big_grin")
    d.line([(21, 39), (32, 44)], fill=P["gray_m"], width=2)  # boom mic
    d.ellipse([30, 42, 35, 46], fill=P["black"])
    # Khô bò jar on right shoulder corner
    d.rectangle([52, 60, 66, 80], fill=P["lacquer_red"], outline=P["outline"])
    d.rectangle([53, 57, 65, 61], fill=P["gold_hi"], outline=P["outline"])
    d.rectangle([55, 66, 63, 74], fill=P["paper"])
    save_img(img, os.path.join("NPC", "npc_cameo_toc_truong.png"))

    # 2. Hoa Khôi Đèn Tròn — long dark hair, bright LED ring light halo behind, cream blouse, matcha cup
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], (242, 226, 208, 255), P["paper_shadow"], (255, 248, 210, 45))
    d.ellipse([10, 6, 62, 58], outline=(255, 250, 222, 230), width=3)  # LED ring light halo!
    d.pieslice([19, 15, 53, 42], 180, 360, fill=P["ink"], outline=P["outline"])
    d.rectangle([17, 26, 23, 56], fill=P["ink"])
    d.rectangle([49, 26, 55, 56], fill=P["ink"])
    _draw_face(d, mood="smile", blush=True)
    # Matcha iced cup with straw
    d.polygon([(52, 62), (65, 62), (63, 81), (54, 81)], fill=(122, 188, 102, 255), outline=P["outline"])
    d.line([(59, 54), (58, 63)], fill=P["cream"], width=2)
    save_img(img, os.path.join("NPC", "npc_cameo_hoa_khoi_live.png"))

    # 3. Nữ Game Thủ Tai Mèo — pink cat-ear headset, violet hoodie, mini frying pan charm
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], (124, 78, 158, 255), (76, 44, 104, 255), (242, 138, 188, 40))
    d.pieslice([20, 16, 52, 39], 180, 360, fill=(68, 42, 34, 255), outline=P["outline"])
    d.rectangle([18, 26, 23, 52], fill=(68, 42, 34, 255))
    d.rectangle([49, 26, 54, 52], fill=(68, 42, 34, 255))
    # Pink cat ears + headset band
    d.arc([16, 12, 56, 42], 180, 360, fill=(242, 132, 178, 255), width=3)
    d.polygon([(19, 18), (24, 6), (30, 15)], fill=(242, 132, 178, 255), outline=P["outline"])
    d.polygon([(42, 15), (48, 6), (53, 18)], fill=(242, 132, 178, 255), outline=P["outline"])
    d.rectangle([15, 29, 21, 40], fill=(242, 132, 178, 255), outline=P["outline"])
    d.rectangle([51, 29, 57, 40], fill=(242, 132, 178, 255), outline=P["outline"])
    _draw_face(d, mood="big_grin", blush=True)
    # Mini black frying pan charm
    d.ellipse([52, 62, 65, 75], fill=P["black"], outline=P["steel_hi"])
    d.line([(58, 75), (58, 83)], fill=P["gray_m"], width=3)
    save_img(img, os.path.join("NPC", "npc_cameo_nu_game_thu.png"))

    # 4. Anh Út Đũa Vàng — dark cap, cool shades, polo shirt, bamboo chopsticks in pocket
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (42, 62, 92, 255), (24, 36, 56, 255), (235, 190, 72, 30))
    d.pieslice([19, 12, 53, 30], 180, 360, fill=P["black"], outline=P["outline"])
    d.rectangle([18, 21, 58, 25], fill=P["wood_dark"], outline=P["outline"])
    _draw_face(d, mood="sly", glasses="shades")
    # Iconic pair of golden bamboo chopsticks sticking out of shirt pocket
    d.rectangle([44, 64, 56, 77], fill=(28, 44, 68, 255), outline=P["outline"])
    d.line([(47, 50), (49, 68)], fill=P["gold_hi"], width=2)
    d.line([(52, 50), (53, 68)], fill=P["gold"], width=2)
    save_img(img, os.path.join("NPC", "npc_cameo_dua_vang.png"))

    # 5. Ông Hoàng Kim Sa — silver-streak spiked hair, sequined crimson/gold blazer, silk scarf
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], P["lacquer_red"], P["lacquer_dark"], (245, 200, 75, 45))
    d.polygon([(20, 26), (24, 12), (34, 15), (42, 10), (52, 24), (48, 28), (22, 28)], fill=P["ink"], outline=P["outline"])
    d.line([(32, 14), (44, 18)], fill=P["steel_hi"], width=3)  # silver streak!
    _draw_face(d, mood="smile")
    # Sequined blazer sparkles & flowing gold scarf
    d.polygon([(28, 53), (44, 53), (40, 82), (32, 82)], fill=P["gold_hi"], outline=P["gold_dark"])
    for sx, sy in [(18, 62), (24, 70), (50, 64), (54, 74), (20, 77)]:
        d.point((sx, sy), fill=P["gold_hi"])
    save_img(img, os.path.join("NPC", "npc_cameo_ong_hoang_nhac.png"))

    # 6. Anh Ba Đại Gia Đình — white dress shirt, silver waistcoat, bowing polite hands
    img, d = _base_cameo_canvas(P["skin"], P["skin_shadow"], P["cream"], P["gray_l"], (210, 226, 244, 40))
    d.pieslice([20, 15, 52, 36], 180, 360, fill=P["ink"], outline=P["outline"])
    _draw_face(d, mood="smile")
    # Silver vest lapels
    d.polygon([(18, 55), (34, 55), (34, 83), (14, 83)], fill=(176, 186, 198, 255), outline=P["outline"])
    d.polygon([(38, 55), (54, 55), (58, 83), (38, 83)], fill=(176, 186, 198, 255), outline=P["outline"])
    d.polygon([(34, 56), (38, 56), (37, 74), (35, 74)], fill=P["lacquer_red"])
    # Clasped greeting hands with clear folded-finger crease
    d.rounded_rectangle([27, 70, 45, 82], radius=4, fill=P["skin"], outline=P["outline"])
    d.line([(36, 71), (36, 81)], fill=P["skin_shadow"])
    d.line([(31, 75), (41, 75)], fill=P["skin_shadow"])
    save_img(img, os.path.join("NPC", "npc_cameo_anh_ba_ca_si.png"))

    # 7. Cậu Ba Múa Quạt — classic mullet hair, burgundy/gold retro jacket, waving fan-dance hand streaks
    img, d = _base_cameo_canvas(P["skin"], P["skin_shadow"], (132, 28, 48, 255), (78, 16, 28, 255), (220, 96, 128, 35))
    d.pieslice([20, 14, 52, 35], 180, 360, fill=P["ink"], outline=P["outline"])
    d.rectangle([16, 28, 24, 52], fill=P["ink"])  # mullet tail left
    d.rectangle([48, 28, 56, 52], fill=P["ink"])  # mullet tail right
    d.line([(16, 58), (56, 58)], fill=P["gold_hi"], width=2)  # retro gold stripe
    _draw_face(d, mood="sly")
    # Motion-blur waving hands!
    d.arc([4, 46, 24, 70], 110, 260, fill=P["gold_hi"], width=2)
    d.arc([48, 46, 68, 70], 280, 70, fill=P["gold_hi"], width=2)
    d.ellipse([7, 56, 16, 65], fill=P["skin"], outline=P["outline"])
    d.ellipse([56, 56, 65, 65], fill=P["skin"], outline=P["outline"])
    save_img(img, os.path.join("NPC", "npc_cameo_mua_quat.png"))

    # 8. Thầy Đạo Lý Hoa Hồng — slicked hair, floral shirt, thick gold chain, red rose pin
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (46, 98, 128, 255), (28, 62, 84, 255), (242, 186, 68, 35))
    d.pieslice([20, 15, 52, 35], 180, 360, fill=P["black"], outline=P["outline"])
    d.line([(26, 18), (44, 18)], fill=P["gray_m"])  # slicked sheen
    _draw_face(d, mood="stern", beard="goatee")
    # Floral shirt dots + gold chain + red rose
    for fx, fy in [(18, 66), (26, 75), (48, 66), (54, 76)]:
        d.ellipse([fx, fy, fx + 4, fy + 4], fill=P["sunset_low"])
    d.arc([24, 52, 48, 68], 0, 180, fill=P["gold_hi"], width=3)
    d.ellipse([48, 58, 56, 66], fill=P["lacquer_hi"], outline=P["outline"])  # red rose!
    d.line([(52, 66), (52, 74)], fill=P["leaf_hi"], width=2)
    save_img(img, os.path.join("NPC", "npc_cameo_thay_dao_ly.png"))

    # 9. Anh Hai Vùng Cao — olive vest over flannel, phone gimbal, smoked-meat pouch
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (86, 102, 58, 255), (54, 66, 36, 255), (146, 178, 96, 35))
    d.pieslice([20, 16, 52, 36], 180, 360, fill=P["ink"], outline=P["outline"])
    _draw_face(d, mood="big_grin")
    # Flannel inner collar
    d.polygon([(30, 54), (42, 54), (36, 68)], fill=P["lacquer_red"], outline=P["outline"])
    # Handheld phone gimbal on right!
    d.rectangle([54, 48, 64, 64], fill=P["black"], outline=P["steel_hi"])
    d.rectangle([56, 50, 62, 61], fill=P["river_light"])
    d.line([(59, 64), (59, 80)], fill=P["gray_m"], width=3)
    save_img(img, os.path.join("NPC", "npc_cameo_hai_vung_cao.png"))

    # 10. Tư Bơi Về Quê — damp muddy polo, tousled wet hair, relieved emotional face, crumpled 50k
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (116, 134, 124, 255), (74, 84, 72, 255), (96, 152, 168, 35))
    d.pieslice([20, 16, 52, 38], 180, 360, fill=P["ink"], outline=P["outline"])
    # Wet strands & organic river-silt smudges on damp polo
    d.line([(26, 24), (25, 31)], fill=P["ink"], width=2)
    d.line([(44, 24), (46, 30)], fill=P["ink"], width=2)
    for mx, my, mw, mh in [(16, 66, 7, 4), (23, 75, 5, 3), (45, 69, 8, 4), (50, 77, 6, 3)]:
        d.ellipse([mx, my, mx + mw, my + mh], fill=P["wood_mid"])
    _draw_face(d, mood="relieved")
    d.rectangle([28, 36, 30, 38], fill=(130, 212, 242, 255))  # clear relieved tear glint
    save_img(img, os.path.join("NPC", "npc_cameo_thoat_bay_bien_gioi.png"))

    # 11. Anh Mười Sọc Xanh — sky-blue/white striped #10 jersey, short beard, mate gourd & straw
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], (244, 248, 252, 255), (208, 224, 238, 255), (104, 186, 242, 42))
    # Vertical sky-blue stripes!
    for sx in (18, 30, 42, 54):
        d.rectangle([sx, 55, sx + 5, 83], fill=(92, 178, 236, 255))
    d.pieslice([20, 16, 52, 36], 180, 360, fill=(72, 48, 34, 255), outline=P["outline"])
    _draw_face(d, mood="smile", brow_c=(72, 48, 34, 255), beard="full")
    # Mate gourd cup + silver bombilla straw
    d.ellipse([51, 65, 65, 80], fill=P["wood_mid"], outline=P["outline"])
    d.line([(59, 54), (58, 67)], fill=P["steel_hi"], width=2)
    save_img(img, os.path.join("NPC", "npc_cameo_so_muoi_soc_xanh.png"))

    # 12. Anh Bảy Nước Lọc — crimson #07 jersey, sharp quiff hair, clear water bottle!
    img, d = _base_cameo_canvas(P["skin_tan"], P["skin_tan_s"], (182, 28, 36, 255), (122, 16, 24, 255), (218, 52, 58, 35))
    d.polygon([(20, 26), (22, 14), (36, 11), (50, 15), (52, 26)], fill=P["ink"], outline=P["outline"])
    d.line([(20, 56), (52, 56)], fill=P["leaf_hi"], width=2)  # green collar trim
    _draw_face(d, mood="big_grin")
    # Clear water bottle held up!
    d.rectangle([54, 52, 64, 79], fill=(168, 228, 248, 220), outline=P["outline"])
    d.rectangle([56, 48, 62, 52], fill=P["cream"], outline=P["outline"])
    d.rectangle([55, 62, 63, 70], fill=(72, 148, 212, 255))
    save_img(img, os.path.join("NPC", "npc_cameo_so_bay_ao_do.png"))

    # 13. Cô Bé Kính Tròn — wholesome tourist: bob haircut, straw sunhat, oversized round gold glasses, floral dress, vintage film camera
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], (246, 218, 174, 255), P["paper_shadow"], (252, 212, 226, 40))
    # Floral sundress accents
    for fx, fy in [(18, 64), (26, 74), (48, 66), (52, 76)]:
        d.ellipse([fx, fy, fx + 3, fy + 3], fill=(238, 128, 158, 255))
    # Bob haircut
    d.pieslice([19, 16, 53, 40], 180, 360, fill=(44, 30, 28, 255), outline=P["outline"])
    d.rectangle([18, 26, 23, 48], fill=(44, 30, 28, 255))
    d.rectangle([49, 26, 54, 48], fill=(44, 30, 28, 255))
    # Wide straw sunhat with red ribbon
    d.ellipse([6, 13, 66, 24], fill=P["paper"], outline=P["outline"])
    d.pieslice([18, 7, 54, 23], 180, 360, fill=P["paper_hi"], outline=P["outline"])
    d.line([(18, 17), (54, 17)], fill=P["lacquer_red"], width=2)
    _draw_face(d, mood="smile", glasses="gold_round", blush=True)
    # Vintage film camera hanging on neck strap!
    d.line([(28, 54), (30, 66)], fill=P["wood_dark"])
    d.line([(44, 54), (42, 66)], fill=P["wood_dark"])
    d.rectangle([28, 65, 44, 76], fill=P["black"], outline=P["steel_hi"])
    d.ellipse([32, 67, 40, 75], fill=P["gray_m"], outline=P["steel_hi"])
    save_img(img, os.path.join("NPC", "npc_cameo_du_khach_kinh_tron.png"))

    # 14. Anh Chủ Tiệm Bánh Mì — square glasses, red/white shop apron, paper bag with baguettes
    img, d = _base_cameo_canvas(P["skin"], P["skin_shadow"], P["cream"], P["gray_l"], (236, 178, 92, 35))
    d.pieslice([20, 15, 52, 36], 180, 360, fill=P["ink"], outline=P["outline"])
    _draw_face(d, mood="smile", glasses="square")
    # Red bakery apron
    d.rectangle([22, 56, 50, 83], fill=P["lacquer_red"], outline=P["outline"])
    d.rectangle([28, 62, 44, 70], fill=P["cream"])
    # Paper bag with golden baguettes!
    d.rectangle([50, 62, 66, 82], fill=P["wood_light"], outline=P["outline"])
    d.ellipse([51, 52, 58, 68], fill=P["gold"], outline=P["wood_dark"])
    d.ellipse([58, 54, 65, 68], fill=P["gold_hi"], outline=P["wood_dark"])
    save_img(img, os.path.join("NPC", "npc_cameo_chu_tiem_banh_mi.png"))

    # 15. Cô Nàng Tạ Hồng — high ponytail, mint sporty zip jacket, pink mini dumbbell!
    img, d = _base_cameo_canvas(P["skin_hi"], P["skin"], (108, 204, 176, 255), (62, 146, 122, 255), (142, 232, 206, 40))
    # High sporty ponytail behind head
    d.ellipse([44, 8, 60, 26], fill=(64, 38, 28, 255), outline=P["outline"])
    d.pieslice([20, 16, 52, 38], 180, 360, fill=(64, 38, 28, 255), outline=P["outline"])
    _draw_face(d, mood="big_grin", blush=True)
    # White center zip line
    d.line([(36, 55), (36, 83)], fill=P["cream"], width=2)
    # Pink mini dumbbell!
    d.line([(50, 68), (64, 68)], fill=P["steel_hi"], width=3)
    d.rectangle([48, 63, 53, 73], fill=(244, 118, 168, 255), outline=P["outline"])
    d.rectangle([61, 63, 66, 73], fill=(244, 118, 168, 255), outline=P["outline"])
    save_img(img, os.path.join("NPC", "npc_cameo_ca_si_tap_ta.png"))


def generate_ui_and_cover():
    # Artisan 9-slice Pixel Art UI Panels & Tactile Beveled Buttons (48x48, 8px 9-slice border)
    def make_9slice_box(fname, fill, border_outer, border_mid, border_inner, bevel_top=None, bevel_bot=None, corner_rivet=None):
        img = Image.new("RGBA", (48, 48), P["trans"])
        d = ImageDraw.Draw(img)
        # Outer 1px pixel-cut corner silhouette (authentic 16-bit RPG/Papers Please box!)
        d.rectangle([1, 0, 46, 47], fill=border_outer)
        d.rectangle([0, 1, 47, 46], fill=border_outer)
        # Mid frame (2px..45px)
        d.rectangle([2, 2, 45, 45], fill=border_mid)
        if bevel_top:
            d.line([(2, 2), (45, 2)], fill=bevel_top)
            d.line([(2, 3), (2, 44)], fill=bevel_top)
        if bevel_bot:
            d.line([(2, 45), (45, 45)], fill=bevel_bot)
            d.line([(45, 3), (45, 45)], fill=bevel_bot)
        # Inner trim & body fill (5px..42px)
        d.rectangle([4, 4, 43, 43], fill=border_inner)
        d.rectangle([5, 5, 42, 42], fill=fill)
        # Subtle corner rivets/ornaments inside the 8px 9-slice corners
        if corner_rivet:
            for cx, cy in [(3, 3), (43, 3), (3, 43), (43, 43)]:
                d.rectangle([cx, cy, cx + 1, cy + 1], fill=corner_rivet)
        save_img(img, os.path.join("UI", fname))

    make_9slice_box("ui_panel_wood.png", P["wood_dark"], P["outline"], P["wood_mid"], P["wood_light"], P["wood_hi"], P["black"], P["gold"])
    make_9slice_box("ui_panel_deskmat.png", (48, 34, 27, 255), P["outline"], P["wood_dark"], P["gold_dark"], P["wood_mid"], P["black"], P["gold"])
    make_9slice_box("ui_panel_paper.png", P["paper"], P["outline"], P["paper_shadow"], P["paper_hi"], P["paper_hi"], P["wood_light"], P["lacquer_red"])
    make_9slice_box("ui_panel_bubble.png", P["paper_hi"], P["outline"], P["wood_dark"], P["paper_shadow"], None, None, P["gold_dark"])
    make_9slice_box("ui_panel_dark.png", (22, 16, 20, 244), P["outline"], P["wood_dark"], P["gold_dark"], P["wood_light"], P["black"], P["gold"])
    make_9slice_box("ui_panel_danger.png", (72, 14, 20, 248), P["outline"], P["lacquer_red"], P["gold"], P["lacquer_hi"], P["lacquer_dark"], P["gold_hi"])

    # Tactile raised 3D-bevel pixel buttons
    make_9slice_box("ui_button.png", P["wood_mid"], P["outline"], P["wood_light"], P["wood_dark"], P["wood_hi"], P["black"], P["gold"])
    make_9slice_box("ui_button_red.png", P["lacquer_red"], P["outline"], P["lacquer_hi"], P["lacquer_dark"], (250, 118, 108, 255), (60, 8, 12, 255), P["gold_hi"])
    make_9slice_box("ui_button_gold.png", P["gold"], P["outline"], P["gold_hi"], P["gold_dark"], P["cream"], P["wood_dark"], P["lacquer_red"])
    make_9slice_box("ui_button_green.png", (52, 108, 58, 255), P["outline"], P["leaf_hi"], P["leaf_dark"], (146, 196, 112, 255), (22, 44, 26, 255), P["gold"])
    make_9slice_box("ui_button_paper.png", P["paper"], P["outline"], P["paper_hi"], P["paper_shadow"], P["cream"], P["wood_light"], None)

    # Distinct Vietnamese Polymer Denomination Bills for Tactile Change Tray (64x30)
    bill_glyphs = {
        "0": ["111", "101", "101", "101", "111"],
        "1": ["010", "110", "010", "010", "111"],
        "2": ["111", "001", "111", "100", "111"],
        "5": ["111", "100", "111", "001", "111"],
        "K": ["101", "101", "110", "101", "101"],
    }
    bill_specs = [
        ("bill_10k.png", "10K", (196, 168, 86, 255), (122, 88, 28, 255)),
        ("bill_20k.png", "20K", (68, 134, 196, 255), (28, 68, 124, 255)),
        ("bill_50k.png", "50K", (198, 104, 134, 255), (128, 42, 72, 255)),
        ("bill_100k.png", "100K", (92, 158, 88, 255), (38, 92, 42, 255)),
        ("bill_200k.png", "200K", (208, 112, 76, 255), (134, 52, 28, 255)),
    ]
    for bname, blabel, bg_c, bd_c in bill_specs:
        img = Image.new("RGBA", (64, 30), P["trans"])
        d = ImageDraw.Draw(img)
        d.rectangle([1, 1, 62, 28], fill=bg_c, outline=P["outline"])
        d.rectangle([3, 3, 60, 26], outline=bd_c)
        d.ellipse([6, 6, 21, 23], fill=lerp_col(bg_c, P["paper_hi"], 0.45), outline=bd_c)
        d.rectangle([50, 6, 58, 23], fill=(220, 242, 248, 190), outline=P["paper_hi"])
        # Crisp pixel denomination stamp in center
        sx = 25 if len(blabel) == 3 else 22
        for ch in blabel:
            g = bill_glyphs[ch]
            for r, row in enumerate(g):
                for c, bit in enumerate(row):
                    if bit == "1":
                        d.point((sx + c * 2 + 1, 10 + r * 2 + 1), fill=P["outline"])
                        d.rectangle([sx + c * 2, 10 + r * 2, sx + c * 2 + 1, 10 + r * 2 + 1], fill=P["paper_hi"])
            sx += 7
        save_img(img, os.path.join("Props", bname))

    # Native 16-bit Pixel-Art Title Emblem (128x128 -> crisp 2x integer pixel art matching Title Board!)
    emb = Image.new("RGBA", (128, 128), P["wood_dark"])
    ed = ImageDraw.Draw(emb)
    # Bayer-dithered Mekong 4h15 sunset sky & shimmering river inside gold-rimmed emblem
    e_px = emb.load()
    for yy in range(4, 124):
        for xx in range(4, 124):
            t = (yy - 4) / 120.0
            bayer = (BAYER4[yy & 3][xx & 3] + 0.5) / 16.0
            if yy < 68:
                u = yy / 68.0
                if u < 0.45:
                    col = P["sunset_mid"] if (u / 0.45) > bayer else P["sunset_top"]
                else:
                    col = P["sunset_low"] if ((u - 0.45) / 0.55) > bayer else P["sunset_mid"]
            else:
                u = (yy - 68) / 56.0
                col = P["river_deep"] if u > bayer else P["river_mid"]
            e_px[xx, yy] = col
    # Setting golden sun & river reflection streaks
    ed.ellipse([48, 38, 80, 70], fill=P["gold_hi"], outline=P["sunset_low"])
    ed.rectangle([4, 66, 123, 70], fill=P["wood_dark"])
    for ry in range(72, 118, 5):
        span = max(8, 28 - (ry - 72) // 2)
        ed.line([(64 - span, ry), (64 + span, ry)], fill=P["gold_hi"] if ry % 10 == 2 else P["sunset_low"])
    # Twin Mekong palm silhouettes on left & right banks
    for px_t, dir_x in [(16, 1), (112, -1)]:
        ed.line([(px_t, 68), (px_t + dir_x * 6, 30)], fill=P["outline"], width=3)
        for dx, dy in [(-12, -6), (12, -6), (-14, 2), (14, 2), (0, -12)]:
            ed.line([(px_t + dir_x * 6, 30), (px_t + dir_x * 6 + dx, 30 + dy)], fill=P["leaf_dark"], width=2)
    # Tilted Mekong Lottery Ticket in center-upper
    ed.polygon([(30, 22), (88, 14), (96, 78), (38, 86)], fill=P["paper"], outline=P["outline"])
    ed.polygon([(33, 25), (85, 18), (92, 74), (40, 81)], outline=P["lacquer_red"])
    ed.polygon([(34, 26), (84, 19), (86, 34), (36, 41)], fill=P["lacquer_red"])
    ed.rectangle([45, 44, 83, 66], fill=P["paper_hi"], outline=P["gold_dark"])
    # Brass Loupe over the ticket!
    ed.line([(48, 72), (24, 98)], fill=P["wood_dark"], width=8)
    ed.line([(47, 73), (26, 96)], fill=P["wood_hi"], width=4)
    ed.ellipse([44, 34, 84, 74], fill=(242, 252, 255, 90), outline=P["outline"], width=3)
    ed.ellipse([46, 36, 82, 72], outline=P["gold"], width=4)
    ed.ellipse([49, 39, 79, 69], outline=P["gold_hi"], width=1)
    ed.arc([53, 43, 75, 65], 200, 260, fill=P["cream"], width=2)
    # Glowing red coiled incense (Nhang Khoanh) in bottom-right + smoke wisps
    for r_i in (18, 13, 8, 4):
        ed.ellipse([96 - r_i, 92 - r_i, 96 + r_i, 92 + r_i], outline=P["lacquer_hi"] if r_i % 2 == 0 else P["lacquer_red"], width=2)
    ed.ellipse([93, 89, 99, 95], fill=P["gold_hi"])  # glowing ember!
    for sy in range(52, 86, 6):
        sx = 96 + (3 if (sy // 6) % 2 == 0 else -3)
        ed.point((sx, sy), fill=(245, 240, 232, 180))
        ed.point((sx + 1, sy - 1), fill=(245, 240, 232, 120))
    # Pink lotus crest at bottom center
    ed.polygon([(64, 102), (56, 116), (72, 116)], fill=(246, 146, 178, 255), outline=P["outline"])
    ed.polygon([(56, 108), (46, 116), (60, 118)], fill=(228, 108, 148, 255), outline=P["outline"])
    ed.polygon([(72, 108), (68, 118), (82, 116)], fill=(228, 108, 148, 255), outline=P["outline"])
    # Ornate wooden-gold outer pixel frame
    ed.rectangle([0, 0, 127, 127], outline=P["outline"], width=2)
    ed.rectangle([2, 2, 125, 125], outline=P["gold"], width=2)
    ed.rectangle([4, 4, 123, 123], outline=P["wood_dark"], width=1)
    for cx, cy in [(4, 4), (118, 4), (4, 118), (118, 118)]:
        ed.rectangle([cx, cy, cx + 5, cy + 5], fill=P["gold_hi"], outline=P["lacquer_red"])
    save_img(emb, os.path.join("UI", "title_emblem_pixel.png"))

    # Convert generated AI square icon to PNG in Docs/Art and Resources/Sprites/UI (OS Launcher / Store Icon)
    src_icon = r"C:\Users\thanh\.gemini\antigravity\brain\4c1d52da-d4af-4c6a-a577-c687938f3bf2\icon_4h15_1798214135898.jpg"
    if os.path.exists(src_icon):
        ic = Image.open(src_icon).convert("RGBA").resize((512, 512), Image.Resampling.LANCZOS)
        save_img(ic, "icon_4h15.png", base=DOCS_ART)
        save_img(ic, os.path.join("UI", "app_icon.png"), base=RES_SPRITES)

    # Compose a gorgeous 960x540 (2x pixel-perfect) Cover Banner from actual game art!
    bg = Image.open(os.path.join(RES_SPRITES, "Backgrounds", "bg_sunset_415.png")).convert("RGBA")
    frame = Image.open(os.path.join(RES_SPRITES, "Props", "kiosk_frame.png")).convert("RGBA")
    sampan = Image.open(os.path.join(RES_SPRITES, "Backgrounds", "boat_sampan.png")).convert("RGBA")
    ghost = Image.open(os.path.join(RES_SPRITES, "Backgrounds", "boat_ghost.png")).convert("RGBA")
    hyacinth = Image.open(os.path.join(RES_SPRITES, "Backgrounds", "hyacinth_cluster.png")).convert("RGBA")
    altar = Image.open(os.path.join(RES_SPRITES, "Props", "altar_blessed.png")).convert("RGBA")
    radio = Image.open(os.path.join(RES_SPRITES, "Props", "radio_broadcast.png")).convert("RGBA")
    cal = Image.open(os.path.join(RES_SPRITES, "Props", "calendar_bloc.png")).convert("RGBA")
    ticket = Image.open(os.path.join(RES_SPRITES, "Props", "ticket_TD.png")).convert("RGBA")
    mag = Image.open(os.path.join(RES_SPRITES, "Props", "tool_magnifier.png")).convert("RGBA")
    book = Image.open(os.path.join(RES_SPRITES, "Props", "book_dream.png")).convert("RGBA")
    coba = Image.open(os.path.join(RES_SPRITES, "NPC", "npc_coba.png")).convert("RGBA")

    canvas = Image.new("RGBA", (480, 270), P["wood_dark"])
    canvas.paste(bg, (0, 12))
    canvas.alpha_composite(sampan, (72, 102))
    canvas.alpha_composite(ghost, (318, 92))
    canvas.alpha_composite(hyacinth, (190, 128))
    canvas.alpha_composite(coba, (204, 70))
    canvas.alpha_composite(frame, (0, 0))
    canvas.alpha_composite(altar, (32, 74))
    canvas.alpha_composite(cal, (406, 34))
    canvas.alpha_composite(radio, (382, 114))
    canvas.alpha_composite(book, (32, 174))
    canvas.alpha_composite(ticket, (158, 168))
    canvas.alpha_composite(mag, (242, 184))

    # Crisp bold pixel title "4h15" on the red signboard + numbers on cover ticket & calendar
    d = ImageDraw.Draw(canvas)
    d.rectangle([136, 2, 344, 24], fill=P["lacquer_red"], outline=P["gold"])
    d.rectangle([138, 4, 342, 22], outline=P["lacquer_dark"])
    for cx, cy in [(141, 6), (336, 6), (141, 18), (336, 18)]:
        d.rectangle([cx, cy, cx + 3, cy + 2], fill=P["gold_hi"])
    glyphs = {
        "0": ["111", "101", "101", "101", "111"],
        "1": ["010", "110", "010", "010", "111"],
        "3": ["111", "001", "111", "001", "111"],
        "4": ["101", "101", "111", "001", "001"],
        "5": ["111", "100", "111", "001", "111"],
        "6": ["111", "100", "111", "101", "111"],
        "7": ["111", "001", "010", "010", "010"],
        "8": ["111", "101", "111", "101", "111"],
        "9": ["111", "101", "111", "001", "111"],
        "h": ["100", "100", "111", "101", "101"],
    }
    def draw_px_text(text, sx, sy, cw, ch, fg, shadow=None, gap=2):
        cx = sx
        for ch_k in text:
            if ch_k == " ":
                cx += cw * 2
                continue
            g = glyphs[ch_k]
            for r, row in enumerate(g):
                for c, bit in enumerate(row):
                    if bit == "1":
                        if shadow:
                            d.rectangle([cx + c * cw + 1, sy + r * ch + 1, cx + (c + 1) * cw, sy + (r + 1) * ch], fill=shadow)
                        d.rectangle([cx + c * cw, sy + r * ch, cx + (c + 1) * cw - 1, sy + (r + 1) * ch - 1], fill=fg)
            cx += 3 * cw + gap

    draw_px_text("4h15", 214, 7, 3, 2, P["gold_hi"], P["outline"], gap=4)
    # Calendar date "15"
    draw_px_text("15", 416, 58, 2, 2, P["lacquer_red"], None, gap=2)
    # Sample lottery digits on the cover ticket
    draw_px_text("793868", 213, 211, 2, 3, P["lacquer_dark"], None, gap=3)

    banner_2x = canvas.resize((960, 540), Image.Resampling.NEAREST)
    save_img(banner_2x, "cover_4h15_banner.png", base=DOCS_ART)
    print("Generated all 4h15 pixel art assets + cover banner successfully!")


if __name__ == "__main__":
    generate_river_backgrounds()
    generate_boats_and_weather()
    generate_kiosk_and_props()
    generate_all_npcs()
    generate_ui_and_cover()
