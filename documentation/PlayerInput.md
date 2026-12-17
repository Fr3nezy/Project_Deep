# Player Input
Ultima verifica: 2026-12-17

## Scopo e confini
Raccoglie ed espone i vettori di movimento, mira e gli stati dei tasti primari del diver (`move`, `look`, `sprint`, `jump`, `jumpDown`), gestisce il blocco/sblocco del puntatore (`GameCursor`) e fornisce un punto unico per stato, mappatura tasti e icone CRT dei controller Xbox e PlayStation (`PadInput`).

## File e componenti
- `Assets/_Project/Code/Player/Input/StarterAssetsInputs.cs`: Componente MonoBehaviour che espone campi pubblici per i dati di input e gestisce il locking del puntatore del mouse.
- `Assets/_Project/Code/Player/Input/GameCursor.cs`: Gestore statico del blocco/rilascio del cursore.
- `Assets/_Project/Code/Player/Input/PadInput.cs`: Helper statico per rilevamento gamepad Xbox / PlayStation (`DualShockGamepad`, inclusi DualShock 4 e DualSense), lettura tasti contestuali e caricamento delle icone CRT da `Resources/InputIcons/`.

## Dipendenze e flusso dati
- **UnityEngine.InputSystem**: I metodi `OnMove`, `OnLook`, `OnJump`, `OnSprint` ricevono oggetti `InputValue` tramite il meccanismo `Send Messages` del componente Unity `PlayerInput`.
- **Consumatori**:
  - `DiverController`: Interroga `move`, `look` e `sprint`.
  - Componenti dedicati (`DiverFlashlight`, `PlayerInteraction`, `PlayerHands`) gestiscono autonomamente i propri tasti d'azione (F, E, G): nel New Input System leggono direttamente i tasti hardcoded da `Keyboard.current`, mentre i rispettivi campi `KeyCode` configurano unicamente i rami legacy fallback.

```mermaid
flowchart TD
    Hardware[Keyboard / Mouse / Gamepad] --> NIS[UnityEngine.InputSystem]
    NIS -->|Send Messages: InputValue| Inputs[StarterAssetsInputs]
    Inputs --> Diver[DiverController: Move, Look, Sprint]
    Hardware -.-> Flashlight[DiverFlashlight: F]
    Hardware -.-> Interaction[PlayerInteraction: E]
    Hardware -.-> Hands[PlayerHands: G]
```

## Componenti

### StarterAssetsInputs
- **Responsabilità e ciclo di vita**:
  - `OnApplicationFocus(bool hasFocus)`: Ripristina lo stato del cursore (`CursorLockMode.Locked` / `CursorLockMode.None`) in base al flag `cursorLocked`.
  - Riceve gli input dal `PlayerInput` di Unity attraverso callback `On*` con argomento `InputValue`.
- **Campi Inspector**:
  - `Vector2 move`: Vettore orizzontale di movimento (X = strafe, Y = avanti/indietro).
  - `Vector2 look`: Delta di rotazione del mouse o stick analogico.
  - `bool jump`: Stato continuo del tasto salto (true finché mantenuto premuto).
  - `bool jumpDown`: Flag di rising edge. Diventa `true` sul fronte di salita della pressione e viene azzerato unicamente al rilascio del tasto (`jumpDown = false` quando `newJumpState` è false); non si azzera automaticamente al frame successivo.
  - `bool sprint`: Stato continuo del tasto sprint (Shift).
  - `bool analogMovement` (default: `false`): Flag booleano serializzato esposto per i consumatori (il componente non esegue alcuna interpolazione interna).
  - `bool cursorLocked` (default: `true`): Blocca il mouse al centro della schermata.
  - `bool cursorInputForLook` (default: `true`): Permette di abilitare o disabilitare l'acquisizione del look da puntatore.
- **API pubbliche**:
  - Firme condizionate al preprocessore `#if ENABLE_INPUT_SYSTEM`:
    ```csharp
    void OnMove(InputValue value);
    void OnLook(InputValue value);
    void OnJump(InputValue value);
    void OnSprint(InputValue value);
    ```
  - Metodi setter pubblici:
    ```csharp
    void MoveInput(Vector2 newMoveDirection);
    void LookInput(Vector2 newLookDirection);
    void JumpInput(bool newJumpState);
    void SprintInput(bool newSprintState);
    ```
- **Riferimenti obbligatori e comportamento se mancanti**:
  - Se il New Input System non è attivo (`ENABLE_INPUT_SYSTEM` disattivato), i metodi `On*` basati su `InputValue` non vengono compilati.

## Punti di lettura input negli altri sistemi
1. **DiverController**:
   - `input.move`: Direzione target di moto sul piano XZ (WASD / Left Stick).
   - `input.look`: Calcolo di yaw e pitch con damping (Mouse delta per frame; Right Stick su schema `"Gamepad"` moltiplicato per `Time.deltaTime`).
   - `input.sprint`: Modula la velocità (Shift / LT o L2) e il consumo addizionale di O₂; `input.jump` alimenta `DiverHydropack` (Spazio / A o Croce).
2. **DiverFlashlight**:
   - Tasto F o `PadInput.CycleLight` (`North`: Y / Triangolo): `CycleMode()`, Full ↔ Low (da Red va a Full). Tasto R o `PadInput.RedLight` (`LeftShoulder`: LB / L1): alterna Red e Full, solo dopo `UnlockRed`.
3. **PlayerInteraction**:
   - Tasto E o `PadInput.Interact` (`West`: X / Quadrato).
4. **PlayerGrab**:
   - Tasto sinistro del mouse o `PadInput.Grab` (`RightTrigger`: RT / R2) tenuto premuto per afferrare/trascinare; tasto destro o `PadInput.Throw` (`RightShoulder`: RB / R1) per lanciare.
5. **PlayerHands**:
   - Tasto G o `PadInput.Drop` (`East`: B / Cerchio).
6. **HelmetHydrophone**:
   - Tasto Q o `PadInput.Hydrophone` (`DpadUp`: Croce su).
7. **HelmetMenu & IntroDescent**:
   - `Esc` o `PadInput.Pause` (`Start`: Menu / Options) apre e chiude la pausa; `PadInput.Back` (`East`: B / Cerchio) torna indietro nei menu; `PadInput.AnyPressed` avanza la schermata titolo/boot e mostra il prompt di skip dell'intro (`PadInput.Skip` = `South`: A / Croce tenuto premuto).

### PadInput
- **Responsabilità e ciclo di vita**: enum `PadButton` (`South`, `East`, `West`, `North`, `LeftShoulder`, `RightShoulder`, `LeftTrigger`, `RightTrigger`, `DpadUp`, `Start`) e classe statica in `Deeploration.Player` (2026-12-17). Rileva in tempo reale `Gamepad.current` e distingue PlayStation (`Gamepad.current is DualShockGamepad`: DualShock 4 e DualSense) da Xbox/XInput.
- **API pubbliche**:
  - Costanti azione: `Interact` (`West`), `Grab` (`RightTrigger`), `Throw` (`RightShoulder`), `Drop` (`East`), `CycleLight` (`North`), `RedLight` (`LeftShoulder`), `Hydrophone` (`DpadUp`), `Pause` (`Start`), `Back` (`East`), `Skip` (`South`), `Select` (`South`).
  - `static bool Connected`, `static bool PlayStation` (vero con `GameSettings.PadIconsMode == 2`, o in modalità `0` auto quando `Gamepad.current is DualShockGamepad`), `static int Style` (`0` tastiera/mouse, `1` Xbox, `2` PlayStation), `static int DiagramStyle` (`1` Xbox, `2` PlayStation anche a pad scollegato, per il diagramma nella tab `Controller`).
  - `static ButtonControl Control(PadButton)`, `static bool Pressed(PadButton)`, `static bool Held(PadButton)`, `static bool AnyPressed`.
  - `static string Name(PadButton button, bool italian = false)`: nome testuale localizzato del tasto per menu e prompt di skip.
  - `static Texture2D Icon(PadButton button, Texture2D keyboardIcon)`: restituisce con cache l'icona CRT 128×128 da `Resources/InputIcons/T_Input_*` del controller attivo, oppure `keyboardIcon` quando il pad è scollegato.

### GameCursor
- **Responsabilità e ciclo di vita**: classe statica, unico punto che blocca e libera il cursore (dal 2026-12-14). Chi ha bisogno del mouse lo chiede e poi lo rende; finché c'è almeno una richiesta il cursore è libero e i comandi di gioco non rispondono. Lo stato si azzera a ogni Play (`SubsystemRegistration`) e i proprietari distrutti da un cambio scena si scartano da soli.
- **Campi Inspector**: nessuno. L'immagine del cursore è in Project Settings > Player > Default Cursor: `Assets/_Project/Assets/Textures/UI/T_Cursor_CRT.png`, freccia nera con bordo ambra, 32 × 32, punta in (0, 0).
- **API pubbliche**:
  - `static void Request(Object owner)` / `static void Release(Object owner)`: chiede e rende il cursore.
  - `static bool IsFree { get; }`: vero con un menu aperto. Lo leggono `PlayerGrab`, `PlayerHands`, `PlayerInteraction`, `DiverFlashlight` per ignorare i tasti.
  - `static event Action Changed`: solo quando passa da libero a bloccato o viceversa.
  - `static void Apply()`: riscrive lo stato sul sistema, al ritorno del focus.
- **Chi lo usa**: `HelmetMenu`, `CheatMenu`. `StarterAssetsInputs` ascolta `Changed`: azzera movimento, visuale e salto, e alla ripresa rilegge `Move` e `Sprint` già premuti.

## Setup in Unity
1. Aggiungere `StarterAssetsInputs` al GameObject `PlayerCapsule`.
2. Aggiungere il componente Unity `PlayerInput` e selezionare l'asset `StarterAssets.inputactions`.
3. Impostare la proprietà **Behavior** di `PlayerInput` su **Send Messages** (necessario affinché Unity inoltri i messaggi `OnMove`, `OnLook`, `OnJump`, `OnSprint` con parametro `InputValue`).
4. In `Assets/StarterAssets/InputSystem/StarterAssets.inputactions`, l'azione `Jump` è configurata come `"type": "PassThrough"` con `"expectedControlType": ""` (come `Sprint`): con *Send Messages*, un'azione `Button` invia `OnJump` solo alla pressione e non al rilascio, mentre [Hydropack.md](Hydropack.md) (`DiverHydropack`) richiede il rilascio di `input.jump` per interrompere la spinta e riattivare la ricarica a terra.
5. Verificare che `cursorLocked` e `cursorInputForLook` siano impostati su `true`.

## Configurazione verificata in prefab e scene
- Nel prefab [Player.prefab](file:///Z:/_PROJECTS/Unity/Project_Deep/Assets/_Project/Prefabs/Player.prefab):
  - `StarterAssetsInputs` è posizionato sulla radice `PlayerCapsule` insieme a `PlayerInput` (Behavior: Send Messages).

## Limiti e problemi noti
- Le azioni secondarie (torcia F, interazione E, drop G) sono cablate via codice direttamente sui singoli tasti della tastiera nei rispettivi script invece di utilizzare Action Map dedicate nell'asset `.inputactions`.

## Sistemi collegati
- [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md)
- [Flashlight.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Flashlight.md)
- [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md)
