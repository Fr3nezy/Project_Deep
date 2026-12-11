# Hydropack
Ultima verifica: 2026-12-11

## Scopo e confini
Lo zaino a getti d'acqua che dà al diver la verticalità: tenendo premuto il salto spinge verso l'alto finché c'è carburante. Il carburante si ricarica solo appoggiati al fondale, quindi ogni volo obbliga a scegliere dove atterrare. La spinta fa rumore per le creature. Mentre il diver è staccato da terra (o finché il serbatoio non è di nuovo pieno) un dial a semicerchio attorno al mirino mostra la spinta rimasta (richiesta di Manu, 2026-12-11).

Nel flusso della slice è il premio della Z3 Lizardfish (posto d'ascolto militare) e serve per il gradino della gola di Z4 Leviathan e per le terrazze della Torre (vedi `Flusso-Slice.md` nel vault). Si trova in una cassa apribile: si trascina via il coperchio e si indossa con [E], come il modulo luce rossa.

Non fa parte del sistema: la gravità e il moto verticale, che restano di `DiverController` (vedi [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md)); il rumore verso le creature, emesso da `DiverStimulusSource` (vedi [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md)).

## File e componenti
- `Assets/_Project/Code/Player/Equipment/DiverHydropack.cs`: spinta, carburante, ricarica a terra, sblocco, rumore, audio in loop.
- `Assets/_Project/Code/Player/Feedback/HydropackDial.cs`: dial a semicerchio del carburante attorno al mirino.
- `Assets/_Project/Prefabs/Puzzle/HydropackCrate.prefab`: cassa da 100 con coperchio trascinabile e l'Hydropack dentro.
- `Assets/_Project/Assets/Models/Hydropack/SM_Hydropack.fbx`: mesh placeholder basic dello zaino (272 triangoli, senza materiali propri; sorgente `C:\Users\manue\Desktop\Deeplonauts\Blend\Hydropack.blend`).
- Fotogrammi del dial: `Assets/_Project/Assets/Models/O2Station/Screen/T_O2Dial_Arc_00..11.png`, gli stessi archi del dial della stazione O₂ (generatore `Assets/_Project/Code/Editor/Screens/gen_o2_dial.py`).

## Dipendenze e flusso dati
```mermaid
flowchart LR
    Input[StarterAssetsInputs.jump] --> Pack[DiverHydropack]
    Pack -->|Thrust, ThrustMaxSpeed| Diver[DiverController.ApplyGravity]
    Diver -->|IsGrounded| Pack
    Pack -->|NoiseRadius| Stim[DiverStimulusSource]
    Pack -->|Fuel, IsGrounded, IsUnlocked| Dial[HydropackDial]
    Crate[HydropackCrate: SimpleInteractable] -->|Unlock| Pack
    Cheat[CheatMenu] -->|Unlock| Pack
```
- `DiverHydropack.Update` scrive `DiverController.Thrust` a ogni frame; `DiverController.Update` (stesso GameObject, ordine di esecuzione non fissato) la legge in `ApplyGravity`. Un frame di ritardo al massimo.
- L'azione Jump (spazio) dell'Input System arriva in `StarterAssetsInputs.jump`. Prima del 2026-12-11 nessun sistema la usava.

## Componenti

### DiverHydropack
- **Responsabilità e ciclo di vita**: sta sul `PlayerCapsule` accanto a `DiverController` (`[RequireComponent]`). In `Awake` prende `DiverController`, `CharacterController` e `StarterAssetsInputs` dello stesso GameObject. In `Update`:
  - spinge se è sbloccato, `jump` è premuto, c'è carburante, `DiverController` e `CharacterController` sono accesi, `LockMovement` è falso e `ClimbSpeed` è 0 (niente spinta da seduti, sulle scale o durante le sequenze);
  - spingendo il carburante cala di `dt / fuelSeconds`; senza spinta, appoggiato al fondale e con il salto rilasciato cresce di `dt / rechargeSeconds` (col salto tenuto a serbatoio vuoto ricarica e spinta si alternavano: il diver restava sospeso a mezzo metro); in aria senza spinta resta fermo;
  - scrive `diver.Thrust` (`thrust` o 0) e `diver.ThrustMaxSpeed`;
  - avvia o ferma `thrustAudio` quando cambia lo stato di spinta.
  - `OnDisable` azzera spinta e audio.
- **Campi Inspector**:

| Campo | Tipo | Default | Significato |
|---|---|---|---|
| `unlocked` | bool | false | Già sbloccato all'avvio (prove). In gioco lo sblocca la raccolta |
| `thrust` | float ≥ 0 | 8 | Spinta verso l'alto in m/s², sommata alla gravità del profilo (−4.5): accelerazione netta 3.5 m/s² |
| `maxRiseSpeed` | float ≥ 0.1 | 3 | Velocità massima di salita, m/s |
| `fuelSeconds` | float ≥ 0.1 | 1.8 | Secondi di spinta con il serbatoio pieno |
| `rechargeSeconds` | float ≥ 0.1 | 1.5 | Secondi per riempire il serbatoio vuoto, appoggiati al fondale |
| `thrustNoise` | float ≥ 0 | 14 | Portata del rumore mentre spinge, m (creatura con sensibilità 1) |
| `thrustAudio` | AudioSource | null | Loop della spinta; vuoto = muto. Da riempire con una registrazione (regola dei suoni) |

- **API pubbliche**:
  - `void Unlock()`: sblocca con il serbatoio pieno ed emette `Unlocked`; le chiamate successive non fanno nulla. La chiamano la cassa e il menu cheat.
  - `event Action Unlocked`.
  - `bool IsUnlocked { get; }`, `bool IsThrusting { get; }`, `float Fuel { get; }` (0..1), `float NoiseRadius { get; }` (`thrustNoise` mentre spinge, altrimenti 0), `bool IsGrounded { get; }` (quello di `DiverController`).
- **Riferimenti obbligatori**: `DiverController` (garantito da `RequireComponent`). Senza `StarterAssetsInputs` non spinge mai.
- **Prestazioni di volo con i default** (misurate, vedi Verifica): stacco immediato, 3 m/s di salita dopo 0.9 s; serbatoio pieno: apice 5.2 m a 2.5 s; caduta fino a ~4 m/s da 3 m.

### HydropackDial
- **Responsabilità e ciclo di vita**: due quad 3D figli del mirino (`InteractionCrosshair`), come anello e ganasce: `Track`, tutti gli spicchi a `trackAlpha`, e `Fill`, il fotogramma con `ceil(Fuel × 12)` spicchi accesi da sinistra. In `Awake` cerca il `DiverHydropack` della scena se il campo è vuoto. In `LateUpdate` la visibilità va verso 1 se l'Hydropack è sbloccato e il diver è staccato da terra o il serbatoio non è pieno, altrimenti verso 0, a `response` al secondo. Texture e colore passano da `MaterialPropertyBlock` (`_BaseMap`, `_BaseColor`); renderer spenti ad alfa 0 o carburante 0 (il `Fill`). Sotto `lowFuel` il riempimento passa a `lowColor`.
- **Campi Inspector**: `DiverHydropack hydropack` (vuoto = cercato), `Renderer track`, `Renderer fill`, `Texture2D[] frames` (il fotogramma i ha i+1 spicchi), `Color color` (ambra `(1, 0.6, 0.15, 1)`), `Color lowColor` (`(1, 0.25, 0.1, 1)`), `float lowFuel` (0.25), `float trackAlpha` (0.1), `float response` (6).
- **API pubbliche**: nessuna.
- **Riferimenti obbligatori**: senza `track`, `fill` o `frames` non disegna la parte che manca; senza Hydropack in scena resta spento.

## Setup in Unity
1. `DiverHydropack` sul `PlayerCapsule` del prefab `Player`.
2. Sotto `MainCamera/InteractionCrosshair` un GameObject con `HydropackDial` e due figli `Track` e `Fill`: `MeshFilter` Quad, `MeshRenderer` con `M_Crosshair_Ring` (URP Unlit trasparente), ombre spente, scala (0.016, 0.016, 1). `frames` = `T_O2Dial_Arc_00..11`.
3. Cassa: istanza di `HydropackCrate.prefab`; nell'`onInteracted` dell'Hydropack aggiungere come prima chiamata `DiverHydropack.Unlock` sul `PlayerCapsule` della scena (il prefab non può riferire il player; la seconda chiamata, già nel prefab, spegne il pacco).

## Configurazione verificata in prefab e scene
- `Player.prefab`: `DiverHydropack` sul `PlayerCapsule` con i default, `thrustAudio` vuoto.
- `SCN_Gameplay`: `Player/MainCamera/InteractionCrosshair/HydropackDial` (il mirino è un oggetto della scena, non del prefab), `trackAlpha` 0.1.
- `HydropackCrate.prefab`:
  - `Body`: `SM_KA_Crate_100_Apribile_low` (1 × 0.75 × 1 m) con il suo `UBX_KA_Crate_100_Apribile` **spento**: è un box pieno che copriva il pacco anche a coperchio tolto.
  - `BodyColliders`: fondo da 0.1 m e quattro pareti da 0.06 m, alte 0.75.
  - `Lid` a y 0.751: `Rigidbody` 20 kg, `Grabbable` con i default, `BoxCollider` 1 × 0.3 × 1; figlio `Visual` = `SM_KA_Crate_100_Coperchio_low` con `UBX_KA_Crate_100_Coperchio` spento.
  - `Hydropack` a y 0.1: `BoxCollider` 0.5 × 0.5 × 0.3, `SimpleInteractable` («Indossa l'Hydropack», non riusabile, `onInteracted` → `GameObject.SetActive(false)`), `Visual` con istanza di `SM_Hydropack.fbx` ruotata −90° su X (l'FBX arriva con l'altezza sull'asse Z) e materiale della cassa (`MTL_TrimA`): ingombro 0.38 × 0.47 × 0.18 m, dentro il collider.
- Istanza in `Zones/Z2_Lizardfish/Z3_Vedetta/HydropackCrate` (dal 2026-12-11, richiesta di Manu: al posto dell'armadio della cabina, eliminato) a (−86.89, −9.10, −218.62), rot y 107.76 come l'armadio, retro a ~5 cm dalla parete inclinata della cabina, verificato con `Physics.ComputePenetration` contro `BLK_Z3L_Vedetta_Fusto` e `.001`; `Unlock` collegato. La cassa si apre sempre: la leva del relè non la blocca. Prima stava 3 m davanti al warp «Z3 Entrata».

## Estensione del sistema
- Modello vero dell'Hydropack: sostituire `Hydropack/Visual`; il collider di interazione resta.
- Suono: un `AudioSource` in loop sul `PlayerCapsule`, assegnato a `thrustAudio`.
- Mostrare l'Hydropack addosso (zaino visibile): ascoltare `Unlocked`.

## Limiti e problemi noti
- **Bug risolto (2026-12-11):** al playtest premendo spazio la spinta proseguiva fino a svuotare il serbatoio e a terra il carburante non si ricaricava. Causa: in `Assets/StarterAssets/InputSystem/StarterAssets.inputactions` l'azione `Jump` era `"type": "Button"` con `"expectedControlType": "Button"`; con `PlayerInput` in *Send Messages*, un `Button` invia `OnJump(InputValue)` solo alla pressione e non al rilascio, lasciando `StarterAssetsInputs.jump` bloccato su `true` (e bloccando la ricarica in `DiverHydropack`, che richiede `!input.jump`). Correzione: impostata `Jump` su `"type": "PassThrough"` con `"expectedControlType": ""` come `Sprint`, così `OnJump` riceve anche `value.isPressed == false` al rilascio. Verificati tutti i riferimenti a `jump`/`jumpDown`/`JumpInput` in `Assets/_Project/Code`: nessun chiamante rotto dal cambio.
- **Spinta modulabile (Manu, 2026-12-11):** chiusa. Con il rilascio corretto tenere e lasciare spazio dosa la spinta; playtest a mano di Manu: «funzionamento eccellente». Nessuna curva progressiva.
- **Pianificato, non implementato (Manu, 2026-12-11):** suoni (spinta, e gli altri eventi del pacco, solo da registrazioni), linea di dialogo di H.E.L.M. legata all'Hydropack, mesh vera del pacco, schermata di acquisizione con «SPACE to Use» sullo schermo quando si prende il pacco.
- Spinta solo verticale: la camminata orizzontale resta quella del fondale anche in aria (si guida il volo con WASD alla velocità di camminata).
- Placeholder: mesh basic senza materiali (2026-12-11), nessun suono, nessun effetto di bolle.
- Grounded entro ~0.57 m dal fondale (sfera di `DiverController`): negli ultimi 0.6 m di discesa la caduta è già frenata a 2 m/s e il carburante riprende a caricarsi.
- Il dial usa gli stessi archi a 12 spicchi del dial O₂: risoluzione di 1/12 di serbatoio.
- Indossarlo è un [E] su un oggetto, come il modulo luce rossa, non un gesto fisico.

## Verifica
2026-12-11, Play in `SCN_Gameplay`, warp «Z3 Entrata», **input simulato da tastiera reale (`Keyboard.current` via `InputSystem.QueueStateEvent` + `InputSystem.Update`)** con `Jump` su `PassThrough`:
- **tap 0,30 s da terra**: alla pressione `StarterAssetsInputs.jump == true`, `IsThrusting == true`, carburante scende (`1,000 -> 0,830` a `0,300 s`, quota `-21,511 -> -21,333`); al rilascio `jump == false` immediato e `IsThrusting == false` dal frame successivo (spinta dosabile tenendo/rilasciando);
- **volo 0,90 s con rilascio in aria e atterraggio**: in salita `jump == true`, `IsThrusting == true`, `IsGrounded` diventa `false` (carburante `1,000 -> 0,497`, quota `-19,790`); al rilascio in aria `jump == false`, `IsThrusting == false`, carburante fermo a `0,497` per tutta la fase in aria (`~1,65 s`, apice `-18,827`); all'atterraggio (`IsGrounded == true`) il carburante risale da `0,497` a `1,000` in `0,760 s` (coerente con `rechargeSeconds = 1,5`).

Verifiche precedenti (2026-12-11, Play in `SCN_Gameplay`, warp «Z3 Entrata», input simulato da codice con `jump` impostato direttamente):
- dial: cattura a mezz'aria con carburante 0.5, metà sinistra dell'arco piena e metà destra tenue attorno al punto del mirino; traccia poi abbassata da 0.2 a 0.1 per il contrasto;
- cassa: un raggio verso il pacco colpisce `Lid` a coperchio chiuso, `Hydropack` a coperchio spostato di 1.5 m; `onInteracted` porta `IsUnlocked` a vero e spegne il pacco. Il coperchio a riposo resta a y 0.750;
- salto tenuto 6 s da fermo: apice 5.17 m a 2.5 s, carburante 0 a 2 s, atterraggio a 4 s.

**Non verificato:** gioco a mano da parte di Manu con tastiera/controller fisici, trascinamento del coperchio con il mouse vero, cheat dal menu in runtime, reazione delle creature al rumore della spinta.

## Sistemi collegati
- [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md): `Thrust`, `ThrustMaxSpeed`, `VerticalVelocity`, grounded.
- [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md): rumore della spinta in `DiverStimulusSource`.
- [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md): mirino che ospita il dial.
- [DevTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/DevTools.md): «Dai l'Hydropack» nel menu cheat.
- [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md): `Grabbable` del coperchio, `SimpleInteractable` del pacco.
