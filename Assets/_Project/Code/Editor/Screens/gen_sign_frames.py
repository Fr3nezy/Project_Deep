"""Fotogrammi placeholder dei cartelli CRT animati (bianco su trasparente, 256x128, 6 fotogrammi).

Stile delle icone T_Screen_*: contorno spesso con estremità arrotondate. Disegnati a 4x e ridotti per l'antialias.
Uso: python gen_sign_frames.py [lights] [red] [fauna] [attracts]  (scrive in Assets/_Project/Assets/Models/Screens/Animated/;
senza argomenti rigenera tutto, con argomenti solo quei cartelli: non sovrascrivere fotogrammi già ridisegnati a mano)
Da sostituire con i disegni di Manu tenendo gli stessi nomi file.
"""
import math
import os

from PIL import Image, ImageDraw

W, H, S = 256, 128, 4
STROKE = 6 * S
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "..", "Assets", "Models", "Screens", "Animated")


def canvas():
    img = Image.new("L", (W * S, H * S), 0)
    return img, ImageDraw.Draw(img)


def line(d, pts, width=STROKE):
    pts = [(x * S, y * S) for x, y in pts]
    d.line(pts, fill=255, width=width, joint="curve")
    r = width / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse((x - r, y - r, x + r, y + r), fill=255)


def poly(d, pts, width=STROKE):
    line(d, pts + [pts[0]], width)


def fish(d, cx, cy, size, facing):
    """Pesce a contorno: corpo a goccia e coda a V. facing +1 guarda a destra, -1 a sinistra."""
    body = []
    for i in range(24):
        a = 2 * math.pi * i / 24
        body.append((cx + math.cos(a) * size * facing, cy + math.sin(a) * size * 0.55))
    poly(d, body, int(STROKE * 0.8))
    tx = cx - size * facing
    line(d, [(tx, cy), (tx - size * 0.7 * facing, cy - size * 0.5), (tx - size * 0.7 * facing, cy + size * 0.5), (tx, cy)], int(STROKE * 0.8))
    ex = cx + size * 0.45 * facing
    r = size * 0.12 * S
    d.ellipse((ex * S - r, (cy - size * 0.1) * S - r, ex * S + r, (cy - size * 0.1) * S + r), fill=255)


def cell(d, cx, cy, h):
    """Cella a profilo conico come T_Screen_Cell_Full, alta h."""
    top, bottom = cy - h / 2, cy + h / 2
    poly(d, [(cx - h * 0.18, top + h * 0.12), (cx + h * 0.18, top + h * 0.12), (cx + h * 0.32, bottom), (cx - h * 0.32, bottom)])
    line(d, [(cx - h * 0.1, top), (cx + h * 0.1, top)])
    line(d, [(cx - h * 0.42, bottom), (cx + h * 0.42, bottom)])


def rays(d, cx, cy, r0, r1, count=8, width=STROKE):
    for i in range(count):
        a = 2 * math.pi * i / count + math.pi / count
        line(d, [(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], width)


def save(img, name):
    img = img.resize((W, H), Image.LANCZOS)
    out = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    out.putalpha(img)
    os.makedirs(OUT, exist_ok=True)
    out.save(os.path.join(OUT, name + ".png"))


def light_attracts():
    """Cella accesa che attira: la cella si accende, i pesci arrivano dai lati e le si stringono attorno."""
    cx, cy = W / 2, H / 2 + 4
    # (distanza dei pesci dal centro, cella accesa, seconda coppia di pesci)
    steps = [(98, False, False), (90, True, False), (76, True, False), (62, True, True), (50, True, True), (50, True, True)]
    for i, (dist, lit, second) in enumerate(steps):
        img, d = canvas()
        cell(d, cx, cy, 56)
        if lit:
            rays(d, cx, cy - 4, 40, 50 if i % 2 else 46, 8, int(STROKE * 0.7))
        fish(d, cx - dist, cy - 10, 15, +1)
        fish(d, cx + dist, cy + 12, 15, -1)
        if second:
            fish(d, cx - dist - 14, cy + 34, 12, +1)
            fish(d, cx + dist + 12, cy - 34, 12, -1)
        save(img, "T_Sign_LightAttracts_%02d" % i)


# --- FAUNA PROTOCOL: cartello di sicurezza Thaladyne a vignette numerate con ✓/✕ (Flusso-Slice, 2026-11-24) ---

ASSETS = os.path.join(os.path.dirname(__file__), "..", "..", "..", "Assets")
ICONS = {
    "full": os.path.join(ASSETS, "Models", "Photocell", "Screen", "T_TorchMode_Full.png"),
    "low": os.path.join(ASSETS, "Models", "Photocell", "Screen", "T_TorchMode_Low.png"),
    "red": os.path.join(ASSETS, "Models", "Photocell", "Screen", "T_TorchMode_Red.png"),
    "eye": os.path.join(ASSETS, "Models", "Photocell", "Screen", "T_PhotocellScreen_Eye_0.png"),
    "cell": os.path.join(ASSETS, "Models", "Screens", "T_Screen_Cell_Full.png"),
}
FONT = os.path.join(ASSETS, "Fonts", "VT323-Regular.ttf")
GROUND = 118
WORKER_X = 50


def icon(img, key, cx, cy, size, crop=False):
    """Incolla un'icona vera del progetto (alfa), così torcia e cella sono identiche a quelle del casco e dei CRT.
    crop: ritaglia prima il bordo vuoto (l'occhio del CRT occupa solo una striscia della sua texture)."""
    a = Image.open(ICONS[key]).convert("RGBA").getchannel("A")
    if crop:
        a = a.crop(a.getbbox())
        side = max(a.size)
        sq = Image.new("L", (side, side), 0)
        sq.paste(a, ((side - a.width) // 2, (side - a.height) // 2))
        a = sq
    a = a.resize((int(size * S), int(size * S)), Image.LANCZOS)
    img.paste(255, (int((cx - size / 2) * S), int((cy - size / 2) * S)), a)


def viperfish(d, cx, cy, length, facing, jaw=0.0):
    """Viperfish di profilo: corpo lungo, mascella inferiore sporgente con zanne fuori dalla bocca, esca sul dorso.
    facing +1 guarda a destra; jaw in radianti apre la mascella verso il basso."""
    hx, hy = 0.28, 0.10
    ca, sa = math.cos(jaw), math.sin(jaw)

    def j(x, y):
        dx, dy = x - hx, y - hy
        return hx + dx * ca - dy * sa, hy + dx * sa + dy * ca

    def p(pts):
        return [(cx + x * length * facing, cy + y * length * 1.2) for x, y in pts]

    w = int(STROKE * 0.55)
    body = [(0.5, -0.01), (0.44, -0.11), (0.25, -0.15), (0.0, -0.12), (-0.25, -0.07), (-0.42, -0.03),
            (-0.56, -0.15), (-0.5, 0.0), (-0.56, 0.15), (-0.42, 0.03), (-0.25, 0.07), (0.0, 0.11), (0.2, 0.13),
            (hx, hy), j(0.57, 0.08), j(0.38, 0.04), (0.29, 0.03)]
    poly(d, p(body), w)
    fang = int(STROKE * 0.4)
    line(d, p([j(0.47, 0.07), j(0.45, -0.12)]), fang)
    line(d, p([j(0.55, 0.08), j(0.55, -0.06)]), fang)
    line(d, p([(0.45, -0.03), (0.46, 0.07)]), fang)
    # esca su un raggio che parte da metà dorso, non dalla testa: sulla testa si legge come rana pescatrice (lettura agy)
    line(d, p([(-0.05, -0.12), (-0.02, -0.28), (0.15, -0.34), (0.3, -0.3)]), int(STROKE * 0.35))
    for x, y, r in ((0.31, -0.29, 0.035), (0.4, -0.06, 0.025)):
        (px, py), = p([(x, y)])
        rr = r * length * S
        d.ellipse((px * S - rr, py * S - rr, px * S + rr, py * S + rr), fill=255)


def worker(d, x, holding):
    """Operaio col casco tondo e visore, di fronte a destra; holding alza il braccio verso la mano a (x+16, 90)."""
    hy = GROUND - 2 - 52
    w = int(STROKE * 0.7)
    r = 10
    d.ellipse(((x - r) * S, (hy - r) * S, (x + r) * S, (hy + r) * S), outline=255, width=w)
    poly(d, [(x + 2, hy - 4), (x + 7, hy - 4), (x + 7, hy + 3), (x + 2, hy + 3)], int(STROKE * 0.4))
    poly(d, [(x - 8, hy + 12), (x + 8, hy + 12), (x + 8, hy + 36), (x - 8, hy + 36)], w)
    line(d, [(x - 4, hy + 36), (x - 5, GROUND - 2)], w)
    line(d, [(x + 4, hy + 36), (x + 5, GROUND - 2)], w)
    line(d, [(x + 7, hy + 15), (x + 16, hy + 26)] if holding else [(x + 9, hy + 15), (x + 11, hy + 32)], w)


def lit_cell(img, d, cx, cy, size, frame, ground=False):
    """Cella accesa che pulsa; a terra solo i raggi sopra il suolo."""
    icon(img, "cell", cx, cy, size)
    r0, r1 = size * 0.62, size * (0.85 if frame % 2 else 0.78)
    for i in range(8):
        a = 2 * math.pi * i / 8 + math.pi / 8
        if not (ground and math.sin(a) > 0.2):
            line(d, [(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], int(STROKE * 0.45))


def mark(d, ok):
    x0, y0, x1, y1 = W - 30, 6, W - 8, 28
    w = int(STROKE * 0.9)
    if ok:
        line(d, [(x0, y0 + 12), (x0 + 8, y1), (x1, y0)], w)
    else:
        line(d, [(x0, y0), (x1, y1)], w)
        line(d, [(x0, y1), (x1, y0)], w)


def dashed(d, a, b, n=7):
    for k in range(0, n * 2, 2):
        t0, t1 = k / (n * 2 - 1), (k + 1) / (n * 2 - 1)
        line(d, [(a[0] + (b[0] - a[0]) * t0, a[1] + (b[1] - a[1]) * t0), (a[0] + (b[0] - a[0]) * t1, a[1] + (b[1] - a[1]) * t1)], int(STROKE * 0.45))


def vignette(number, torch_mode, held, cell_ground, fish_steps, ok):
    """Un fotogramma per passo del pesce; l'ultimo ha il ✓/✕ ed è ripetuto per tenerlo a schermo.
    A sinistra la colonna con icona e scritta della luce (side_panel), a destra numero, operaio, cono e viperfish.
    fish_steps: (x, y, facing, jaw). L'operaio è identico in ogni fotogramma della vignetta; cell_ground "drop" mostra
    la cella in mano solo nel primo fotogramma, così si vede che è la stessa posata a terra (lettura agy)."""
    from PIL import ImageFont
    font = ImageFont.truetype(FONT, 30 * S)
    wx = SIDE + 28
    frames = []
    for i, (fx, fy, facing, jaw) in enumerate(fish_steps + fish_steps[-1:]):
        img, d = canvas()
        d.text(((SIDE + 6) * S, -2 * S), str(number), font=font, fill=255)
        line(d, [(4, GROUND), (W - 4, GROUND)], int(STROKE * 0.4))
        side_panel(img, d, torch_mode, torch_mode.upper())
        holding = held or (cell_ground == "drop" and i == 0)
        worker(d, wx, holding)
        if torch_mode == "full":
            line(d, [(wx + 12, 62), (W - 24, 34)], int(STROKE * 0.45))
            line(d, [(wx + 12, 66), (W - 24, 96)], int(STROKE * 0.45))
        elif torch_mode == "red":
            # cono corto e tratteggiato: sul CRT ambra il rosso non si vede, senza cono l'icona si legge «luce spenta» (lettura agy)
            dashed(d, (wx + 12, 62), (wx + 92, 46))
            dashed(d, (wx + 12, 66), (wx + 92, 82))
        if holding:
            lit_cell(img, d, wx + 20, 86, 26, i)
        elif cell_ground:
            lit_cell(img, d, wx + 53, GROUND - 14, 26, i, True)
        viperfish(d, fx, fy, 64, facing, jaw)
        if i >= len(fish_steps) - 1:
            mark(d, ok)
        frames.append(img)
    return frames


def tube_bush(d, cx):
    """Cespuglio di tubicoli: tubi dritti dal fondale con il pennacchio tondo in cima, disegnati sopra l'operaio."""
    w = int(STROKE * 0.4)
    for k, dx in enumerate(range(-26, 27, 9)):
        top = GROUND - 62 - (k * 7) % 16
        line(d, [(cx + dx, GROUND), (cx + dx * 1.15, top)], w)
        r = 3.2 * S
        x, y = (cx + dx * 1.15) * S, (top - 3) * S
        d.ellipse((x - r, y - r, x + r, y + r), outline=255, width=w)


SIDE = 84  # colonna sinistra dei cartelli delle luci: icona e scritta grandi, separate dalla scena (schizzo di Manu 2026-11-29)
LANG = "en"
IT_LABELS = {"FULL": "PIENA", "LOW": "BASSA", "RED": "ROSSA", "HIDDEN": "NASCOSTO"}


def tr_label(label):
    u = label.upper()
    return IT_LABELS.get(u, u) if LANG == "it" else u


def side_panel(img, d, key, label, crop=False):
    """Colonna a sinistra: icona del CRT del casco grande, scritta grande sotto, linea verticale che la separa."""
    from PIL import ImageFont
    label = tr_label(label)
    icon(img, key, SIDE / 2, 40, 54, crop)
    font = ImageFont.truetype(FONT, 40 * S)
    while font.getbbox(label)[2] > (SIDE - 10) * S:
        font = ImageFont.truetype(FONT, font.size - S)
    d.text((SIDE / 2 * S, 76 * S), label, font=font, fill=255, anchor="ma")
    line(d, [(SIDE, 6), (SIDE, GROUND)], int(STROKE * 0.4))


def light_frames(mode, fish_steps, ok):
    """Cartello delle luci: a sinistra icona e scritta del CRT del casco (FULL/LOW/RED), a destra il fascio di quella
    modalità e un pesce. Full: cono lungo, il pesce lontano lo vede e arriva (portata per la fauna 25 m); Low: cono corto
    pieno, il pesce passa senza girarsi (8 m); Red: cono corto tratteggiato come nel FAUNA PROTOCOL, il pesce passa sopra
    (non lo vede). ok: ✓/✕ sull'ultimo fotogramma come nel FAUNA PROTOCOL (lettura agy del 2026-11-29: senza, non era
    chiaro se il pesce che arriva fosse un pericolo)."""
    wx = SIDE + 28
    frames = []
    for i, (fx, fy, facing) in enumerate(fish_steps + fish_steps[-1:]):
        img, d = canvas()
        line(d, [(4, GROUND), (W - 4, GROUND)], int(STROKE * 0.4))
        side_panel(img, d, mode, mode.upper())
        worker(d, wx, False)
        if mode == "full":
            line(d, [(wx + 12, 62), (W - 24, 34)], int(STROKE * 0.45))
            line(d, [(wx + 12, 66), (W - 24, 100)], int(STROKE * 0.45))
        elif mode == "low":
            line(d, [(wx + 12, 62), (wx + 56, 55)], int(STROKE * 0.45))
            line(d, [(wx + 12, 66), (wx + 56, 73)], int(STROKE * 0.45))
        else:
            dashed(d, (wx + 12, 62), (wx + 92, 46))
            dashed(d, (wx + 12, 66), (wx + 92, 82))
        fish(d, fx, fy, 13, facing)
        if i >= len(fish_steps) - 1:
            mark(d, ok)
        frames.append(img)
    return frames


def lights():
    """Cartello del tutorial fuori dalla capsula (2026-11-29): ogni luce del CRT è un'icona; Full e Low, il rosso ha il
    suo cartello vicino al modulo (decisione di Manu)."""
    cycles = {
        "Full": light_frames("full", [(236, 46, -1), (218, 52, -1), (200, 58, -1), (184, 62, -1)], False),
        "Low": light_frames("low", [(140, 32, +1), (160, 30, +1), (182, 28, +1), (202, 28, +1)], True),
    }
    for key, frames in cycles.items():
        for i, img in enumerate(frames):
            save(img, "T_Lights_%s_%02d" % (key, i))


def red_light():
    """Cartello del modulo luce rossa: stesso vocabolario del cartello delle luci (stessi nomi dei vecchi fotogrammi,
    mai montati)."""
    for i, img in enumerate(light_frames("red", [(236, 70, -1), (204, 52, -1), (172, 38, -1), (140, 32, -1), (108, 30, -1)], True)):
        save(img, "T_Sign_RedLight_%02d" % i)


def hidden_vignette():
    """C tubicoli (2026-11-29): l'operaio dentro il cespuglio, luce spenta (occhio chiuso del CRT, stato HIDDEN);
    il viperfish arriva a caccia e se ne va ✓."""
    steps = [(242, 72, -1, 0.0), (217, 70, -1, 0.0), (197, 68, -1, 0.0), (190, 74, -1, 0.0), (211, 84, +1, 0.0), (241, 90, +1, 0.0)]
    frames = []
    for i, (fx, fy, facing, jaw) in enumerate(steps + steps[-1:]):
        img, d = canvas()
        line(d, [(4, GROUND), (W - 4, GROUND)], int(STROKE * 0.4))
        # occhio e scritta come sul CRT del casco nello stato nascosto (HelmetInstruments.hiddenIcon, «HIDDEN»)
        side_panel(img, d, "eye", "HIDDEN", crop=True)
        worker(d, SIDE + 40, False)
        tube_bush(d, SIDE + 40)
        viperfish(d, fx, fy, 64, facing, jaw)
        if i >= len(steps) - 1:
            mark(d, True)
        frames.append(img)
    return frames


def fauna_protocol():
    """A luce rossa: torcia bianca ✕ (il viperfish punta il cono e apre la bocca), rossa ✓ (passa oltre senza girarsi).
    B cella: in mano ✕, anche con la rossa ✕, a terra e operaio fermo ✓ (il pesce resta sulla cella; se se ne va sembra
    respinto, lettura agy):
    da CreatureStealth, la cella in mano allerta sempre e dopo averla mollata il pesce attacca se il sub si muove."""
    attack = [(232, 74, -1, 0.0), (212, 72, -1, 0.0), (194, 72, -1, 0.2), (182, 74, -1, 0.7)]
    cycles = {
        "A": [
            vignette(1, "full", False, False, attack, False),
            vignette(2, "red", False, False, [(232, 40, -1, 0.0), (194, 40, -1, 0.0), (160, 40, -1, 0.0), (134, 40, -1, 0.0)], True),
        ],
        "B": [
            vignette(1, "full", True, False, attack, False),
            vignette(2, "red", True, False, attack, False),
            vignette(3, "red", False, "drop", [(248, 70, -1, 0.0), (232, 72, -1, 0.0), (207, 80, -1, 0.0), (200, 86, -1, 0.0), (201, 84, -1, 0.0)], True),
        ],
    }
    cycles["C"] = [hidden_vignette()]
    for key, vignettes in cycles.items():
        for i, img in enumerate(f for v in vignettes for f in v):
            save(img, "T_Fauna_%s_%02d" % (key, i))


if __name__ == "__main__":
    import hashlib
    import sys
    args = [a for a in sys.argv[1:] if a != "--it"]
    if "--it" in sys.argv[1:]:
        LANG = "it"
        en_out = OUT
        OUT = os.path.join(os.path.dirname(__file__), "..", "..", "..", "Resources", "LocalizedSigns_IT")
        jobs = {"red": red_light, "fauna": fauna_protocol, "lights": lights}
    else:
        en_out = OUT
        jobs = {"attracts": light_attracts, "red": red_light, "fauna": fauna_protocol, "lights": lights}
    chosen = args or list(jobs)
    t0 = __import__("time").time()
    for name in chosen:
        jobs[name]()
    if LANG == "it":
        dir_meta = OUT + ".meta"
        if not os.path.exists(dir_meta):
            g = hashlib.md5(b"Deeplonauts.Resources.LocalizedSigns_IT").hexdigest()
            with open(dir_meta, "w", encoding="utf-8", newline="\n") as f:
                f.write(f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        meta_tpl = open(os.path.join(en_out, "T_Lights_Full_00.png.meta"), encoding="utf-8").read().splitlines()
        for fn in os.listdir(OUT):
            if fn.endswith(".png") and not os.path.exists(os.path.join(OUT, fn + ".meta")):
                lines = list(meta_tpl)
                lines[1] = "guid: " + hashlib.md5(("Deeplonauts.LocalizedSigns_IT." + fn).encode("utf-8")).hexdigest()
                with open(os.path.join(OUT, fn + ".meta"), "w", encoding="utf-8", newline="\n") as f:
                    f.write("\n".join(lines) + "\n")
    # self-check: ogni fotogramma scritto ora è 256x128 con qualcosa disegnato
    written = [f for f in os.listdir(OUT) if f.endswith(".png") and os.path.getmtime(os.path.join(OUT, f)) >= t0 - 1]
    assert written, chosen
    for n in written:
        im = Image.open(os.path.join(OUT, n))
        assert im.size == (W, H) and im.getextrema()[3][1] == 255, n
    print("ok", LANG, len(written), sorted(written)[0], "...", sorted(written)[-1])
