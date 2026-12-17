# Player Movement
Ultima verifica: 2026-12-17

## Scopo e confini
Gestisce la locomozione sul fondale marino del diver in scafandro pesante ispirata a *SOMA*. Non prevede salto convenzionale né manovre 6DOF in acqua libera: il movimento è vincolato al contatto col fondale tramite `CharacterController`, con inerzia percepibile, roll/pitch del casco e head-bob sinusoidale legato al passo. La verticalità è dell'Hydropack, componente a sé (`DiverHydropack`, reference [Hydropack.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Hydropack.md)) che imposta `Thrust`.
Il sistema calcola lo sforzo fisico del movimento e lo espone come fonte di consumo di ossigeno (`IOxygenDrainSource`).

## File e componenti
- `Assets/_Project/Code/Player/Movement/DiverController.cs`: MonoBehaviour principale per la fisica, la camminata, il bobbing della camera e l'emissione del drain O₂.
- `Assets/_Project/Code/Player/Movement/DiverProfile.cs`: ScriptableObject per la configurazione dei parametri fisici, cinematici, head-bob e consumo O₂.
- `Assets/_Project/Code/Player/Movement/BasicRigidBodyPush.cs`: Utility per spingere oggetti fisici (`Rigidbody`) collidendo con il `CharacterController`.

## Dipendenze e flusso dati
- **Input**: Legge `StarterAssetsInputs` (`move`, `look`, `sprint`) sullo stesso GameObject.
- **Fisica**: `CharacterController.Move()` chiamato in `Update()`.
- **Camera Root**: Modifica la posizione locale di `cameraTarget` in `Update()` per l'oscillazione del passo (head-bob), e ruota il diver (yaw su Transform orizzontale) e il target (pitch verticale) in `LateUpdate()`.
- **Ossigeno**: Implementa `IOxygenDrainSource.GetOxygenDrainPerSecond()`, interrogato da `OxygenSystem`.

```mermaid
flowchart LR
    Inputs[StarterAssetsInputs] --> Diver[DiverController]
    Profile[DiverProfile] --> Diver
    Diver --> CC[CharacterController.Move]
    Diver --> Cam[cameraTarget localPosition/Rotation]
    Diver -.->|IOxygenDrainSource| Oxy[OxygenSystem]
```

## Componenti

### DiverController
- **Responsabilità e ciclo di vita**:
  - `Awake()`: Cache di `CharacterController`, `StarterAssetsInputs`, posizione neutra di `cameraTarget`, validazione profilo.
  - `Update()`: Controllo fondale (`GroundedCheck`), calcolo gravità (`ApplyGravity`), calcolo velocità e moto con inerzia (`Move`), applicazione head-bob prima del campionamento Cinemachine (`ApplyHeadBob`).
  - `LateUpdate()`: Rotazione visuale yaw del diver e pitch del casco (`RotateView`). Dal 2026-12-17, quando `PlayerInput.currentControlScheme == "Gamepad"`, la scala di `input.look` usa la base ridotta `PadBaseLookScale = 0.5f` moltiplicata per `GameSettings.PadSensitivity * Time.deltaTime` (mentre il mouse usa `GameSettings.MouseSensitivity`) e l'inversione verticale combina `profile.invertLookY` con `GameSettings.InvertPadY` o `GameSettings.InvertMouseY`.

- **Campi Inspector**:
  - `DiverProfile profile` (default: `null`): Riferimento obbligatorio alla configurazione fisica.
  - `Transform cameraTarget` (default: `null`): Target di rotazione verticale della camera (pitch del casco).
  - `LayerMask groundLayers` (default: `~0` / Everything): Layer considerati fondale calpestabile.
  - `float groundedOffset` (default: `-0.14f`): Offset verticale della sfera di contatto col fondale rispetto alla base della capsula.
  - `float groundedRadius` (default: `0.5f`): Raggio della sfera di contatto col fondale. La sfera scende circa 0.57 m sotto la base della capsula: fino a quella quota il diver conta come appoggiato.
  - Il controllo esclude sempre il layer del diver (`groundLayers & ~(1 << gameObject.layer)`, dal 2026-12-11): con la maschera `~0` la sfera toccava la capsula stessa e `grounded` restava sempre vero, quindi la caduta era fissa a 2 m/s e il rumore di atterraggio non partiva mai.
  - `bool grounded` (debug sola lettura): Indica se il diver poggia sul fondale.
  - `float currentSpeed` (debug sola lettura): Velocità scalare orizzontale attuale in m/s.
  - `bool lockMovement` (default: `false`): Se abilitato, blocca la locomozione orizzontale e l'accelerazione mantenendo attiva la rotazione della visuale (freelook) e la gravità.
- **API pubbliche**:
  - `bool LockMovement { get; set; }`: Proprietà per attivare/disattivare il blocco della locomozione; quando impostata a `true`, azzera immediatamente `horizontalVelocity` e `currentSpeed`.
  - `Vector3 CameraBasePosition { get; set; }`: Quota e offset base della camera (altezza occhi eretta standard).
  - `Transform CameraTarget { get; }`: Il `cameraTarget` assegnato in Inspector, per le sequenze scriptate che animano la testa (`PlayerWakeUpSequence`, `HatchExit`).
  - `float ViewRoll { get; set; }` (default 0): Roll fisso della visuale in gradi, sommato a quello del head-bob in `RotateView()` e in `ResetMotion()`. Usato da seduto sul sedile inclinato della capsula; `HatchExit` lo riporta a 0.
  - `void LimitView(Vector2 yaw, Vector2 pitch)` (dal 2026-12-15): limiti della visuale da seduti, in gradi assoluti nel mondo per lo yaw, applicati in `RotateView()`. Usato da `IntroDescent`; senza chiamata valgono solo `lookDownLimit` e `lookUpLimit`.
  - `void SetViewPitch(float pitch)`: Imposta pitch corrente e target della visuale senza smorzamento (limitato da `lookDownLimit`/`lookUpLimit`), per riprendere il controllo dalla posa di una sequenza senza scatti.
  - `float SpeedMultiplier { get; set; }` (default 1, dal 2026-11-10): moltiplica `walkSpeed` e `sprintSpeed` in `Move()`. Lo abbassa `PlayerGrab` mentre il diver trascina un oggetto pesante (vedi [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md)).
  - `event Action OnFootstep`: Invocato a ogni appoggio del piede a terra durante la falcata.
  - `float CurrentSpeed { get; }`: Restituisce `currentSpeed`.
  - `bool IsGrounded { get; }`: Restituisce `grounded`.
  - `float GetOxygenDrainPerSecond()`: Calcola il consumo di O₂ in base a andatura (walk/sprint) e velocità effettiva (`effortDrain * (currentSpeed / profile.sprintSpeed)`).
  - `float Thrust { get; set; }` (dal 2026-12-11, default 0): spinta verso l'alto in m/s² sommata a `profile.gravity` in `ApplyGravity`. Con spinta e diver appoggiato in discesa la velocità verticale riparte da 0 (stacco immediato, senza recuperare i −2 m/s del contatto); in salita è limitata a `ThrustMaxSpeed`. La imposta `DiverHydropack` a ogni frame.
  - `float ThrustMaxSpeed { get; set; }` (default 3): velocità massima di salita sotto spinta, m/s.
  - `float VerticalVelocity { get; }`: velocità verticale corrente, m/s, positiva in salita.
  - `float ClimbSpeed { get; set; }` (dal 2026-12-02, default 0): impostato da `Ladder`. Se > 0 `ApplyGravity` non applica gravità e la velocità verticale vale `input.move.y * ClimbSpeed`, invertita quando `cameraTarget.forward.y < -0.5` (guardando in basso avanti scende); la camminata orizzontale resta attiva per uscire in cima.
  - `public void PlaceStanding(Vector3 position, float yaw, float eyeHeight)` (dal 2026-11-14): mette il diver in piedi nel punto con solo lo yaw; spegne il `CharacterController` attorno a `SetPositionAndRotation`, poi `ViewRoll = 0`, `CameraBasePosition = (0, eyeHeight, 0)`, `cameraTarget` a quella posizione con rotazione identità, `enabled = true`, `SetViewPitch(0)`, `ResetMotion()`, `LockMovement = false`. Usato da `HatchExit` a fine uscita e da `CheatMenu`. Non posa sul fondale: lo fa chi chiama.
  - `public void ResetMotion()`: Azzera velocità orizzontale/verticale, velocità corrente, ciclo/peso/roll del bob e passo pendente; riallinea i target di yaw/pitch allo stato corrente e riporta `cameraTarget` alla posa base (posizione `CameraBasePosition`, rotazione pitch corrente e `ViewRoll`). Non teletrasporta il player.
  - Con il `CharacterController` disattivato `Move()` non fa nulla (nessuna chiamata a `CharacterController.Move`); gravità, head-bob e rotazione della visuale continuano. È lo stato del diver seduto nella capsula.
  - `CharacterController`: Richiesto tramite `[RequireComponent]`.
  - `profile`: Se nullo genera `Debug.LogError` e disabilita il componente in `Awake()`.
  - `cameraTarget`: Se nullo, l'head-bobbing e il pitch del casco non possono essere applicati.

### DiverProfile
- **Responsabilità e ciclo di vita**:
  - `ScriptableObject` serializzato come asset `.asset`.
- **Campi Inspector**:
  - **Andatura**:
    - `float walkSpeed` (range: 0.5-4, default: `1.6f` m/s; nell'asset `DiverProfile` `2.0` dal 2026-11-23, +25% dopo il playtest blind. Il drain da sforzo cresce con la velocità, quindi camminando si consuma di più al secondo, ma uguale per metro).
    - `float sprintSpeed` (range: 0.5-6, default: `2.8f` m/s).
  - **Inerzia**:
    - `float acceleration` (range: 0.5-12, default: `2.2f`).
    - `float deceleration` (range: 0.5-12, default: `1.6f`).
  - **Assetto sul fondale**:
    - `float gravity` (range: -20 a -1, default: `-4.5f` m/s²: peso meno spinta idrostatica).
    - `float terminalVelocity` (range: 1-20, default: `6.0f` m/s).
  - **Visuale (casco)**:
    - `float lookSensitivity` (range: 0.1-5, default: `1.0f`).
    - `float lookDamping` (range: 1-40, default: `12.0f`).
    - `float lookUpLimit` (range: 0-90, default: `70.0f` gradi).
    - `float lookDownLimit` (range: -90 a 0, default: `-70.0f` gradi).
    - `bool invertLookY` (default: `false`).
  - **Oscillazione del passo (Head-bob)**:
    - `bool enableHeadBob` (default: `true`).
    - `float bobStrideLength` (range: 0.5-5, default: `1.8f` metri per ciclo completo destro/sinistro).
    - `float bobVerticalAmplitude` (range: 0-0.3, default: `0.055f` m).
    - `float bobLateralAmplitude` (range: 0-0.3, default: `0.035f` m).
    - `float bobRollAmplitude` (range: 0-5, default: `0.8f` gradi).
    - `float bobSettleSpeed` (range: 1-20, default: `6.0f`).
  - **Consumo ossigeno**:
    - `float walkOxygenDrain` (range: 0-5, default: `0.4f` O₂/s).
    - `float sprintOxygenDrain` (range: 0-10, default: `1.6f` O₂/s).

### BasicRigidBodyPush
- **Responsabilità e ciclo di vita**:
  - Riceve `OnControllerColliderHit(ControllerColliderHit hit)` e applica forza impulsiva orizzontale a corpi rigidi non cinematici appartenenti ai layer abilitati.
- **Campi Inspector**:
  - `LayerMask pushLayers`: Layer degli oggetti spingibili.
  - `bool canPush` (default: `false` nel sorgente C#, configurabile nell'Inspector).
  - `float strength` (range: 0.5-5, default: `1.1f`).

> Dal 2026-12-14 la sensibilità del mouse di `DiverProfile` è moltiplicata da `GameSettings.MouseSensitivity` (0.2-3, vedi [HelmetMenu.md](HelmetMenu.md)).

## Setup in Unity
1. Aggiungere il componente `DiverController` al GameObject `PlayerCapsule` dotato di `CharacterController`.
2. Assegnare un asset `DiverProfile` nel campo `Profile`.
3. Assegnare il nodo `PlayerCameraRoot` al campo `Camera Target`.
4. Assegnare `StarterAssetsInputs` sullo stesso GameObject.
5. `CharacterController` del prefab `Player` (verificato 2026-10-10): altezza 2 m, raggio 0.5 m, center (0, 0.93, 0), skin width 0.02 m, slope limit 45°, **step offset 0.45 m** (alzato da 0.25 il 2026-10-10: il diver si bloccava sulle rocce basse del fondale, alte 0.25–0.45 m; 0.45 è circa l'altezza del ginocchio, scavalca i sassi ma non sale sui massi).

## Configurazione verificata in prefab e scene
- Nel prefab [Player.prefab](file:///Z:/_PROJECTS/Unity/Project_Deep/Assets/_Project/Prefabs/Player.prefab):
  - `DiverController` è configurato con `DiverProfile_Heavy` (`Assets/_Project/Profiles/DiverProfile_Heavy.asset`).
  - `Camera Target` punta a `PlayerCameraRoot`.
  - `ApplyHeadBob` è eseguito in `Update()`, garantendo la sincronizzazione prima di Cinemachine in `LateUpdate()`.
  - Sul `PlayerCapsule` c'è anche `SeaPenTouchGlow` (dal 2026-10-11): usa il pivot ai piedi per far accendere le penne di mare dove passa il diver, vedi [Coral.md](Coral.md).

### Struttura del prefab Player (ricostruita il 2026-10-13)
Fino al 2026-10-13 `Player.prefab` era un contenitore di quattro prefab annidati di *Starter Assets* (`MainCamera`, `PlayerFollowCamera`, `PlayerCapsule`, `UI_EventSystem`) con i figli spostati di (9.37, 14.11) dalla radice, cioè la posizione della loro demo: il pivot della radice stava a 17 m dal diver e ogni scena compensava con decine di override (57 in `SCN_Gameplay`). In più `CinemachineBrain` (`[ExecuteAlways]`) spostava `MainCamera` sulla camera virtuale anche in Editor, quindi aprendo il prefab il casco, figlio della camera, saltava. Ora:
- i quattro prefab sono spacchettati di un livello: il Player è autonomo, solo il modello `Helmet.fbx` resta collegato;
- la radice coincide con i piedi del diver: `PlayerCapsule` e `UI_EventSystem` in (0, 0, 0), `MainCamera` e `PlayerFollowCamera` in (0, 1.375, 0), cioè sul `PlayerCameraRoot` (dal 2026-11-23 `PlayerCameraRoot`, `MainCamera` e `PlayerFollowCamera` sono a (0, 1.5, 0) nel `Player.prefab`, con `HatchExit.eyeHeight` 1.5: camera alzata dopo il playtest blind). Il brain sposta la camera dove già si trova, quindi in Editor non salta più niente;
- portati nel prefab i valori che esistevano solo nelle scene: `PlayerInteraction` e `PlayerHands` sul `PlayerCapsule`, colore ambra della torcia (1, 0.725, 0.498), camera con sfondo a tinta unita (0, 0.057, 0.113) e far clip 800 (anche sulla lente di `PlayerFollowCamera`, che è quella che conta);
- tolti il `Rigidbody` del `PlayerCapsule` (nessuno script lo usa; due scene su tre lo avevano già tolto) e il figlio `Capsule` spento;
- la spia rossa `EmergencyLight` sta sotto `MainCamera/HelmetVisualPivot` (vedi [Flashlight.md](Flashlight.md)).

Dal 2026-10-16 la `MainCamera` ha *Stop NaN* acceso (`UniversalAdditionalCameraData.stopNaN`): un pixel NaN diventa nero prima del post-processing invece di essere allargato dal bloom (intensità 5) in un flash. Motivo e misure in [Creatures.md](Creatures.md) (*Limiti*, NaN).

Gerarchia: `Player` → `MainCamera` (Camera, CinemachineBrain) → `HelmetVisualPivot` (`RotationalFollowThrough`) → `Helmet` (FBX), `EmergencyLight`; `UI_EventSystem`; `PlayerFollowCamera` (camera virtuale) → `cm`; `PlayerCapsule` (controller e sistemi della tuta) → `PlayerCameraRoot`, `TorchPivot` (`RotationalFollowThrough`) → `PlayerGameLight`.

Istanze nelle scene (2026-10-13): radice dritta, solo rotazione sull'asse verticale, nella posizione dei piedi. Override oltre la posa della radice: `SCN_Gameplay` `DiverFlashlight.initialMode` = Red e `rotationOffsetEuler` di `TorchPivot` (lo riscrive l'`OnValidate` di `RotationalFollowThrough` con scarti di un milionesimo di grado, innocuo); `SCN_Intro` posizione della `PlayerGameLight`; `SCN_EnvDemo` (scena eliminata il 2026-12-14) nessuno. Dal 2026-12-15 in `SCN_Intro` il player è seduto, con molti componenti spenti e il casco più vicino agli occhi: elenco in [Prologue.md](Prologue.md), *Setup in Unity*. Tutti i riferimenti delle scene verso il player (cancelli e timeline del prologo, risveglio, neve marina, `CreatureManager`, sequenza dell'ascensore) sono sopravvissuti allo spacchettamento. Per controllare che resti così: *Deeplonauts → Validate Player* (vedi [EditorTools.md](EditorTools.md)).

## Estensione del sistema
- Altre spinte verticali (correnti, geyser): impostare `Thrust` come fa `DiverHydropack`; un solo scrittore per frame, altrimenti l'ultimo vince.
- Emissione suoni passi: sottoscrivere `OnFootstep` da un modulo audio per instanziare o riprodurre clip di passi metallici/fangosi sul fondale.

## Limiti e problemi noti
- Se Cinemachine legge il `PlayerCameraRoot` prima o durante `Update()`, l'ordine dei componenti o dell'execution order può alterare la stabilità della camera. Il fix consolidato applica l'head-bob in `Update()` e la rotazione in `LateUpdate()`.

## Verifica
- 2026-12-11, Play in `SCN_Gameplay` (Z3 Entrata) con l'Hydropack: `IsGrounded` falso da 0.6 m d'altezza, vero all'atterraggio; caduta che accelera fino a −4.2 m/s su 3.3 m; spinta da fermo con salita già a 0.2 s. Il nuovo grounded cambia la caduta da ogni gradino più alto di ~0.6 m. Stessa sessione: uscita dal portello della capsula (risveglio saltato, `HatchExit.Interact`) atterra a y 0.02 con il diver a terra e `VerticalVelocity` −2; camminata in sprint per 600 frame da «Z2 Viperfish · bocca» (28 m), «Z3 Entrata» (13 m) e «Chiusa 1 · oltre» (31 m) senza un solo frame staccato da terra, quindi nessun falso rumore di atterraggio. Scale (`Ladder`) non riprovate.
- 2026-10-13, dopo la ricostruzione del prefab (Play Mode): `SCN_Gameplay` risveglio completo, camera sull'occhio, roll del sedile mantenuto, torcia in Red con la spia accesa; `SCN_Intro` sequenza dell'ascensore fino al caricamento di `SCN_Gameplay`; `SCN_EnvDemo` diver a terra e camera sull'occhio. Nessun errore in console. *Validate Player*: 0 problemi (solo gli avvisi sulla scala delle mesh del casco).
- 2026-10-09, Play Mode in `SCN_Gameplay` (Unity 6000.3.19f1): `CameraTarget`, `ViewRoll`, `SetViewPitch(0)` e `ResetMotion()` usati da `PlayerWakeUpSequence` e `HatchExit`. Passaggio di controllo senza scatti nei valori di posizione, pitch e roll della camera; da seduto `ViewRoll` 16.8° mantenuto dal controller; nessun errore `CharacterController.Move` con il controller spento. Camminata dopo l'uscita non riverificata con input reale.
- Avviare la scena `SCN_Gameplay.unity` in Play Mode.
- Camminando con W/A/S/D si deve avvertire l'accelerazione graduale e il dondolio della visuale.
- Al rilascio dei comandi la decelerazione produce uno scivolamento breve.
- In sprint (Shift) il consumo di O₂ riportato nell'overlay debug cresce proporzionalmente alla velocità.

## Sistemi collegati
- [PlayerInput.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerInput.md)
- [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md)
- [CameraFollowThrough.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/CameraFollowThrough.md)
- [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md)
