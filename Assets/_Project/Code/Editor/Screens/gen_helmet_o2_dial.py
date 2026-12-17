"""Quadrante dell'ossigeno del casco come schermo CRT tondo (T_O2_Dial.png).

Già a colori, letto come mappa di emissione con colore bianco: fondo come l'emissione di PH_Screen (lo schermo
del CRT sinistro) e inchiostro con l'ambra dei testi del casco (#FFB040), così il quadrante si legge come gli altri
schermi. Alfa = disco: fuori dal cerchio è trasparente.
Scala 0-100 in senso orario da in basso a sinistra (teschio al posto dello 0) a in basso a destra,
arco di 270° come la corsa della lancetta (HelmetInstruments.sweepDegrees). Lancia con: python gen_helmet_o2_dial.py
"""
import math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.normpath(os.path.join(HERE, "..", "..", "..", "Assets"))
FONTS = os.path.join(ASSETS, "Fonts")
OUT = os.path.join(ASSETS, "Models", "Helmet", "Textures", "T_O2_Dial.png")
SKULL = os.path.join(HERE, "o2_dial_skull.png")  # reference scelta da Manu: nero su trasparente

N = 1024
C = N / 2
INK = (255, 176, 64)  # HelmetInstruments.Amber in sRGB
BACK = (117, 73, 0)  # PH_Screen _EmissionColor (0.18, 0.065, 0) lineare, in sRGB


def pol(v, r):
    """Punto sulla scala: v 0..100, 0 in basso a sinistra, senso orario."""
    a = math.radians(-135 + 2.7 * v)
    return C + r * math.sin(a), C - r * math.cos(a)


def main():
    ink = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(ink)
    for v in range(0, 25, 2):  # zona di morte 0-25
        d.polygon([pol(v, 430), pol(v + 1.3, 430), pol(v + 1.3, 395), pol(v, 395)], fill=255)
    for k in range(21):
        v = k * 5
        big = k % 5 == 0
        d.line([pol(v, 440 if big else 430), pol(v, 370 if big else 400)], fill=255, width=14 if big else 6)
    num = ImageFont.truetype(os.path.join(FONTS, "Jersey15-Regular.ttf"), 128)  # 96 illeggibile sotto i 1080p
    for v in (25, 50, 75, 100):
        d.text(pol(v, 280), str(v), font=num, fill=255, anchor="mm")
    ref = Image.open(SKULL).convert("RGBA")
    skull = ImageChops.multiply(ImageChops.invert(ref.convert("L")), ref.getchannel("A"))
    h = 170
    skull = skull.resize((round(skull.width * h / skull.height), h), Image.BICUBIC)
    skull = skull.point(lambda x: 255 if x > 110 else 0).filter(ImageFilter.GaussianBlur(0.8))
    sx, sy = pol(0, 290)
    ink.paste(255, (round(sx - skull.width / 2), round(sy - h / 2)), skull)
    big = ImageFont.truetype(os.path.join(FONTS, "Jersey25-Regular.ttf"), 190)
    d.text((C, C + 150), "O2", font=big, fill=255, anchor="mm")
    d.text((C, C + 262), "%", font=num, fill=255, anchor="mm")

    disc = Image.new("L", (N, N), 0)
    ImageDraw.Draw(disc).ellipse([4, 4, N - 5, N - 5], fill=255)
    out = Image.composite(Image.new("RGB", (N, N), INK), Image.new("RGB", (N, N), BACK), ink)
    out.putalpha(disc)
    out.save(OUT)
    assert out.getpixel((0, 0))[3] == 0 and out.getpixel((int(C), int(C)))[3] == 255
    print(OUT)


if __name__ == "__main__":
    main()
