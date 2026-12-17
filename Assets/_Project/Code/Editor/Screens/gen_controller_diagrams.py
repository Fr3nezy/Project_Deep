"""Genera i 4 diagrammi CRT 1568x728 (bianco su alfa) della mappatura controller Xbox e PlayStation (EN e IT)
partendo dagli SVG in svg/ e incollando le icone CRT di Resources/InputIcons."""
import hashlib
import os
import fitz
from PIL import Image, ImageDraw, ImageFont

W, H = 1568, 728
SS = 2  # supersampling 2x sulle linee guida per eliminare ogni scalettatura
HERE = os.path.dirname(os.path.abspath(__file__))
SVG_DIR = os.path.join(HERE, "svg")
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
ICONS_DIR = os.path.join(PROJECT, "Resources", "InputIcons")
FONT_PATH = os.path.join(PROJECT, "Assets", "Fonts", "Jersey15-Regular.ttf")
META_SRC = os.path.join(PROJECT, "Assets", "Models", "Photocell", "Screen", "T_Input_KeyE.png.meta")

# SVG 420x300 scalato 1.38x (580x414) al centro del diagramma
SCALE = 1.38
PAD_W = int(round(420 * SCALE))
PAD_H = int(round(300 * SCALE))
X0 = (W - PAD_W) // 2 - 18  # leggero offset a sinistra per dare spazio ai testi lunghi a destra
Y0 = 158

LEFT_ICON_CX = 338
LEFT_LINE_END = 382
LEFT_TEXT_RIGHT = 294

RIGHT_ICON_CX = 1138
RIGHT_LINE_END = 1094
RIGHT_TEXT_LEFT = 1182

ICON_SIZE = 70
FONT_PX = 52


def pt(sx, sy):
    return int(round(X0 + sx * SCALE)), int(round(Y0 + sy * SCALE))


def render_svg_alpha(svg_path):
    doc = fitz.open(svg_path)
    mat = fitz.Matrix(SCALE, SCALE)
    pix = doc[0].get_pixmap(matrix=mat, alpha=True)
    rgba = Image.frombytes("RGBA", (pix.width, pix.height), pix.samples)
    return rgba.getchannel("A")


def paste_icon_alpha(dst_alpha, icon_name, cx, cy, size=ICON_SIZE):
    im = Image.open(os.path.join(ICONS_DIR, icon_name + ".png")).convert("RGBA")
    a = im.getchannel("A").resize((size, size), Image.Resampling.LANCZOS)
    box = Image.new("L", dst_alpha.size, 0)
    box.paste(a, (int(cx - size // 2), int(cy - size // 2)))
    return Image.composite(Image.new("L", dst_alpha.size, 255), dst_alpha, box)


def render_leaders_aa(all_pts):
    hi = Image.new("L", (W * SS, H * SS), 0)
    hd = ImageDraw.Draw(hi)
    for pts in all_pts:
        spts = [(int(round(x * SS)), int(round(y * SS))) for x, y in pts]
        hd.line(spts, fill=220, width=3 * SS, joint="curve")
        x0, y0 = spts[0]
        r = 5 * SS
        hd.ellipse((x0 - r, y0 - r, x0 + r, y0 + r), fill=255)
    return hi.resize((W, H), Image.Resampling.LANCZOS)


def build_diagram(is_ps, is_it):
    alpha = Image.new("L", (W, H), 0)
    svg_file = os.path.join(SVG_DIR, "ps_controller.svg" if is_ps else "xbox_controller.svg")
    pad_a = render_svg_alpha(svg_file)
    alpha.paste(pad_a, (X0, Y0))

    def tr(en, it):
        return it if is_it else en

    # ---- LATO SINISTRO (5 comandi: Pausa in cima sopra i grilletti, poi LT/L2, LB/L1, Stick/D-Pad) ----
    if not is_ps:
        p_menu = pt(240, 119)
        p_lt = pt(108, 25)
        p_lb = pt(92, 56)
        p_ls = pt(88, 124)
        p_dp = pt(150, 168)  # fianco sinistro del braccio SU del D-Pad
        left_items = [
            (66, "T_Input_Xbox_Menu", tr("PAUSE", "PAUSA"),
             [p_menu, (p_menu[0], 104), (p_menu[0] - 38, 66), (LEFT_LINE_END, 66)]),
            (196, "T_Input_Xbox_LT", tr("SPRINT", "SCATTO"),
             [p_lt, (LEFT_LINE_END, p_lt[1])] if abs(p_lt[1] - 196) <= 4 else [p_lt, (p_lt[0] - abs(196 - p_lt[1]), 196), (LEFT_LINE_END, 196)]),
            (318, "T_Input_Xbox_LB", tr("RED LIGHT", "LUCE ROSSA"),
             [p_lb, (p_lb[0] - (318 - p_lb[1]), 318), (LEFT_LINE_END, 318)]),
            (448, "T_Input_Pad_LStick", tr("MOVE", "MOVIMENTO"),
             [p_ls, (p_ls[0] - (448 - p_ls[1]), 448), (LEFT_LINE_END, 448)]),
            # Esce prima orizzontale a sinistra di 54 px sopra il braccio sinistro, poi scende a 45°
            (586, "T_Input_Pad_DpadUp", tr("HYDROPHONE", "IDROFONO"),
             [p_dp, (p_dp[0] - 54, p_dp[1]), (p_dp[0] - 54 - (586 - p_dp[1]), 586), (LEFT_LINE_END, 586)]),
        ]
    else:
        p_opt = pt(284, 68)
        p_l2 = pt(108, 24)
        p_l1 = pt(92, 54)
        p_dp = pt(102, 104)  # fianco sinistro del tasto SU del D-Pad PS
        p_ls = pt(132, 192)
        left_items = [
            (66, "T_Input_PS_Options", tr("PAUSE", "PAUSA"),
             [p_opt, (p_opt[0] - 18, 226), (p_opt[0] - 18, 104), (p_opt[0] - 56, 66), (LEFT_LINE_END, 66)]),
            (196, "T_Input_PS_L2", tr("SPRINT", "SCATTO"),
             [p_l2, (p_l2[0] - abs(196 - p_l2[1]), 196), (LEFT_LINE_END, 196)]),
            (318, "T_Input_PS_L1", tr("RED LIGHT", "LUCE ROSSA"),
             [p_l1, (p_l1[0] - (318 - p_l1[1]), 318), (LEFT_LINE_END, 318)]),
            # Esce prima orizzontale a sinistra di 52 px sopra il tasto sinistro del D-Pad, poi scende a 45°
            (448, "T_Input_Pad_DpadUp", tr("HYDROPHONE", "IDROFONO"),
             [p_dp, (p_dp[0] - 52, p_dp[1]), (p_dp[0] - 52 - (448 - p_dp[1]), 448), (LEFT_LINE_END, 448)]),
            (586, "T_Input_Pad_LStick", tr("MOVE", "MOVIMENTO"),
             [p_ls, (p_ls[0] - (586 - p_ls[1]), 586), (LEFT_LINE_END, 586)]),
        ]

    # ---- LATO DESTRO (7 comandi, passo 94 px: RT/R2, RB/R1, Y/Tri, B/Cir, A/Cross, X/Sq, R-Stick) ----
    if not is_ps:
        p_rt = pt(312, 25)
        p_rb = pt(328, 56)
        p_n = pt(311, 89)   # arco alto-destro di Y
        p_e = pt(341, 124)  # bordo destro di B
        p_s = pt(311, 159)  # basso-destra di A
        p_w = pt(285, 134)  # ore 4-5 di X: canale libero tra A e Stick R!
        p_rs = pt(262, 216)
        clear_b_x = p_e[0] + 18
        right_items = [
            (72, "T_Input_Xbox_RT", tr("HOLD TO GRAB", "PRESA (TIENI)"),
             [p_rt, (p_rt[0] + (p_rt[1] - 72), 72), (RIGHT_LINE_END, 72)]),
            (168, "T_Input_Xbox_RB", tr("THROW", "LANCIA"),
             [p_rb, (p_rb[0] + abs(p_rb[1] - 168), 168), (RIGHT_LINE_END, 168)]),
            # Orizzontale a destra oltre B, poi giù a 45° senza toccare B
            (264, "T_Input_Xbox_Y", tr("CYCLE LIGHTS", "CAMBIA LUCE"),
             [p_n, (clear_b_x, p_n[1]), (clear_b_x + abs(264 - p_n[1]), 264), (RIGHT_LINE_END, 264)]),
            (360, "T_Input_Xbox_B", tr("DROP / BACK", "LASCIA / INDIETRO"),
             [p_e, (p_e[0] + (360 - p_e[1]), 360), (RIGHT_LINE_END, 360)]),
            (456, "T_Input_Xbox_A", tr("HYDROPACK", "SALTO / HYDROPACK"),
             [p_s, (p_s[0] + (456 - p_s[1]), 456), (RIGHT_LINE_END, 456)]),
            # Subito a 45° in basso-destra nel canale libero tra A e Stick R
            (552, "T_Input_Xbox_X", tr("INTERACT", "INTERAGISCI"),
             [p_w, (p_w[0] + (552 - p_w[1]), 552), (RIGHT_LINE_END, 552)]),
            (648, "T_Input_Pad_RStick", tr("LOOK", "VISUALE"),
             [p_rs, (p_rs[0] + (648 - p_rs[1]), 648), (RIGHT_LINE_END, 648)]),
        ]
    else:
        p_r2 = pt(312, 24)
        p_r1 = pt(328, 54)
        p_n = pt(319, 91)   # arco alto-destro di Triangolo
        p_e = pt(349, 126)  # bordo destro di Cerchio
        p_s = pt(319, 161)  # basso-destra di Croce
        p_w = pt(293, 136)  # ore 4-5 di Quadrato: canale libero tra Croce e Stick R!
        p_rs = pt(262, 212)
        clear_b_x = p_e[0] + 18
        right_items = [
            (72, "T_Input_PS_R2", tr("HOLD TO GRAB", "PRESA (TIENI)"),
             [p_r2, (p_r2[0] + (p_r2[1] - 72), 72), (RIGHT_LINE_END, 72)]),
            (168, "T_Input_PS_R1", tr("THROW", "LANCIA"),
             [p_r1, (p_r1[0] + abs(p_r1[1] - 168), 168), (RIGHT_LINE_END, 168)]),
            (264, "T_Input_PS_Triangle", tr("CYCLE LIGHTS", "CAMBIA LUCE"),
             [p_n, (clear_b_x, p_n[1]), (clear_b_x + abs(264 - p_n[1]), 264), (RIGHT_LINE_END, 264)]),
            (360, "T_Input_PS_Circle", tr("DROP / BACK", "LASCIA / INDIETRO"),
             [p_e, (p_e[0] + (360 - p_e[1]), 360), (RIGHT_LINE_END, 360)]),
            (456, "T_Input_PS_Cross", tr("HYDROPACK", "SALTO / HYDROPACK"),
             [p_s, (p_s[0] + (456 - p_s[1]), 456), (RIGHT_LINE_END, 456)]),
            (552, "T_Input_PS_Square", tr("INTERACT", "INTERAGISCI"),
             [p_w, (p_w[0] + (552 - p_w[1]), 552), (RIGHT_LINE_END, 552)]),
            (648, "T_Input_Pad_RStick", tr("LOOK", "VISUALE"),
             [p_rs, (p_rs[0] + (648 - p_rs[1]), 648), (RIGHT_LINE_END, 648)]),
        ]

    leaders_a = render_leaders_aa([pts for _, _, _, pts in left_items + right_items])
    alpha = Image.composite(Image.new("L", (W, H), 255), alpha, leaders_a)

    d = ImageDraw.Draw(alpha)
    for ty, _, label, _ in left_items:
        font = ImageFont.truetype(FONT_PATH, FONT_PX)
        while font.getbbox(label)[2] - font.getbbox(label)[0] > LEFT_TEXT_RIGHT - 16:
            font = ImageFont.truetype(FONT_PATH, font.size - 2)
        bbox = font.getbbox(label)
        tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
        d.text((LEFT_TEXT_RIGHT - tw - bbox[0], ty - th / 2 - bbox[1]), label, font=font, fill=255)

    for ty, _, label, _ in right_items:
        font = ImageFont.truetype(FONT_PATH, FONT_PX)
        while font.getbbox(label)[2] - font.getbbox(label)[0] > (W - 16) - RIGHT_TEXT_LEFT:
            font = ImageFont.truetype(FONT_PATH, font.size - 2)
        bbox = font.getbbox(label)
        th = bbox[3] - bbox[1]
        d.text((RIGHT_TEXT_LEFT - bbox[0], ty - th / 2 - bbox[1]), label, font=font, fill=255)

    for ty, icon_name, _, _ in left_items:
        alpha = paste_icon_alpha(alpha, icon_name, LEFT_ICON_CX, ty)
    for ty, icon_name, _, _ in right_items:
        alpha = paste_icon_alpha(alpha, icon_name, RIGHT_ICON_CX, ty)

    out = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def save_with_meta(img, name, meta_tpl):
    os.makedirs(ICONS_DIR, exist_ok=True)
    png_path = os.path.join(ICONS_DIR, name + ".png")
    img.save(png_path)
    meta_path = png_path + ".meta"
    if not os.path.exists(meta_path):
        guid = hashlib.md5(("Deeplonauts.PadMap." + name).encode("utf-8")).hexdigest()
        lines = meta_tpl.splitlines()
        lines[1] = "guid: " + guid
        with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")


def main():
    meta_tpl = open(META_SRC, encoding="utf-8").read()
    variants = [
        ("T_PadMap_Xbox_EN", False, False),
        ("T_PadMap_Xbox_IT", False, True),
        ("T_PadMap_PS_EN", True, False),
        ("T_PadMap_PS_IT", True, True),
    ]
    for name, is_ps, is_it in variants:
        im = build_diagram(is_ps, is_it)
        save_with_meta(im, name, meta_tpl)
        assert im.size == (W, H) and im.getextrema()[3][1] >= 250, name
    print("OK: 4 diagrammi controller v2 generati in", ICONS_DIR)


if __name__ == "__main__":
    main()
