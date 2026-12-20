#!/usr/bin/env python3
"""Procedural Arabic signage textures for ojol-egypt art assets.
Run: python3 make_textures.py   (writes PNGs to ../Assets/Art/Textures/)
Uses PIL + libraqm for correct Arabic shaping/RTL.
All shop names are fictional.
"""
import os
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Art", "Textures")
os.makedirs(OUT, exist_ok=True)

KUFI_XB = "/usr/share/fonts/truetype/noto/NotoKufiArabic-ExtraBold.ttf"
KUFI_B = "/usr/share/fonts/truetype/noto/NotoKufiArabic-Bold.ttf"
SANS_B = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
SANS_XB = "/usr/share/fonts/truetype/noto/NotoSansArabic-ExtraBold.ttf"


def font(path, size):
    return ImageFont.truetype(path, size)


def text_center(d, cx, cy, s, fnt, fill, stroke=0, stroke_fill=None):
    d.text((cx, cy), s, font=fnt, fill=fill, anchor="mm",
           direction="rtl", language="ar",
           stroke_width=stroke, stroke_fill=stroke_fill)


def save(img, name):
    p = os.path.normpath(os.path.join(OUT, name))
    img.save(p)
    print("wrote", p, img.size)


def sign(name, bg, border, title, title_fill, sub, sub_fill, deco=None):
    W, H = 1024, 256
    img = Image.new("RGB", (W, H), bg)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([6, 6, W - 7, H - 7], radius=26, outline=border, width=10)
    d.rounded_rectangle([24, 24, W - 25, H - 25], radius=18, outline=border, width=3)
    if deco == "dots":
        for x in range(60, W - 40, 64):
            d.ellipse([x, 34, x + 16, 50], fill=border)
    if deco == "cross":
        for cx in (92, W - 92):
            d.rounded_rectangle([cx - 20, H // 2 - 58, cx + 20, H // 2 + 58], radius=8, fill=border)
            d.rounded_rectangle([cx - 58, H // 2 - 20, cx + 58, H // 2 + 20], radius=8, fill=border)
    text_center(d, W // 2, 100, title, font(KUFI_XB, 96), title_fill)
    text_center(d, W // 2, 196, sub, font(SANS_B, 46), sub_fill)
    save(img, name)


# --- shop signs (1024x256, applied to 3.8 x 0.95 m band) ---
sign("sign_koshary.png", (176, 28, 32), (255, 205, 60),
     "كشري الحارة", (255, 240, 200), "أرز وعدس ومكرونة وصلصة حارة", (255, 205, 60), deco="dots")
sign("sign_ahwa.png", (16, 74, 62), (240, 220, 170),
     "قهوة الحارة", (250, 240, 210), "شاي وقهوة وعصير قصب", (240, 220, 170), deco="dots")
sign("sign_pharmacy.png", (245, 248, 245), (18, 140, 70),
     "صيدلية الشفا", (12, 110, 58), "خدمة ٢٤ ساعة", (18, 140, 70), deco="cross")

# --- delivery top-box side (512x512) ---
img = Image.new("RGB", (512, 512), (242, 107, 29))
d = ImageDraw.Draw(img)
d.rectangle([0, 400, 512, 512], fill=(23, 54, 93))
d.rounded_rectangle([18, 18, 494, 494], radius=34, outline=(255, 255, 255), width=10)
# simple scooter glyph: two wheels + body line
d.ellipse([120, 286, 190, 356], outline=(255, 255, 255), width=14)
d.ellipse([330, 286, 400, 356], outline=(255, 255, 255), width=14)
d.line([155, 321, 245, 240, 325, 240, 365, 321], fill=(255, 255, 255), width=16, joint="curve")
d.rounded_rectangle([325, 182, 408, 240], radius=10, fill=(23, 54, 93))
text_center(d, 256, 96, "وصّلها", font(KUFI_XB, 96), (255, 255, 255))
text_center(d, 256, 448, "دليفري سريع", font(SANS_XB, 46), (255, 255, 255))
save(img, "delivery_box.png")

# --- microbus destination board (512x128) ---
img = Image.new("RGB", (512, 128), (250, 250, 245))
d = ImageDraw.Draw(img)
d.rectangle([4, 4, 508, 124], outline=(20, 60, 140), width=8)
text_center(d, 256, 66, "رمسيس - الجيزة", font(SANS_XB, 58), (20, 60, 140))
save(img, "microbus_route.png")

# --- tuk-tuk rear sign (512x256) ---
img = Image.new("RGB", (512, 256), (20, 20, 24))
d = ImageDraw.Draw(img)
d.rounded_rectangle([8, 8, 504, 248], radius=22, outline=(255, 190, 30), width=8)
text_center(d, 256, 100, "توك توك", font(KUFI_XB, 92), (255, 190, 30))
text_center(d, 256, 196, "الحارة كلها", font(SANS_B, 44), (255, 255, 255))
save(img, "tuktuk_rear.png")

# --- koshary menu board (512x640) ---
img = Image.new("RGB", (512, 640), (255, 248, 230))
d = ImageDraw.Draw(img)
d.rounded_rectangle([10, 10, 502, 630], radius=20, outline=(176, 28, 32), width=10)
text_center(d, 256, 72, "المنيو", font(KUFI_XB, 76), (176, 28, 32))
items = [("كشري صغير", "٣٥"), ("كشري كبير", "٥٠"), ("طاجن مكرونة", "٦٥"),
         ("أرز بلبن", "٣٠"), ("عصير قصب", "٢٥")]
y = 168
for name, price in items:
    d.text((452, y), name, font=font(SANS_B, 44), fill=(60, 40, 30),
           anchor="rm", direction="rtl", language="ar")
    d.text((60, y), price, font=font(SANS_XB, 44), fill=(176, 28, 32),
           anchor="lm", direction="rtl", language="ar")
    d.line([52, y + 36, 460, y + 36], fill=(220, 190, 160), width=3)
    y += 92
save(img, "menu_koshary.png")

# --- ahwa poster (512x640) ---
img = Image.new("RGB", (512, 640), (16, 74, 62))
d = ImageDraw.Draw(img)
d.rounded_rectangle([10, 10, 502, 630], radius=20, outline=(240, 220, 170), width=8)
text_center(d, 256, 96, "قهوة بلدي", font(KUFI_XB, 80), (250, 240, 210))
# tea glass
d.polygon([(206, 250), (306, 250), (288, 430), (224, 430)], outline=(240, 220, 170), width=8)
d.polygon([(214, 300), (298, 300), (288, 424), (224, 424)], fill=(170, 70, 20))
d.ellipse([196, 438, 316, 468], outline=(240, 220, 170), width=6)
text_center(d, 256, 548, "شاي خمسينة", font(SANS_XB, 56), (240, 220, 170))
save(img, "poster_ahwa.png")

# --- pharmacy poster (512x640) ---
img = Image.new("RGB", (512, 640), (245, 248, 245))
d = ImageDraw.Draw(img)
d.rounded_rectangle([10, 10, 502, 630], radius=20, outline=(18, 140, 70), width=10)
d.rounded_rectangle([216, 70, 296, 310], radius=14, fill=(18, 140, 70))
d.rounded_rectangle([136, 150, 376, 230], radius=14, fill=(18, 140, 70))
text_center(d, 256, 400, "قياس ضغط وسكر", font(SANS_XB, 54), (12, 110, 58))
text_center(d, 256, 492, "توصيل للبيت", font(SANS_B, 50), (60, 90, 70))
text_center(d, 256, 572, "٢٤ ساعة", font(SANS_XB, 54), (18, 140, 70))
save(img, "poster_pharmacy.png")

print("done")
