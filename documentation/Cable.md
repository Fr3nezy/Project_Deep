# Cable — cavo fisico trascinabile
Ultima verifica: 2026-12-11

## Scopo e confini
Cavo che il sub tira da un rocchetto fisso fino a una presa: la spina è un `Grabbable` qualunque, la presa un `GrabSocket` qualunque, il cavo in mezzo è una corda fisica a particelle che si posa sul fondale, scorre sulle gobbe e, a fine lunghezza, trattiene la spina. Disegnato come tubo di mesh; dove struscia sul fondo fa rumore per le creature.

Coperto qui: `PhysicsCable`, il prefab `CableReel`, i materiali del cavo, i due cavi spenti della Z2 di gioco (scena `Z3_Viperfish`) e il cavo del blocking Z3 Lizardfish.
Non coperto: presa e trascinamento (`PlayerGrab`, `Grabbable`, `GrabSocket`, `SocketGroup` in [Interaction.md](Interaction.md)), stazioni O₂ ([Environment.md](Environment.md)).

## File e componenti
- `Assets/_Project/Code/Interaction/PhysicsCable.cs`: simulazione e disegno del cavo.
- `Assets/_Project/Prefabs/Puzzle/CableReel.prefab`: rocchetto placeholder + ancoraggio + spina + cavo.
- `Assets/_Project/Materials/Environment/M_Cable.mat` (URP Lit, (0.32, 0.24, 0.05)), `M_CableReel.mat` ((0.18, 0.18, 0.17)), `M_CablePlug.mat` ((0.55, 0.38, 0.05)).

## Dipendenze e flusso dati
1. `FixedUpdate`: integrazione Verlet delle particelle libere (velocità smorzata + gravità ridotta), estremi fissati su `anchor` e sul punto d'attacco della spina.
2. `iterations` passate di vincoli **solo in trazione**: un segmento più corto di quello a riposo non spinge, quindi il cavo si raccoglie senza esplodere.
3. Collisioni per particella: `SphereCastNonAlloc` dalla posizione precedente (trigger ignorati, collider della spina ignorato), arresto al contatto e scorrimento del moto restante sul piano della superficie, poi `Depenetrate` (`OverlapSphereNonAlloc` + `Physics.ComputePenetration` con una sfera di prova nascosta su Ignore Raycast).
4. Lunghezza del percorso → `Excess` oltre la lunghezza a riposo (oltre `maxLength` con `payOut`, che prima fa uscire cavo dal verricello se la spina è in mano) → forza sulla spina verso la particella precedente, `min(Excess × tensionStiffness, maxTension)`; con la spina in mano la forza va nel baricentro, da libera nel punto d'attacco.
5. Rumore: le particelle che in questo passo hanno toccato una superficie (sweep o depenetrazione) sono segnate `touching`; la più veloce dà `noiseRadius = (velocità − quietSpeed) × noisePerSpeed` e il suo punto. `EmitStimuli` lo passa a `CreatureManager` come `CreatureStimulus.Noise(punto, noiseRadius, fromPlayer: true)` quando supera 0.05 m: il cavo trascinato sul fango è rumore del sub, lo sentono anche le lucertole.
6. `LateUpdate`: estremi sui transform interpolati, poi `WriteTube` scrive gli anelli del tubo (frame a trasporto parallelo) nello spazio locale della radice e ricalcola i bounds.

Con `maxTension` (900 N) sopra `PlayerGrab.maxForce` (400 N) il sub non riesce a portare la spina oltre la lunghezza: la distanza dalla mano cresce e `PlayerGrab` rilascia a `breakDistance` (2.5 m). Nessun codice in più per il fine corsa.

## Componenti
### PhysicsCable
- Responsabilità e ciclo di vita: `MonoBehaviour` sealed, `IStimulusSource`, `[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]`, namespace `Deeploration.Interaction`. In `Awake` crea `ceil(maxLength / segmentLength) + 1` particelle stese in linea retta tra ancoraggio e spina, ognuna sollevata sopra il fondale con un raycast, la sfera di prova `CableProbe` (`HideAndDontSave`, layer 2, trigger) e la mesh del tubo (`BuildTube`: un anello di `tubeSides + 1` vertici per particella, UV da `uvAround`/`uvAlong`/`uvAlongU`, default v lungo il cavo, `MarkDynamic`, `HideFlags.DontSave`, assegnata al `MeshFilter`). `OnEnable`/`OnDisable` registrano e tolgono la sorgente da `CreatureManager`; `OnDestroy` distrugge la mesh. Simula in `FixedUpdate`, disegna in `LateUpdate`. Numero di particelle fissato all'avvio: cambiare `maxLength` in Play non ha effetto.
- Campi Inspector:

| Campo | Tipo | Default | Significato |
|---|---|---|---|
| `anchor` | Transform | null = questo transform | Punto fisso da cui esce il cavo |
| `plug` | Grabbable | null | Spina all'altro capo (con Rigidbody) |
| `plugAttachLocal` | Vector3 | (0, 0, −0.15) | Punto d'attacco del cavo nello spazio della spina |
| `maxLength` | float ≥ 0.1 (≥ 1 fino al 2026-12-11) | 30 | Lunghezza a riposo; con `SetLength` anche la massima, m |
| `payOut` | bool | falso | Verricello (dal 2026-12-11): il cavo parte lungo quanto la distanza fra gli estremi più `payOutSlack` e si srotola solo mentre la spina è in mano e lo tira, fino a `maxLength`; non si riavvolge. `Excess` e la tensione contano oltre `maxLength`. Acceso su `CableReel.prefab`, spento sul tubo O₂ che usa `SetLength` |
| `payOutSlack` | float ≥ 0.05 | 0.3 | Con `payOut`: metri di cavo lasco oltre quelli tirati |
| `segmentLength` | float 0.1–1 | 0.25 | Distanza tra particelle, m |
| `iterations` | int 1–60 | 24 | Passate dei vincoli per passo fisico |
| `gravity` | float ≥ 0 | 2.5 | Gravità in acqua, m/s² |
| `damping` | float 0–1 | 0.08 | Smorzamento della velocità per passo |
| `collisionMask` | LayerMask | tutto | Layer con cui il cavo collide |
| `radius` | float ≥ 0.005 | 0.04 | Raggio di collisione della particella, m |
| `skin` | float ≥ 0 | 0.01 | Margine dalle superfici, m |
| `friction` | float 0–1 | 0.6 | Quota di velocità persa a ogni contatto |
| `tensionStiffness` | float ≥ 0 | 1500 | N per metro oltre la lunghezza |
| `maxTension` | float ≥ 0 | 900 | Forza massima sulla spina, N |
| `tubeRadius` | float ≥ 0.005 | 0.03 | Raggio del tubo disegnato, m |
| `tubeSides` | int 3–16 | 6 | Lati del tubo |
| `uvAround` | Vector2 | (0, 1) | UV attorno al tubo, da x a y (su un trim: la fascia del tubo). Dal 2026-12-11 |
| `uvAlong` | Vector2 | (0, 1) | UV lungo il tubo: x all'ancoraggio, y unità per metro di lunghezza a riposo. Dal 2026-12-11 |
| `uvAlongU` | bool | false | Lungo il tubo varia U e il giro sta su V (fasce orizzontali dei trim); spento = come prima, lungo varia V. Dal 2026-12-11 |
| `creatures` | CreatureManager | null = il primo in scena | Chi riceve il rumore |
| `noisePerSpeed` | float ≥ 0 | 8 (4 fino al 2026-11-29) | Metri di raggio del rumore per m/s oltre `quietSpeed` |
| `quietSpeed` | float ≥ 0 | 2 (0.3 fino al 2026-11-29) | Sotto questa velocità il cavo che struscia è muto, m/s. 2 = muto camminando con la spina, rumoroso correndo o a strattoni (misure in *Verifica*) |
| `currentLength` | float | — | Debug, sola lettura |
| `noiseRadius` | float | — | Debug, raggio dell'ultimo rumore |

- API pubbliche: `float CurrentLength { get; }` (lunghezza del percorso, m), `float Excess { get; }` (metri oltre la lunghezza a riposo, o oltre `maxLength` con `payOut`; 0 se lento), `Grabbable Plug { get; }`, `Transform Anchor { get; }` (ancoraggio, o questo transform), `Vector3 PlugEnd { get; }` (punto d'attacco sulla spina, nel mondo), `void SetLength(float meters)` (dal 2026-12-11: nuova lunghezza a riposo fra 0.01 m e `maxLength`; cambia il passo fra le particelle, non il loro numero, e riscrive le UV lungo il tubo; prima di `Awake` non fa nulla), `float NoiseRadius { get; }` (raggio del rumore di questo passo, 0 se muto), `void EmitStimuli(List<CreatureStimulus> output)` (da `IStimulusSource`).
- Senza `CreatureManager` in scena il cavo funziona ma non fa rumore.
- Riferimenti obbligatori: `plug`. Senza spina `FixedUpdate` e `LateUpdate` non fanno nulla (il cavo resta fermo dove è stato creato). Spina cinematica (inserita in una presa): niente forza di tensione, il cavo continua a posarsi.

## Setup in Unity
1. Trascinare `CableReel.prefab` in scena, rocchetto appoggiato al fondale, ruotato verso la presa.
2. La spina nasce nel `Dock` del rocchetto (collegare un evento a `Dock.AllowEject` per liberarla). Senza `Dock`, mettere `CablePlug` a 1-3 m dal rocchetto, sopra il terreno: se coincide con l'ancoraggio il cavo parte raccolto in un punto. Su un pendio controllare il terreno **sotto la spina**, non sotto il rocchetto: il fondale è un `MeshCollider` a foglio e una spina che parte anche pochi cm sotto la superficie ci cade attraverso (successo il 2026-11-29 con `Cavo_Z3_Ripetitore`, spina finita a y −47).
3. Misurare il percorso reale fino alla presa e impostare `maxLength` al percorso + 15-35 %: la lunghezza è la leva del puzzle.
4. Sulla presa (`GrabSocket`) mettere `acceptedItemId = cable_plug` **come override di scena**: `PowerStation.prefab` resta su `power_cell` per la chiusa 1 (`O2Station.prefab` non ha una presa: verificato il 2026-12-10).
5. Cablare `onSocketed` della presa su ciò che il cavo alimenta.

## Configurazione verificata in prefab e scene
**Dal 2026-12-11 (sera)** `CableReel.prefab` non ha più la spina a cubo:
- `CablePlug`: mesh `Attachment` di `SM_O2Station_v2_low` (l'innesto della stazione O₂, `MTL_TrimB`) in `CablePlug/Mesh` ruotata 270° in x, `BoxCollider` centro (0, 0.115, 0) lati 0.22 × 0.26 × 0.22, `Grabbable.grabMode` **Locked** (in mano resta dritta, rivolta come lo sguardo, e non urta nulla).
- Tubo come il tubo della stazione O₂: `MTL_TrimB`, `tubeRadius` 0.0225, `tubeSides` 6, `uvAround` (0.719, 0.782), `uvAlong` (0.39, 0.48), `uvAlongU` vero; `segmentLength` 0.5, `plugAttachLocal` (0, 0.229, 0). Fisica e rumore invariati.
- `Dock` (figlio, (0, 0.55, 0.62)): `GrabSocket` `cable_plug` con trigger 0.3 m, `allowEject` falso nel prefab. La spina parte inserita qui (cinematica, non può cadere nel terreno) e non si prende finché un evento non mette `AllowEject` a vero. `onUnsocketed` spegne il `BoxCollider` del `Dock`: senza, la spina tenuta in mano vicino al verricello ci si riagganciava.

In scena, `Zones/Z2_Lizardfish/Z3_Puzzle` (puzzle Z3 a due tratte, approvato da Manu il 2026-12-11; per ora c'è solo la tratta 1):
- `Cavo_Z3_Tratta1`: verricello fuori dalla porta della Vedetta a (−81.3, −29.53, −212), `maxLength` 55, con `GroundSnap`.
- `Slitta_Z3` a (−55.5, −19.42, −187), a 42 m in linea di salita dal verricello (3 balzi di Hydropack): blocking a cubi (`M_CableReel`) con `Presa_Slitta` (`GrabSocket` `cable_plug`, `SphereCollider` trigger r 0.8, `allowEject` falso, senza magnete) e un secondo `Attachment` capovolto come attacco. `gazeRange` 3: con la spina in mano, guardare la presa entro 3 m la aggancia. È l'unica via: la spina in mano non genera contatti, quindi il trigger non scatta. La spina entra e scivola sull'attacco.
- `Leva_Rele` in cabina: `startLocked` falso; `onPulled` → `Dock.AllowEject = true` (non ferma più il ping). **Per ora il blocco è spento:** il `Dock` in scena ha `allowEject` vero (2026-12-11, Manu non riusciva a prendere la spina durante la prova del cavo), quindi la spina si prende senza tirare la leva. `Presa_Slitta.onSocketed` → `SonarPing.StopPinging`.
- Spenti (non cancellati): `Cavo_Z3_Ripetitore`, `Z3_Bunker`, `NavalMine_Z3_Porta`.
- Verificato in Play via script il 2026-12-11 con `payOut`: presa senza leva, 0,9 m di cavo a riposo, 1,4 m dopo 8 s con la spina in mano da fermo, 43,2 m usciti alla slitta (35,7 m in linea d'aria), spina agganciata.

Storico:
- `CableReel.prefab` (dal 2026-11-29): radice con `MeshFilter` + `MeshRenderer` (`M_Cable`) e `PhysicsCable` (tubo e rumore ai default del codice) (`collisionMask` = Default, Obstacle, Seafloor); `Reel` cilindro con `BoxCollider`; `CableAnchor` a y 0.95; `CablePlug` a (0, 0.2, 2) con `Rigidbody` massa 4, `Grabbable` (`itemId = cable_plug`, `stimulusReach = 0` → la spina non attira creature, prompt «Tieni premuto il tasto sinistro per tirare il cavo»), `Visual` cubo 0.16 × 0.16 × 0.3 con `BoxCollider`, `Pins` senza collider.
- `SCN_Gameplay`, `Zones/Z3_Viperfish/Z3_Puzzle` (2026-11-21). **Dalla notte del 2026-11-21 i due cavi sono disattivati** (flusso ristrutturato: la Z3 si gioca solo con le celle, il cavo si impara in Z2 Lizardfish). Restano in scena spenti come riferimento per la Z2; le prese delle stazioni non accettano più `cable_plug` (vedi [Environment.md](Environment.md)). Configurazione com'era:
  - `Cavo_A_bocca`: rocchetto a (53, −21.0, −145.5), in testa al nastro; presa di `Stazione_O2_A_bocca` a 12.9 m in linea d'aria; `maxLength` 24.
  - `Cavo_B_gradone`: rocchetto a (90, −4.0, −98.7) sul gradone, unico punto piano alla quota della presa entro 22 m; presa di `Stazione_O2_B_gradone` a 22 m; `maxLength` 30.
  - Le due `PowerSocket` delle stazioni hanno `acceptedItemId = cable_plug` e `requireSeating` spento (snap all'ingresso nel trigger da 1.45 m, magnete 0.7 m invariato); `onSocketed` invariato (`SafeOxygenStressZone.PowerOn` + `Beacon_Unpowered.SetActive(false)`).
- `SCN_Gameplay`, `Zones/Z2_Lizardfish/Z3_Puzzle/Cavo_Z3_Ripetitore` (blocking Z3 di gioco, 2026-11-29, proposta non approvata): rocchetto a (−61, −22.72, −166) ruotato −90° in y, spina alzata a (−63, −22.24, −166) sopra il pendio; `maxLength` 100, `segmentLength` 0.5 (201 particelle); presa `Ripetitore_Z3_Presa` dentro il bunker a (−125.2, −16.64, −195), 70 m in linea d'aria. La presa è un `PowerStation.prefab` con override `acceptedItemId = cable_plug`, `requireSeating` spento, `rejectedItemId` vuoto. Configurazione completa e puzzle in [Environment.md](Environment.md).

- `O2Station.prefab`, `Hose/HoseTube` (2026-12-11, rifatto la sera): tubo dell'innesto della stazione O₂ che esce dalla fine della spirale di `OxPipe`. A riposo 0.2 m con la spina `HosePlug` dinamica che penzola; in ricarica `O2StationHose` lo allunga con `SetLength` fino al casco (circa 1.5 m dall'angolo della pedana) e muove la spina cinematica. `maxLength` 2.6 (angoli dei trigger di ricarica a 2.17-2.32 m dall'ancoraggio ad altezza testa), `segmentLength` 0.1, `gravity` 0.3, `collisionMask` nulla, `tubeRadius` 0.0225, `tubeSides` 6, UV come `OxPipe` su `MTL_TrimB` (`uvAround` (0.719, 0.782), `uvAlong` (0.39, 0.48), `uvAlongU`), `noisePerSpeed` 0 (muto). Configurazione e prova in [Environment.md](Environment.md).

## Estensione del sistema
- Cavi fissi decorativi della compagnia: stesso componente con la spina cinematica già nella presa.
- Cavi che si accendono a facility attiva: emissione su `M_Cable` (o un'istanza del materiale) legata a `onSocketed`.
- Rumore anche dal cavo teso che vibra, non solo da quello che struscia: oggi un cavo sospeso tra due gobbe è muto.

## Limiti e problemi noti
- Con `payOut` il cavo resta dove è uscito e struscia poco: fa molto meno rumore per le creature di prima, quando i 55 m erano tutti a terra e si trascinavano. Da giudicare in prova.
- **Spina che ruota in modo strano quando la si prende** (playtest di Manu, 2026-11-21): **corretto il 2026-12-11** con il modo `Locked` sulla spina e, in `PullPlug`, tensione nel baricentro quando la spina è in mano (`plug.IsHeld`); da libera resta all'attacco. Da riprovare a mano.
- L'aggancio a sguardo non controlla cosa c'è in mezzo: entro `gazeRange` aggancia anche attraverso una roccia sottile.
- La tratta 1 non si fa a piedi: la salita diretta è di circa 42 m con 3 balzi di Hydropack; la rampa a piedi è di circa 158 m, oltre i 55 m di cavo.
- Le prese delle stazioni O₂ sono ancora quelle della cella.
- Il cavo non collide con il sub (Player escluso dalla maschera) né con le creature: ci passano attraverso.
- Una particella finita molto sotto un `MeshCollider` a foglio non viene vista da `ComputePenetration` e non risale; non succede durante la simulazione perché ogni spostamento è spazzato da una posizione fuori, solo con teletrasporti della spina attraverso il terreno.
- Le particelle in eccesso, a cavo lento, si raccolgono dentro il collider della spina (non visibili).
- Il tubo ha `tubeSides` fissi e nessun LOD: 201 particelle × 7 vertici = 1407 vertici riscritti ogni frame per cavo, anche lontano.
- Il rumore parte solo dalle particelle a contatto e prende la più veloce: un cavo lungo trascinato piano fa lo stesso rumore di uno corto.
- Rocchetto, spina e materiali sono placeholder di blocking.
- La motivazione narrativa (rocchetti come cassette di giunzione ancora sotto tensione della linea dell'escavatore) è una proposta da confermare con Manu.

## Verifica
2026-11-21, Play mode con passi chiamati a mano (editor senza focus):
- Stesa iniziale sopra il fondale, nessun NaN.
- Spina portata lungo il fondale fino alle prese: A 15.6 m su 24, B 24.4 m su 30; tutti i segmenti ≤ 0.252 m su 0.25 dopo la correzione dello scorrimento (prima il cavo si incollava alle gobbe con segmenti fino a 18 m).
- Spina portata 15 m oltre: `Excess` 20.8 m, forza 900 N.
- Riavvolgimento tornando indietro: lunghezza da 33.6 a 3.2 m.
- Costo: 0.3 ms per passo fisico per un cavo da 97 particelle.
- Playtest di Manu (2026-11-21): base approvata; spina che ruota in modo strano in mano; inserimento non provato (manca la mesh del socket).
- Non verificato: presa reale col sub (strattone, rilascio a `breakDistance`), inserimento con `requireSeating` e magnete.

2026-11-29, Play mode con frame forzati da `EditorApplication.update` (editor senza focus), cavo `Cavo_Z3_Ripetitore`:
- Tubo creato: 1407 vertici, compila senza errori; i tre `PhysicsCable` di scena hanno `MeshRenderer` con `M_Cable` e nessun `LineRenderer` rimasto.
- Spina ferma sul pendio dopo l'alzata (prima cadeva sotto il fondale).
- Rumore: spinta della spina a 2.9 m/s → `NoiseRadius` 1.04 m in assestamento e uno stimolo `FromPlayer` nel manager.
- `GrabSocket.Insert` chiamato da codice: spina nella presa, cavo posato 80.8 m su 100, `Excess` 0, eventi della presa partiti.
- Taratura del rumore (2026-11-29, decisione di Manu: il cavo «non deve strusciare continuamente, ma a seconda di come lo sposti», o se si corre): in Play, `Cavo_Z3_Ripetitore` con la spina cinematica trascinata 0.9 m sopra il fondale verso (−1, 0, −0.45) per 7 s a 1.45 m/s (camminata del sub con la spina, ×0.91) e 7 s a 2.55 m/s (corsa), primi 1.5 s di ogni tratto scartati. Velocità della particella più veloce a contatto: camminata mediana 1.49, p99 1.74, massimo 1.76 m/s; corsa mediana 2.62, p90 2.86, p99 3.42, massimo 6.78 (frusta del cavo), mai sotto 2.2. Con `quietSpeed` 0.3 il cavo faceva rumore nel 94% dei frame anche camminando (fino a 6 m). Con 2: camminata muta in tutti i frame misurati, corsa rumorosa in tutti; con `noisePerSpeed` 8 la corsa fa circa 5 m (p90 6.9 m, ×1.5 di udito della lucertola), uno strattone forte di più. Valori nel codice e in `CableReel.prefab`. Riprova coi valori nuovi e la velocità vera con la spina (4 kg, `massForHalfSpeed` 80 della scena → ×0.95): camminata a 1.52 m/s muta in 629 frame su 629; corsa a 2.67 m/s rumorosa in 628 su 628, raggio mediano 5.6 m, p90 6.4 m, massimo 29.6 m (strattone).
- Non verificato: camminata a mano (la misura usa la spina cinematica, non il sub che nuota), trascinamento a mano per 70 m tra le mine e sul pendio, resa del tubo in Game view, quanto il rumore del cavo svegli davvero le lucertole, rotazione strana della spina (non toccata).

## Sistemi collegati
[Interaction.md](Interaction.md), [Environment.md](Environment.md), [Landmark.md](Landmark.md).
