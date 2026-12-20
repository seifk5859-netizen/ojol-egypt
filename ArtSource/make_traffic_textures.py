#!/usr/bin/env python3
"""Arabic decals for traffic vehicles (taxi/police/pickup/truck/trailer/van).
PIL + libraqm RTL shaping. Opaque backgrounds match body colours in
build_traffic_vehicles.py so FBX materials need no transparency."""
import os
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                    "..", "Assets", "Art", "Textures"))
os.makedirs(OUT, exist_ok=True)
KUFI_XB = "/usr/share/fonts/truetype/noto/NotoKufiArabic-ExtraBold.ttf"
SANS_B  = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
SANS_XB = "/usr/share/fonts/truetype/noto/NotoSansArabic-ExtraBold.ttf"
WHITE = (244, 245, 247)

def F(p, s): return ImageFont.truetype(p, s)
def txt(d, cx, cy, s, fnt, fill, stroke=0, sf=None):
    d.text((cx, cy), s, font=fnt, fill=fill, anchor="mm",
           direction="rtl", language="ar", stroke_width=stroke, stroke_fill=sf)
def save(img, name):
    img.save(os.path.join(OUT, name)); print("wrote", name, img.size)

def plate(name, band, band_txt, letters, num):
    img = Image.new("RGB", (512, 256), (248, 248, 248)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([6, 6, 506, 250], radius=22, outline=(20, 20, 20), width=10)
    d.rectangle([6, 6, 512, 74], fill=band)
    txt(d, 256, 40, band_txt, F(SANS_XB, 44), (255, 255, 255))
    txt(d, 150, 162, letters, F(SANS_XB, 70), (15, 15, 15))
    d.line([292, 92, 292, 232], fill=(15, 15, 15), width=8)
    d.text((402, 162), num, font=F(SANS_XB, 84), fill=(15, 15, 15), anchor="mm")
    save(img, name)

plate("plate_b.png", (16, 58, 138), "مصر", "ق ر ب", "7419")
plate("plate_c.png", (16, 58, 138), "مصر", "ن ص ر", "3058")
plate("plate_taxi.png", (242, 107, 29), "أجرة", "ط س ع", "8123")
plate("plate_police.png", (16, 58, 138), "الشرطة", "ش ر ط", "122")
plate("plate_truck.png", (178, 34, 34), "نقل", "ج م ع", "6640")

# ---------- taxi door (bg white) + roof sign + rear ----------
img = Image.new("RGB", (1024, 512), WHITE); d = ImageDraw.Draw(img)
for i in range(16):  # checker band
    if i % 2 == 0: d.rectangle([i*64, 372, i*64+64, 436], fill=(22, 22, 26))
    else: d.rectangle([i*64, 436, i*64+64, 500], fill=(22, 22, 26))
txt(d, 512, 150, "تاكسي القاهرة", F(KUFI_XB, 128), (22, 22, 26))
txt(d, 512, 292, "أجرة - عداد شغال", F(SANS_XB, 76), (242, 107, 29))
save(img, "taxi_door.png")

img = Image.new("RGB", (512, 256), (255, 214, 64)); d = ImageDraw.Draw(img)
d.rounded_rectangle([10, 10, 502, 246], radius=36, outline=(22, 22, 26), width=14)
txt(d, 256, 128, "أجرة", F(KUFI_XB, 130), (22, 22, 26))
save(img, "taxi_sign.png")

img = Image.new("RGB", (1024, 256), WHITE); d = ImageDraw.Draw(img)
txt(d, 512, 92, "خلي بالك من الطريق", F(KUFI_XB, 92), (22, 22, 26),
    stroke=3, sf=(242, 107, 29))
txt(d, 512, 202, "تاكسي أجرة - القاهرة", F(SANS_XB, 58), (90, 96, 104))
save(img, "taxi_rear.png")

# ---------- police door / rear (bg white) ----------
img = Image.new("RGB", (1024, 512), WHITE); d = ImageDraw.Draw(img)
d.ellipse([392, 36, 632, 276], outline=(16, 58, 138), width=16)
d.ellipse([432, 76, 592, 236], fill=(16, 58, 138))
txt(d, 512, 156, "شرطة", F(KUFI_XB, 84), (255, 255, 255))
txt(d, 512, 356, "الشرطة", F(KUFI_XB, 118), (16, 58, 138))
d.text((512, 462), "POLICE", font=F("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 52), fill=(90, 96, 104), anchor="mm")
save(img, "police_door.png")

img = Image.new("RGB", (1024, 256), WHITE); d = ImageDraw.Draw(img)
d.rectangle([0, 0, 1024, 66], fill=(16, 58, 138))
txt(d, 512, 34, "الشرطة في خدمة الشعب", F(SANS_XB, 46), (255, 255, 255))
txt(d, 512, 158, "النجدة ١٢٢", F(KUFI_XB, 96), (178, 34, 34))
save(img, "police_rear.png")

# ---------- pickup tailgate board ----------
img = Image.new("RGB", (1024, 256), (250, 250, 246)); d = ImageDraw.Draw(img)
d.rounded_rectangle([10, 10, 1014, 246], radius=28, outline=(178, 34, 34), width=12)
txt(d, 512, 92, "يا رزاق يا كريم", F(KUFI_XB, 96), (178, 34, 34))
txt(d, 512, 198, "نقل خفيف - مشاوير", F(SANS_XB, 56), (90, 96, 104))
save(img, "pickup_tailgate.png")

# ---------- truck box side / rear (bg box white) ----------
img = Image.new("RGB", (1024, 512), (240, 241, 243)); d = ImageDraw.Draw(img)
d.rectangle([0, 392, 1024, 512], fill=(16, 58, 138))
d.rectangle([0, 368, 1024, 392], fill=(242, 107, 29))
txt(d, 512, 150, "النقل السريع", F(KUFI_XB, 140), (16, 58, 138))
txt(d, 512, 292, "شحن لجميع المحافظات", F(SANS_XB, 74), (60, 66, 74))
txt(d, 512, 452, "وصّلها في معادها", F(SANS_XB, 62), (255, 255, 255))
save(img, "truck_box_side.png")

img = Image.new("RGB", (1024, 512), (240, 241, 243)); d = ImageDraw.Draw(img)
txt(d, 512, 130, "حافظ على مسافة الأمان", F(KUFI_XB, 96), (178, 34, 34))
txt(d, 512, 262, "يا مسهّل الحال", F(KUFI_XB, 104), (16, 58, 138),
    stroke=3, sf=(242, 107, 29))
for i in range(12):  # red/white chevron strip
    d.polygon([(i*86, 512), (i*86+43, 404), (i*86+86, 512)],
              fill=(178, 34, 34) if i % 2 == 0 else (250, 250, 250))
save(img, "truck_rear.png")

# ---------- trailer container side / rear (bg teal) ----------
img = Image.new("RGB", (1024, 512), (14, 110, 120)); d = ImageDraw.Draw(img)
d.rectangle([0, 0, 1024, 84], fill=(242, 107, 29))
txt(d, 512, 44, "حاوية شحن - ميناء الإسكندرية", F(SANS_XB, 48), (255, 255, 255))
txt(d, 512, 216, "مصر للشحن", F(KUFI_XB, 150), (255, 255, 255),
    stroke=5, sf=(8, 70, 78))
d.text((512, 348), "EGYPT CARGO - EGXU 2026", font=F("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 54),
       fill=(255, 214, 150), anchor="mm")
txt(d, 512, 448, "من الباب للباب", F(SANS_XB, 62), (255, 255, 255))
save(img, "trailer_side.png")

img = Image.new("RGB", (1024, 512), (14, 110, 120)); d = ImageDraw.Draw(img)
txt(d, 512, 140, "مصر للشحن", F(KUFI_XB, 120), (255, 255, 255))
txt(d, 512, 278, "خليك بعيد - حمولة تقيلة", F(SANS_XB, 68), (255, 214, 150))
for i in range(12):
    d.polygon([(i*86, 512), (i*86+43, 404), (i*86+86, 512)],
              fill=(242, 107, 29) if i % 2 == 0 else (250, 250, 250))
save(img, "trailer_rear.png")

# ---------- panel van side (bg white) ----------
img = Image.new("RGB", (1024, 512), WHITE); d = ImageDraw.Draw(img)
d.polygon([(0, 400), (1024, 330), (1024, 420), (0, 490)], fill=(37, 140, 70))
txt(d, 512, 150, "توصيل طلبات", F(KUFI_XB, 128), (22, 90, 48))
txt(d, 512, 288, "نقل خفيف - داخل القاهرة", F(SANS_XB, 66), (60, 66, 74))
save(img, "van_side.png")
