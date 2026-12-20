#!/usr/bin/env python3
"""Assemble docs/art-preview.png contact sheet from /tmp/art_panels renders."""
import json
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PANELS = "/tmp/art_panels"
OUT = os.path.join(ROOT, "docs", "art-preview.png")
KUFI_B = "/usr/share/fonts/truetype/noto/NotoKufiArabic-Bold.ttf"
SANS_B = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
DEJA = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
DEJA_R = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"

stats = {}
if os.path.exists("/tmp/art_stats.json"):
    stats = json.load(open("/tmp/art_stats.json"))


FALLBACK_TRIS = {"DeliveryMotorbike": 6182, "Rider": 8174, "Microbus": 6834,
                 "TukTuk": 6164, "Shop_Koshary": 4102, "Shop_Ahwa": 6940,
                 "Shop_Pharmacy": 6636}


def tris(name):
    n = stats.get(name, {}).get("triangles", FALLBACK_TRIS.get(name))
    return f"{n:,} tris" if n else ""


CELLS = [
    ("Hero_BikeRider.png", "Bike + Rider (shared origin)", "الموتوسيكل والراكب", ""),
    ("DeliveryMotorbike.png", "DeliveryMotorbike.fbx", "موتوسيكل الدليفري", tris("DeliveryMotorbike")),
    ("Rider.png", "Rider.fbx (seated pose)", "الراكب", tris("Rider")),
    ("Microbus.png", "Microbus.fbx", "الميكروباص", tris("Microbus")),
    ("TukTuk.png", "TukTuk.fbx", "التوك توك", tris("TukTuk")),
    ("Shop_Koshary.png", "Shop_Koshary.fbx", "كشري الحارة", tris("Shop_Koshary")),
    ("Shop_Ahwa.png", "Shop_Ahwa.fbx", "قهوة الحارة", tris("Shop_Ahwa")),
    ("Shop_Pharmacy.png", "Shop_Pharmacy.fbx", "صيدلية الشفا", tris("Shop_Pharmacy")),
]

W = 1920
banner = Image.open(os.path.join(PANEL_DIR := PANELS, "Street.png")).convert("RGB")
banner = banner.resize((W, banner.height * W // banner.width))

cols = 4
cell_w = W // cols
img_h = cell_w * 3 // 4
label_h = 86
rows = (len(CELLS) + cols - 1) // cols
title_h = 92
H = title_h + banner.height + 14 + rows * (img_h + label_h) + 16
sheet = Image.new("RGB", (W, H), (23, 54, 93))
d = ImageDraw.Draw(sheet)
d.text((36, title_h // 2), "Egyptian Delivery Game - Art Assets Preview",
       font=ImageFont.truetype(DEJA, 40), fill=(255, 255, 255), anchor="lm")
d.text((W - 36, title_h // 2), "دليفري مصر",
       font=ImageFont.truetype(KUFI_B, 48), fill=(255, 205, 120), anchor="rm",
       direction="rtl", language="ar")
sheet.paste(banner, (0, title_h))
d.rectangle([0, title_h + banner.height, W, title_h + banner.height + 14],
            fill=(242, 107, 29))

y0 = title_h + banner.height + 14
for i, (fname, en, ar, extra) in enumerate(CELLS):
    cx = (i % cols) * cell_w
    cy = y0 + (i // cols) * (img_h + label_h)
    img = Image.open(os.path.join(PANELS, fname)).convert("RGB")
    img = img.resize((cell_w - 8, img_h - 8))
    sheet.paste(img, (cx + 4, cy + 4))
    ly = cy + img_h + 6
    d.text((cx + 16, ly + 20), en, font=ImageFont.truetype(DEJA, 26),
           fill=(255, 255, 255), anchor="lm")
    d.text((cx + cell_w - 16, ly + 58), ar,
           font=ImageFont.truetype(SANS_B, 30), fill=(255, 205, 120), anchor="rm",
           direction="rtl", language="ar")
    if extra:
        d.text((cx + 16, ly + 58), extra, font=ImageFont.truetype(DEJA_R, 24),
               fill=(180, 200, 225), anchor="lm")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
sheet.save(OUT)
print("wrote", OUT, sheet.size)
