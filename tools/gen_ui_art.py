#!/usr/bin/env python3
"""Procedural UI sprites for دليفري مصر (Egyptian delivery game).

Warm shaabi palette: navy / orange / sand / cream. Everything is drawn at
4x supersample with PIL and downscaled for clean anti-aliasing.
Output: Assets/Art/UI/*.png (RGBA, transparency where it matters).
Re-run any time:  python3 tools/gen_ui_art.py
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Art", "UI")
os.makedirs(OUT, exist_ok=True)
SS = 4  # supersample factor

NAVY = (20, 33, 61, 255)
NAVY2 = (27, 42, 74, 255)
ORANGE = (249, 115, 22, 255)
ORANGE2 = (255, 159, 28, 255)
RED = (214, 48, 49, 255)
SAND = (246, 227, 197, 255)
CREAM = (255, 248, 235, 255)
TEAL = (13, 148, 136, 255)
GREEN = (46, 160, 67, 255)
GOLD = (245, 183, 49, 255)
BROWN = (122, 72, 32, 255)
INK = (35, 32, 38, 255)

AR_FONT = "/usr/share/fonts/truetype/noto/NotoKufiArabic-ExtraBold.ttf"
AR_FONT_B = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
EN_FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"


def font(path, size):
    return ImageFont.truetype(path, int(size * SS))


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def save(img, name, w, h):
    img = img.resize((w, h), Image.LANCZOS)
    img.save(os.path.join(OUT, name))
    print("wrote", name, img.size)


def S(v):
    return v * SS


def box(x0, y0, x1, y1):
    return [S(x0), S(y0), S(x1), S(y1)]


def rrect(d, xy, r, **kw):
    d.rounded_rectangle(box(*xy), radius=S(r), **kw)


def ellipse(d, xy, **kw):
    d.ellipse(box(*xy), **kw)


def circle(d, cx, cy, r, **kw):
    ellipse(d, (cx - r, cy - r, cx + r, cy + r), **kw)


def line(d, pts, fill, width):
    d.line([(S(x), S(y)) for x, y in pts], fill=fill, width=int(S(width)), joint="curve")


def poly(d, pts, **kw):
    d.polygon([(S(x), S(y)) for x, y in pts], **kw)


def arc(d, xy, a0, a1, fill, width):
    d.arc(box(*xy), a0, a1, fill=fill, width=int(S(width)))


def vgrad(w, h, top, bottom):
    """Vertical gradient RGBA image at supersample size."""
    img = Image.new("RGBA", (w * SS, h * SS))
    px = img.load()
    for y in range(h * SS):
        t = y / max(1, h * SS - 1)
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(4))
        for x in range(w * SS):
            px[x, y] = c
    return img


def rounded_mask(w, h, r, inset=0):
    m = Image.new("L", (w * SS, h * SS), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle(box(inset, inset, w - inset, h - inset), radius=S(r), fill=255)
    return m


def badge(w, h, top, bottom, r=56, border=CREAM, bw=7):
    """Rounded-square badge with gradient fill + cream rim + soft inner shade."""
    img = vgrad(w, h, top, bottom)
    img.putalpha(rounded_mask(w, h, r))
    d = ImageDraw.Draw(img)
    rrect(d, (bw / 2, bw / 2, w - bw / 2, h - bw / 2), r - 4, outline=border, width=int(S(bw)))
    # top gloss
    gloss = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.ellipse(box(-w * 0.2, -h * 0.55, w * 1.2, h * 0.35), fill=(255, 255, 255, 46))
    gloss.putalpha(Image.composite(gloss.split()[3], Image.new("L", img.size, 0),
                                   rounded_mask(w, h, r, inset=bw)))
    img.alpha_composite(gloss)
    return img, ImageDraw.Draw(img)


def ar_text(d, xy, text, size, fill=CREAM, path=AR_FONT, anchor="mm", stroke=0, stroke_fill=None):
    kw = dict(font=font(path, size), fill=fill, anchor=anchor, direction="rtl", language="ar")
    if stroke:
        kw.update(stroke_width=int(S(stroke)), stroke_fill=stroke_fill or NAVY)
    d.text((S(xy[0]), S(xy[1])), text, **kw)


def label_pill(img, d, cx, cy, text, size=34, bg=NAVY, fg=CREAM, pad_x=26):
    f = font(AR_FONT, size)
    tw = d.textlength(text, font=f, direction="rtl", language="ar") / SS
    w, h = tw + pad_x * 2, size * 1.55
    rrect(d, (cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2), h / 2, fill=bg)
    ar_text(d, (cx, cy - size * 0.06), text, size, fill=fg)


def star_pts(cx, cy, r_out, r_in, rot=-90):
    pts = []
    for i in range(10):
        r = r_out if i % 2 == 0 else r_in
        a = math.radians(rot + i * 36)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def draw_bike(d, cx, cy, scale, body=ORANGE, box_color=GREEN, rider=NAVY, helmet=GOLD):
    """Side-view delivery motorbike + rider, centred ~(cx,cy). scale: px per unit."""
    def P(x, y):
        return (cx + x * scale, cy + y * scale)
    # wheels
    for wx in (-52, 52):
        circle(d, *P(wx, 30), 21 * scale, fill=INK)
        circle(d, *P(wx, 30), 11 * scale, fill=(210, 210, 215, 255))
        circle(d, *P(wx, 30), 4.5 * scale, fill=INK)
    # frame / body
    line(d, [P(-52, 30), P(-18, -2), P(28, -6), P(52, 30)], body, 11 * scale)
    line(d, [P(-18, -2), P(-6, 26)], body, 10 * scale)
    poly(d, [P(-34, -14), P(6, -16), P(16, -2), P(-22, 2)], fill=body)          # tank/seat base
    rrect(d, (P(-38, -22)[0], P(-38, -22)[1], P(-2, -13)[0], P(-2, -13)[1]), 5 * scale, fill=INK)  # seat
    line(d, [P(34, -34), P(52, 30)], INK, 7 * scale)                              # front fork
    line(d, [P(34, -34), P(22, -42)], INK, 7 * scale)                             # handlebar
    circle(d, *P(40, -26), 7 * scale, fill=(255, 240, 180, 255), outline=INK, width=int(S(2.5 * scale)))
    # delivery box
    bx0, by0 = P(-74, -52)
    bx1, by1 = P(-34, -16)
    rrect(d, (bx0, by0, bx1, by1), 7 * scale, fill=box_color, outline=CREAM, width=int(S(3.5 * scale)))
    line(d, [P(-74, -40), P(-34, -40)], CREAM, 3 * scale)
    line(d, [P(-40, -16), P(-52, 28)], INK, 5 * scale)  # rack strut
    # rider: legs, torso, arm, helmet head
    line(d, [P(-16, -18), P(2, 6), P(-2, 24)], NAVY2, 13 * scale)                 # leg
    line(d, [P(-18, -20), P(-4, -52)], rider, 17 * scale)                         # torso (jacket)
    line(d, [P(-6, -50), P(24, -40)], rider, 10 * scale)                          # arm to bars
    circle(d, *P(24, -40), 5.5 * scale, fill=(232, 183, 140, 255))                # hand
    circle(d, *P(2, -66), 15 * scale, fill=(232, 183, 140, 255))                  # head
    hx, hy = P(2, -66)
    d.pieslice(box(hx - 17 * scale, hy - 17 * scale, hx + 17 * scale, hy + 17 * scale),
               180, 360, fill=helmet)
    line(d, [P(2, -82), P(20, -80)], helmet, 6 * scale)                           # helmet brim


# ---------------------------------------------------------------- app icon
def app_icon():
    W = 1024
    img = vgrad(W, W, (27, 42, 74, 255), (249, 115, 22, 255))  # dusk navy -> orange
    img.putalpha(rounded_mask(W, W, 210))
    d = ImageDraw.Draw(img)
    circle(d, 512, 430, 265, fill=(255, 196, 86, 255))            # sun
    circle(d, 512, 430, 265, outline=(255, 226, 160, 255), width=int(S(10)))
    # skyline silhouette (shaabi blocks + minaret + dome)
    sil = (24, 30, 52, 255)
    buildings = [(0, 470, 150, 1024), (140, 540, 300, 1024), (700, 500, 860, 1024),
                 (845, 430, 1024, 1024), (285, 610, 420, 1024), (590, 620, 715, 1024)]
    for x0, y0, x1, y1 in buildings:
        d.rectangle(box(x0, y0, x1, y1), fill=sil)
    # minaret
    d.rectangle(box(150, 300, 196, 1024), fill=sil)
    poly(d, [(140, 305), (206, 305), (173, 205)], fill=sil)
    rrect(d, (128, 415, 218, 448), 14, fill=sil)
    circle(d, 173, 190, 13, fill=GOLD)
    # lit windows
    import random
    rng = random.Random(7)
    for x0, y0, x1, y1 in buildings:
        for _ in range(26):
            wx, wy = rng.uniform(x0 + 18, x1 - 34), rng.uniform(y0 + 30, 940)
            d.rectangle(box(wx, wy, wx + 17, wy + 24), fill=(255, 205, 110, 235))
    # road
    d.rectangle(box(0, 838, W, W), fill=(16, 20, 36, 255))
    for x in range(30, W, 150):
        rrect(d, (x, 918, x + 82, 938), 10, fill=(255, 214, 120, 255))
    draw_bike(d, 545, 690, 3.1)
    ar_text(d, (512, 128), "وصّلها", 150, fill=CREAM, stroke=5, stroke_fill=NAVY)
    ar_text(d, (512, 250), "دليفري مصر", 62, fill=(255, 214, 140, 255), stroke=3, stroke_fill=NAVY)
    save(img, "app_icon.png", W, W)


# ---------------------------------------------------------------- job icons
def job_icon(name, top, bottom, label, draw_fn):
    W = 256
    img, d = badge(W, W, top, bottom)
    draw_fn(d)
    label_pill(img, d, 128, 214, label, size=36)
    save(img, name, W, W)


def glyph_food(d):
    # koshary bowl with steam
    for x in (92, 128, 164):
        pts = [(x + 9 * math.sin(t / 9.0), 78 - t) for t in range(0, 48, 4)]
        line(d, pts, (255, 255, 255, 225), 7)
    poly(d, [(52, 108), (204, 108), (186, 168), (70, 168)], fill=CREAM)
    ellipse(d, (46, 92, 210, 124), fill=(255, 214, 140, 255))          # food surface
    for (x, y, c) in [(92, 104, RED), (128, 98, GREEN), (162, 105, BROWN), (112, 112, ORANGE), (148, 112, RED)]:
        circle(d, x, y, 9, fill=c)
    rrect(d, (84, 168, 172, 182), 6, fill=NAVY)                        # bowl foot


def glyph_passenger(d):
    circle(d, 128, 78, 34, fill=(232, 183, 140, 255))                  # head
    d.pieslice(box(90, 40, 166, 116), 180, 360, fill=GOLD)              # helmet
    line(d, [(128, 42), (168, 46)], GOLD, 9)
    poly(d, [(76, 186), (88, 124), (168, 124), (180, 186)], fill=CREAM)  # shoulders/jacket
    poly(d, [(112, 124), (144, 124), (128, 168)], fill=TEAL)           # shirt V
    circle(d, 128, 150, 7, fill=ORANGE)


def glyph_parcel(d):
    poly(d, [(128, 44), (198, 82), (128, 120), (58, 82)], fill=(255, 214, 150, 255))   # top
    poly(d, [(58, 82), (128, 120), (128, 192), (58, 154)], fill=(222, 164, 94, 255))   # left
    poly(d, [(198, 82), (128, 120), (128, 192), (198, 154)], fill=(196, 132, 62, 255)) # right
    line(d, [(93, 63), (163, 101)], BROWN, 8)                          # tape
    line(d, [(128, 120), (128, 192)], BROWN, 7)
    rrect(d, (140, 132, 184, 162), 5, fill=CREAM)                      # label
    line(d, [(148, 143), (176, 143)], RED, 5)
    line(d, [(148, 153), (168, 153)], NAVY, 5)


def glyph_grocery(d):
    # paper bag with groceries poking out
    circle(d, 96, 66, 20, fill=RED)                                    # tomato
    line(d, [(96, 48), (96, 36)], GREEN, 6)
    rrect(d, (122, 34, 146, 84), 9, fill=(255, 214, 120, 255))         # bread/bottle
    circle(d, 166, 64, 19, fill=GREEN)                                 # cabbage
    poly(d, [(62, 92), (194, 92), (182, 196), (74, 196)], fill=(255, 240, 214, 255))
    poly(d, [(62, 92), (194, 92), (190, 122), (66, 122)], fill=ORANGE)  # bag rim band
    ar_text(d, (128, 162), "ماركت", 32, fill=BROWN)


def glyph_pharmacy(d):
    rrect(d, (84, 52, 172, 196), 18, fill=CREAM)                       # bottle
    rrect(d, (102, 34, 154, 58), 8, fill=NAVY)                         # cap
    # red cross
    rrect(d, (116, 86, 140, 158), 6, fill=RED)
    rrect(d, (92, 110, 164, 134), 6, fill=RED)
    rrect(d, (96, 168, 160, 182), 6, fill=(180, 200, 220, 255))        # label strip


def job_icons():
    job_icon("icon_job_food.png", (255, 159, 28, 255), (214, 73, 20, 255), "أكل", glyph_food)
    job_icon("icon_job_passenger.png", (38, 132, 199, 255), (20, 64, 120, 255), "راكب", glyph_passenger)
    job_icon("icon_job_parcel.png", (146, 96, 196, 255), (92, 52, 150, 255), "طرد", glyph_parcel)
    job_icon("icon_job_grocery.png", (74, 186, 96, 255), (28, 128, 62, 255), "بقالة", glyph_grocery)
    job_icon("icon_job_pharmacy.png", (45, 196, 186, 255), (10, 122, 130, 255), "صيدلية", glyph_pharmacy)


# ---------------------------------------------------------------- HUD icons
def hud_icons():
    W = 256
    # money: banknote + coin
    img, d = badge(W, W, (46, 160, 67, 255), (22, 110, 52, 255))
    rrect(d, (34, 78, 200, 168), 14, fill=(220, 245, 214, 255), outline=(16, 90, 44, 255), width=int(S(6)))
    circle(d, 117, 123, 34, fill=(255, 255, 255, 255), outline=(16, 90, 44, 255), width=int(S(5)))
    ar_text(d, (117, 122), "ج.م", 30, fill=(16, 90, 44, 255), path=AR_FONT_B)
    for (x, y) in [(56, 98), (178, 98), (56, 148), (178, 148)]:
        circle(d, x, y, 9, fill=(120, 200, 140, 255))
    circle(d, 196, 178, 40, fill=GOLD, outline=(190, 130, 20, 255), width=int(S(6)))
    d.text((S(196), S(176)), "£", font=font(EN_FONT, 52), fill=(140, 92, 8, 255), anchor="mm")
    save(img, "icon_money.png", W, W)

    # star (rating) - no badge, transparent so it sits on any HUD panel
    img = canvas(W, W)
    d = ImageDraw.Draw(img)
    poly(d, star_pts(128, 134, 104, 44), fill=GOLD, outline=(190, 130, 20, 255), width=int(S(7)))
    poly(d, star_pts(112, 118, 58, 25), fill=(255, 224, 130, 160))
    save(img, "icon_star.png", W, W)

    # fuel: jerry can with droplet
    img, d = badge(W, W, (255, 120, 60, 255), (196, 52, 28, 255))
    rrect(d, (66, 62, 182, 202), 16, fill=(255, 240, 214, 255), outline=NAVY, width=int(S(6)))
    rrect(d, (150, 40, 196, 74), 10, fill=NAVY)                        # spout cap
    line(d, [(158, 66), (182, 92)], NAVY, 12)
    rrect(d, (84, 80, 150, 100), 9, outline=NAVY, width=int(S(7)))     # handle slot
    # droplet
    poly(d, [(124, 112), (148, 152), (100, 152)], fill=ORANGE)
    circle(d, 124, 152, 24, fill=ORANGE)
    circle(d, 114, 146, 7, fill=(255, 220, 170, 255))
    save(img, "icon_fuel.png", W, W)


# ---------------------------------------------------------------- phone frame
def phone_frame():
    """512x1024 overlay frame; screen area is fully transparent so the
    in-game phone UI renders underneath. Header band carries the app name."""
    W, H = 512, 1024
    img = canvas(W, H)
    d = ImageDraw.Draw(img)
    # side buttons
    rrect(d, (2, 210, 14, 300), 6, fill=(52, 56, 66, 255))
    rrect(d, (2, 320, 14, 392), 6, fill=(52, 56, 66, 255))
    rrect(d, (498, 240, 510, 356), 6, fill=(52, 56, 66, 255))
    # body
    rrect(d, (10, 6, 502, 1018), 64, fill=(28, 30, 38, 255))
    rrect(d, (22, 18, 490, 1006), 54, fill=(52, 56, 66, 255))
    # screen cut-out (transparent) below header
    screen = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(screen)
    sd.rounded_rectangle(box(34, 150, 478, 962), radius=S(36), fill=(0, 0, 0, 255))
    img.paste((0, 0, 0, 0), (0, 0), screen.split()[3])
    d = ImageDraw.Draw(img)
    rrect(d, (34, 150, 478, 962), 36, outline=(120, 128, 145, 255), width=int(S(3)))
    # header band inside top of screen area
    hdr = vgrad(444, 122, NAVY2, NAVY)
    hdr.putalpha(rounded_mask(444, 122, 36))
    img.alpha_composite(hdr, (int(S(34)), int(S(30))))
    d = ImageDraw.Draw(img)
    d.rectangle(box(34, 120, 478, 152), fill=NAVY)                     # square off header bottom
    rrect(d, (196, 42, 316, 66), 12, fill=(10, 12, 18, 255))           # notch / camera pill
    circle(d, 292, 54, 7, fill=(70, 90, 130, 255))
    ar_text(d, (256, 108), "وصّلها", 52, fill=CREAM)
    circle(d, 84, 108, 17, fill=ORANGE)                                # online dot badge
    poly(d, star_pts(84, 108, 11, 5), fill=CREAM)
    ar_text(d, (428, 108), "متصل", 30, fill=(140, 230, 160, 255))
    # home indicator
    rrect(d, (196, 978, 316, 990), 6, fill=(200, 205, 215, 255))
    save(img, "phone_frame.png", W, H)


# ---------------------------------------------------------------- buttons
def button(name, top, bottom, rim, text_color_hint=None):
    """512x160 nine-slice-friendly button (safe border ~48px each side)."""
    W, H = 512, 160
    img = vgrad(W, H, top, bottom)
    img.putalpha(rounded_mask(W, H, 48))
    d = ImageDraw.Draw(img)
    rrect(d, (4, 4, W - 4, H - 4), 46, outline=rim, width=int(S(8)))
    # bottom shade + top gloss for a chunky mobile-game feel
    shade = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    sd.ellipse(box(-80, H * 0.62, W + 80, H * 1.5), fill=(0, 0, 0, 52))
    sd.ellipse(box(-60, -H * 0.85, W + 60, H * 0.42), fill=(255, 255, 255, 58))
    shade.putalpha(Image.composite(shade.split()[3], Image.new("L", img.size, 0),
                                   rounded_mask(W, H, 48, inset=8)))
    img.alpha_composite(shade)
    save(img, name, W, H)


def buttons():
    button("button_primary.png", ORANGE2, (232, 84, 10, 255), CREAM)
    button("button_secondary.png", NAVY2, NAVY, (255, 196, 110, 255))
    button("button_disabled.png", (168, 170, 178, 255), (128, 130, 140, 255), (225, 227, 232, 255))


if __name__ == "__main__":
    app_icon()
    job_icons()
    hud_icons()
    phone_frame()
    buttons()
    print("done ->", OUT)
