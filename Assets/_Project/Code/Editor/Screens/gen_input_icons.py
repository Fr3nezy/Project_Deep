"""Genera le icone 128x128 (bianco su alfa, stile CRT di T_Input_KeyE) dei tasti pad Xbox e PlayStation in Resources/InputIcons."""
import hashlib
import math
import os
from PIL import Image, ImageDraw, ImageFont

SIZE = 128
S = 4
N = SIZE * S
HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(PROJECT, "Resources", "InputIcons")
FONT_PATH = os.path.join(PROJECT, "Assets", "Fonts", "Jersey25-Regular.ttf")
META_SRC = os.path.join(PROJECT, "Assets", "Models", "Photocell", "Screen", "T_Input_KeyE.png.meta")


def new_alpha():
    img = Image.new("L", (N, N), 0)
    return img, ImageDraw.Draw(img)


def save_icon(alpha_hi, name, meta_tpl):
    os.makedirs(OUT, exist_ok=True)
    a = alpha_hi.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    out = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
    out.putalpha(a)
    png_path = os.path.join(OUT, name + ".png")
    out.save(png_path)
    meta_path = png_path + ".meta"
    if not os.path.exists(meta_path):
        guid = hashlib.md5(("Deeplonauts.InputIcons." + name).encode("utf-8")).hexdigest()
        lines = meta_tpl.splitlines()
        lines[1] = "guid: " + guid
        with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")


def ensure_folder_meta(folder_path, seed):
    meta_path = folder_path + ".meta"
    if not os.path.exists(meta_path):
        guid = hashlib.md5(seed.encode("utf-8")).hexdigest()
        with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
            f.write(
                f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n"
                "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
            )


def draw_centered_text(d, text, cx, cy, font_px):
    font = ImageFont.truetype(FONT_PATH, font_px * S)
    bbox = font.getbbox(text)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    d.text((cx * S - tw / 2 - bbox[0], cy * S - th / 2 - bbox[1]), text, font=font, fill=255)


def round_button_shell():
    """Tasto tondo con bordo da 8 px e labbro inferiore spesso come T_Input_KeyE."""
    img, d = new_alpha()
    d.ellipse((12 * S, 12 * S, 116 * S, 118 * S), fill=255)
    d.ellipse((20 * S, 19 * S, 108 * S, 104 * S), fill=0)
    return img, d


def face_letter(letter):
    img, d = round_button_shell()
    draw_centered_text(d, letter, 64, 61, 66)
    return img


def ps_cross():
    img, d = round_button_shell()
    cx, cy, r, w = 64 * S, 61 * S, 20 * S, 8 * S
    d.line((cx - r, cy - r, cx + r, cy + r), fill=255, width=w)
    d.line((cx - r, cy + r, cx + r, cy - r), fill=255, width=w)
    for dx in (-r, r):
        for dy in (-r, r):
            d.ellipse((cx + dx - w // 2, cy + dy - w // 2, cx + dx + w // 2, cy + dy + w // 2), fill=255)
    return img


def ps_circle():
    img, d = round_button_shell()
    cx, cy, r, w = 64 * S, 61 * S, 24 * S, 7 * S
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=255, width=w)
    return img


def ps_square():
    img, d = round_button_shell()
    cx, cy, r, w = 64 * S, 61 * S, 21 * S, 7 * S
    d.rounded_rectangle((cx - r, cy - r, cx + r, cy + r), radius=3 * S, outline=255, width=w)
    return img


def ps_triangle():
    img, d = round_button_shell()
    cx, cy = 64 * S, 63 * S
    pts = [
        (cx, cy - 24 * S),
        (cx + 23 * S, cy + 17 * S),
        (cx - 23 * S, cy + 17 * S),
    ]
    w = 7 * S
    d.line(pts + [pts[0]], fill=255, width=w, joint="curve")
    for px, py in pts:
        d.ellipse((px - w // 2, py - w // 2, px + w // 2, py + w // 2), fill=255)
    return img


def bumper(label):
    """Dorsale largo (LB / RB / L1 / R1) con profilo arrotondato in alto e labbro spesso sotto."""
    img, d = new_alpha()
    d.rounded_rectangle((8 * S, 26 * S, 120 * S, 102 * S), radius=24 * S, fill=255)
    d.rounded_rectangle((16 * S, 34 * S, 112 * S, 89 * S), radius=16 * S, fill=0)
    draw_centered_text(d, label, 64, 61, 50)
    return img


def trigger(label):
    """Grilletto (LT / RT / L2 / R2): spalla stretta in alto che si allarga in basso."""
    img, d = new_alpha()
    outer = [
        (28 * S, 14 * S), (100 * S, 14 * S),
        (114 * S, 42 * S), (114 * S, 98 * S),
        (100 * S, 114 * S), (28 * S, 114 * S),
        (14 * S, 98 * S), (14 * S, 42 * S),
    ]
    inner = [
        (33 * S, 22 * S), (95 * S, 22 * S),
        (106 * S, 44 * S), (106 * S, 92 * S),
        (96 * S, 101 * S), (32 * S, 101 * S),
        (22 * S, 92 * S), (22 * S, 44 * S),
    ]
    d.polygon(outer, fill=255)
    d.polygon(inner, fill=0)
    draw_centered_text(d, label, 64, 61, 48)
    return img


def dpad_up():
    """Croce direzionale con il braccio SU pieno (come T_Input_MouseLeft)."""
    img, d = new_alpha()
    a0, a1 = 44 * S, 84 * S
    b0, b1 = 10 * S, 118 * S
    r = 7 * S
    d.rounded_rectangle((a0, b0, a1, b1), radius=r, fill=255)
    d.rounded_rectangle((b0, a0, b1, a1), radius=r, fill=255)
    pad = 7 * S
    # Svuota centro + bracci giù/sinistra/destra, lasciando il braccio SU pieno.
    d.rectangle((a0 + pad, a0 + pad, a1 - pad, b1 - pad - 4 * S), fill=0)
    d.rectangle((b0 + pad, a0 + pad, b1 - pad, a1 - pad - 3 * S), fill=0)
    # Triangolino direzionale scuro inciso nel braccio SU pieno.
    cx = 64 * S
    d.polygon([(cx, 19 * S), (cx + 12 * S, 36 * S), (cx - 12 * S, 36 * S)], fill=0)
    return img


def stick_cap(letter):
    """Stick analogico visto dall'alto: anello esterno + calotta interna con lettera L/R."""
    img, d = new_alpha()
    d.ellipse((10 * S, 10 * S, 118 * S, 118 * S), outline=255, width=7 * S)
    d.ellipse((23 * S, 23 * S, 105 * S, 107 * S), fill=255)
    d.ellipse((30 * S, 29 * S, 98 * S, 96 * S), fill=0)
    draw_centered_text(d, letter, 64, 62, 50)
    return img


def xbox_menu():
    """Tasto Menu Xbox: tondo con tre linee orizzontali."""
    img, d = round_button_shell()
    for y in (46, 61, 76):
        d.rounded_rectangle((38 * S, (y - 3) * S, 90 * S, (y + 3) * S), radius=3 * S, fill=255)
    return img


def ps_options():
    """Tasto Options PlayStation: capsula verticale con tre linee orizzontali."""
    img, d = new_alpha()
    d.rounded_rectangle((28 * S, 12 * S, 100 * S, 116 * S), radius=34 * S, fill=255)
    d.rounded_rectangle((36 * S, 20 * S, 92 * S, 104 * S), radius=26 * S, fill=0)
    for y in (47, 62, 77):
        d.rounded_rectangle((46 * S, (y - 3) * S, 82 * S, (y + 3) * S), radius=3 * S, fill=255)
    return img


def main():
    meta_tpl = open(META_SRC, encoding="utf-8").read()
    os.makedirs(OUT, exist_ok=True)
    ensure_folder_meta(os.path.join(PROJECT, "Resources"), "Deeplonauts.Resources")
    ensure_folder_meta(OUT, "Deeplonauts.Resources.InputIcons")

    icons = {
        "T_Input_Xbox_A": face_letter("A"),
        "T_Input_Xbox_B": face_letter("B"),
        "T_Input_Xbox_X": face_letter("X"),
        "T_Input_Xbox_Y": face_letter("Y"),
        "T_Input_Xbox_LB": bumper("LB"),
        "T_Input_Xbox_RB": bumper("RB"),
        "T_Input_Xbox_LT": trigger("LT"),
        "T_Input_Xbox_RT": trigger("RT"),
        "T_Input_PS_Cross": ps_cross(),
        "T_Input_PS_Circle": ps_circle(),
        "T_Input_PS_Square": ps_square(),
        "T_Input_PS_Triangle": ps_triangle(),
        "T_Input_PS_L1": bumper("L1"),
        "T_Input_PS_R1": bumper("R1"),
        "T_Input_PS_L2": trigger("L2"),
        "T_Input_PS_R2": trigger("R2"),
        "T_Input_Pad_DpadUp": dpad_up(),
        "T_Input_Pad_LStick": stick_cap("L"),
        "T_Input_Pad_RStick": stick_cap("R"),
        "T_Input_Xbox_Menu": xbox_menu(),
        "T_Input_PS_Options": ps_options(),
    }
    for name, img in icons.items():
        save_icon(img, name, meta_tpl)
        im = Image.open(os.path.join(OUT, name + ".png"))
        assert im.size == (SIZE, SIZE) and im.getextrema()[3][1] >= 250, name
    print(f"OK: {len(icons)} icone generate in {OUT}")


if __name__ == "__main__":
    main()
