# Editor Tools & Level Builders
Ultima verifica: 2026-12-15

## Scopo e confini
Raggruppa gli strumenti di automazione, generazione procedurale e utility dell'Editor di Unity per accelerare il blockout delle scene, la configurazione dei prefab e la creazione di asset di dati:
1. `DeeplonautsLevelBuilder`: Generatore automatico del livello di graybox per la slice prototipale (fossa oceanica, crash site, base DR-04, alloggiamenti energetici, trigger di missione, illuminazione e player setup).
2. `PrologueSmokeCheck`: Controllo parziale eseguibile in Play Mode per input e reset del moto dopo una sequenza del prologo.
3. `PrologueWave1Builder`: Strumento di setup automatico per la Wave 1 (LocalizationSettings, tabelle stringhe, Timeline intro/exit, allestimento UI Canvas e scena `SCN_Gameplay`).
4. `PrologueElevatorSceneBuilder`: Costruttore e setup automatico della scena isolata di prologo `SCN_Intro.unity` (cabina ascensore con oblò, slot mesh Blender, player in prima persona e treadmill sottomarino).

## File e componenti
- `Assets/_Project/Code/Editor/DeeplonautsLevelBuilder.cs`: Script Editor (disponibile via menu `Tools/Deeplonauts/Build Prototype Graybox Level`) che costruisce l'intera scena prototipo da zero.
- `Assets/_Project/Code/Editor/PrologueElevatorSceneBuilder.cs`: Script Editor (menu `Deeplonauts/Prologue/Build Elevator Prologue Scene`) che genera la scena isolata di discesa `SCN_Intro.unity`.
- `Assets/_Project/Code/Editor/PrologueSmokeCheck.cs`: Script Editor con menu `Deeploration/Tests/Check Prologue Control Restored`.
- `Assets/_Project/Code/Editor/PrologueWave1Builder.cs`: Script Editor con menu `Deeplonauts/Prologue/Build Wave 1 Prologue Setup`.
- `Assets/_Project/Code/Editor/PlayerPrefabValidator.cs`: Script Editor con menu `Deeplonauts/Validate Player` che controlla il prefab `Player` e le sue istanze nelle scene di `Assets/_Project/Scenes`. Solo lettura.
- `Assets/_Project/Code/Editor/RockBlendDebugMenu.cs`: Script Editor con menu `Deeplonauts/Debug/Rock Blend Masks` che mostra le maschere di fusione delle rocce come colori. Documentato in [EnvironmentShading.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EnvironmentShading.md).
- `Assets/_Project/Code/Editor/ColliderPrefixPostprocessor.cs`: `AssetPostprocessor` che crea i collider dai prefissi `UBX_`/`USP_`/`UCP_`/`UCX_`/`UMC_` all'import dei modelli. Strumento lato Blender: `C:\Users\manue\Desktop\Deeplonauts\Blend\Collider_tools.py` (fuori repo).
- `Assets/_Project/Code/Editor/CableSplineBaker.cs` (2026-12-15; cavo energia 2026-12-16): menu `Deeplonauts/Cavo/Cuoci cavo lungo la spline selezionata`, `…/Cuoci binario lungo la spline selezionata` e `…/Cuoci cavo energia lungo la spline selezionata`, piega un pezzo del kit (cavo `KS_Cavo_Terra`, binario `KG_Carrello_Barra`, cavo energia `KS_CavoEnergia`) lungo uno `SplineContainer` appoggiandolo sul fondale: mesh statica unica, o tratti da 2 m per il cavo energia.
- `CreatureProfileCreator` (ex `Assets/_Project/Code/EntitySystem/Editor/`) è stato rimosso il 2026-10-13 con il vecchio sistema creature: duplicava il `CreateAssetMenu` già presente su `CreatureProfile`.

```mermaid
flowchart TD
    Menu[Menu: Tools/Deeplonauts/Build Prototype Graybox Level] --> Builder[DeeplonautsLevelBuilder]
    Builder --> Terrain[Scogliera / Gola / Pavimentazione]
    Builder --> Base[Base DR-04 & AirlockDoor]
    Builder --> Items[Power Cells & ItemSockets]
    Builder --> Station[OxygenRefillStation]
    Builder --> Quests[QuestManager & QuestProfile]
    Builder --> Player[Player Setup & Positioning]
```

## Componenti

### DeeplonautsLevelBuilder
- **Responsabilità e ciclo di vita**:
  - Classe statica con metodo menu `[MenuItem("Tools/Deeplonauts/Build Prototype Graybox Level")]`.
  - Distrugge la vecchia gerarchia di graybox (`_GRAYBOX_ROOT`) se già presente, prevenendo duplicati.
  - Ricostruisce ordinatamente:
    1. Geometria del canyon e della piana abissale.
    2. Modulo base scientifica DR-04 con paratia mobile `AirlockDoor`.
    3. Stazione di ricarica ossigeno `OxygenRefillStation`.
    4. Console di comunicazione e pod di rifornimento.
    5. Tre celle energetiche (`ItemPickup`) e il generatore principale (`ItemSocket`).
    6. Materiali URP con colori e proprietà fisiche/emissive appropriate.
    7. Generatore di particelle marine con `MarineSnowFollower`.
    8. Setup e riposizionamento della capsula giocatore (`PlayerCapsule`) con `PlayerInteraction` e `PlayerHands`.
    9. Generazione dell'asset di quest `Quest_Objective_1.asset` con reflection dei campi privati.
- **API pubbliche**:
  - `static void BuildLevel()`: Punto di ingresso invocato dall'editor.
- **Riferimenti obbligatori e comportamento se mancanti**:
  - Cerca `PlayerCapsule` o GameObject con tag `"Player"`. Se non trovato, genera l'ambiente ma avvisa sulla console per il posizionamento del player.

### PrologueSmokeCheck
- **Responsabilità**: in Play Mode trova il primo `DiverController`, verifica che sia abilitato e che abbia `StarterAssetsInputs`, forza e poi azzera `jump`/`jumpDown`, chiama `ResetMotion()` e verifica `CurrentSpeed == 0`.
- **API pubbliche**: `static void Check()`, richiamabile dal menu `Deeploration/Tests/Check Prologue Control Restored`.
- **Limite**: è un controllo manuale e parziale; non verifica Timeline, ripristino degli altri componenti, sottotitoli, scena o input reale.

### PrologueWave1Builder
- **Responsabilità**: Allestisce l'intero stack narrativo e cinematico della Wave 1: inizializza `LocalizationSettings` con locale `it`/`en`, genera la String Table Collection `Prologue` con chiavi per portello e 7 battute dell'intro, istanzia i 7 ScriptableObject `SubtitleLine`, genera le Timeline `Intro_Blockout.playable` ed `ExitTitle_Blockout.playable`, e configura la scena `SCN_Gameplay.unity` con `PrologueCanvas`, `SubtitlePanel`, `FadeOverlay`, `Prologue_Hatch` con `SimpleInteractable` e cancelli `CinematicControlGate`. Include dialog di conferma prima di rieseguire su scene già esistenti (nessuna auto-esecuzione all'avvio).
- **API pubbliche**: `static void BuildWave1()`, richiamabile dal menu `Deeplonauts/Prologue/Build Wave 1 Prologue Setup`.

### PrologueElevatorSceneBuilder
- **Responsabilità**: Genera e allestisce la scena isolata di discesa `SCN_Intro.unity`. Ricostruisce la cabina di blocking dell'ascensore `01_Elevator_Rig` con pavimento a collider spesso (5 metri verso il basso per protezione tunneling), pareti con apertura per oblò e vetro (`Porthole_Glass`), punto di ancoraggio vuoto `DROP_BLENDER_MESH_HERE` per la mesh importata da Blender, istanza del prefab `Player` allineata a terra rivolta verso l'oblò, illuminazione interna soffusa/d'emergenza e backdrop esterno `Treadmill_Environment` con pareti abissali, fascio di luce oceanica e `ParticleSystem` a velocità ascensionale per simulare la discesa rapida senza spostare l'ascensore nello spazio world. Configura inoltre la sequenza runtime (`ElevatorPrologueSequence`), il blocco del moto con freelook, i cubi treadmill, i dialoghi UI localizzati, il camera shake e la dissolvenza verso il gameplay. È rigorosamente manuale via MenuItem e protetto da dialogo modale per impedire la sovrascrittura di modifiche manuali o mesh accordate.
- **API pubbliche**:
  - `static void BuildElevatorScene()`: Genera la scena da zero (menu `Deeplonauts/Prologue/Build Elevator Prologue Scene`, protetta da dialog se la scena esiste).
  - `static void SetupElevatorSceneComponents()`: Configura o aggiorna la sequenza, i dialoghi, il camera shake e i cubi nella scena attiva (menu `Deeplonauts/Prologue/Setup Elevator Sequence & Dialogues`).

### PlayerPrefabValidator
- **Responsabilità**: controllo da menu (`Deeplonauts/Validate Player`), nato il 2026-10-13 dopo la ricostruzione del prefab per non doverla ripetere. Non modifica niente: scrive il resoconto in console (warning se ci sono problemi) e mostra una finestra con il conteggio.
  - Prefab `Assets/_Project/Prefabs/Player.prefab`: radice con rotazione zero e scala 1; figli diretti senza spostamento orizzontale dalla radice (stanno sopra i piedi); nessuno script mancante; nessun prefab annidato tranne i modelli (FBX); scala non uniforme segnalata come avviso, non come problema.
  - Ogni scena in `Assets/_Project/Scenes` (aperta in additivo e chiusa senza salvare se non è già aperta): radice dell'istanza senza inclinazione su X e Z e a scala 1; elenco degli override oltre la posa della radice, problema oltre 6; componenti od oggetti aggiunti o tolti solo in scena.
- **API pubbliche**: nessuna (metodi privati). Costanti: `PrefabPath`, `ScenesFolder`, `OverrideWarningThreshold` (6).
- **Limite**: la finestra di dialogo è modale, quindi da automazione vanno chiamati i metodi interni (`CheckPrefab`, `CheckScene`) via reflection.

### RockBlendDebugMenu
- **Responsabilità**: strumento di debug per `SG_Rock_Blend`; imposta la globale `_EnvRockBlendDebug` (rosso = contatto col suolo, verde = giuntura con le rocce vicine, blu = sedimento e cavità). Lo stato non è salvato e torna a 0 al riavvio dell'Editor.
- **API pubbliche**: nessuna (metodi privati). Dettagli completi in [EnvironmentShading.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EnvironmentShading.md).

### ColliderPrefixPostprocessor
- **Responsabilità**: in `OnPostprocessModel` cerca i discendenti il cui nome inizia con un prefisso (suffissi tipo `.001` ignorati) e aggiunge il collider sull'oggetto stesso, che in Blender è figlio del pezzo e quindi segue le parti mobili. Poi toglie il `MeshRenderer`, e per i primitivi anche il `MeshFilter`. Senza mesh logga un warning e salta.
  - `UBX_`: `BoxCollider`, center e size = bounds locali della mesh.
  - `USP_`: `SphereCollider`, center = bounds.center, radius = estensione massima (mezza dimensione maggiore).
  - `UCP_`: `CapsuleCollider`, direction = asse più lungo, height = quella lunghezza, radius = metà della maggiore fra le altre due.
  - `UCX_`: `MeshCollider` convex. `UMC_`: `MeshCollider` non convex. La mesh resta referenziata dal collider.
- **API pubbliche**: nessuna (callback di Unity). Nessuna opzione.
- **Strumento Blender** (`Collider_tools.py`, Blender 5.3): Text Editor -> Run Script, oppure installabile come add-on. Pannello nella sidebar N del 3D Viewport, tab "Collider", bottoni Box / Sphere / Capsule / Convex / Mesh sugli oggetti mesh selezionati. Crea `<PREFISSO><nome>` figlio del sorgente (posa conservata, stesse collezioni), display WIRE, `hide_render` False (finisce nell'FBX), senza materiali. Convex = convex hull della mesh valutata, decimato se supera 255 triangoli. Funzioni richiamabili senza UI: `create_box/sphere/capsule/convex/mesh(obj)`.
- **Limiti**: il box/sfera/capsula usano i bounds locali, quindi non seguono forme ruotate rispetto all'oggetto; la capsula Blender è solo visiva. Serve riesportare l'FBX dopo aver creato i collider. Le mesh dei collider UCX/UMC restano nel modello importato.
- **Stato**: implementato e verificato (2026-12-10) con un FBX di prova (cubo e cilindro ruotati, un collider per tipo): vedi Verifica.

### CableSplineBaker
- **Responsabilità**: classe statica di Editor, namespace `Deeplonauts.EditorTools`. Cuoce un pezzo del kit ripetuto lungo una spline (cavo a terra; dal 2026-12-15 notte anche il binario): i pezzi dritti di `SplineInstantiate` (0.5 m con tappi) si aprivano sulle curve e salivano e scendevano fra i nodi (2026-12-15, segnalato da Manu).
  1. Legge la mesh del prefab del pezzo nello spazio del prefab (asse lungo +Z, sezione centrata in X), ne ricava lunghezza del pezzo e quota minima (il pezzo poggia sul fondale con il suo punto più basso). Con `endCapsOnly` (cavo) tiene i triangoli dei tappi solo sul primo capo del primo pezzo e sull'ultimo capo dell'ultimo: fra pezzi contigui sarebbero facce nascoste. Tappo = normale lungo l'asse (`|n.z| ≥ 0.9`) **e** tutti i vertici entro `CapTol` (3 mm) da un capo del pezzo (dal 2026-12-16: le fasce di `KS_CavoEnergia` hanno 50 facce assiali interne, che prima sparivano). Una lista di triangoli per submesh: il pezzo può avere più materiali.
  2. Costruisce una sua tabella parametro → distanza (la spline valutata ogni 0.0125 m circa) e campiona la linea centrale della spline ogni 0.05 m di distanza vera. Fino al 2026-12-16 usava `SplineUtility.GetPointAtLinearDistance`, che sulle spline lunghe sbaglia: su `CavoEnergia_Z2` (135 m) a 26 m saltava 25 m di curva e si fermava a 70 m, così un pezzo si stirava per 32 m sul buco (screenshot di Manu dopo aver aggiunto nodi). Poi porta ogni campione sul fondale: raycast verso il basso da 5 m sopra, solo collider il cui nome inizia con `Cliff`, quota più vicina a quella della spline, più la distanza fra origine e punto più basso del pezzo. Rocce e prop non sollevano il pezzo. Senza fondale sotto il campione resta sulla spline. Con `smooth` > 0 la quota è mediata su una finestra di quei metri (binario: 1.5 m, perché è rigido).
  3. Ripete il pezzo un numero intero di volte (lunghezza adattata di poco perché l'ultimo finisca sul nodo finale) e piega ogni vertice nel riferimento del campione (avanti = tangente fra i vicini, su = Y del mondo). UV del trim copiate dal pezzo, UV2 con `Unwrapping.GenerateSecondaryUVSet`, indici a 32 bit.
  4. Senza tratti (cavo a terra, binario) salva la mesh in `Assets/_Project/Assets/Models/Generated/<Cable|Rail>_<scena>_<oggetto>.asset`, sopra l'asset esistente se c'è (GUID conservato; dal 2026-12-16 copia vertici, normali, UV e triangoli con l'API `Mesh` dopo `Mesh.Clear`: con `EditorUtility.CopySerialized` i dati cambiavano ma la Scene view continuava a mostrare la mesh vecchia, segnalato da Manu sul binario), e la assegna al figlio `CableMesh` (o `RailMesh`) dello `SplineContainer` (creato se manca) con i materiali del pezzo e flag statici `ContributeGI` e `BatchingStatic`. Nessun collider.
  5. Con tratti (cavo energia, `segLen` = `EnergySegment` 2 m): raggruppa i pezzi in tratti di circa 2 m, dal primo nodo della spline (la sorgente) all'ultimo. Cancella e ricrea `Generated/Energy_<scena>_<oggetto>.asset` con un tratto per sotto-asset (lo usano solo i figli del contenitore, il GUID non serve). Nel contenitore `Segmenti` (creato se manca, conservato fra un bake e l'altro con i suoi componenti e gli eventi che lo puntano) distrugge i figli e crea `Seg_000…` con i materiali del pezzo e flag statici. Se il contenitore ha una `AudioSource`, la usa come modello del ronzio: la spegne e ne copia le impostazioni su un figlio `Hum` al centro di un tratto ogni `AudioEvery` (4, ~8 m). Aggiunge `LampChain` al contenitore se manca.
- **API pubbliche**: `public static Mesh Bake(SplineContainer sc)` (cavo), `public static Mesh BakeRail(SplineContainer sc)` (binario), `public static Mesh[] BakeEnergy(SplineContainer sc)` (cavo energia, un elemento per tratto), `public static Mesh[] Bake(SplineContainer sc, string piecePrefab, float smooth, bool endCapsOnly, string prefix, string childName, float segLen = 0f)`: ritornano gli asset mesh salvati. Menu attivo solo con un oggetto selezionato che ha `SplineContainer`.
- **Riferimenti obbligatori**: `PF_KS_Cavo_Terra.prefab`, `PF_KG_Binario.prefab` e `PF_KS_CavoEnergia.prefab` ai percorsi fissi (costanti `PiecePrefab`, `RailPrefab`, `EnergyPrefab`); fondale con collider `Cliff*`.
- **Uso**: selezionare l'oggetto con lo `SplineContainer`, contesto **Spline** nell'overlay Tools della Scene view, spostare i nodi (l'altezza non conta, il cavo va sul fondale), tornare al contesto GameObject e rieseguire il menu del tipo giusto. Dal 2026-12-16 basta spostare i nodi: vedi «Auto-bake».
- **Auto-bake (2026-12-16, richiesta di Manu)**: `[InitializeOnLoad]`, ascolta `Spline.Changed`. Una spline già cotta (lo `SplineContainer` ha il figlio `Segmenti`, `RailMesh` o `CableMesh`) si ricuoce col tipo giusto appena il mouse è rilasciato (`GUIUtility.hotControl` 0) e la spline resta ferma 0.4 s (`AutoDelay`); più spline cambiate insieme si cuociono nello stesso giro. Il bake entra nello stesso passo di Undo della modifica (`Undo.CollapseUndoOperations`). Undo/Redo non lancia `Spline.Changed` e rimette i tratti del bake precedente, le cui mesh il bake energia ha già cancellato: `Undo.undoRedoPerformed` ricuoce le spline cotte con forma diversa da quella dell'ultimo bake (hash di nodi e matrice, tenuto in memoria fino al reload) o con mesh mancanti. Interruttore: menu `Deeplonauts/Cavo/Cuoci in automatico quando la spline cambia` (spunta, `EditorPrefs` `Deeplonauts.CableSplineBaker.Auto`, acceso di default); spento in Play. Limiti: il ribake dopo un Undo è una nuova operazione, quindi il Redo si perde; con Unity in secondo piano il ribake aspetta il prossimo aggiornamento dell'Editor. Frecce: se lo `SplineContainer` ha un figlio `Frecce` (`ArrowChild`), a ogni bake i suoi figli vanno sulla linea centrale cotta (asse del cavo, sul fondale) a `ArrowStart` 0.9 m + `ArrowEvery` 3 m · indice, orientati sulla tangente (dal 2026-12-16, prima andavano ripiazzate a mano). Verificato da codice su `CavoEnergia_Z0_Hub`: nodo spostato → ricotto; Undo → nodo e tratti tornati, 0 mesh mancanti.
- **Stato cavo energia (2026-12-16)**: implementato e cotto in `SCN_Gameplay` (`CavoEnergia_Z0_Hub` 44 m, 25 tratti; `CavoEnergia_Z2` 95 m, 53 tratti). Verificato da codice: 2 submesh per tratto, tappi solo ai capi, `LampChain` e modello del ronzio conservati al secondo bake. Visto in Scene view (emissione lime). Non verificato: cavo e binario esistenti non ancora ricotti con il nuovo filtro dei tappi.
- **Stato**: implementato e verificato da codice (2026-12-15) su `Cavo_Guida_Z2` di `SCN_Gameplay`: 36.8 m, 0 vertici sotto il fondale oltre 1 cm, nessun collider non-`Cliff` attraversato dalla linea centrale. Binario `Binario_Z1_Z2` (2026-12-15 notte): 53 m, 25.8k vertici; su celle da 0.5 m il punto più basso del binario sta al massimo 0.20 m sopra il fondale (21 celle su 241 oltre 0.10 m) e affonda al massimo 0.26 m (41 celle oltre 0.10 m). Non visto a schermo.

## Setup in Unity
- Per rigenerare il livello prototipo da zero (usare con cautela per non sovrascrivere modifiche manuali alla scena):
  1. Aprire la scena desiderata.
  2. Cliccare sulla barra dei menu di Unity: **Tools -> Deeplonauts -> Build Prototype Graybox Level**.
- Per creare un nuovo profilo creatura: **Create -> Deeploration -> Creature Profile** (dal `CreateAssetMenu` di `CreatureProfile`, vedi [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md)).

## Configurazione verificata in prefab e scene
- La scena `Prototype.unity` (rimossa il 2026-10-07 nel commit `f0fb87b`, recuperabile dalla storia di Git) è stata inizialmente impostata tramite `DeeplonautsLevelBuilder` e poi rifinita a mano con volumi post-processing URP e illuminazione ambientale.

## Limiti e problemi noti
- I builder `PrologueElevatorSceneBuilder` e `PrologueWave1Builder` e i materiali generati da `DeeplonautsLevelBuilder` puntano ancora a `Assets/_Project/Prototype/` (`Prologue_Elevator.unity`, `GameplayLoop_Blockout.unity`, `M_*.mat`). Il 2026-10-07 le scene sono state spostate in `Assets/_Project/Scenes/` e rinominate `SCN_Intro` (ex `Prologue_Elevator`) e `SCN_Gameplay` (ex `GameplayLoop_Blockout`); `Prototype.unity` è stata rimossa. Rigenerare con i builder crea scene e materiali al vecchio percorso senza toccare quelle attuali: aggiornare le costanti `SCENE_PATH` e `SCENE_DIR` prima di usarli.
- L'esecuzione di `BuildLevel()` elimina qualsiasi oggetto sotto `_GRAYBOX_ROOT`. Non invocare senza aver preventivamente committato o salvato la scena.
- Non usare `BuildLevel()` per preparare `SCN_Gameplay.unity`: la Wave 1 deve conservare la mappa importata e le modifiche manuali della scena.

## Verifica
- `PlayerPrefabValidator` (2026-10-13): prima della correzione del controllo segnalava il casco FBX come prefab annidato (il tipo va chiesto all'asset sorgente, non all'istanza); dopo, 0 problemi su prefab e tre scene, con 3 avvisi di scala non uniforme sulle mesh del casco (scala 89.8/100/100 dall'export FBX).
- `PrologueSmokeCheck` è stato eseguito in Play Mode con esito positivo (`PASS: controllo Diver e reset input`); verifica che il `DiverController` sia abilitato, gli input di salto funzionino e `ResetMotion()` azzeri `CurrentSpeed`.
- `PrologueWave1Builder` è stato eseguito con successo, generando asset di localizzazione, Timeline, canali segnali e allestimento della scena `SCN_Gameplay.unity`.

- `ColliderPrefixPostprocessor` (2026-12-10): FBX di prova da Blender 5.3 in background (cubo scala 1,2,0.5 ruotato e cilindro ruotato; Forward -Z, Up Y, FBX_SCALE_UNITS). Importati 5 collider corretti (UBX BoxCollider, USP SphereCollider, UCP CapsuleCollider, UCX MeshCollider convex, UMC MeshCollider non convex), senza MeshRenderer; MeshFilter rimasto solo su UCX/UMC (serve alla mesh referenziata). Box atteso size (2,2,2) in locale con lossyScale (1,2,0.5), cioè 2x4x1 in mondo come il cubo Blender: ottenuto (2,2,2) e (1,2,0.5). Capsula attesa h=3 r=0.5 sul lungo: ottenuto h=3 r=0.5. Sfera r=1 come atteso. Decimazione convex oltre 255 triangoli: sfera UV 48x24 ridotta a 242 triangoli (verificata in Blender).

## Sistemi collegati
- [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md)
- [Quests.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Quests.md)
- [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md)
- [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md)
