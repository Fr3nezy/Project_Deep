"""Fotogrammi dell'arco del dial della stazione O2 (bianco su trasparente, 256 px, tinti d'ambra dal materiale).

Semicerchio superiore da sinistra a destra in SEGMENTS spicchi con una piccola fessura tra l'uno e l'altro, come
l'anello di T_PhotocellScreen_Ring_*: il fotogramma i ha i primi i+1 spicchi accesi. Disegnati a 4x e ridotti
per l'antialias. Letti da O2StationScreen.arcFrames.
Uso: python gen_o2_dial.py  (scrive T_O2Dial_Arc_00..11 in Assets/_Project/Assets/Models/O2Station/Screen/)
"""
import os

from PIL import Image, ImageDraw

SIZE, S, SEGMENTS, GAP_DEG = 256, 4, 12, 3.0
R_OUT, R_IN = 0.47, 0.37  # frazioni del lato
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "..", "Assets", "Models", "O2Station", "Screen")


def frame(lit):
    big = SIZE * S
    img = Image.new("L", (big, big), 0)
    d = ImageDraw.Draw(img)
    c, ro, ri = big / 2, big * R_OUT, big * R_IN
    step = 180.0 / SEGMENTS
    for i in range(lit):
        # PIL: angoli in senso orario da +X; il semicerchio superiore va da 180 a 360
        a0 = 180.0 + i * step + GAP_DEG / 2
        a1 = 180.0 + (i + 1) * step - GAP_DEG / 2
        d.pieslice((c - ro, c - ro, c + ro, c + ro), a0, a1, fill=255)
    d.ellipse((c - ri, c - ri, c + ri, c + ri), fill=0)
    alpha = img.resize((SIZE, SIZE), Image.LANCZOS)
    out = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for i in range(SEGMENTS):
        frame(i + 1).save(os.path.join(OUT, "T_O2Dial_Arc_%02d.png" % i))
    # self-check: dimensioni giuste, metà inferiore vuota, area accesa che cresce a ogni fotogramma
    prev = 0
    for i in range(SEGMENTS):
        im = Image.open(os.path.join(OUT, "T_O2Dial_Arc_%02d.png" % i)).getchannel("A")
        assert im.size == (SIZE, SIZE), i
        assert im.crop((0, SIZE // 2 + 2, SIZE, SIZE)).getextrema()[1] == 0, i
        lit = sum(im.histogram()[128:])
        assert lit > prev, i
        prev = lit
    print("ok", SEGMENTS, "fotogrammi in", os.path.normpath(OUT))
