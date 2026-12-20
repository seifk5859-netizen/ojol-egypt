#!/usr/bin/env python3
"""Hero-vehicle Arabic decals for ojol-egypt. PIL + libraqm = correct RTL shaping.
Writes PNGs to Assets/Art/Textures/. Opaque backgrounds match body colours
exactly (sRGB values mirrored in build_hero_vehicles.py) so Unity's imported
FBX materials need no transparency for side decals."""
import os, math
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                    "..", "Assets", "Art", "Textures"))
os.makedirs(OUT, exist_ok=True)
KUFI_XB = "/usr/share/fonts/truetype/noto/NotoKufiArabic-ExtraBold.ttf"
KUFI_B  = "/usr/share/fonts/truetype/noto/NotoKufiArabic-Bold.ttf"
SANS_B  = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
SANS_XB = "/usr/share/fonts/truetype/noto/NotoSansArabic-ExtraBold.ttf"

def F(p, s): return ImageFont.truetype(p, s)
def txt(d, cx, cy, s, fnt, fill, stroke=0, sf=None):
    d.text((cx, cy), s, font=fnt, fill=fill, anchor="mm",
           direction="rtl", language="ar", stroke_width=stroke, stroke_fill=sf)
def save(img, name):
    img.save(os.path.join(OUT, name)); print("wrote", name, img.size)

# ---------- delivery top-box (1024) ----------
img = Image.new("RGB", (1024, 1024), (242, 107, 29)); d = ImageDraw.Draw(img)
d.rectangle([0, 806, 1024, 1024], fill=(18, 48, 84))
d.rounded_rectangle([26, 26, 998, 998], radius=54, outline=(255,255,255), width=14)
d.rounded_rectangle([52, 52, 972, 972], radius=40, outline=(255,214,150), width=4)
txt(d, 512, 196, "وصّلها", F(KUFI_XB, 210), (255,255,255), stroke=6, sf=(180,70,10))
# scooter glyph
W = (255,255,255)
d.ellipse([238, 560, 386, 708], outline=W, width=26)
d.ellipse([638, 560, 786, 708], outline=W, width=26)
d.ellipse([296, 618, 328, 650], fill=W); d.ellipse([696, 618, 728, 650], fill=W)
d.line([312, 634, 452, 470, 612, 470, 712, 634], fill=W, width=30, joint="curve")
d.line([452, 470, 408, 402], fill=W, width=26)
d.line([356, 402, 470, 402], fill=W, width=26)
d.rounded_rectangle([612, 372, 792, 486], radius=20, fill=(18,48,84), outline=W, width=10)
txt(d, 512, 902, "دليفري سريع - ٢٤ ساعة", F(SANS_XB, 84), (255,255,255))
save(img, "delivery_box.png")

# ---------- microbus destination board (1024x256) ----------
img = Image.new("RGB", (1024, 256), (250, 250, 246)); d = ImageDraw.Draw(img)
d.rounded_rectangle([8, 8, 1016, 248], radius=26, outline=(16, 58, 138), width=12)
d.rectangle([8, 178, 1016, 248], fill=(16, 58, 138))
txt(d, 512, 96, "رمسيس - الجيزة", F(SANS_XB, 104), (16, 58, 138))
txt(d, 512, 214, "أجرة موحدة", F(SANS_XB, 52), (255, 255, 255))
save(img, "microbus_route.png")

# ---------- microbus side decal (1024x256, bg = body white) ----------
img = Image.new("RGB", (1024, 256), (244, 245, 247)); d = ImageDraw.Draw(img)
d.polygon([(0,196),(1024,150),(1024,196),(0,242)], fill=(16,58,138))
d.polygon([(0,242),(1024,196),(1024,214),(0,256)], fill=(242,107,29))
txt(d, 512, 92, "ميكروباص الأجرة", F(KUFI_XB, 104), (16, 58, 138))
save(img, "microbus_side.png")

# ---------- microbus rear slogan (1024x256, bg = body white) ----------
img = Image.new("RGB", (1024, 256), (244, 245, 247)); d = ImageDraw.Draw(img)
txt(d, 512, 88, "يا مسهّل الحال", F(KUFI_XB, 92), (16, 58, 138), stroke=3, sf=(242,107,29))
txt(d, 512, 202, "رمسيس - الجيزة - الهرم", F(SANS_XB, 58), (90, 96, 104))
save(img, "microbus_rear.png")

# ---------- tuk-tuk rear sign (1024x512) ----------
img = Image.new("RGB", (1024, 512), (22, 22, 26)); d = ImageDraw.Draw(img)
d.rounded_rectangle([16, 16, 1008, 496], radius=44, outline=(250, 190, 30), width=14)
for i, cx in enumerate(range(90, 980, 74)):
    d.ellipse([cx-17, 44, cx+17, 78], fill=(250,190,30) if i % 2 else (230,60,50))
txt(d, 512, 228, "توك توك الحارة", F(KUFI_XB, 102), (250, 190, 30), stroke=5, sf=(120,80,0))
txt(d, 512, 392, "مشوارك علينا يا بطل", F(SANS_XB, 76), (255, 255, 255))
save(img, "tuktuk_rear.png")

# ---------- tuk-tuk side decal (1024x256, bg = body yellow) ----------
img = Image.new("RGB", (1024, 256), (250, 190, 30)); d = ImageDraw.Draw(img)
d.polygon([(0,210),(1024,168),(1024,210),(0,250)], fill=(22,22,26))
txt(d, 512, 104, "توك توك", F(KUFI_XB, 132), (22, 22, 26))
save(img, "tuktuk_side.png")

# ---------- Egyptian plate (512x256) ----------
img = Image.new("RGB", (512, 256), (248, 248, 248)); d = ImageDraw.Draw(img)
d.rounded_rectangle([6, 6, 506, 250], radius=22, outline=(20,20,20), width=10)
d.rectangle([6, 6, 512, 74], fill=(16, 58, 138))
txt(d, 256, 40, "مصر", F(SANS_XB, 44), (255,255,255))
txt(d, 150, 162, "س ي ف", F(SANS_XB, 70), (15,15,15))
d.line([292, 92, 292, 232], fill=(15,15,15), width=8)
d.text((402, 162), "2026", font=F(SANS_XB, 84), fill=(15,15,15), anchor="mm")
save(img, "plate.png")

# ---------- rider jacket back logo (512, bg = jacket teal) ----------
img = Image.new("RGB", (512, 512), (10, 110, 120)); d = ImageDraw.Draw(img)
d.ellipse([56, 56, 456, 456], outline=(255,255,255), width=12)
d.ellipse([84, 84, 428, 428], outline=(242,107,29), width=6)
txt(d, 256, 218, "وصّلها", F(KUFI_XB, 92), (255,255,255))
txt(d, 256, 338, "دليفري", F(SANS_XB, 64), (255, 214, 150))
save(img, "rider_back.png")

# ---------- speedometer dial (256) ----------
img = Image.new("RGB", (256, 256), (18, 18, 22)); d = ImageDraw.Draw(img)
d.ellipse([10, 10, 246, 246], outline=(230,230,230), width=8)
for i in range(13):
    a = math.radians(135 + i * 22.5)
    r0, r1 = (88, 108) if i % 3 == 0 else (96, 108)
    d.line([128+math.cos(a)*r0, 128+math.sin(a)*r0,
            128+math.cos(a)*r1, 128+math.sin(a)*r1],
           fill=(255,90,60) if i >= 10 else (255,255,255), width=6 if i % 3 == 0 else 3)
a = math.radians(135 + 4.2 * 22.5)
d.line([128, 128, 128+math.cos(a)*92, 128+math.sin(a)*92], fill=(255,90,60), width=9)
d.ellipse([114, 114, 142, 142], fill=(230,230,230))
txt(d, 128, 196, "كم/س", F(SANS_B, 34), (200,200,200))
save(img, "dash_dial.png")
