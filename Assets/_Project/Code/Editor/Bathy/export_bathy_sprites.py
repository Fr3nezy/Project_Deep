"""Esporta gli sprite dello schermo di BATHY dal mockup approvato (vault, UI/Mockup-BATHY.html).

Riusa le funzioni di disegno del mockup (eyesSVG, mouthSVG, ...) e salva PNG bianchi
con il bagliore già dentro: in Unity li colora Image.color. L'interno scuro di bocche e
capsula resta #050402, così copre ciò che sta sotto anche dopo la tinta.

Uso: python export_bathy_sprites.py [mockup.html] [cartella_png]
"""
import sys
from pathlib import Path
from playwright.sync_api import sync_playwright

MOCKUP = Path(sys.argv[1] if len(sys.argv) > 1 else
              r"Z:\_VAULTS\NEXUS\Progetti\OpenProjects\Unity\Deeplonauts\UI\Mockup-BATHY.html")
OUT = Path(sys.argv[2] if len(sys.argv) > 2 else
           Path(__file__).resolve().parents[3] / "Assets/Textures/UI/Bathy")

# Ogni sprite: (nome, viewBox, larghezza e altezza a schermo nel mockup in px, corpo SVG in JS).
# Il corpo è un'espressione JS valutata nella pagina del mockup.
G = '`<g fill="none" stroke="#FF9A1A" stroke-width="11" stroke-linejoin="miter" stroke-linecap="butt">${%s}</g>`'
FACE = ("0 0 200 200", 320, 320)
MOODS = {  # stato: (occhi, bocca come in STATES del mockup)
    "Standby": ("closed", '["curve",138,0,26]'),
    "Neutral": ("bars", '["curve",130,10,30]'),
    "Proud": ("caret", '["grin"]'),
    "Surprised": ("wide", '["o"]'),
    "Computing": ("scan_boxes", '["curve",140,0,22]'),
    "Tense": ("bars", '["grin",1]'),
    "Worried": ("dots", '["curve",146,-8,26]'),
    "Scared": ("rings_frame", '["wave"]'),
    "Affection": ("hearts", '["curve",136,8,18]'),
    "Broken": ("x", '["curve",140,0,28]'),
}
EYES = {e: f'eyesSVG("{e}",0,0)' for e in ("closed", "bars", "caret", "wide", "dots", "x", "hearts")}
EYES["blink"] = 'eyesSVG("bars",0,1)'
EYES["scan_boxes"] = '`<rect x="64" y="86" width="32" height="18"/><rect x="104" y="86" width="32" height="18"/>`'
EYES["rings_frame"] = '`<circle cx="80" cy="96" r="15" stroke-width="8"/><circle cx="120" cy="96" r="15" stroke-width="8"/>`'

SPRITES = [("Face_Frame", *FACE, G % '`<path d="${HEX}" fill="url(#dots)"/><path d="M30 116L64 56H136L170 116" stroke-width="5" opacity=".55"/>`')]
SPRITES += [(f"Face_Eyes_{e}", *FACE, G % js) for e, js in EYES.items()]
SPRITES += [
    ("Face_Pupils_Scan", *FACE, G % '`<rect class="fill" stroke="none" x="76" y="90" width="8" height="10"/><rect class="fill" stroke="none" x="116" y="90" width="8" height="10"/>`'),
    ("Face_Pupils_Rings", *FACE, G % '`<circle class="fill" stroke="none" cx="80" cy="96" r="4.5"/><circle class="fill" stroke="none" cx="120" cy="96" r="4.5"/>`'),
    ("Face_Brows_Worry", *FACE, G % '`<path d="M62 80L90 70M138 80L110 70" stroke-width="7"/>`'),
    ("Face_Brows_Fear", *FACE, G % '`<path d="M60 72L90 60M140 72L110 60" stroke-width="7"/>`'),
    ("Face_Sweat", *FACE, G % '`<path d="M152 62L160 76A9 9 0 1 1 144 76Z" stroke-width="5"/>`'),
]
SPRITES += [(f"Face_Dot_{i}", *FACE, G % f'`<rect class="fill" stroke="none" x="{84 + i * 13}" y="160" width="7" height="7"/>`') for i in range(3)]
for mood, (_, mouth) in MOODS.items():
    for k, o in enumerate((0, 0.5, 1)):
        SPRITES.append((f"Face_Mouth_{mood}_{k}", *FACE, G % f"mouthSVG({mouth},{o})"))

RADAR = ("0 0 200 200", 216, 216)
R = '`<g fill="none" stroke="#FF9A1A">${%s}</g>`'
SPRITES += [
    ("Radar_Frame", *RADAR, R % ('`<rect x="4" y="4" width="192" height="192" stroke-width="5"/><rect class="fill" x="178" y="12" width="8" height="8" stroke="none"/>`'
                                 '+[25,50,75,100,125,150,175].map(g=>`<path d="M${g} 8V192M8 ${g}H192" stroke-width="1" opacity=".18"/>`).join("")'
                                 '+[30,60].map(h=>`<rect x="${100-h}" y="${100-h}" width="${2*h}" height="${2*h}" stroke-width="2.5" opacity=".5"/>`).join("")'
                                 '+`<path d="M100 8V192M8 100H192" stroke-width="2" opacity=".45"/><path d="M108 100L104 107H96L92 100L96 93H104Z" class="fill" stroke="none"/>`')),
    # Scia di scansione verso l'alto, coda in senso antiorario: 300 x 300 centrato sul radar, Unity la ruota.
    ("Radar_Sweep", "-50 -50 300 300", 324, 324, R % 'Array.from({length:14},(_,i)=>{const a=-i*3*Math.PI/180;return `<path d="M100 100L${100+130*Math.sin(a)} ${100-130*Math.cos(a)}" stroke-width="5" opacity="${(1-i/14)*.7}"/>`}).join("")'),
    ("Radar_Blip", *RADAR, R % '`<circle class="fill" cx="100" cy="100" r="7" stroke="none"/>`'),
    ("Radar_Ring", *RADAR, R % '`<circle cx="100" cy="100" r="14" stroke-width="3"/>`'),
]

DEPTH = ("0 0 90 380", 103, 436)
D = '`<g stroke="#FF9A1A" fill="none">${%s}</g>`'
YS = "(14+338*1200/2000)"
SPRITES += [
    ("Depth_Column", *DEPTH, D % ('`<path d="M45 14V352" stroke-width="4"/>`'
                                  '+[0,250,500,750,1000,1250,1500,1750,2000].map(v=>`<path d="M${v%500?38:32} ${14+338*v/2000}H45" stroke-width="3" opacity=".7"/>`).join("")'
                                  f'+`<path d="M60 ${{{YS}}}L56 ${{{YS}+7}}H48L44 ${{{YS}}}L48 ${{{YS}-7}}H56Z" transform="translate(12 0)" stroke-width="3"/><path d="M45 ${{{YS}}}H56" stroke-width="2" stroke-dasharray="3 3"/>`'
                                  '+`<path d="M10 352H82" stroke-width="5"/>`+[12,21,30,39,48,57,66,75].map(x=>`<path d="M${x} 364L${x+8} 355" stroke-width="2.5" opacity=".7"/>`).join("")')),
    # Tratteggio del cavo già percorso: tutta la colonna, Unity lo taglia con fillAmount dall'alto.
    ("Depth_Trail", *DEPTH, D % '`<path d="M45 14V352" stroke-width="4" stroke-dasharray="2 5" opacity=".9"/>`'),
    # Capsula e frecce disegnate a profondità 0 (y 14): Unity le sposta in basso.
    ("Depth_Capsule", *DEPTH, D % '`<rect x="33" y="3" width="24" height="22" rx="8" class="fillf" stroke-width="5"/><path d="M45 3V-6" stroke-width="3"/>`'),
] + [(f"Depth_Arrow_{i}", *DEPTH, D % f'`<path d="M64 {6 + i * 9}L71 {12 + i * 9}L78 {6 + i * 9}" stroke-width="3.5"/>`') for i in range(3)]

CABLES = ("0 0 200 72", 216, 78)
C = '`<g stroke="#FF9A1A" fill="none" stroke-linecap="butt">${%s}</g>`'
XS = (32, 78, 124, 172)
SPRITES.append(("Cables_Frame", *CABLES, C % ("`" + "".join(f'<path d="M{x - 9} 8H{x + 9}" stroke-width="6"/>' for x in XS) + '<path d="M150 4V70" stroke-width="2" opacity=".35"/>`')))
for i, x in enumerate(XS):
    w, dash = (5, ' stroke-dasharray="9 5"') if i == 3 else (10, "")
    SPRITES.append((f"Cables_Intact_{i}", *CABLES, C % f'`<path d="M{x} 11V66" stroke-width="{w}"{dash}/>`'))
    SPRITES.append((f"Cables_Cut_{i}", *CABLES, C % f'`<path d="M{x} 11V28L{x + 6} 34M{x - 6} 44L{x} 50V66" stroke-width="{w}" opacity=".3"/>`'))

PAD = 12  # margine in px a schermo: il bagliore non si taglia sul bordo del viewBox


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    with sync_playwright() as p:
        # Chrome di sistema: niente download di Chromium.
        page = p.chromium.launch(channel="chrome").new_page(device_scale_factor=2)
        page.goto(MOCKUP.as_uri())
        page.wait_for_function("typeof eyesSVG === 'function'")
        for name, vb, w, h, body in SPRITES:
            svg = page.evaluate(f"(()=>{{let s={body};return s.replaceAll('class=\"fillf\"','fill=\"#050402\"').replaceAll('class=\"fill\"','fill=\"#FF9A1A\"').replaceAll('#FF9A1A','#FFFFFF')}})()")
            x, y, vw, vh = map(float, vb.split())
            k = w / vw  # px a schermo per unità del viewBox
            p_ = PAD / k
            html = (f'<html><body style="margin:0;background:transparent">'
                    f'<svg id="s" width="{w + 2 * PAD}" height="{h + 2 * PAD}" viewBox="{x - p_} {y - p_} {vw + 2 * p_} {vh + 2 * p_}" '
                    f'style="display:block;filter:drop-shadow(0 0 5px rgba(255,255,255,.55))">'
                    f'<defs><pattern id="dots" width="7" height="7" patternUnits="userSpaceOnUse"><circle cx="3.5" cy="3.5" r="1.3" fill="#FFFFFF" opacity=".22"/></pattern></defs>'
                    f'{svg}</svg></body></html>')
            page.set_content(html)
            page.locator("#s").screenshot(path=str(OUT / f"T_Bathy_{name}.png"), omit_background=True)
        print(f"{len(SPRITES)} sprite in {OUT} (margine {PAD} px per lato a schermo)")


if __name__ == "__main__":
    main()
