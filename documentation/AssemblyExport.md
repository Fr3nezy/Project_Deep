# Assembly Export
Ultima verifica: 2026-12-16

## Scopo e confini

Porta in Unity gli assembly di `Props.blend` (`C:\Users\manue\Desktop\Deeplonauts\Blend\Props.blend`): le collezioni `KA_*` sotto `10_Assembly`, compresa la capannina T-04 (`KA_T04`, fino al 2026-12-10 `20_Prove/KT_Esempio_T04`). In Blender un assembly resta fatto di istanze del kit (`Alt+D`), che si modificano pezzo per pezzo. All'export ogni collezione diventa **una sola mesh unita per materiale**, cioè un renderer con una submesh per trim, invece di un renderer per pezzo. Più i collider `UBX_` generati.

Fuori dal sistema:
- gate e muro delle chiuse, che hanno il loro script (`Wall_Merge_Export.py`, vedi [Environment.md](Environment.md));
- il kit sciolto (`KT_/KC_/KE_/KG_Pezzi.fbx` in `Models/Kit`), esportato con i Collection Exporters di Blender in `Desktop\Deeplonauts\Export\Kit` e copiato in `Models/Kit`; l'exporter di `KT_Pezzi` include le sottocollezioni (dal 2026-12-11 `GRIDFUNDATION`: `KT_Fondazione_Grigliata_200x100`, `_100x100`, `_100x50`, lastre forate spesse 0.197 m per terreni irregolari, scala Z 2.972 non applicata; il vecchio `KT_Basamento_Forato_200x100` sottile resta);
- i prefab `PF_KA_*` e il piazzamento in scena, che si fanno in Unity a partire dalle collezioni di layout `LY_*` (vedi «Postazioni composte»).

Stato:
- **Implementato e verificato (2026-12-10):** script, 35 FBX esportati e importati, materiali rimappati, Mesh LOD, UV2, collider controllati con capsule di prova.
- **Implementato e controllato a vista (2026-12-10/11):** prima postazione composta, `PF_KA_Postazione_RedLight` in Z0 al posto del graybox della red light.
- **Implementato (2026-12-11), prima passata da rifinire da Manu:** `PF_KA_Postazione_O2` attorno a O₂ e power station di Z0.
- **Implementato, posizioni verificate (2026-12-15), NON giocabile:** `PF_KA_Hub`, avamposto T-01 di Z1 Center con console, dressing e collider a mesh. Il diver non entra: la porta ha 2.08 m di luce libera e il `CharacterController` del diver è alto 2 m (skin compresa resta bloccato a z locale −2.96, prova con un `CharacterController` r 0.5 h 2 spinto dalla porta su tre corsie).
- **Pianificato:** allineamento dei modificatori delle istanze al pezzo del kit, dopo il quale si rilancia il batch.

## File e componenti

- [assembly_export.py](file:///Z:/_PROJECTS/Unity/Project_Deep/Assets/_Project/Code/Editor/Assembly/assembly_export.py): script Python che gira dentro Blender. Non è C# e quindi non compare nella tabella del catalogo.
- Uscita: `Assets/_Project/Assets/Models/Assembly/SM_<nome>_low.fbx`.
- Import: [ColliderPrefixPostprocessor](EditorTools.md) trasforma gli oggetti `UBX_` in `BoxCollider`.

## Dipendenze e flusso dati

```
Props.blend (KA_*: istanze del kit con modificatori; LY_*: layout, non esportati)
  └─ assembly_export.py (dentro Blender, depsgraph valutato)
       ├─ mesh valutate → spazio del pivot → join (materiali per slot, UV, normali custom)
       ├─ collider UBX_ figli della radice
       └─ export FBX (-Z forward, Y up, FBX_SCALE_UNITS) → Models/Assembly/SM_<nome>_low.fbx
Unity: ModelImporter (remap su Models/Trims, Mesh LOD, UV2) + ColliderPrefixPostprocessor
```

## Componenti

### assembly_export.py

**Ciclo di vita.** Si lancia a mano dopo ogni modifica agli assembly o al kit. Ogni FBX ha la sua copia dei pezzi, quindi una modifica al kit vale solo dopo aver rilanciato il batch. A ogni giro lo script:
1. sceglie le collezioni: nome `KA_*` oppure chiave di `RENAME`, non in `EXCLUDE`, con almeno un oggetto proprio. Le collezioni che raggruppano soltanto (`KA_T02`, `KA_Casse`, `KA_Recinzione`) non producono un FBX;
2. include per il tempo dell'export le collezioni escluse dal view layer (fino al 2026-12-10 la T-04 stava in `20_Prove`, esclusa). Da escluse non vengono valutate: le matrici restano a identità e i modificatori non si applicano. Le rimette com'erano alla fine, anche in caso di errore;
3. per ogni collezione prende solo gli **oggetti propri**: le sottocollezioni (es. `*_Carico`) diventano FBX a parte. Salta gli oggetti non mesh, quelli con `hide_render` e quelli con `_ND` o `_old` nel nome;
4. copia le mesh valutate nello spazio del pivot e gira le normali dei pezzi con scala negativa (Manu specchia così). Poi le unisce con `bpy.ops.object.join`;
5. genera i collider, esporta l'FBX e cancella tutti gli oggetti, le mesh e la collezione temporanea `_AssemblyExport_tmp`. `Props.blend` resta com'era.

**Pivot.** Centro della base: x/y al centro del bounding box valutato, z al minimo, assi del mondo. Solo una sottocollezione `*_Carico` con madre che ha oggetti propri usa il pivot della madre (le altre sottocollezioni, es. `KA_Crate_*` dentro `KA_Cassa_100`, usano il proprio): in Unity `SM_KA_T02_*_Carico_low` va figlio del container a posizione e rotazione zero.

**Lucchetti delle casse (2026-12-11).** Ogni cassa (`KA_Crate_100`, `_200`, `_Apribile`, `_Coperchio`) ha il suo lucchetto `KA_Crate_*_Lucchetto`, figlio dell'oggetto della cassa. Deve stare **nella collezione della cassa**: fino al 2026-12-11 i sei lucchetti erano oggetti `Cube*` sciolti in `KA_Cassa_100` e l'export li saltava. Il pivot non cambia perché il lucchetto è centrato sulla cassa e non scende sotto la base.

**Casse apribili.** Corpo (`KA_Crate_*_Apribile`) e coperchio (`KA_Crate_*_Coperchio`) sono collezioni separate dentro `KA_Cassa_100`, ognuna col proprio pivot al centro della base. In Blender il coperchio è sollevato di 0.81 m per vederlo: in Unity va sopra il corpo a +0.751 m lungo l'alto del corpo, che corrisponde alla posizione chiusa. Il fermo è diviso in due metà, una sul corpo e una sul coperchio; nelle casse sigillate resta intero.

**Collider.**
- Modalità `bounds`, il default: un `UBX_<nome>` sul bounding box della mesh unita.
- Nessun collider, per le collezioni in `NO_COLLIDER`: l'FBX esce senza `UBX_` e il collider si mette sul prefab in Unity (`MeshCollider` non convesso). Serve dove il diver entra in un guscio chiuso su tutti i lati, come l'avamposto T-01 (decisione di Manu del 2026-12-15).
- Modalità a pezzi, per le collezioni in `PIECES`: un `UBX_<pezzo>` per ogni pezzo, orientato sul pezzo, con scala 1 e un asse girato se il pezzo è specchiato. Unity non accetta `BoxCollider` con scala negativa. Spessore minimo `MIN_HALF`.

**Costanti in testa al file.**

| Nome | Tipo | Default | Significato |
|---|---|---|---|
| `OUT_DIR` | `str` | `Z:\_PROJECTS\Unity\Project_Deep\Assets\_Project\Assets\Models\Assembly` | Cartella degli FBX (percorso assoluto, `shortcut:` nel codice). |
| `RENAME` | `dict` | `{}` | Nome della collezione → nome dell'FBX, se diverso. Vuoto dal 2026-12-10, quando la T-04 è diventata `KA_T04`. |
| `EXCLUDE` | `set` | `{"KA_Hub", "KA_Carrello", "KA_Hub_FondazioneCementata"}` | `KA_Hub` è il kit degli hub, non un assembly; `KA_Carrello` ha parti mobili composte in Unity; `KA_Hub_FondazioneCementata` è una sottocollezione del kit hub non usata (lo script prende anche le sottocollezioni, quindi va esclusa per nome). |
| `PIECES` | `set` | `{"KA_T04", "KA_Centrale_Z2"}` | Collezioni con un collider per pezzo (il diver entra sotto la tettoia). |
| `NO_COLLIDER` | `set` | `{"KA_Avamposto_T01"}` | Collezioni esportate senza `UBX_`: il collider si fa in Unity. |
| `MIN_HALF` | `float` | `0.005` | Mezzo spessore minimo (m) dei box sui pezzi piatti. |

**Uso.**
- In Blender: apri `assembly_export.py` nel Text Editor di `Props.blend` e fai Run Script. Legge anche le modifiche non salvate.
- Via MCP: `exec(open(path, encoding="utf-8").read(), g)`, con `g = {"__name__": "assembly"}`.
- Per esportare solo alcune collezioni: metti `g["ASSEMBLY_ONLY"] = ["KA_T04", ...]` prima di eseguire. **Attenzione:** l'ultima riga del file chiama `run()`, quindi un `exec` senza `ASSEMBLY_ONLY` riesporta tutto il batch, anche solo per usare le funzioni dello script. Il 2026-12-15 è successo così: gli FBX non toccati sono stati rimessi com'erano con `git checkout`.
- Il risultato sta in `ASSEMBLY_RESULT`: lista di dict con `name, src, pieces, tris, mats, uv, colliders, min, max, fbx`. Per ogni FBX stampa anche una riga `ASSEMBLY_OK`.

**Errori.** Se un oggetto della collezione non è nel view layer anche dopo la reinclusione, lo script si ferma con `RuntimeError` e non esporta quella collezione. Le collezioni già esportate restano.

**Nomi degli oggetti nell'FBX.** La radice si chiama `SM_<nome>_low` (prima il nome di Blender `_part`). I collider si chiamano `UBX_<pezzo>` o `UBX_<nome>`.

**Postazioni composte (dal 2026-12-10).** Un gruppo di assembly con oggetti interattivi (moduli, schermi con UI, stazioni) non si fonde in un FBX: il box unico chiuderebbe l'interno e la logica di gioco resta nei prefab di Unity. Si compone così:
- in Blender una collezione `LY_<nome>` sotto `10_Assembly` (non `KA_`, quindi lo script la ignora) con un empty radice e, come figli, **istanze di collezione** degli assembly (`<KA>.ly`) più empty segnaposto per gli oggetti interattivi (`RedLightModule.ly`). L'`instance_offset` di ogni collezione `KA_` usata è il suo pivot (centro della base), così la posizione dell'istanza coincide con la radice dell'FBX;
- i pezzi nuovi e statici diventano assembly `KA_` a sé (es. `KA_Pedana_T04`, `KA_Monitor_91x55_Vuoto`);
- in Unity un prefab `PF_KA_<nome>` in `Assets/_Project/Prefabs/Environment/` con un figlio per FBX, posizionato con la mappatura **Blender (x, y, z) relativo alla radice → Unity locale (−x, z, −y)** (verificata sui pannelli della T-04 e sulla normale dello schermo). I figli tengono la rotazione d'import (270, 0, 0). Empty `Anchor_*` segnano dove vanno gli oggetti interattivi, che restano nella loro gerarchia di scena (riferimenti dei puzzle) e si spostano solo di posizione;
- renderer con `StaticEditorFlags.ContributeGI` come muro e gate (niente static batching: hanno Mesh LOD).

**`PF_KA_Postazione_RedLight`** (layout `LY_Postazione_RedLight`, radice in Blender a (2.11, 24, 0)):

| Figlio | Locale Unity | Da Blender |
|---|---|---|
| `SM_KA_T04_low`, `SM_KA_Pedana_T04_low` | (0, 0, 0) | (0, 0, 0) |
| `SM_KA_Basamento_T04_low` | (0.11, −0.2, 0.5) | (−0.11, −0.5, −0.2) |
| `SM_KA_Crate_100_low` | (1.35, 0.081, −0.35), yaw −194.64 | (−1.35, 0.35, 0.081), rot Z 3.397 rad |
| `SM_KA_Crate_200_low` | (−0.984, 0.081, −0.256), yaw 12.548 | (0.984, 0.256, 0.081), rot Z −0.219 rad |
| `SM_KA_Monitor_91x55_Vuoto_low` | (−1.016, 1.133, −0.403), yaw 12.548 | (1.016, 0.403, 1.133), rot Z −0.219 rad |
| `Anchor_RedLightModule` | (1.35, 1.133, −0.35) | piano del coperchio della cassa 100 |
| `Anchor_Screen` | centro della faccia schermo, yaw 180 + 12.548 | offset (0, 0.277, 0.166) dal pivot del monitor, ruotato col monitor |

Rotazione: una rotazione Z di θ in Blender diventa yaw −θ in Unity, composta con la rotazione della radice FBX: `localRotation = Euler(0, −θ°, 0) * Euler(270.02, 0, 0)`. Verificata il 2026-12-11 sul vertice estremo lungo (1, 2, 0.3) di casse e monitor: scarto sotto 0.6 mm.

Il basamento (`KA_Basamento_T04`, 2026-12-11) sono 12 lastre forate spesse 0.197 m (le `KT_Fondazione_Grigliata_*` del kit, copie a mesh propria) sotto la pedana, per assorbire il terreno irregolare: 5 × 3 m, da −0.2 a +0.01 m, 8448 tris, collider in modalità bounds. Sta nelle coordinate della T-04 (spostato di −8 m in Y dal layout); `instance_offset` = pivot (2, 15.5, −0.2).

**`PF_KA_Hub`** (2026-12-15, layout `LY_Hub`, radice `Hub` in Blender a (110, −15.5, 0)): avamposto T-01 di Z1 Center, in scena in `Zones/Z1_Center`. Dal 2026-12-15 (spostato da Manu) a (−17.2, −14.77, −126.7), yaw 183.1°, con la finestra (sud in Blender, +Z locale in Unity) verso sud e la porta verso la chiusa 1; prima era a (−5, −11.25, −122), yaw −168.4°. Il fondale lì è spianato dallo stampo `Cylinder.004` di `TerrainStamps` in `MapBlocking.blend` (Blender (18.4, 127.1)): sotto l'ingombro varia da −15.03 a −14.62, quindi le lastre restano sollevate al massimo 0.26 m e affondano al massimo 0.15 m.

**Eccezione sul pivot.** In `LY_Hub` l'`instance_offset` di `KA_Avamposto_T01` è (84.5, −15.5, 0), ma il pivot calcolato dallo script è (85.5, −15.5, 0), perché il bounding box si è allargato con le lastre di bordo e il serbatoio sferico. In generale la posizione di un figlio è `locale_Blender = (inst_loc − root_loc) + Rz(θ_inst) · (pivot − instance_offset)`, poi la mappatura (−x, z, −y). Qui l'avamposto finisce a Unity (−1, 0, 0). Prima di comporre un prefab, confronta il pivot con l'offset.

| Figlio | Locale Unity | Da Blender |
|---|---|---|
| `SM_KA_Avamposto_T01_low` (+ `MeshCollider` non convesso) | (−1, 0, 0) | (0, 0, 0) + correzione del pivot (1, 0, 0) |
| `SM_KA_Console_Hub_low` | (0, 0.4, 1.266) | (0, −1.266, 0.4) |
| `SM_KA_Rack_Server_low` | (−1.595, 0.4, −0.006), yaw 90 | (1.595, 0.006, 0.4), rot Z −π/2 |
| `SM_KA_Armadio_Ventole_low` (2) | (−1.57, 0.4, −0.9) e (−1.57, 0.4, −1.666), yaw 90 | rot Z −π/2 |
| `SM_KA_Crate_200_low` | (2.28, 0.4, −0.2), yaw −90 | (−2.28, 0.2, 0.4), rot Z π/2 |
| `SM_KA_Crate_100_low` | (2.28, 0.4, −2.1), yaw −8 | (−2.28, 2.1, 0.4), rot Z 0.1396 rad |
| `SM_KA_T02_Grande_Grigliato_Bombole_low` (+ `_Carico` figlio a zero) | (−5.997, 0.4, −0.5), yaw −85.49 | (5.997, 0.5, 0.4), rot Z 1.4921 rad |
| `Anchor_Screen_Z2` / `_Torre` / `_Z3` | (−0.895, 1.458, 1.419) / (0, 1.458, 1.577) / (0.894, 1.458, 1.419) | empty `Screen_*` di `LY_Hub`, yaw +160 / 180 / −160 |

`KA_Serbatoio_Sferico.ly` in `LY_Hub` punta a una collezione vuota: il serbatoio sferico sta dentro `KA_Avamposto_T01`. Il 2026-12-16 Manu l'ha spostato dietro (Blender, rispetto al pivot, da (4.96, 4.5) a (4.96, −3.78), cioè da locale prefab z −4.5 a +3.78) per liberare l'angolo davanti alla porta, dove ora sta `Stazione_O2_Hub` (vedi [Environment.md](Environment.md)). Riesportato solo `SM_KA_Avamposto_T01_low` (49 pezzi, 4242 tris); pivot invariato (85.5, −15.5, 0), quindi nessun figlio del prefab si sposta; `MeshCollider` riassegnato dall'import. Verifica: centro dei renderer di ogni figlio nello spazio del prefab uguale al layout Blender (scarto sotto 1 cm).

**`PF_KA_Centrale_Z2`** (2026-12-15, layout `LY_Centrale_Z2`, radice `Centrale_Z2` in Blender a (130, 0, 0)): centrale della cava di Z2 (opzione A di `Flusso-Slice.md`), in scena in `Zones/Z2_Viperfish/Z3_Puzzle` a (52.7, −22.25, −156.6), yaw −29°, al posto di `World/MapBlocking/BLK_Centrale` (disattivato). `KA_Centrale_Z2` sono 48 pezzi separati, copie dei pezzi del kit con i loro modificatori (modificabili da Manu, non un'istanza): 2 `KH_Fondazione_Bordo_400x200` (piastra 4 × 4 m, piano a 0.4), i 36 pezzi del telaio `KA_T04`, 2 `KG_Generatore`, `KE_V12_QuadroElettrico` con anta, `KE_Armadietto`, scarico `KC_Tubo_D25_200` + `KC_Flangia_Cieca_D25`, 2 `KS_Testa_Luce_Lavoro` sul tetto, monitor `KE_V10_MonitorStaffa.i` con la faccia grande spostata nella riserva nera di `T_S` (u 0.72–0.88, v 0.04–0.07). Export: `SM_KA_Centrale_Z2_low`, 11268 tris, `MTL_TrimA/B/C/E/Schermi`, 48 `UBX_` (modalità a pezzi). Il fondale sotto l'ingombro varia da −22.31 a −22.11.

| Figlio | Locale Unity | Da Blender |
|---|---|---|
| `SM_KA_Centrale_Z2_low` | (0, 0, 0), rot (270.02, 0, 0) | `KA_Centrale_Z2.ly` |
| `Anchor_PowerStation_1` | (1.143, 0.5, 1.338), yaw 0 | `PowerStation_1.ly` (−1.143, −1.338, 0.5) |
| `Anchor_PowerStation_2` | (0.203, 0.5, 1.337), yaw 0 | `PowerStation_2.ly` (−0.203, −1.337, 0.5) |
| `Anchor_Screen` | (−0.963, 1.278, 0.946), yaw 162 | empty `Centrale_ScreenCenter` (0.963, −0.946, 1.278), faccia 0.678 × 0.349 |

In scena (sotto `Centrale_Socket`): `PowerStation_1/2` sugli ancoraggi con `GroundSnap` spento (altrimenti scendono sotto la piastra); `GeneratorScreen` su `Anchor_Screen`, scala 0.79 rispetto al genitore, `Housing` spento; `Beacon_Unpowered` (con `BeaconLight` e `BeaconBulb`) nella testa luce sinistra, locale (2, 3.62, 1.2), `CentraleOnlineLight` nella destra (−2, 3.62, 1.2); `Comms_Z2/Comms_Generator` al centro, locale (0, 1.2, 0). Scatter da togliere dalla maschera: `SM_SmallRock_low` (53.5, −22.2, −158.9) e `SM_SeaPen_B` (56, −160.3) sul bordo della piastra.

**`PF_KA_Postazione_O2`** (2026-12-11, layout `LY_Postazione_O2`, radice in Blender a (2, 38, 0)). Qui la radice del prefab coincide con la radice di `Chiusa1_Puzzle/O2Station` (posizione e yaw), così la stazione non si sposta; nel layout `O2Station` e `PowerStation` (collezioni di `30_Unici`, origine 0) sono istanze di riferimento, non esportate da qui.

| Figlio | Locale Unity | Da Blender |
|---|---|---|
| `SM_KA_Basamento_O2_low` | (0.5, −0.19, −0.5) | (−0.5, 0.5, −0.19) |
| `SM_KA_Crate_100_low` | (1.851, −0.089, −1.258), yaw 8 | (−1.851, 1.258, −0.089), rot Z −0.14 rad |
| `SM_KA_GruppoBombola_low` | (−1.18, 0.01, −1.75), yaw −73.39 | (1.18, 1.75, 0.01), rot Z 1.281 rad |
| `Anchor_O2Station` | (0, 0, 0) | `O2Station.ly` |
| `Anchor_PowerStation` | (1.321, 0.107, 0.317), yaw 0 | `PowerStation.ly` (−1.321, −0.317, 0.107), rot 0 |

Riallineata il 2026-12-11 sera agli spostamenti di Manu in `LY_Postazione_O2` (prima: cassa (2.0, 0.01, −1.5), bombola (1.0, 0.01, −1.75) yaw 0, ancoraggio (1.582, 0.107, −0.032) yaw −7.6). `Chiusa1_Puzzle/PowerStation` portata sul nuovo ancoraggio e riappoggiata dal suo `GroundSnap` (6 cm sotto, come prima; 1 cm dentro il bordo di `FootPad`). La cassa sta a z −0.089 anche nel layout: affonda circa 10 cm nella piastra (la bombola, a 0.01, ci appoggia); lasciata come in Blender, da confermare con Manu.

`KA_Basamento_O2` sono 6 copie di `KT_Fondazione_Grigliata_200x100` (mesh condivisa col pezzo del kit, 2 × 3 lastre, 4 × 3 m, 4224 tris), con `instance_offset` (−0.5, 31.5, −0.19). La power station sta 6 cm più in alto della O₂ perché la sua base scende 10 cm sotto l'origine.

La pedana (`KA_Pedana_T04`) è fatta di 7 `KT_Tubo_200` stesi a terra fra i montanti e 2 `KT_Pannello_Grigliato_186x180` a 0.081 m, nelle coordinate della T-04: le due collezioni hanno lo stesso pivot.

**Schermi vuoti.** `KE_Monitor_Rettangolare_91x55_Vuoto` e `KE_Monitor_Quadrato_55x55_Vuoto` in `KE_Pezzi` (1.2 m davanti agli originali): mesh copiate con la faccia `MTL_Schermi` spostata nella riserva nera di `T_S` (u 0.70–0.90, v 0.03–0.08), più un empty figlio `<nome>_ScreenCenter` al centro della faccia (normale −Y). Faccia schermo: 0.678 × 0.349 m (91x55) e 0.374 × 0.364 m (55x55). Il cartello `CRTSign` (contenuto 1.0 × 0.44 in locale) ci entra a scala 0.678.

## Setup in Unity

Impostazioni di import di ogni FBX in `Models/Assembly`, date una volta il 2026-12-10 e conservate nei `.meta` ai reimport successivi:
- `materialImportMode` = `ImportViaMaterialDescription`, `materialLocation` = `InPrefab`;
- remap dei materiali per nome, presi dai `.meta` dei quattro FBX del kit: `MTL_TrimA..E` e `MTL_Schermi` su `Models/Trims`, `MTL_NuclearCell(_Glow)` su `M_NuclearCell(_Glow)`;
- `generateMeshLods` attivo, come il kit e il muro;
- `generateSecondaryUV` attivo, come `SM_GateWall_low`: sono architettura ferma, pronta per le lightmap.

Un assembly **nuovo** produce un FBX nuovo, che va impostato allo stesso modo: dall'Inspector, Model > `Generate Mesh LODs` e `Generate Lightmap UVs`, poi Materials > remap sui materiali di `Models/Trims`.

## Configurazione verificata in prefab e scene

`PF_KA_Postazione_RedLight` usa `SM_KA_T04_low`, `SM_KA_Basamento_T04_low`, `SM_KA_Pedana_T04_low`, `SM_KA_Crate_100_low`, `SM_KA_Crate_200_low` e `SM_KA_Monitor_91x55_Vuoto_low` (vedi «Postazioni composte»). `PF_KA_Postazione_O2` usa `SM_KA_Basamento_O2_low`, `SM_KA_Crate_100_low` e `SM_KA_GruppoBombola_low`. `PF_KA_Hub` usa avamposto, console, rack, armadio ventole (2), casse 100 e 200 e il container grande con bombole e carico; `PF_KA_Centrale_Z2` usa `SM_KA_Centrale_Z2_low`; `PF_KA_Luce_Lavoro` usa `SM_KA_Luce_Lavoro_low`; `PF_KA_Cartello_F_Hub` usa `SM_KA_Cartello_F_low` (vedi [Environment.md](Environment.md)). Gli altri FBX non sono ancora in scena.

| FBX | Pezzi | Tris | Collider |
|---|---|---|---|
| `SM_KA_T04_low` | 36 | 6228 | 36 |
| `SM_KA_T02_Grande_*_low` (3) | 154 | 28.2k–28.3k | 1 |
| `SM_KA_T02_Piccolo_*_low` (4) | 90 | 16.8k | 1 |
| `SM_KA_T02_*_Carico_low` (7) | 1–15 | 1.3k–25.8k | 1 |
| `SM_KA_Cassa_100_low` | 50 | 12.5k | 1 |
| `SM_KA_Crate_100_low`, `SM_KA_Crate_200_low` | 2 | 2.4k | 1 |
| `SM_KA_Crate_*_Apribile_low` (2) | 2 | 1.6k | 1 |
| `SM_KA_Crate_*_Coperchio_low` (2) | 2 | 1.3k | 1 |
| `SM_KA_Basamento_O2_low` | 6 | 4224 | 1 |
| `SM_KA_Basamento_T04_low` | 12 | 8448 | 1 |
| `SM_KA_Pedana_T04_low` | 9 | 284 | 1 |
| `SM_KA_Monitor_91x55_Vuoto_low` | 1 | 164 | 1 |
| `SM_KA_Portale_low` | 15 | 3.1k | 1 |
| `SM_KA_Cartello_F_low`, `SM_KA_Cartello_Animato_low` | 9, 8 | 2.2k | 1 |
| `SM_KA_Recinzione_Campata/_Rotta/_Palo_low` | 8/5/3 | 1.2k/0.8k/0.7k | 1 |
| `SM_KA_Armadietti_low`, `SM_KA_GruppoBombola_low`, `SM_KA_Luce_Lavoro_low` | 3/7/3 | 0.7k/0.9k/0.5k | 1 |
| `SM_KA_Avamposto_T01_low` | 49 | 4242 | 0 (`MeshCollider` sul prefab) |
| `SM_KA_Console_Hub_low` | 2 | 1106 | 1 |
| `SM_KA_Rack_Server_low`, `SM_KA_Armadio_Ventole_low` | 2/2 | 0.9k/1.3k | 1 |

## Estensione del sistema

- **Nuovo assembly:** crea una collezione `KA_<nome>` con istanze del kit, rilancia lo script e imposta l'import del nuovo FBX (vedi Setup).
- **Rinominare** una collezione già esportata cambia il nome del file e quindi il GUID in Unity. Si fa con `RENAME`, mai rinominando l'FBX.
- **Collider fatti a mano:** oggi non sono supportati, perché lo script salta solo gli oggetti non mesh e un `UBX_` dentro la collezione verrebbe unito alla mesh. Se servono, va aggiunto il caso.

## Limiti e problemi noti

- Gli assembly a telaio tubolare sono pesanti: i container grandi arrivano a 28k triangoli, `SM_KA_Cassa_100_low` a 12.5k dopo aver tolto i 40 `KT_Morsetto` (decisione di Manu del 2026-12-10, solo su questa cassa). Il grosso sono `KT_Nodo_T` e `KT_Curva_T02`, che restano come sono perché ridurli li rovinerebbe. Le Mesh LOD e la nebbia tagliano molto; per l'uso frequente arrivano le casse metalliche chiuse modellate da Manu, e il mini container resta un pezzo raro.
- Il box unico dei container blocca anche i vani grigliati: va bene finché il diver non deve entrarci.
- Con la modalità a pezzi, 2 box della T-04 escono fino a 2 cm dal bounding box della mesh: sono gli spessori minimi e gli arrotondamenti dei bounds.
- `OUT_DIR` è assoluto.
- **Porta dell'avamposto troppo bassa:** 2.08 m dal pavimento (+0.4) all'architrave, larga 1.64 m. Il diver (h 2, r 0.5) non passa. Va alzata in `Props.blend` (pezzo porta KH) o va rivista l'altezza del diver.
- `SM_KA_Avamposto_T01_low` in Unity ha 5 materiali, l'export ne elencava 6 (`MTL_TrimE` in più): probabilmente uno slot senza facce. Da controllare se manca un pezzo di trim E.
- Il fondale sotto l'avamposto (posizione del 2026-12-15) varia di 0.41 m: lastre sollevate al massimo 0.26 m, interrate al massimo 0.15 m.
- Lo scatter (`World/Scatter/ScatterGenerated_Map`) metteva penne di mare e spugne dentro l'avamposto nella posizione vecchia: da ricontrollare a vista nella nuova (nessun renderer dello scatter ha il centro dentro l'ingombro, ma lo scatter può essere disegnato senza renderer per oggetto).
- Gli oggetti con `hide_render` vengono saltati: un pezzo nascosto al render per errore sparisce dall'FBX.

## Verifica

2026-12-10, sullo stato di `Props.blend` di quel giorno:
- **Blender:** batch completo, 31 FBX (più `Pedana_T04` e `Monitor_91x55_Vuoto` esportati a parte, poi `Basamento_T04` e `Basamento_O2`: 35). Tutti hanno 1 UV map e pivot con x/y centrati e z minima a 0; i carichi stanno sopra lo zero del container (min z 0.03–0.12). `Props.blend` resta senza oggetti né collezioni temporanee, e `20_Prove` torna esclusa.
- **T-04:** prima della reinclusione risultava 2.0 × 2.3 × 3.1 m, con tutti i pezzi sovrapposti nell'origine. Dopo la correzione è 4.22 × 2.22 × 3.07 m, come nel log precedente.
- **Unity:** 35 FBX importati. Ognuno ha 1 renderer, materiali tutti su `Models/Trims` (le celle su `Materials/M_NuclearCell*`), Mesh LOD 5–11 e UV2. Bounds dei collider uguali ai bounds della mesh.
- **T-04 a pezzi:** griglia di capsule del diver (r 0.475, h 2) sul pavimento ogni 0,5 m. Interno libero, bloccati i bordi, i piedi e i pannelli.

## Sistemi collegati

- [EditorTools.md](EditorTools.md): `ColliderPrefixPostprocessor`.
- [Environment.md](Environment.md): chiuse, `Wall_Merge_Export.py`, kit in `Models/Kit`.
- [Rendering.md](Rendering.md): Mesh LOD, `FogLayerCull`, niente static batching sugli asset con LOD.
