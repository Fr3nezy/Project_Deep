# Coral — organismi sessili procedurali (corallo bambù, spugna di vetro, penne di mare, tubicoli, crinoidi, ceriantus)
Ultima verifica: 2026-12-03

## Scopo e confini
Organismi sessili del pool M1, pronti da scatterare sul fondale: corallo bambù (famiglia Isididae), spugna di vetro tubolare a reticolo (Hexactinellida) toppe di penne di mare (Pennatulacea: penne piumate tipo *Pennatula* e fruste tipo *Funiculina*) e cespugli di vermi tubicoli (dal 2026-11-28, il nascondiglio dei viperfish nella Z2) e la flora della Z3 Lizardfish (dal 2026-12-01, bozza): crinoidi peduncolati (gigli di mare, Isocrinida) sulla roccia e ceriantus (anemoni tubicoli, Ceriantharia) sul fango, ognuno in tre varianti con LOD (i tubicoli in cinque varianti da nascondiglio più tre basse decorative). Copre lo shader condiviso `Deeplonauts/Coral`, i materiali, i modelli importati, i prefab, il componente `SeaPenTouchGlow` che fa accendere le penne di mare dove passa il sub e le fa scansare dai suoi piedi, e il componente `TubeWormDisturbance` che fa ritirare i pennacchi dei tubicoli quando passano il sub o le creature. Il piazzamento dei tubicoli in mappa sta in [Scatter.md](Scatter.md), il loro ruolo di nascondiglio in [Creatures.md](Creatures.md) (`ShelterVolume`).

Non coperto: la generazione in Blender, che sta fuori dal repository (vedi *Estensione del sistema*); lo scatter in scena (task M1 successiva, vedi [EnvironmentShading.md](EnvironmentShading.md) per Polybrush); il post-processing (vedi [Rendering.md](Rendering.md)).

Stato: **implementato**; **verificato** con cluster temporanei in `SCN_Gameplay` sotto `PostFX_Style_Analog` (vedi Verifica). Coralli scatterati nel canyon di `SCN_Gameplay` (commit `46d0d40`). Penne di mare **implementate** e **verificate** con toppe temporanee in `SCN_Gameplay` (2026-10-11); scatterate da Manu con Polybrush sulla piana fangosa (109 toppe, commit `66dba22`). Bioluminescenza delle penne al passaggio del sub **implementata**, solo visiva, **verificata** nello shader con punti di tocco simulati, **non verificata in Play**. **Pianificato**: ruolo nel gameplay della bioluminescenza delle penne (allarme per le creature o conforto contro il buio: due ipotesi in roadmap, M4/M7), texture del ramo da Painter, collare a rete dell'apertura delle spugne.

Crinoidi e ceriantus (2026-12-01): **bozza implementata** (generatori, LOD, FBX, materiali, prefab), **non verificata in scena Unity** (solo render Workbench in Blender). Dal 2026-12-03 hanno gli strati `SCT_Crinoids` e `SCT_Ceriantus` con maschere da dipingere in `MapBlocking.blend` ([Scatter.md](Scatter.md)), ancora vuote. **Pianificato** (dopo l'alpha): ritrazione dei ceriantus al **rumore** invece che al passaggio, ondeggiamento dei crinoidi al passaggio dell'anello del ping ([Flusso-Slice] nel vault, Z3).

## File e componenti
- `Assets/_Project/Rendering/Shaders/Coral.shader`: shader `Deeplonauts/Coral` (URP, scritto a mano).
- `Assets/_Project/Code/Environment/SeaPenTouchGlow.cs`: componente sul `PlayerCapsule` del prefab `Player`, pubblica i punti di tocco per la bioluminescenza e la posizione dei piedi per lo spostamento. Dal 2026-10-13 invoca anche l'evento `Touched(Vector3)` a ogni nuovo punto: lo ascolta `DiverStimulusSource` per trasformare la scia del prato in uno stimolo di luce per le creature ([Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md)).
- `Assets/_Project/Code/Environment/TubeWormDisturbance.cs` (2026-11-28): componente sul `PlayerCapsule` del prefab `Player`, pubblica i punti di disturbo (sub e creature vicine ai cespugli) per la ritrazione dei pennacchi. Solo visivo.
- `Assets/_Project/Materials/Environment/Organisms/BambooFan/`:
  - `SM_BambooFan_A.fbx`, `SM_BambooFan_B.fbx`, `SM_BambooFan_C.fbx`: modelli, ognuno con `MSH_BambooFan_<X>_LOD0/1/2`;
  - `M_BambooFan_Branch.mat`, `M_BambooFan_Polyp.mat`: materiali;
  - `T_BambooPolyp_Albedo.png` (RGBA, sRGB), `T_BambooPolyp_Normal.png` (Normal Map), `T_BambooPolyp_Mask.png` (lineare, R = glow): atlante 2×2 dei polipi, 1024².
- `Assets/_Project/Materials/Environment/Organisms/GlassSponge/`:
  - `SM_GlassSponge_A.fbx`, `SM_GlassSponge_B.fbx`, `SM_GlassSponge_C.fbx`: modelli, ognuno con `MSH_GlassSponge_<X>_LOD0/1/2`;
  - `M_GlassSponge.mat`: materiale;
  - `T_GlassSponge_Albedo.png` (sRGB), `T_GlassSponge_Normal.png` (Normal Map), `T_GlassSponge_Mask.png` (lineare, G = profondità dei fori, B = barrette di silice): reticolo a nido d'ape tileabile, 1024², 12 × 12 celle con barrette spesse (devono reggere il pixel filter) con jitter forte, celle allungate lungo il tubo e distorsione del dominio a frequenze intere (resta tileabile).
- `Assets/_Project/Materials/Environment/Organisms/SeaPen/`:
  - `SM_SeaPen_A.fbx`, `SM_SeaPen_B.fbx`, `SM_SeaPen_C.fbx`: modelli, ognuno con `MSH_SeaPen_<X>_LOD0/1/2`;
  - `M_SeaPen.mat`: materiale;
  - `T_SeaPen_Albedo.png` (RGBA, sRGB, alpha = copertura), `T_SeaPen_Normal.png` (Normal Map), `T_SeaPen_Mask.png` (lineare, R = intensità della bioluminescenza, G = 1 sulle fruste): atlante 1024 × 2048 disegnato da script (vedi *Componenti*).
- `Assets/_Project/Materials/Environment/Organisms/TubeWorm/` (2026-11-28):
  - `SM_TubeWorm_A.fbx` … `SM_TubeWorm_E.fbx` (nascondigli) e `SM_TubeWormLow_A.fbx` … `SM_TubeWormLow_C.fbx` (bassi, decorativi): modelli, ognuno con `MSH_<nome>_LOD0/1/2`;
  - `M_TubeWorm.mat`: materiale;
  - `T_TubeWorm_Albedo.png` (RGBA, sRGB), `T_TubeWorm_Normal.png` (Normal Map), copiati da `Desktop\Deeplonauts\Painter\MTL_TubeWorm\`; nessuna maschera.
- `Assets/_Project/Materials/Environment/Organisms/Crinoid/` (2026-12-01):
  - `SM_Crinoid_A.fbx`, `SM_Crinoid_B.fbx`, `SM_Crinoid_C.fbx`: modelli, ognuno con `MSH_Crinoid_<X>_LOD0/1/2`;
  - `M_Crinoid.mat`: materiale;
  - `T_Z3Flora_Albedo.png` (RGBA, sRGB, alpha = copertura), `T_Z3Flora_Normal.png` (Normal Map): atlante 1024² condiviso con i ceriantus, disegnato da `Desktop\Deeplonauts\Painter\MTL_Z3Flora\z3flora_atlas.py`;
  - `T_Z3Flora_Mask.png` (2026-12-03, lineare, sRGB spento, stesso script): maschera della bioluminescenza. R = bagliore fisso (punte delle braccia dei crinoidi da V 0.55, anelli dei tentacoli dei ceriantus crescenti verso la punta), B = impulso che sale lungo l'elemento (tutta la piuma dei crinoidi, rachide più forte; tutto il tentacolo dei ceriantus), G = 0 (in questo shader G pilota trasmissione e secondo colore del touch glow).
- `Assets/_Project/Materials/Environment/Organisms/Ceriantus/` (2026-12-01):
  - `SM_Ceriantus_A.fbx`, `SM_Ceriantus_B.fbx`, `SM_Ceriantus_C.fbx`: modelli, ognuno con `MSH_Ceriantus_<X>_LOD0/1/2`;
  - `M_Ceriantus.mat`: materiale (usa l'atlante in `Crinoid/`).
- `Assets/_Project/Prefabs/Organisms/SM_Crinoid_A.prefab`, `_B.prefab`, `_C.prefab`, `SM_Ceriantus_A.prefab`, `_B.prefab`, `_C.prefab` (2026-12-01).
- `Assets/_Project/Prefabs/Organisms/SM_BambooFan_A.prefab`, `_B.prefab`, `_C.prefab`, `SM_GlassSponge_A.prefab`, `_B.prefab`, `_C.prefab`, `SM_SeaPen_A.prefab`, `_B.prefab`, `_C.prefab`, `SM_TubeWorm_A.prefab` … `_E.prefab`, `SM_TubeWormLow_A.prefab`, `_B.prefab`, `_C.prefab`.

## Dipendenze e flusso dati
1. Blender (`GN_BambooFan_Gen` → `GN_BambooFan_Skin`) esporta una mesh per LOD con due submesh: tubi dei rami e card a X dei polipi.
2. Canali che lo shader legge dalla mesh:
   - UV0: per i rami coordinate in metri (U = circonferenza, V = lunghezza), per i polipi coordinate nell'atlante;
   - UV1.x: fase dei nodi del bambù, che cresce di 1 a ogni nodo (un nodo ogni 1.6 diametri, mai più fitti di 18 mm);
   - colore di vertice R: spessore del ramo (1 = raggio 15 mm o più, salvato in sRGB), solo sui rami;
   - posizione in object space: Y = altezza, base della colonia a Y = 0.
3. Spugna: Blender (`GN_GlassSponge_Gen` → `GN_GlassSponge_Skin`) esporta una mesh per LOD con una sola submesh. UV0: U ripete la texture un numero intero di volte attorno a ogni tubo (`Tiles Around` = 1, cioè 12 celle per giro e celle di circa 3 cm: a 3 ripetizioni le celle da 9 mm diventavano rumore sotto `PostFX_Style_Analog`; niente cucitura), V nella stessa misura di cella lungo il tubo; ogni tubo ha un offset casuale e una torsione a spirale (`Twist` 0.25), così due tubi non mostrano lo stesso disegno. UV1.x = numero casuale per tubo (`UV_Tube`), usato per sfasare gli impulsi del glow. Niente colore di vertice.
4. Penne di mare: Blender (`GN_SeaPen_Gen` → `GN_SeaPen_Skin`) esporta una mesh per LOD con una sola submesh, che contiene tre tipi di elemento: tubi degli steli veri (tutte le penne piumate e le fruste più alte di 30 cm), card piatte del ciuffo delle penne piumate (nel piano della piuma) e ciuffi di fruste basse come due card incrociate a X. UV0 = coordinate nell'atlante; UV1.x = numero casuale per stelo o ciuffo (fase dell'ondeggiamento), UV1.y = posizione lungo l'elemento (0 radice, 1 punta). Niente colore di vertice. Le mesh sono dritte: l'inclinazione con la corrente la aggiunge lo shader, così resta coerente con qualunque rotazione delle istanze.
5. Il `ModelImporter` crea da solo il `LODGroup` grazie ai suffissi `_LOD0/1/2`; i prefab lo tarano.
6. Tubicoli: `GN_TubeWorm_Skin` esporta anche UV2 (`UV_Anchor`) e UV3 (`UV_Plume`): UV2 = (x, y) e UV3.x = z, in object space Blender, del punto di ritiro del pennacchio (2.5 cm dentro il tubo sotto la base del pennacchio); UV3.y = 1 sui vertici del pennacchio, 0 sul tubo. Dopo l'import in Unity l'ancora in object space è (UV2.x, UV3.x, UV2.y). UV1.x resta il numero casuale per tubo.
7. Ritrazione dei tubicoli: `TubeWormDisturbance` (sul `PlayerCapsule`) pubblica fino a 32 punti di disturbo (`_TubeWormPoints`, xyz = posizione, w = inizio), il loro raggio (`_TubeWormRadii`), l'ultimo istante in cui la sorgente era ancora lì (`_TubeWormEnds`), il numero di slot (`_TubeWormCount`) e l'ora (`_TubeWormTime`). I materiali con `_CORAL_RETRACT` spostano i vertici del pennacchio sull'ancora.
8. Bioluminescenza e spostamento: `SeaPenTouchGlow` (sul `PlayerCapsule`) registra un punto ogni `stampSpacing` metri percorsi in orizzontale, spostato di `lookAhead` metri avanti nella direzione di marcia, e pubblica come globali degli shader gli ultimi 12 punti (`_SeaPenTouchPoints`, xyz = posizione, w = `Time.time`), il loro numero (`_SeaPenTouchCount`), l'ora corrente (`_SeaPenTouchTime`) e la posizione attuale dei piedi (`_SeaPenPlayer`, w = 1 finché il componente è attivo). I materiali con `_CORAL_TOUCH_GLOW` calcolano da lì le onde di luce per pixel, quelli con `_PushStrength` > 0 piegano i vertici via dai piedi. Nessun collider: conta solo la distanza.

```mermaid
flowchart LR
    Gen[GN_BambooFan_Gen] --> Skin[GN_BambooFan_Skin]
    Skin -->|FBX: UV0, UV1 fase nodi, colore R spessore| Model[SM_BambooFan_X.fbx]
    Model --> Prefab[SM_BambooFan_X.prefab + LODGroup]
    Atlas[T_BambooPolyp_*] --> Polyp[M_BambooFan_Polyp]
    Shader[Deeplonauts/Coral] --> Branch[M_BambooFan_Branch]
    Shader --> Polyp
    Branch --> Prefab
    Polyp --> Prefab
```

## Componenti

### Shader `Deeplonauts/Coral`
- Responsabilità: superficie lit URP con due modalità.
  - Ramo (`_CORAL_BRANCH`): albedo = `_BaseMap` × `_BaseColor` × gradiente da `_BottomColor` a `_TopColor` sull'altezza in object space, più le bande dei nodi calcolate per pixel da `frac(UV1.x)`. Le bande si attenuano sui rametti sottili in base al colore di vertice R.
  - Polipo (`_ALPHATEST_ON`): atlante con alpha clip, doppia faccia con normale ribaltata sul retro.
  - Entrambe: normal map opzionale, emissione = `_GlowColor` × `_GlowStrength` × `_MaskMap.r`, ondeggiamento con la corrente, bordo luminoso opzionale (`_RimStrength`), tinta delle facce posteriori (`_BackfaceTint`) glow del reticolo (maschera B: base costante più un impulso che risale lungo UV0.y con fronte netto e coda esponenziale; fase per istanza dalla posizione mondo e per tubo da UV1.x) e modalità traslucida (`_CORAL_TRANSLUCENT`: colore finale = mescola tra lo sfondo della Opaque Texture, con rifrazione e finta parete interna, e il colore illuminato, in base a opacità per angolo e maschera G dei fori). Aggiunti il 2026-10-11 per la spugna, con default neutri.
- Ondeggiamento: spostamento in world space lungo `_SwayDirection` pari a (Y / `_SwayHeight`)² × (`_SwayAmount` × oscillazione + `_SwayLean`). L'oscillazione è la somma di due seni a `_SwayFrequency` e 2.3×. La fase dipende dalla posizione mondo dell'oggetto, quindi istanze diverse non si muovono all'unisono; a questa si sommano UV1.x × `_SwayPhaseUV1` giri (fase per elemento, per mesh che contengono molti steli) e un'onda che avanza lungo la corrente (posizione mondo del vertice proiettata su `_SwayDirection` × `_SwayWave`). `_SwayLean`, `_SwayPhaseUV1` e `_SwayWave` sono stati aggiunti il 2026-10-11 per le penne di mare con default 0, che lasciano invariati gli altri materiali (sul corallo UV1.x è la fase dei nodi e non deve entrare nell'ondeggiamento). Lo stesso spostamento è applicato in tutti i pass, che per questo leggono anche UV1, così ombre e profondità restano allineate.
- Bioluminescenza al tocco (`_CORAL_TOUCH_GLOW`, aggiunta il 2026-10-11 per le penne di mare, spenta di default): per ogni punto di tocco ancora vivo parte un fronte d'onda che si allarga a `_TouchSpeed` (gaussiana larga `_TouchWidth`), con una luce residua `_TouchAfterglow` dietro il fronte; il tutto svanisce in `_TouchLifetime` (al quadrato), si spegne oltre `_TouchRadius` e a più di 1–1.5 m di dislivello dal punto. UV1.x ritarda il fronte di `_TouchJitter` metri per elemento e sfasa uno sfarfallio a `_TouchFlicker`, così la luce salta da stelo a stelo. Fra i punti vale il massimo, non la somma. Emissione = colore × livello × maschera R × onda × `_TouchGlowStrength`. Il colore in punta è `_TouchGlowColor` dove la maschera G vale 0 e `_TouchGlowColor2` dove vale 1; scendendo verso la radice (UV1.y da 1 a 0) sfuma verso `_TouchGlowBaseColor` e il livello scende a `_TouchBaseLevel`, in proporzione a `_TouchGradient` (0 = colore e livello uniformi). Solo nel pass `ForwardLit`. Senza `SeaPenTouchGlow` attivo il numero di punti è 0 e non si accende niente.
- Spostamento dal sub (`_PushStrength`, aggiunto il 2026-10-11 per le penne di mare, 0 di default): nel calcolo dell'ondeggiamento si somma uno spostamento orizzontale che allontana ogni vertice dai piedi del sub (`_SeaPenPlayer`), pieno entro il 30% di `_PushRadius` e nullo oltre, con lo stesso peso (Y / `_SwayHeight`)² dell'ondeggiamento (radici ferme) e solo entro 1–1.5 m di dislivello. Vale in tutti i pass, quindi anche ombre e profondità seguono. Lo spostamento orizzontale totale (ondeggiamento, inclinazione e spostamento) abbassa anche il vertice di |offset|² / (2 × Y in object space), così lo stelo si piega ad arco invece di allungarsi: vale per tutti i materiali, ma con l'ondeggiamento di corallo e spugna (3–5 cm) l'abbassamento è sotto il millimetro.
- Ritrazione (`_CORAL_RETRACT`, 2026-11-28, per i tubicoli, spenta di default): solo i vertici con UV3.y ≥ 0.5 (pennacchi) si muovono, interpolati verso l'ancora (UV2.x, UV3.x, UV2.y) in object space, quindi un pennacchio chiuso diventa un punto dentro il tubo. Per ogni punto di disturbo entro il suo raggio dall'ancora (in world space): ritardo = distanza / `_RetractFront` + UV1.x × `_RetractJitter`; chiusura in `_RetractClose` secondi dall'inizio del punto più il ritardo; riapertura (smoothstep) in `_RetractOpen` secondi a partire da `_RetractHold` secondi dopo la fine del punto (`_TubeWormEnds`) più il ritardo. Fra i punti vale il massimo. In più un respiro a riposo: una frazione `_RetractIdle` dei tubi (scelta da UV1.x) si chiude di scatto e si riapre in circa 5 s, con periodo di circa 17 s; usa `_Time`, quindi si vede anche in Editor. Applicata prima dell'ondeggiamento, in tutti i pass.
- Spostamento in altezza (`_PushReach`, 2026-11-28): lo spostamento dal sub agisce fino a `_PushReach` metri sopra i piedi invece di 1–1.5 m; 0 = comportamento di prima (penne di mare). Serve ai tubicoli alti 2–3 m.
- Gambi verticali sul pendio (`_SlopeConform`, 2026-11-28, implementato e misurato, non visto a schermo): le penne sono ciuffi larghi ~1.3 m con l'origine a terra; su un pendio i gambi ai bordi restavano sospesi. Lo scatter ora inclina l'istanza al piano del terreno sotto l'impronta (`Raggio impronta` in [Scatter.md](Scatter.md)) e lo shader rimette i gambi in verticale. Vedi `CoralObjectToWorld` / `CoralObjectToWorldNormal`.
- Sgombero tubicoli (`_PushClear`, 2026-11-28, implementato, non verificato a schermo): ogni tubo entro `_PushClear` metri dai piedi viene spostato intero fuori dal raggio, ginocchio morbido (tubo al centro finisce a `_PushClear`, il più vicino a 0.75×). Direzione presa dall'ancora del tubo (UV2.x, UV3.x, UV2.y) così un tubo attraversato non si apre in due; radice ferma per i primi `_PushClear`×0.6 m; abbassamento ad arco limitato a metà altezza del vertice. Sostituisce la spinta classica solo dove è più forte. 0 = spento (penne di mare invariate). Motivo: con il peso h² la spinta a 0.45 dava ~19 cm all'altezza degli occhi e la camera compenetrava i tubi.
- Pass: `ForwardLit` (luce principale e aggiuntive, ombre, SSAO, nebbia, cookie, LOD cross-fade), `ShadowCaster`, `DepthOnly`, `DepthNormals` (questi tre con alpha clip quando attivo). Compatibile con SRP Batcher e GPU instancing.
- Proprietà:

| Proprietà | Tipo | Default | Significato |
|---|---|---|---|
| `_BaseMap` | 2D | white | Albedo (atlante per i polipi, tileabile per i rami) |
| `_BaseColor` | Color | (1,1,1,1) | Tinta e moltiplicatore dell'alpha |
| `_BumpMap` / `_BumpScale` | 2D / Float | bump / 1 | Normal map |
| `_MaskMap` | 2D | black | R = intensità del glow |
| `_Smoothness` | Range 0–1 | 0.25 | Lucidità |
| `_TexScale` | Float | 1 | Moltiplicatore di UV0 (per i rami: ripetizioni per metro) |
| `_Cull` | Enum CullMode | 2 (Back) | 0 sui polipi (doppia faccia) |
| `_AlphaClip` | Toggle `_ALPHATEST_ON` | 0 | Attiva l'alpha clip |
| `_Cutoff` | Range 0–1 | 0.5 | Soglia dell'alpha |
| `_Branch` | Toggle `_CORAL_BRANCH` | 0 | Modalità ramo |
| `_BottomColor` / `_TopColor` | Color | (0.70,0.64,0.50) / (0.92,0.90,0.84) | Gradiente in altezza |
| `_GradientHeight` | Float | 1 | Altezza (m) a cui si arriva a `_TopColor` |
| `_NodeColor` | Color | (0.16,0.09,0.08) | Colore delle bande |
| `_NodeWidth` / `_NodeSoftness` | Range | 0.05 / 0.02 | Mezza larghezza della banda e sfumatura, in fase |
| `_NodeFadeMin` / `_NodeFadeMax` | Range 0–1 | 0.25 / 0.58 | Colore R (sRGB) a cui le bande sono spente / piene: circa 0.75 e 4.5 mm di raggio |
| `_GlowColor` | HDR Color | (0.25,0.85,1) | Colore del glow |
| `_GlowStrength` | Range 0–4 | 0.15 | Intensità del glow |
| `_LatticeGlowColor` | HDR Color | (0.55,0.85,1) | Colore del glow del reticolo (maschera B) |
| `_LatticeGlow` | Range 0–2 | 0 | Glow costante sulle barrette |
| `_PulseStrength` | Range 0–4 | 0 | Intensità dell'impulso che risale il tubo |
| `_PulseSpeed` | Float | 0.3 | Velocità dell'impulso, in unità di UV0.y al secondo |
| `_PulseSpacing` | Float | 3 | Distanza fra due impulsi, in UV0.y |
| `_PulseTail` | Range 0.01–1 | 0.15 | Lunghezza della coda, in frazione di `_PulseSpacing` |
| `_RimColor` | Color | (0.85,0.95,1) | Colore del bordo luminoso |
| `_RimStrength` | Range 0–4 | 0 | Intensità del bordo, moltiplicata per quanto il pixel è già illuminato (al buio resta spento) |
| `_RimPower` | Range 0.5–8 | 3 | Strettezza del bordo (Fresnel) |
| `_BackfaceTint` | Color | (1,1,1) | Moltiplica l'albedo delle facce posteriori (interni dei tubi visti dall'apertura) |
| `_Translucent` | Toggle `_CORAL_TRANSLUCENT` | 0 | Parete sottile traslucida: richiede coda Transparent (3000) e la Opaque Texture di URP (attiva in `PC_RPAsset`) |
| `_OpacityFacing` / `_OpacityGrazing` | Range 0–1 | 0.55 / 0.95 | Opacità della parete vista di fronte / di taglio |
| `_HoleTransmission` | Range 0–1 | 0.6 | Quanto i fori (maschera G) lasciano passare lo sfondo |
| `_TransmissionTint` | Color | (0.85,0.92,1) | Tinta dello sfondo visto attraverso |
| `_Refraction` | Range 0–0.1 | 0.02 | Spostamento dello sfondo dato dalla normal map (in UV di schermo) |
| `_InteriorFill` | Range 0–1 | 0.55 | Finta parete interna dietro i fori: la Opaque Texture non contiene l'oggetto stesso, quindi senza questo si vedrebbe il fondale invece del retro del tubo |
| `_SwayDirection` | Vector | (1,0,0,0) | Direzione della corrente in world space; (0,0,0) spegne l'ondeggiamento |
| `_SwayAmount` | Range 0–0.3 | 0.03 | Spostamento (m) alla quota `_SwayHeight` |
| `_SwayFrequency` | Range 0–2 | 0.2 | Frequenza principale (Hz) |
| `_SwayHeight` | Float | 1 | Quota (m) di normalizzazione dell'ondeggiamento |
| `_SwayLean` | Range 0–0.5 | 0 | Inclinazione statica lungo la corrente: spostamento (m) alla quota `_SwayHeight`, con lo stesso profilo quadratico |
| `_SwayPhaseUV1` | Range 0–1 | 0 | Giri di fase aggiunti per ogni unità di UV1.x; 0 = spento |
| `_SwayWave` | Range 0–10 | 0 | Onda lungo la corrente, in radianti per metro; 0 = spenta |
| `_TouchGlow` | Toggle `_CORAL_TOUCH_GLOW` | 0 | Attiva la bioluminescenza al tocco (serve `SeaPenTouchGlow` sul player) |
| `_TouchGlowColor` / `_TouchGlowColor2` | HDR Color | (0.02,1,0.25) / (0,0.55,1) | Colore dove la maschera G vale 0 / 1 |
| `_TouchGlowBaseColor` | HDR Color | (0,0.25,1) | Colore alla radice degli steli, comune alle due specie |
| `_TouchGradient` | Range 0–1 | 0 | Quanto pesa il gradiente dal basso verso l'alto (0 = colore e livello uniformi) |
| `_TouchBaseLevel` | Range 0–1 | 0.25 | Livello del glow alla radice, rispetto alla punta |
| `_TouchGlowStrength` | Range 0–8 | 1 | Intensità |
| `_TouchRadius` | Float | 1.2 | Distanza (m) oltre la quale un tocco non accende più niente |
| `_TouchSpeed` | Float | 1.2 | Velocità del fronte (m/s) |
| `_TouchWidth` | Float | 0.25 | Larghezza del fronte (m) |
| `_TouchAfterglow` | Range 0–1 | 0.3 | Luce residua dietro il fronte |
| `_TouchLifetime` | Float | 2.5 | Durata (s) di un tocco |
| `_TouchJitter` | Float | 0.3 | Ritardo massimo del fronte per elemento, in metri, da UV1.x |
| `_TouchFlicker` | Float | 9 | Velocità dello sfarfallio (rad/s) |
| `_PushStrength` | Range 0–0.5 | 0 | Spostamento (m) alla quota `_SwayHeight` dei vertici vicini ai piedi del sub; 0 = spento |
| `_PushRadius` | Float | 0.7 | Distanza (m) dai piedi oltre la quale non c'è spostamento |
| `_PushReach` | Float | 0 | Metri sopra i piedi fino a cui vale lo spostamento (0 = 1–1.5 m come prima) |
| `_PushClear` | Float | 0 | Raggio di sgombero (m) attorno ai piedi: i tubi dentro escono interi; richiede l'ancora tubo in UV2/UV3. 0 = spento. `M_TubeWorm`: 0.75 |
| `_SlopeConform` | Float (`[Toggle]`) | 0 | 1 = gambi verticali su istanze inclinate alla pendenza: XZ dell'oggetto passa per la matrice (le basi stanno sul piano del pendio), Y dell'oggetto diventa su del mondo × scala; normali con l'inversa trasposta della stessa mappa (forward, shadow caster, depth-normals). Su istanze solo ruotate in yaw è identico a prima. `M_SeaPen`: 1 |
| `_Retract` | Toggle `_CORAL_RETRACT` | 0 | Ritrazione dei pennacchi (servono UV2/UV3 e `TubeWormDisturbance` sul player) |
| `_RetractFront` | Float | 4 | Velocità (m/s) del fronte che parte da un punto di disturbo |
| `_RetractClose` | Float | 0.15 | Tempo (s) di chiusura |
| `_RetractHold` | Float | 1.5 | Secondi chiusi dopo che la sorgente se n'è andata |
| `_RetractOpen` | Float | 4 | Tempo (s) di riapertura |
| `_RetractJitter` | Float | 0.5 | Ritardo casuale massimo per tubo (s), da UV1.x |
| `_RetractIdle` | Range 0–1 | 0.15 | Frazione di tubi che "respirano" a riposo |

- Globali letti (non proprietà del materiale, scritti da `SeaPenTouchGlow`): `_SeaPenTouchPoints` (float4[12], la dimensione `CORAL_TOUCH_POINTS` deve coincidere con `SeaPenTouchGlow.MaxPoints`), `_SeaPenTouchCount`, `_SeaPenTouchTime`, `_SeaPenPlayer`. Scritti da `TubeWormDisturbance`: `_TubeWormPoints` (float4[32]), `_TubeWormRadii` (float[32]), `_TubeWormEnds` (float[32]), `_TubeWormCount`, `_TubeWormTime`; `CORAL_TUBEWORM_POINTS` deve coincidere con `TubeWormDisturbance.MaxPoints`.
- Riferimenti obbligatori: nessuno. Senza UV1 le bande prendono la fase 0 (banda piena ovunque sui rami spessi); senza colore di vertice le bande restano spente.

### M_BambooFan_Branch
Shader `Deeplonauts/Coral`, `_Branch` = 1, `_Cull` = Back, `_GlowStrength` = 0, `_Smoothness` = 0.3, `_BottomColor` (0.62, 0.61, 0.57), `_TopColor` (0.84, 0.85, 0.84), instancing attivo. Nessuna texture: colore dal gradiente e dalle bande. Gradiente tarato in Play il 2026-10-11: i default dello shader (avorio 0.92) saturavano con la torcia al massimo a meno di 2 m e il dithering cancellava le bande; un avorio caldo più scuro perdeva il bianco freddo; scelto un bianco neutro-freddo a metà strada.

### M_BambooFan_Polyp
Shader `Deeplonauts/Coral`, `_AlphaClip` = 1, `_Cutoff` = 0.5, `_Cull` = Off, atlante su `_BaseMap`, `_BumpMap`, `_MaskMap`, `_BaseColor` (0.88, 0.89, 0.91), `_GlowStrength` = 0.3, `_Smoothness` = 0.25 (stesso motivo del ramo: con il bianco pieno e 0.35 di smoothness i polipi saturavano e sembravano lucine), render queue 2450 (AlphaTest), tag `RenderType` = `TransparentCutout`, **pass `ShadowCaster` disattivato** (le card dei polipi non proiettano ombra), instancing attivo.

### Modelli SM_BambooFan_A / B / C
Import: `bakeAxisConversion` attivo, normali importate, tangenti MikkTSpace, `generateSecondaryUV` **spento** (altrimenti sovrascriverebbe UV1), camere, luci, blend shape e animazione spenti, materiali rimappati sui due `.mat` qui sopra.

| Variante | Forma | Misure (L × H × P) | Triangoli LOD0 / LOD1 / LOD2 |
|---|---|---|---|
| A | ventaglio adulto | 1.14 × 0.98 × 0.31 m | 5134 / 2960 / 1306 |
| B | colonia giovane | 0.70 × 0.56 × 0.13 m | 1958 / 1114 / 444 |
| C | candelabro a dita parallele | 0.61 × 0.94 × 0.14 m | 4666 / 2714 / 816 |

La LOD2 non ha polipi (una sola submesh, il ramo).

### Prefab SM_BambooFan_A / B / C
Varianti del modello. `LODGroup`: passaggi a 0.30, 0.10 e 0.02 di altezza relativa sullo schermo, `fadeTransitionWidth` 0.15, `fadeMode` CrossFade con `animateCrossFading`. Ombre proiettate da LOD0 e LOD1 (solo i rami, vedi materiale polipi), spente su LOD2.

### M_GlassSponge
Shader `Deeplonauts/Coral`, modalità ramo e alpha clip spente, **modalità traslucida attiva** (coda 3000, tag `RenderType` = `Transparent`, `_OpacityFacing` 0.8, `_OpacityGrazing` 1, `_HoleTransmission` 0.55, `_InteriorFill` 0.7, `_Refraction` 0.02), glow del reticolo tarato da Manu in Play (`_LatticeGlow` 0.006, `_PulseStrength` 0.08, `_PulseSpeed` 1, `_PulseSpacing` 4, `_PulseTail` 0.07), `_Cull` = Off (si vede l'interno dei tubi), `_BaseMap`/`_BumpMap`/`_MaskMap` (G = fori, B = barrette) del reticolo, `_BaseColor` (0.92, 0.94, 0.95), `_Smoothness` 0.35, `_RimStrength` 1.2, `_RimPower` 3, `_RimColor` (0.85, 0.95, 1), `_BackfaceTint` (0.78, 0.80, 0.84), `_GlowStrength` 0, `_SwayAmount` 0.05 con `_SwayDirection` (1,0,0) e `_SwayFrequency` 0.2: licenza artistica scelta da Manu il 2026-10-11 per dare vita all'ambiente (lo scheletro di spicole di silice fuse in realtà è rigido), instancing attivo.

### M_SeaPen
Shader `Deeplonauts/Coral`, `_AlphaClip` = 1, `_Cutoff` = 0.5, `_Cull` = Off (card a doppia faccia), ramo e traslucenza spenti, atlante su `_BaseMap`/`_BumpMap`/`_MaskMap`, `_BaseColor` bianco, `_Smoothness` 0.25, `_GlowStrength` 0 (la maschera R serve alla bioluminescenza al tocco, non al glow costante), `_RimStrength` 0, `_BackfaceTint` (0.9, 0.9, 0.9), render queue 2450 (AlphaTest), tag `RenderType` = `TransparentCutout`, instancing attivo. Ondeggiamento: `_SwayDirection` (1,0,0), `_SwayAmount` 0.04, `_SwayFrequency` 0.25, `_SwayHeight` 0.5, `_SwayLean` 0.08 (circa 10° in media, di più in punta), `_SwayPhaseUV1` 0.35, `_SwayWave` 1.2. A differenza di `M_BambooFan_Polyp` il pass `ShadowCaster` resta attivo: steli e card proiettano ombre lunghe sul fango sotto la torcia. Bioluminescenza al tocco attiva con i colori reali delle due specie: `_TouchGlowColor` verde (0.02, 1, 0.25) per le piume (*Pennatula phosphorea*, picco di emissione a 510 nm) e `_TouchGlowColor2` azzurro (0, 0.55, 1) per le fruste (*Funiculina quadrangularis*, 485 nm); `_TouchGlowStrength` 1.5. Licenze stilistiche chieste da Manu il 2026-10-11 per comunicare meglio l'effetto: `_TouchRadius` 1.6 (con il `lookAhead` del componente le penne si accendono fino a circa 2.4 m davanti al sub, quindi le vedi illuminarsi prima di arrivarci), gradiente dal basso verso l'alto (`_TouchGradient` 1, `_TouchGlowBaseColor` blu profondo (0, 0.25, 1), `_TouchBaseLevel` 0.25: le piume vanno dal blu al verde, le fruste dal blu scuro all'azzurro), spostamento dai piedi (`_PushStrength` 0.22, `_PushRadius` 0.7, poco più del raggio del `CharacterController`, 0.5). Gli altri parametri ai default dello shader. A riposo il prato resta scuro: in natura le penne di mare si accendono solo quando vengono disturbate, con onde di lampi che corrono lungo la colonia.

Atlante (UV con origine in basso a sinistra), disegnato a 2× e ridotto, ogni tratto rasterizzato in modo analitico con normale arrotondata sulla larghezza. Ogni rettangolo viene campionato con un margine di 0.003 in UV per non leggere i vicini nei mip:

| Zona UV | Contenuto |
|---|---|
| U 0–0.5, V 0–0.5 e 0.5–1 | due tile di ciuffi di fruste (7 fruste ciascuna, crema o rosa pallido, polipi rosa sulla parte alta), usate dalle card a X, anche specchiate |
| U 0.5–0.75 e 0.75–1, V 0.5–1 | due ciuffi di *Pennatula*: rachide rosso scuro, 18 coppie di foglie ruggine che schiariscono verso il bordo, frangia dentellata di polipi bianchi (maschera R); una tinta arancio-ruggine e una rosso scuro |
| U 0.5–0.625, V 0–0.5 | striscia dei tubi delle fruste: gradiente dalla base scura al crema, polipi rosa in file oblique |
| U 0.625–0.75, V 0–0.5 | striscia degli steli delle penne: carne pallido in basso, rosso del rachide da V 0.40–0.48 (`Feather Start` del generatore = 0.45) |
| U 0.75–1, V 0–0.5 | libera |

Maschera: R = intensità della bioluminescenza (polipi 1, corpo delle fruste 0.45, corpo delle foglie 0.25, rachide e stelo delle piume 0); G = 1 sulle zone delle fruste (ciuffi e striscia dei tubi delle fruste), che prendono il secondo colore.

Import delle texture: albedo con `mipMapsPreserveCoverage` attivo (riferimento 0.5, stesso valore del cutoff), così le fruste sottili non si cancellano nei mip; wrap Clamp, max 2048.

### Modelli e prefab SM_SeaPen_A / B / C
Stesse impostazioni di import del corallo, materiale rimappato su `M_SeaPen`. `LODGroup` dei prefab: passaggi a 0.25, 0.08 e 0.015, `fadeTransitionWidth` 0.15, cross-fade animato; ombre su LOD0 e LOD1, spente su LOD2. Pivot al centro della toppa, alla base (Y min −0.021: le radici affondano di 2 cm). LOD0: tubi a 4 lati e 7 anelli, card della piuma a 6 punti, card dei ciuffi a 4; LOD1: 3 lati e 5 anelli, 4 e 3 punti; LOD2: 3 lati e 3 anelli, 3 e 2 punti.

| Variante | Densità | Misure (L × H × P) | Steli veri / card piuma / ciuffi | Triangoli LOD0 / LOD1 / LOD2 |
|---|---|---|---|---|
| A | densa | 1.28 × 0.56 × 1.37 m | 50 / 30 / 16 | 2892 / 1508 / 784 |
| B | media | 1.33 × 0.52 × 1.30 m | 34 / 18 / 9 | 1920 / 996 / 516 |
| C | rada | 1.22 × 0.47 × 1.40 m | 10 / 6 / 4 | 588 / 308 / 160 |

La prima versione, tutta in geometria con foglioline a lama, costava 11 038 triangoli al LOD0 per la toppa A, quasi tutti nelle foglioline: siccome le foglie di una piuma stanno su un piano, la card dà la stessa silhouette con circa 10 triangoli.

### M_TubeWorm
Copia di `M_SeaPen` (2026-11-28) con `_BaseMap` = `T_TubeWorm_Albedo`, `_BumpMap` = `T_TubeWorm_Normal`, maschera vuota, `_TouchGlow` 0 (keyword `_CORAL_TOUCH_GLOW` spenta), `_AlphaClip` 1, `_Cull` Off, `_SwayPhaseUV1` 0.35. Tarato lo stesso giorno per i cespugli alti: `_SwayHeight` 2.3 (era 0.5: con 0.5 i tubi da 2.5 m si piegavano 25 volte di più delle penne), `_SwayAmount` 0.05, `_SwayLean` 0.08; spostamento dal sub `_PushStrength` 0.45, `_PushRadius` 1.8, `_PushReach` 2.6 (i tubi si aprono attorno al sub che ci entra, su tutta l'altezza); ritrazione attiva (`_Retract` 1, keyword `_CORAL_RETRACT`) con i default dello shader.

### TubeWormDisturbance
- Responsabilità e ciclo di vita: `MonoBehaviour` sealed, `DisallowMultipleComponent`, `Deeploration.Environment`. Va sul `PlayerCapsule` (pivot ai piedi). In `OnEnable` azzera i punti, cerca `CreatureManager` se manca, raccoglie una volta i cespugli (ogni `LODGroup` il cui primo renderer LOD0 ha un materiale con `_CORAL_RETRACT`: centro dei bounds e raggio = estensione + `creatureRadius`), pubblica gli array e imposta `_TubeWormCount` = 32. In `Update`: velocità del sub smussata; un punto per il sub (busto, `diverHeight` sopra i piedi); per ogni creatura attiva entro `creatureRange` dal sub e vicina a un cespuglio, un punto per lei; poi carica gli array e `_TubeWormTime` = `Time.time`. Una sorgente che resta entro la distanza minima dal suo ultimo punto non ne crea uno nuovo: allunga la fine del suo (`_TubeWormEnds`), così i pennacchi restano chiusi finché lei è lì. Distanza minima = max(`stampSpacing`, velocità × `spacingPerSpeed`), quindi una sorgente crea al massimo 1/`spacingPerSpeed` punti al secondo. Slot 0–11 al sub, 12–31 alle creature in due gruppi separati: i pesci non scalzano i punti del sub. Un punto nuovo prende lo slot del suo gruppo finito da più tempo (vuoti prima), quindi un punto ancora allungato da una sorgente presente viene preso solo se tutto il gruppo lo è. Le creature spendono un token per punto, con 20 / `pointLifetime` token al secondo (massimo 2 accumulati): a regime nessun punto ancora vivo viene sovrascritto (un punto sovrascritto farebbe riaprire di scatto i pennacchi). Senza token una creatura tiene il punto che ha. Le creature tornate nel pool, uscite dal raggio o lontane dai cespugli vengono dimenticate: il loro punto smette di allungarsi e si riapre da solo. `OnDisable` porta `_TubeWormCount` a 0. Nessun evento, nessuno stimolo per le creature: solo grafica.
- Campi Inspector:

| Campo | Tipo | Default | Significato |
|---|---|---|---|
| `creatureManager` | `CreatureManager` | null | Se vuoto cercato in scena con `FindAnyObjectByType`; senza manager reagisce solo al sub |
| `diverHeight` | float | 1 | Quota (m) sopra i piedi del punto del sub |
| `diverRadius` | float | 2.2 | Raggio (m) del disturbo del sub fermo o lento |
| `creatureRadius` | float | 2.5 | Raggio (m) del disturbo di una creatura; entra anche nel raggio dei cespugli |
| `radiusPerSpeed` | float | 0.8 | Metri di raggio in più per m/s (chi corre chiude anche i cespugli vicini: estensione solo cosmetica) |
| `maxRadius` | float | 5 | Raggio massimo |
| `stampSpacing` | float | 1 | Distanza minima (m) fra due punti di una sorgente lenta |
| `spacingPerSpeed` | float | 0.6 | Secondi di marcia fra due punti di una sorgente veloce |
| `pointLifetime` | float | 7.5 | Vita (s) di un punto dopo la fine: deve coprire ritardo del fronte (fino a 5 m / 4 m/s), jitter, Hold e Reopen (con `M_TubeWorm` circa 7.3 s) |
| `creatureRange` | float | 30 | Distanza massima (m) dal sub delle creature considerate |

- API pubbliche: `public const int MaxPoints = 32`, `public const int DiverPoints = 12`. Nessun metodo pubblico.
- Riferimenti obbligatori: nessuno. Senza componente attivo `_TubeWormCount` = 0 e resta solo il respiro a riposo.

Ritrazione progettata con Manu il 2026-11-28: chiusura rapida, attesa, riapertura lenta a onda, anche al passaggio delle creature, respiro casuale a riposo. Il "correre ti tradisce" (raggio che cresce con la velocità) è solo cosmetico: nessun effetto sul gameplay. Per questo non usa `SeaPenTouchGlow.Touch`, che `DiverStimulusSource` trasformerebbe in stimoli per le creature.

### Modelli e prefab SM_TubeWorm_A…E e SM_TubeWormLow_A…C
Import come le penne di mare (`bakeAxisConversion`, normali importate, tangenti Mikk, niente UV secondarie, camere, luci, blend shape e animazioni; impostazioni di D, E e Low copiate da A con un `Preset`), materiale rimappato su `M_TubeWorm`. Le mesh hanno UV0–UV3. Prefab varianti dell'FBX, `LODGroup` 0.25 / 0.08 / 0.015, `fadeTransitionWidth` 0.15, cross-fade animato, ombre su LOD0 e LOD1, spente su LOD2. Nessun collider solido. I prefab A–E hanno un figlio `Shelter`: `CapsuleCollider` trigger (raggio = 0.42 × lato maggiore della LOD0: A 1.37, B 1.26, C 1.20, D 1.50, E 1.12 m; altezza 6, centro (0, 1, 0), asse Y) e `ShelterVolume` ([Creatures.md](Creatures.md)). I `Low` non hanno `Shelter`: sono solo decorazione attorno ai nascondigli. Dal 2026-11-29 la radice dei prefab A–E ha scala 1.12 (Manu: i cespugli arrivavano proprio all'altezza della camera del sub, 1.5 m sopra i piedi, e non coprivano la parte alta); altezze in scena 2.9-3.2 m. `ScatterRoot` moltiplica la scala del JSON per quella della radice del prefab, quindi una nuova build dello scatter la tiene; le 31 istanze di scatter già in scena (scala sovrascritta) sono state moltiplicate a mano per 1.12, le 9 della fascia `Z2_EntryTubes` la ereditano. `_PushReach` di `M_TubeWorm` resta 2.6 m: la punta dei tubi più alti non viene spostata dal sub.

Seconda versione (2026-11-28, dopo il primo playtest di Manu: "il pesce lo vede lo stesso"): tubi più spessi e più fitti, ventaglio più aperto.

| Variante | Seed | Tubi | Altezza tubi (m) | Raggio alla base (m) | Pennacchio (m) | Misure L × H × P (m) | Triangoli LOD0 / 1 / 2 |
|---|---|---|---|---|---|---|---|
| A | 11 | 57 | 1.90–2.60 | 0.034–0.052 | 0.18–0.25 | 2.96 × 2.82 × 3.27 | 7296 / 2964 / 1254 |
| B | 27 | 46 | 1.85–2.45 | 0.032–0.050 | 0.17–0.24 | 3.00 × 2.69 × 2.82 | 5888 / 2392 / 1012 |
| C | 43 | 41 | 1.80–2.35 | 0.031–0.048 | 0.16–0.23 | 2.86 × 2.55 × 2.75 | 5248 / 2132 / 902 |
| D | 59 | 60 | 1.90–2.50 | 0.034–0.052 | 0.18–0.25 | 3.58 × 2.77 × 3.58 | 7680 / 3120 / 1320 |
| E | 71 | 44 | 2.00–2.65 | 0.033–0.050 | 0.18–0.25 | 2.66 × 2.89 × 2.38 | 5632 / 2288 / 968 |
| Low A | 83 | 21 | 0.45–0.90 | 0.022–0.034 | 0.10–0.14 | 1.01 × 1.04 × 0.94 | 2688 / 1092 / 462 |
| Low B | 97 | 26 | 0.60–1.15 | 0.024–0.036 | 0.11–0.15 | 1.52 × 1.29 × 1.47 | 3328 / 1352 / 572 |
| Low C | 113 | 9 | 0.35–0.70 | 0.020–0.030 | 0.09–0.12 | 0.86 × 0.82 × 0.63 | 1152 / 468 / 198 |

Forma: D largo e aperto (`Root Radius` 0.62, `Fan Radius` 1.55, `Curve Bend` 0.30), E stretto e alto (0.40, 1.05, 0.16). `Count` e `Min Distance` (0.075–0.085) vanno tarati insieme: il `Merge by Distance` del generatore scarta circa metà dei tubi candidati. Rendering di controllo: `Desktop\Deeplonauts\Captures\2026-11-28_TubeWorm_varianti.png`.

LOD (`GN_TubeWorm_Skin`): tubi a 6 lati e 11 anelli, pennacchio a 3 punti; LOD1 4 lati, 7 anelli, 2 punti; LOD2 3 lati, 4 anelli, 2 punti. Prima versione (mattina del 2026-11-28): A/B/C con 30 / 24 / 18 tubi e 3584 / 2944 / 2304 triangoli.

### Modelli e prefab SM_GlassSponge_A / B / C
Stesse impostazioni di import del corallo, materiale rimappato su `M_GlassSponge`. `LODGroup` dei prefab: passaggi a 0.25, 0.08 e 0.015, cross-fade animato; ombre su LOD0 e LOD1, spente su LOD2. Pivot alla base (Y min −0.02: la base affonda di 2 cm nel fango).

| Variante | Forma | Misure (L × H × P) | Triangoli LOD0 / LOD1 / LOD2 |
|---|---|---|---|
| A | mazzo di 9 tubi a fuso | 0.50 × 0.50 × 0.44 m | 5508 / 2080 / 840 |
| B | gruppo giovane di 4 tubi | 0.24 × 0.27 × 0.21 m | 2748 / 1040 / 420 |
| C | 6 tubi alti e stretti | 0.41 × 0.68 × 0.33 m | 3852 / 1456 / 588 |

### M_Crinoid e M_Ceriantus (2026-12-01)
- Bioluminescenza (2026-12-03, firma della Z3): entrambi con `_MaskMap` = `T_Z3Flora_Mask`, nessuna modifica allo shader (usa il bagliore della maschera R e l'impulso «lattice» della maschera B). `M_Crinoid`: `_GlowColor` ciano (0.2, 0.85, 1) × `_GlowStrength` 0.2, `_LatticeGlowColor` (0.3, 0.9, 1), `_LatticeGlow` 0.01, `_PulseStrength` 0.16, `_PulseSpeed` 0.35, `_PulseSpacing` 2.5, `_PulseTail` 0.18. `M_Ceriantus`: `_GlowColor` magenta (1, 0.3, 0.85) × 0.22, `_LatticeGlowColor` (0.8, 0.3, 1), `_LatticeGlow` 0.008, `_PulseStrength` 0.12, `_PulseSpeed` 0.5, `_PulseSpacing` 1.5, `_PulseTail` 0.25. Il 2026-12-04, su richiesta di Manu, bagliore e impulso abbassati verso la spugna di vetro (`_LatticeGlow` 0.006, impulso 0.08) e il corallo (polipi 0.3): erano 0.35/0.05/1.6 e 0.45/0.04/1.2, troppo forti col grading della Z3. Nessun picco supera più il bloom. Fase dell'impulso per individuo da UV1.x e dall'origine dell'istanza.
- `M_Crinoid`: copia di `M_SeaPen` con l'atlante `T_Z3Flora_*`, senza maschera fino al 2026-12-03 (vedi sopra), `_CORAL_TOUCH_GLOW` spento (`_TouchGlow` 0), `_SwayHeight` 0.6. Resta `_SLOPECONFORM_ON` come le penne.
- `M_Ceriantus`: copia di `M_TubeWorm` (`_CORAL_RETRACT`) con l'atlante `T_Z3Flora_*`, `_SwayHeight` 0.3, `_PushReach` 0.4, `_PushRadius` 0.9. Siccome il primo materiale della LOD0 ha `_CORAL_RETRACT`, `TubeWormDisturbance` raccoglie anche i ceriantus: i tentacoli si ritraggono al passaggio del sub e delle creature come i pennacchi dei tubicoli. Segnaposto della ritrazione al rumore prevista dal design.

### Modelli e prefab SM_Crinoid_A / B / C e SM_Ceriantus_A / B / C (2026-12-01)
Atlante `T_Z3Flora_*` in quattro colonne verticali (V lungo l'elemento, 0 base, 1 punta): U 0–0.25 stelo, rachide e cirri dei crinoidi (anelli dei columnali, opaco); 0.25–0.5 braccio dei crinoidi con pinnule ai due lati del rachide (cutout); 0.5–0.75 tentacolo dei ceriantus ad anelli chiari (cutout); 0.75–1 tubo di feltro dei ceriantus (opaco). Lilla Z3 `#9C8AB4`.

- **Crinoidi** (`GN_Crinoid_Gen` + `GN_Crinoid_Skin`, copia di `GN_SeaPen_Skin`): stelo a tubo con leggera curva, calice a coppa, verticilli di cirri come card (part 2), braccia a coppie (5 coppie o 10 coppie, come le braccia vere che si biforcano sopra il calice) come card piatte con le pinnule nella texture (part 1, nessun rachide in geometria). Le braccia salgono a tulipano con le punte piegate in fuori (`Arm Rise` 1.35, `Arm Curl` 1.4 rad): la prima prova a ombrello sembrava una palma. UV0 = atlante, UV1 = (`s_ph` per individuo, posizione lungo l'elemento); cirri e braccia hanno UV1.y costante (quota del verticillo, 1 sulla corona) così seguono lo stelo. Pivot alla base dello stelo (Y min 0).
- **Ceriantus** (`GN_Ceriantus_Gen` + `GN_Ceriantus_Skin`, copia di `GN_TubeWorm_Skin` presa da `TubeWorm.blend`): tubo di feltro da 6 cm sotto il fango a 12 cm sopra (alzato il 2026-12-01 dopo la prova in scena: a 3 cm la corona stava stesa sul fango e leggeva come un ragno), corona di tentacoli marginali lunghi (anello esterno) e labiali corti (interno) come card piatte, larghezza lungo la tangente della corona. Scrive anche UV2/UV3 (`UV_Anchor`, `UV_Plume`) come i tubicoli: ancora 2.5 cm dentro la radice di ogni tentacolo, UV3.y = 1 sui tentacoli. Fase dell'ondeggiamento una per individuo. Pivot alla base (Y min ≈ −0.06: il tubo affonda).
- Prefab: varianti dell'FBX, `LODGroup` 0.25 / 0.08 / 0.015, `fadeTransitionWidth` 0.15, cross-fade animato, ombre su LOD0 e LOD1, spente su LOD2. Nessun collider. Import come le penne di mare (`bakeAxisConversion`, normali importate, tangenti Mikk, niente UV secondarie, camere, luci, animazioni).

| Prefab | Individui | Misure L × H × P (m, Unity) | Triangoli LOD0 / LOD1 / LOD2 |
|---|---|---|---|
| `SM_Crinoid_A` | 1, 20 braccia, alto | 0.28 × 0.71 × 0.30 | 700 / 380 / 196 |
| `SM_Crinoid_B` | 3, 20 braccia | 0.48 × 0.59 × 0.52 | 2100 / 1140 / 588 |
| `SM_Crinoid_C` | 6, 10 braccia, bassi | 0.61 × 0.42 × 0.80 | 2820 / 1500 / 756 |
| `SM_Ceriantus_A` | 1, 44 + 20 tentacoli | 0.64 × 0.32 × 0.66 | 928 / 524 / 264 |
| `SM_Ceriantus_B` | 3, 36 + 16 | 0.77 × 0.27 × 0.89 | 2280 / 1284 / 648 |
| `SM_Ceriantus_C` | 5, 28 + 12, scala 0.55–1 | 1.03 × 0.31 × 1.24 | 2960 / 1660 / 840 |

LOD della skin: crinoidi `Stem Sides`/`Stem Rings`/`Vane Points`/`Card Points` 5/10/10/4, 4/6/6/3, 3/4/4/2; ceriantus `Stem Sides`/`Stem Rings`/`Card Points` 8/3/8, 6/2/5, 4/2/3.

## Setup in Unity
1. Trascinare un prefab di `Prefabs/Organisms/` sul fondale; il pivot è alla base.
2. Scatter consigliato (task M1 successiva): cluster su roccia, creste e bordi del canyon; ventagli con la stessa rotazione (perpendicolari alla corrente) ±15°; mix indicativo 60% B, 30% A, 10% C, scala 0.8–1.2.
3. Spugne: sulla piana fangosa, isolate o a coppie, rotazione Y libera.
4. Penne di mare: toppe sulla piana fangosa, rotazione Y libera (l'inclinazione la dà lo shader lungo la corrente). Gradiente di densità scelto il 2026-10-11 (licenza artistica: il what if del mare pieno di scarichi che fanno crescere la flora): A fitte e sovrapposte attorno ai futuri scarichi, poi B, poi C isolate. Le toppe hanno bordi già sfumati, quindi possono sovrapporsi di 0.3–0.5 m senza che si vedano cerchi. Sotto le spugne fanno da tappeto; restano fuori dalle rocce del canyon, che sono dei coralli bambù.
5. Per cambiare la corrente: `_SwayDirection` e `_SwayAmount` su tutti i materiali degli organismi, con la stessa direzione, così rami, polipi, spugne e penne si muovono insieme.

## Configurazione verificata in prefab e scene
Prefab e materiali come descritti sopra. In `SCN_Gameplay` (2026-10-11): 109 toppe di penne di mare dipinte da Manu con Polybrush sulla piana fangosa (37 A, 42 B, 30 C); i prefab `SM_SeaPen_A/B/C` sono nella palette `PrefabPalette-Default` (rotazione e scala fisse a 1). `SeaPenTouchGlow` aggiunto al `PlayerCapsule` del prefab `Player` il 2026-10-11 (`stampSpacing` 0.4, `lookAhead` 0.8 di default dal codice); l'istanza in `SCN_Gameplay` lo eredita dal prefab, tranne `lookAhead`, portato a 2 in scena da Manu (override trovato e committato il 2026-10-14): con `_TouchRadius` 1.6 le penne si accendono fino a circa 3.6 m davanti al sub invece di 2.4. Coralli bambù nel canyon (commit `46d0d40`) e spugne sulla piana (commit `eea201d`). Le istanze dei render di prova erano temporanee e non sono mai state salvate in scena. Tubicoli (2026-11-28, seconda versione): 28 nascondigli `SM_TubeWorm_A…E` e 28 cespugli bassi `SM_TubeWormLow_A…C` generati dallo scatter sotto `ScatterGenerated_Map` (piazzamento a mano in Blender, appoggiati sul terreno: vedi [Scatter.md](Scatter.md)); le vecchie radici `Bosco_Tubicoli/TubeWorm_*` con `FollowModelPart` sono state cancellate. `TubeWormDisturbance` aggiunto al `PlayerCapsule` del prefab `Player` (valori di default, `stampSpacing` 1).

## Estensione del sistema
- **Rigenerare le mesh:** in Blender, file `C:\Users\manue\Desktop\Coral.blend`. Per ogni variante `SKL_BambooFan_<X>` contiene il generatore (`GN_BambooFan_Gen`) e le tre `MSH_BambooFan_<X>_LOD*` lo vestono (`GN_BambooFan_Skin`, polipi inclusi). L'exporter della collezione `EXP_BambooFan_<X>` scrive `Desktop\Deeplonauts\Export\BambooFan\SM_BambooFan_<X>.fbx`, da copiare sopra il file in `Organisms/BambooFan/` mantenendo il `.meta`.
- **Texture custom dei polipi:** sostituire i PNG dell'atlante mantenendo nomi e layout (4 tile da 512, polipo dritto con la base in basso al centro, alpha attorno). Le sorgenti high-poly sono nella scena `TEX_BambooPolyp` del `.blend`.
- **Texture custom dei rami:** materiale tileabile (Painter o Designer) su `_BaseMap`/`_BumpMap` di `M_BambooFan_Branch`, con `_TexScale` = ripetizioni per metro. Le bande dei nodi restano dello shader.
- **Spugna di vetro:** nello stesso `Coral.blend`, collezione `GlassSponge`: `SKL_GlassSponge_<X>` con `GN_GlassSponge_Gen` (numero di tubi, apertura, schiacciamento a ventaglio, profilo a fuso con collo e svasatura, curvatura, base), `MSH_GlassSponge_<X>_LOD*` con `GN_GlassSponge_Skin` (lati, anelli, ripetizioni della texture attorno al tubo). Exporter in `EXP_GlassSponge_<X>` → `Export\GlassSponge\`. Texture generate da script in `Painter\MTL_GlassSponge\`.
- **Penne di mare:** nello stesso `Coral.blend`, collezione `SeaPen`: `SKL_SeaPen_<X>` (in `WIP_SeaPen`) con `GN_SeaPen_Gen` (numero di steli, raggio e forma della toppa, concentrazione al centro, quota di piume, altezze, soglia `Hero Whip Height` sotto la quale le fruste diventano ciuffi, spessori, curvatura, larghezza del ciuffo della piuma, numero e misura dei ciuffi di fruste), `MSH_SeaPen_<X>_LOD*` con `GN_SeaPen_Skin` (lati e anelli dei tubi, punti delle card). `Lean` del generatore serve solo per l'anteprima in Blender e va lasciato a 0 per l'export. Exporter in `EXP_SeaPen_<X>` → `Export\SeaPen\`. Atlante generato da `Painter\MTL_SeaPen\seapen_atlas.py` (Python con numpy, Pillow e scipy: `python seapen_atlas.py <cartella di uscita>`), colori e layout in testa allo script.
- **Tubicoli:** file a parte, `C:\Users\manue\Desktop\Deeplonauts\Blend\TubeWorm.blend` (fuori repo). `SKL_TubeWorm_<X>` (collezione `WIP_TubeWorm`) con `GN_TubeWorm_Gen`: `Seed`, `Count`, `Root Radius` e `Root Inner` (anello delle radici), `Fan Radius` (apertura in alto), `Min Distance`, `Height Min/Max`, `Base Radius Min/Max`, `Tip Scale`, `Curve Bend`, `Curve Wobble`, `Points`, `Plume Height Min/Max`, `Plume Width Ratio`. `MSH_TubeWorm_<X>_LOD*` con `GN_TubeWorm_Skin` (`Stem Sides`, `Stem Rings`, `Card Points`; dal 2026-11-28 scrive anche `UV_Anchor` e `UV_Plume`, nodi con prefisso `TW_`). Varianti `D`, `E`, `Low_A/B/C` copiate da A con propri seed e parametri; ogni variante ha `SKL_`, `MSH_<nome>_LOD0/1/2` ed `EXP_<nome>`. Exporter in `EXP_TubeWorm_<X>` → `Export\TubeWorm\`. Texture in `Painter\MTL_TubeWorm\`. Il `.blend` non ha camera né luce. Da riga di comando i parametri dei modificatori GN si leggono e scrivono con `mod.properties.inputs.<Socket_id>.value` (Blender 5.3).
- **Crinoidi e ceriantus (2026-12-01):** nello stesso `Coral.blend`, collezioni `Crinoid` e `Ceriantus` sotto `COL_OrganismsPool`, costruite dallo script `Desktop\Deeplonauts\Blend\Z3Flora_build.py` (copia anche nel text block `Z3Flora_build.py` del `.blend`). Lo script è idempotente: cancella e ricrea `GN_Crinoid_Gen`/`_Skin`, `GN_Ceriantus_Gen`/`_Skin`, materiali di anteprima, collezioni, oggetti ed exporter; varianti e LOD sono in fondo allo script (`CRINOID`, `CERIANTUS`, `*_LODS`). Lancio: `blender -b Coral.blend --python Z3Flora_build.py` (salva il file), poi export di ogni `EXP_<X>_<V>` (exporter FBX copiato da `EXP_SeaPen_A`) → `Export\Crinoid\`, `Export\Ceriantus\`. Parametri dei generatori: crinoidi `Seed`, `Count`, `Radius`, `Height Min/Max`, `Stalk Radius`, `Bend`, `Arms`, `Arm Length`, `Arm Rise`, `Arm Curl`, `Vane Width`, `Whorls`, `Cirri`, `Cirrus Length/Width`, `Calyx Radius`, `Scale Min`, `Points`; ceriantus `Seed`, `Count`, `Radius`, `Marginal Count`, `Labial Count`, `Marginal Length Min/Max`, `Labial Length`, `Mouth Radius`, `Collar Height`, `Tube Depth`, `Tube Radius`, `Rise`, `Droop`, `Labial Rise/Droop`, `Tentacle Width`, `Tip Width`, `Wobble`, `Scale Min`, `Points`. Le skin sono copie: una modifica a `GN_SeaPen_Skin` o `GN_TubeWorm_Skin` non le cambia. Atlante: `python z3flora_atlas.py [cartella]` in `Painter\MTL_Z3Flora\` (numpy, Pillow, scipy), colori in testa allo script. Backup del file prima del primo salvataggio da script: `Desktop\Coral_backup_2026-12-01.blend`.
- **Bioluminescenza su altri organismi:** attivare `_TouchGlow` sul materiale e dipingere la maschera R (dove si accende) e G (quale dei due colori). Per il gameplay è stata scelta l'ipotesi "allarme" (2026-10-12): `SeaPenTouchGlow.Touched` notifica ogni punto e `DiverStimulusSource` lo trasforma in una luce per le creature solo se il punto è vicino a un materiale Touch Glow. `SeaPenTouchGlow.Touch(Vector3)` si può chiamare anche da altri sistemi e notifica allo stesso modo.
- **Altri organismi:** riusare lo shader. Le bande si spengono togliendo `_Branch`, il glow con `_GlowStrength` = 0.

## Limiti e problemi noti
- Crinoidi e ceriantus (2026-12-01): bozza. Atlante segnaposto senza Painter: crinoidi grigio-lavanda con stelo ardesia (dalla reference di Manu), ceriantus viola saturo con punte chiare; saturazione spinta nell'albedo perché `PostFX_Style_Analog` toglie 40 e `PostFX_Base_Helmet` 10, in scena restano comunque quasi grigi sotto la torcia; braccia dei crinoidi come card piatte (viste di taglio quasi spariscono); i crinoidi non hanno la forma «a ventaglio parabolico» contro corrente dei crinoidi che si nutrono, solo la posa a tulipano; i ceriantus si ritraggono al passaggio (via `TubeWormDisturbance`), non al rumore. I crinoidi vanno su roccia, catene e rottami: lo scatter con le maschere del `Cliff` li mette solo sul terreno, quindi su massi e catene vanno a mano.
- **`_SlopeConform`, tangente e bounds:** la tangente resta quella dell'istanza inclinata (shortcut nel codice: va bene su gambi sottili, da correggere se una normal map lo mostra); i bounds del renderer sono inclinati mentre i gambi restano verticali, quindi ai bordi dello schermo il culling può tagliare qualche ciuffo su pendii forti.
- L'ondeggiamento sposta i vertici solo in base all'altezza: tutta la colonia si inclina insieme, i rami non si piegano in modo indipendente.
- Le bande usano la fase per vertice interpolata: su rami campionati ogni 4.5 cm (LOD0) restano nitide, ma la LOD2 (10 cm) può mostrare bande leggermente oblique.
- Il colore di vertice R è esportato in sRGB, quindi `_NodeFadeMin`/`_NodeFadeMax` sono valori sRGB.
- Nessun bake di AO: le giunture dei rami non si scuriscono.
- La LOD2 ha i rametti a segmenti dritti, da usare solo da lontano.
- Spugna: le pareti dei tubi non hanno spessore (superficie singola a doppia faccia), il bordo dell'apertura è una linea sottile. Manca il collare a rete delle reference.
- Spugna: i tubi del mazzo possono compenetrarsi, come in natura, ma senza fusione nel punto di contatto.
- Penne di mare: le fruste basse sono dipinte su card, quindi ondeggiano un ciuffo alla volta e da vicino, viste di taglio, si nota che sono piatte. Anche il ciuffo della piuma è una card: perde l'arricciatura delle foglie.
- Penne di mare: l'inclinazione dello shader è uno spostamento orizzontale proporzionale a (Y / `_SwayHeight`)², quindi allunga un po' gli steli invece di ruotarli. Con 0.08 m non si nota.
- Penne di mare: fruste più spesse del vero rapporto altezza/diametro di una *Funiculina* giovane (raggio circa 3.3 mm in texture, 3.5 mm sui tubi): a 2 mm si spezzavano in puntini sotto il pixel filter già a 2–3 m.
- Bioluminescenza: i punti sono 12, uno ogni 0.4 m, quindi un punto viene sovrascritto prima di spegnersi (2.5 s) solo sopra 1.9 m/s, più del passo del diver. Il tocco è la posizione dei piedi, spostata in avanti, non un contatto vero: il prato si accende anche se il sub ci passa accanto entro `_TouchRadius`. Da fermo non nascono punti nuovi, quindi il prato si spegne anche se il sub resta in mezzo alle penne.
- Spostamento: segue la posizione attuale dei piedi senza inerzia, quindi gli steli tornano dritti appena il sub si allontana, senza ritorno elastico; lo scansa solo il sub (non creature né oggetti). Le card dei ciuffi di fruste si piegano tutte intere. Il glow segue la nebbia (`MixFog`), quindi da lontano sparisce.
- Tubicoli: con 20 creature ferme accanto ai cespugli contemporaneamente il gruppo delle creature è tutto occupato e una nuova sorgente riapre di scatto il cespuglio più vecchio. Il gruppo del sub (12 slot, al massimo 1.67 punti/s) copre circa 7.2 s, appena sotto i 7.3 s di vita di un punto con `M_TubeWorm`: correndo a lungo un punto vecchio può riaprirsi un attimo prima.
- Tubicoli: la ritrazione legge solo le creature in `CreatureManager.ActiveCreatures`; il banco GPU di pesci e gli oggetti fisici non la fanno scattare. I cespugli sono letti una volta in `OnEnable`: istanze create dopo non contano per le creature (il sub le chiude comunque). Con più di 20 punti di creature in 7.5 s le creature in più aspettano un token: in mezzo a un banco fitto alcune passano senza chiudere i pennacchi. Il raggio di un punto si fissa alla nascita: un teletrasporto genera un punto a raggio massimo.
- Tubicoli: gli assi Blender → Unity delle istanze scatterate risultavano ruotati di 180° in yaw rispetto all'anteprima; corretto con `rotationOffset` (0, 180, 0) nella palette (vedi [Scatter.md](Scatter.md)).
- Modalità traslucida: l'oggetto sta nella coda Transparent, quindi non entra nella depth texture (niente SSAO su di lui) e attraverso la parete non si vedono gli altri tubi dello stesso mazzo né altri oggetti trasparenti. La Opaque Texture è a metà risoluzione (`_2xBilinear`): lo sfondo attraverso è sfocato, cosa che qui aiuta l'effetto lattiginoso.

## Verifica
Eseguita il 2026-10-11 in Unity 6000.3.19f1:
- `Deeplonauts/Coral` compila senza messaggi; console senza errori dopo import e render;
- import: 3 LOD per modello, `LODGroup` creato dall'importer, UV1 e colori presenti, pivot a Y ≈ 0 (−0.001), assi corretti (altezza su Y);
- colore R dei vertici del ramo nell'intervallo 0.21–1, coerente con le soglie delle bande;
- render da una camera temporanea con torcia simulata (spot 6, raggio 15 m, 57°), con e senza post-processing: rametti e polipi leggibili a 3–4 m sotto `PostFX_Style_Analog`, glow dei polipi visibile fuori dal cono della torcia.

- Spugna (2026-10-11): 3 LOD per modello con `LODGroup` automatico, pivot alla base; render di prova con 4 spugne sul fango, torcia simulata e `PostFX_Style_Analog`: silhouette a mazzo leggibile, reticolo reso come porosità fine dal dithering. Interni troppo neri alla prima prova, `_BackfaceTint` alzato da 0.55 a 0.78. Seconda prova con la modalità traslucida: senza `_InteriorFill` i fori mostravano il fondale e i tubi in ombra sembravano vuoti; con finta parete interna 0.55 e opacità 0.8/1 le spugne restano lattiginose, la trasparenza si concentra nei fori. Nella prova le spugne sparivano al primo render della camera nuova: era il cross-fade animato delle LOD che partiva da zero, non lo shader. Terza prova, al buio sulle spugne piazzate da Manu: con glow base 0.06 il reticolo sembrava illuminato, portato a 0.015; impulsi prima quasi sincroni (fronte orizzontale da linea di scansione), sfasati con UV1.x per tubo; coda ridotta a 0.07 e spaziatura 4. Il glow del reticolo è una **licenza artistica**: le spugne di vetro non sono note per emettere luce, ma le loro spicole conducono la luce come fibre ottiche.

- Penne di mare (2026-10-11): 3 LOD per modello con `LODGroup` automatico, UV1 presente, pivot alla base, `Deeplonauts/Coral` compila senza messaggi dopo l'estensione dell'ondeggiamento. Render da camera temporanea con 5 toppe sulla piana accanto alle spugne, torcia simulata (spot 6, 55°) e `PostFX_Style_Analog`: piume rosse leggibili come accento di colore, inclinazione uniforme con la corrente, toppe scure fuori dalla torcia come previsto. Alla prima prova le fruste dei ciuffi, larghe 4 mm, si spezzavano in puntini e l'inclinazione (0.12) era eccessiva: fruste ingrossate e `_SwayLean` portato a 0.08. Istanze temporanee rimosse, scena non sporcata. Dopo, Manu ha notato in Blender una piuma con il rachide sul bordo e le foglie da un solo lato: `Merge by Distance` faceva la media degli attributi dei due steli fusi, e la scelta della tile valeva 0.5 (card a cavallo di due tile). Ora gli attributi casuali vengono estratti dopo la fusione; controllato che ogni elemento delle tre toppe legga un solo rettangolo dell'atlante.

- Bioluminescenza (2026-10-11): `SeaPenTouchGlow` compila senza errori, `Deeplonauts/Coral` senza messaggi. Test in edit mode con le 5 toppe temporanee e 6 punti di tocco scritti a mano lungo un percorso a 1 m/s, render al buio a 0.8, 1.6, 2.6 e 4.5 s e uno con la torcia: le piume si accendono in verde e le fruste in azzurro lungo la scia, il resto del prato resta buio, a 4.5 s è tutto spento. Globali azzerati e istanze rimosse dopo il test. Seconda prova, stesso metodo, con `lookAhead` 0.8, raggio 1.6, gradiente e spostamento: in visuale dal sub, al buio, le penne davanti si accendono prima che il sub ci arrivi, blu alla base e verdi o azzurre in punta; dall'alto i piedi aprono una radura nel prato (confronto con lo spostamento spento). Il primo render di ogni prova a volte esce senza glow: i globali vanno scritti prima di ogni render della camera temporanea, in Play li riscrive il componente a ogni frame.

- Tubicoli (2026-11-28): import senza errori, `LODGroup` con 3 livelli su tutti e tre i prefab, triangoli contati sulle mesh importate (tabella sopra). Nessun render: aspetto in scena da vedere a occhio.
- Crinoidi e ceriantus (2026-12-01): build da script in Blender 5.3 senza errori; render Workbench delle LOD0 su un piano (controllo visivo delegato): corone a tulipano piumate, ceriantus a raggiera, nessuna geometria staccata. Import in Unity senza errori, `LODGroup` a 3 livelli sui 6 prefab, triangoli contati sulle mesh importate (tabella sopra), UV1 presente su tutti, UV3 sui ceriantus. **Non verificati**: aspetto con `Deeplonauts/Coral` e `PostFX_Style_Analog` in scena, ritrazione dei ceriantus in Play, costo in scena.
- Tubicoli seconda versione (2026-11-28, Manu assente, tutto headless): 8 FBX importati con UV2/UV3; ancora controllata sulle mesh importate (distanza media ancora–vertici del pennacchio 0.18 m, cioè dentro il tubo sotto il pennacchio). `Deeplonauts/Coral` compila senza messaggi (`ShaderUtil.GetShaderMessages` vuoto) con la keyword; 0 errori di compilazione C#. In Play (frame avanzati con `EditorApplication.Step`): 56 cespugli rilevati da `TubeWormDisturbance`; sub fermo accanto a un cespuglio per 6 s = un solo slot, con fine allungata fino all'ora corrente; le creature vicine ai cespugli hanno usato 17 slot in 6 s (4 ancora tenuti), nessun punto vivo sovrascritto. Prima della correzione (un punto al secondo per sorgente ferma, ring unico) i 100 lanternfish attorno al sub riempivano i 32 slot al primo frame. 28 nascondigli: `ShelterVolume` contiene i piedi (+0.2 m) e il busto (+1.3 m) in 28 su 28; nessun cespuglio basso dentro un nascondiglio; scarto base–terreno massimo 0.054 m; compenetrazioni grossolane (`OverlapBox` 0.30 × lato, 0.7 × altezza) con rocce e oggetti: 0 su 56.
- Non verificato: la ritrazione vista a schermo (nessun render del pennacchio che si chiude), lo spostamento in altezza dei tubi in Play.
- Costo del bosco (2026-11-28, misurato in edit mode): `SCN_Gameplay` ha 55 cespugli `SM_TubeWorm*` (LODGroup a 3 livelli, 165 renderer, 110 con ombre, `M_TubeWorm` con GPU instancing). Camera temporanea copia di `Camera.main`, 1920×1080, post-processing e ombre attivi, a 1.7 m da terra accanto al cespuglio più fitto (11 vicini entro 8 m, (103.6, −10.4, −150.1)), 4 direzioni, 60 frame per caso con sincronizzazione GPU via `ReadPixels`, ordine alternato. Tubi accesi rispetto a spenti: +0.23 / +0.67 / +0.53 / +0.53 ms per frame; senza le loro ombre il sovrappiù scende a +0.13 / +0.50 / +0.23 / +0.31 ms. RTX 4070 Laptop, Editor. Non serve ottimizzare; da rimisurare in build sulla macchina delle demo.

Non verificato: transizioni del cross-fade in movimento, costo con decine di istanze, spugne in Play, ondeggiamento delle penne in Play (fase per stelo e onda lungo la corrente compilano ma non sono state viste animate), `SeaPenTouchGlow` in Play con il sub che cammina davvero nel prato, costo delle 109 toppe in scena.

## Sistemi collegati
- [EnvironmentShading.md](EnvironmentShading.md): fondale, rocce e scatter con Polybrush.
- [PlayerMovement.md](PlayerMovement.md): `PlayerCapsule`, su cui sta `SeaPenTouchGlow` (pivot ai piedi).
- [Rendering.md](Rendering.md): post-processing `PostFX_Style_Analog`.
- [Landmark.md](Landmark.md): altro shader scritto a mano del progetto.
