# Assembly Export
Ultima verifica: 2026-12-10

## Scopo e confini

Porta in Unity gli assembly di `Props.blend` (`C:\Users\manue\Desktop\Deeplonauts\Blend\Props.blend`): le collezioni `KA_*` sotto `10_Assembly` e la capannina T-04 (`20_Prove/KT_Esempio_T04`). In Blender un assembly resta fatto di istanze del kit (`Alt+D`), che si modificano pezzo per pezzo. All'export ogni collezione diventa **una sola mesh unita per materiale**, cioè un renderer con una submesh per trim, invece di un renderer per pezzo. Più i collider `UBX_` generati.

Fuori dal sistema:
- gate e muro delle chiuse, che hanno il loro script (`Wall_Merge_Export.py`, vedi [Environment.md](Environment.md));
- il kit sciolto (`KT_/KC_/KE_/KG_Pezzi.fbx` in `Models/Kit`), esportato con i Collection Exporters di Blender;
- i prefab `PF_KA_*` e il piazzamento in scena, che si fanno in Unity.

Stato:
- **Implementato e verificato (2026-12-10):** script, 31 FBX esportati e importati, materiali rimappati, Mesh LOD, UV2, collider controllati con capsule di prova.
- **Pianificato:** prefab della T-04 in Z0 al posto del graybox della red light (`RedLightModule` e un monitor vero dentro); allineamento dei modificatori delle istanze al pezzo del kit, dopo il quale si rilancia il batch.

## File e componenti

- [assembly_export.py](file:///Z:/_PROJECTS/Unity/Project_Deep/Assets/_Project/Code/Editor/Assembly/assembly_export.py): script Python che gira dentro Blender. Non è C# e quindi non compare nella tabella del catalogo.
- Uscita: `Assets/_Project/Assets/Models/Assembly/SM_<nome>_low.fbx`, con il nome definitivo `KA_T04` per `KT_Esempio_T04`.
- Import: [ColliderPrefixPostprocessor](EditorTools.md) trasforma gli oggetti `UBX_` in `BoxCollider`.

## Dipendenze e flusso dati

```
Props.blend (KA_* , KT_Esempio_T04: istanze del kit con modificatori)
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
2. include per il tempo dell'export le collezioni escluse dal view layer (`20_Prove` lo è). Da escluse non vengono valutate: le matrici restano a identità e i modificatori non si applicano. Le rimette com'erano alla fine, anche in caso di errore;
3. per ogni collezione prende solo gli **oggetti propri**: le sottocollezioni (es. `*_Carico`) diventano FBX a parte. Salta gli oggetti non mesh, quelli con `hide_render` e quelli con `_ND` o `_old` nel nome;
4. copia le mesh valutate nello spazio del pivot e gira le normali dei pezzi con scala negativa (Manu specchia così). Poi le unisce con `bpy.ops.object.join`;
5. genera i collider, esporta l'FBX e cancella tutti gli oggetti, le mesh e la collezione temporanea `_AssemblyExport_tmp`. `Props.blend` resta com'era.

**Pivot.** Centro della base: x/y al centro del bounding box valutato, z al minimo, assi del mondo. Solo una sottocollezione `*_Carico` con madre che ha oggetti propri usa il pivot della madre (le altre sottocollezioni, es. `KA_Crate_*` dentro `KA_Cassa_100`, usano il proprio): in Unity `SM_KA_T02_*_Carico_low` va figlio del container a posizione e rotazione zero.

**Casse apribili.** Corpo (`KA_Crate_*_Apribile`) e coperchio (`KA_Crate_*_Coperchio`) sono collezioni separate dentro `KA_Cassa_100`, ognuna col proprio pivot al centro della base. In Blender il coperchio è sollevato di 0.81 m per vederlo: in Unity va sopra il corpo a +0.751 m lungo l'alto del corpo, che corrisponde alla posizione chiusa. Il fermo è diviso in due metà, una sul corpo e una sul coperchio; nelle casse sigillate resta intero.

**Collider.**
- Modalità `bounds`, il default: un `UBX_<nome>` sul bounding box della mesh unita.
- Modalità a pezzi, per le collezioni in `PIECES`: un `UBX_<pezzo>` per ogni pezzo, orientato sul pezzo, con scala 1 e un asse girato se il pezzo è specchiato. Unity non accetta `BoxCollider` con scala negativa. Spessore minimo `MIN_HALF`.

**Costanti in testa al file.**

| Nome | Tipo | Default | Significato |
|---|---|---|---|
| `OUT_DIR` | `str` | `Z:\_PROJECTS\Unity\Project_Deep\Assets\_Project\Assets\Models\Assembly` | Cartella degli FBX (percorso assoluto, `shortcut:` nel codice). |
| `RENAME` | `dict` | `{"KT_Esempio_T04": "KA_T04"}` | Nome di prova in Blender → nome definitivo dell'FBX. |
| `EXCLUDE` | `set` | `{"KA_Hub", "KA_Carrello"}` | `KA_Hub` è il kit degli hub, non un assembly; `KA_Carrello` ha parti mobili composte in Unity. |
| `PIECES` | `set` | `{"KT_Esempio_T04"}` | Collezioni con un collider per pezzo (il diver entra sotto la tettoia). |
| `MIN_HALF` | `float` | `0.005` | Mezzo spessore minimo (m) dei box sui pezzi piatti. |

**Uso.**
- In Blender: apri `assembly_export.py` nel Text Editor di `Props.blend` e fai Run Script. Legge anche le modifiche non salvate.
- Via MCP: `exec(open(path, encoding="utf-8").read(), g)`, con `g = {"__name__": "assembly"}`.
- Per esportare solo alcune collezioni: metti `g["ASSEMBLY_ONLY"] = ["KT_Esempio_T04", ...]` prima di eseguire.
- Il risultato sta in `ASSEMBLY_RESULT`: lista di dict con `name, src, pieces, tris, mats, uv, colliders, min, max, fbx`. Per ogni FBX stampa anche una riga `ASSEMBLY_OK`.

**Errori.** Se un oggetto della collezione non è nel view layer anche dopo la reinclusione, lo script si ferma con `RuntimeError` e non esporta quella collezione. Le collezioni già esportate restano.

**Nomi degli oggetti nell'FBX.** La radice si chiama `SM_<nome>_low` (prima il nome di Blender `_part`). I collider si chiamano `UBX_<pezzo>` o `UBX_<nome>`.

## Setup in Unity

Impostazioni di import di ogni FBX in `Models/Assembly`, date una volta il 2026-12-10 e conservate nei `.meta` ai reimport successivi:
- `materialImportMode` = `ImportViaMaterialDescription`, `materialLocation` = `InPrefab`;
- remap dei materiali per nome, presi dai `.meta` dei quattro FBX del kit: `MTL_TrimA..E` e `MTL_Schermi` su `Models/Trims`, `MTL_NuclearCell(_Glow)` su `M_NuclearCell(_Glow)`;
- `generateMeshLods` attivo, come il kit e il muro;
- `generateSecondaryUV` attivo, come `SM_GateWall_low`: sono architettura ferma, pronta per le lightmap.

Un assembly **nuovo** produce un FBX nuovo, che va impostato allo stesso modo: dall'Inspector, Model > `Generate Mesh LODs` e `Generate Lightmap UVs`, poi Materials > remap sui materiali di `Models/Trims`.

## Configurazione verificata in prefab e scene

Nessun prefab e nessuna scena usano ancora questi FBX.

| FBX | Pezzi | Tris | Collider |
|---|---|---|---|
| `SM_KA_T04_low` | 36 | 6228 | 36 |
| `SM_KA_T02_Grande_*_low` (3) | 154 | 28.2k–28.3k | 1 |
| `SM_KA_T02_Piccolo_*_low` (4) | 90 | 16.8k | 1 |
| `SM_KA_T02_*_Carico_low` (7) | 1–15 | 1.3k–25.8k | 1 |
| `SM_KA_Cassa_100_low` | 50 | 12.5k | 1 |
| `SM_KA_Crate_100_low`, `SM_KA_Crate_200_low` | 1 | 1.8k | 1 |
| `SM_KA_Crate_*_Apribile_low` (2) | 1 | 1.5k | 1 |
| `SM_KA_Crate_*_Coperchio_low` (2) | 1 | 1.1k | 1 |
| `SM_KA_Portale_low` | 15 | 3.1k | 1 |
| `SM_KA_Cartello_F_low`, `SM_KA_Cartello_Animato_low` | 9, 8 | 2.2k | 1 |
| `SM_KA_Recinzione_Campata/_Rotta/_Palo_low` | 8/5/3 | 1.2k/0.8k/0.7k | 1 |
| `SM_KA_Armadietti_low`, `SM_KA_GruppoBombola_low`, `SM_KA_Luce_Lavoro_low` | 3/7/3 | 0.7k/0.9k/0.5k | 1 |

## Estensione del sistema

- **Nuovo assembly:** crea una collezione `KA_<nome>` con istanze del kit, rilancia lo script e imposta l'import del nuovo FBX (vedi Setup).
- **Rinominare** una collezione già esportata cambia il nome del file e quindi il GUID in Unity. Si fa con `RENAME`, mai rinominando l'FBX.
- **Collider fatti a mano:** oggi non sono supportati, perché lo script salta solo gli oggetti non mesh e un `UBX_` dentro la collezione verrebbe unito alla mesh. Se servono, va aggiunto il caso.

## Limiti e problemi noti

- Gli assembly a telaio tubolare sono pesanti: i container grandi arrivano a 28k triangoli, `SM_KA_Cassa_100_low` a 12.5k dopo aver tolto i 40 `KT_Morsetto` (decisione di Manu del 2026-12-10, solo su questa cassa). Il grosso sono `KT_Nodo_T` e `KT_Curva_T02`, che restano come sono perché ridurli li rovinerebbe. Le Mesh LOD e la nebbia tagliano molto; per l'uso frequente arrivano le casse metalliche chiuse modellate da Manu, e il mini container resta un pezzo raro.
- Il box unico dei container blocca anche i vani grigliati: va bene finché il diver non deve entrarci.
- Con la modalità a pezzi, 2 box della T-04 escono fino a 2 cm dal bounding box della mesh: sono gli spessori minimi e gli arrotondamenti dei bounds.
- `OUT_DIR` è assoluto.
- Gli oggetti con `hide_render` vengono saltati: un pezzo nascosto al render per errore sparisce dall'FBX.

## Verifica

2026-12-10, sullo stato di `Props.blend` di quel giorno:
- **Blender:** batch completo, 31 FBX. Tutti hanno 1 UV map e pivot con x/y centrati e z minima a 0; i carichi stanno sopra lo zero del container (min z 0.03–0.12). `Props.blend` resta senza oggetti né collezioni temporanee, e `20_Prove` torna esclusa.
- **T-04:** prima della reinclusione risultava 2.0 × 2.3 × 3.1 m, con tutti i pezzi sovrapposti nell'origine. Dopo la correzione è 4.22 × 2.22 × 3.07 m, come nel log precedente.
- **Unity:** 31 FBX importati. Ognuno ha 1 renderer, materiali tutti su `Models/Trims` (le celle su `Materials/M_NuclearCell*`), Mesh LOD 5–11 e UV2. Bounds dei collider uguali ai bounds della mesh.
- **T-04 a pezzi:** griglia di capsule del diver (r 0.475, h 2) sul pavimento ogni 0,5 m. Interno libero, bloccati i bordi, i piedi e i pannelli.

## Sistemi collegati

- [EditorTools.md](EditorTools.md): `ColliderPrefixPostprocessor`.
- [Environment.md](Environment.md): chiuse, `Wall_Merge_Export.py`, kit in `Models/Kit`.
- [Rendering.md](Rendering.md): Mesh LOD, `FogLayerCull`, niente static batching sugli asset con LOD.
