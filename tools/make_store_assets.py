#!/usr/bin/env python3
"""Phase224 store readiness: icon/adaptive/splash/feature/store shots from clean logo + real phase223 screenshots."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOGO=Image.open(f"{ROOT}/Assets/Resources/UIArt/wasselha-logo.png").convert("RGBA")
NAVY=(13,33,71,255); NAVY2=(24,49,100,255); ORANGE=(242,116,32,255); CREAM=(255,243,214,255)
KUFI=f"{ROOT}/Assets/Resources/Fonts/OjolKufiDisplay.ttf"
BODY=f"{ROOT}/Assets/Resources/Fonts/OjolArabicUI-Bold.ttf"
def grad(w,h,top,bottom):
    im=Image.new("RGBA",(w,h)); d=ImageDraw.Draw(im)
    for y in range(h):
        t=y/max(h-1,1); d.line([(0,y),(w,y)],fill=tuple(int(top[i]+(bottom[i]-top[i])*t) for i in range(3))+(255,))
    return im
def paste_logo(base,frac,cy=0.5):
    w,h=base.size; s=int(min(w,h)*frac); lg=LOGO.resize((s,s),Image.LANCZOS)
    base.alpha_composite(lg,((w-s)//2,int(h*cy-s/2))); return base
def text(d,xy,s,font,fill,anchor="mm"):
    d.text(xy,s,font=font,fill=fill,anchor=anchor,direction="rtl",language="ar")
os.makedirs(f"{ROOT}/Assets/Art/Store",exist_ok=True)
os.makedirs(f"{ROOT}/Screenshots/store224",exist_ok=True)
# Play icon 512 + legacy sizes (full-bleed navy, logo 96%)
for size in (512,432,384,288,192,144,96,72,48):
    im=grad(size,size,NAVY2,NAVY); paste_logo(im,0.98)
    im.convert("RGB").save(f"{ROOT}/Assets/Art/Store/icon-{size}.png")
# Adaptive: background solid navy gradient, foreground logo inside 66% safe zone
bg=grad(432,432,NAVY2,NAVY); bg.convert("RGB").save(f"{ROOT}/Assets/Art/Store/icon-adaptive-background.png")
fg=Image.new("RGBA",(432,432),(0,0,0,0)); paste_logo(fg,0.72); fg.save(f"{ROOT}/Assets/Art/Store/icon-adaptive-foreground.png")
# Splash portrait + landscape
for (w,h,name,cy,fs) in [(1080,1920,"splash-portrait",0.40,120),(1920,1080,"splash-landscape",0.40,110)]:
    im=grad(w,h,NAVY2,(8,20,46,255)); paste_logo(im,0.74 if h>w else 0.52,cy)
    d=ImageDraw.Draw(im); d.rectangle([0,h-18,w,h],fill=ORANGE)
    text(d,(w//2,int(h*cy)+int(min(w,h)*(0.44 if h>w else 0.34))),"وصّلها",ImageFont.truetype(KUFI,fs),CREAM)
    text(d,(w//2,int(h*cy)+int(min(w,h)*(0.44 if h>w else 0.34))+fs+34),"دليفري مصر — طلب ورا طلب",ImageFont.truetype(BODY,fs//2),ORANGE)
    im.convert("RGB").save(f"{ROOT}/Assets/Art/Store/{name}.png")
# Feature graphic 1024x500
im=grad(1024,500,NAVY2,(8,20,46,255)); lg=LOGO.resize((430,430),Image.LANCZOS); im.alpha_composite(lg,(40,35))
d=ImageDraw.Draw(im); d.rectangle([0,482,1024,500],fill=ORANGE)
text(d,(720,190),"وصّلها",ImageFont.truetype(KUFI,110),CREAM)
text(d,(720,300),"حياة كابتن دليفري في مصر",ImageFont.truetype(BODY,44),ORANGE)
text(d,(720,365),"١٧ نوع طلب • قصة • رمضان وزفة وسوق",ImageFont.truetype(BODY,34),CREAM)
im.convert("RGB").save(f"{ROOT}/Screenshots/store224/feature-graphic-1024x500.png")
# Store screenshots: real phase223 captures + caption band (gameplay unaltered below band)
shots=[("phase223-hud.png","أهلاً بيك يا كابتن!"),
("phase223-phone.png","شوف صافي ربحك قبل ما تقبل"),
("phase223-cart.png","سوق البركة و١٧ نوع طلب"),
("phase223-corniche.png","شاي على كورنيش النيل"),
("phase223-ramadan.png","رمضان بفوانيسه وموائد الرحمن"),
("phase223-wedding.png","زفة فرح في الشارع!"),
("phase223-shop-ui.png","طوّر موتوسيكلك وبيتك"),
("phase223-quests.png","مهام وإنجازات كل يوم")]
for i,(src,cap) in enumerate(shots,1):
    game=Image.open(f"{ROOT}/Screenshots/{src}").convert("RGB").resize((1280,624),Image.LANCZOS)
    im=Image.new("RGB",(1280,720),NAVY[:3]); im.paste(game,(0,96))
    d=ImageDraw.Draw(im); d.rectangle([0,92,1280,96],fill=ORANGE[:3])
    text(d,(640,48),cap,ImageFont.truetype(KUFI,46),CREAM)
    im.save(f"{ROOT}/Screenshots/store224/{i:02d}-store.png")
# Contact sheet proof
tiles=[Image.open(f"{ROOT}/Assets/Art/Store/icon-512.png").resize((360,360)),
       Image.open(f"{ROOT}/Assets/Art/Store/splash-portrait.png").resize((203,360)),
       Image.open(f"{ROOT}/Screenshots/store224/feature-graphic-1024x500.png").resize((737,360))]
sheet=Image.new("RGB",(1340,400),(240,240,240)); x=10
for t in tiles: sheet.paste(t,(x,20)); x+=t.width+10
sheet.save(f"{ROOT}/Screenshots/phase224-icon-splash.png")
print("store assets done")
