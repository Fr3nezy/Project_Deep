# Prologue
Ultima verifica: 2026-12-15

## Scopo e confini
Dal 2026-12-15 la discesa giocabile è quella di `SCN_Intro` guidata da `IntroDescent` (versione graybox, non ancora in Build Settings). Il resto della pagina documenta anche il prologo precedente, i cui script restano nel progetto ma non sono più usati in `SCN_Intro`.

Fornisce i componenti C#, le estensioni Timeline e l'infrastruttura della Wave 1 per la sequenza cinematica introduttiva di *Deeplonauts*: regia a telecamera dedicata (Cinemachine 2.10.7), sottotitoli localizzati su traccia custom, blocco e sblocco sincronizzato della fisica/input del player (`CinematicControlGate`) e transizione al portello dell'ascensore in scena unica `SCN_Gameplay.unity`.

## File e componenti
- `Assets/_Project/Code/Prologue/CinematicControlGate.cs`: Cancello di controllo per disabilitare/ripristinare i componenti del player, congelare il `CharacterController` e azzerare il moto in sincronia con `PlayableDirector`.
- `Assets/_Project/Code/Prologue/ElevatorPrologueSequence.cs`: Sequencer della vecchia scena dell'ascensore, non più presente in `SCN_Intro` dal 2026-12-15, da rimuovere: blocco locomozione con freelook, treadmill di cubi esterni dall'oblò, screenshake continuo e da impatto, sequenza sottotitoli a battute, dissolvenza a nero e caricamento asincrono/sincrono del gameplay loop.
- `Assets/_Project/Code/Prologue/IntroDescent.cs`: Regia della discesa in `SCN_Intro`: traduce i campi animati dalla Timeline in movimento dell'esterno, luci, scossoni e nero; gestisce limiti di visuale, salto e passaggio a `SCN_Gameplay`.
- `Assets/_Project/Code/Prologue/DescentSnow.cs`: Neve marina vista dall'oblò, spostata di quanto scende la capsula.
- `Assets/_Project/Code/Prologue/BathyScreen.cs`: Schermo di BATHY: voce, sottotitolo, profondità, cavi, comando di salto.
- `Assets/_Project/Code/Prologue/BathyLineTrack.cs`: Traccia Timeline delle battute di BATHY.
- `Assets/_Project/Code/Prologue/BathyLineClip.cs`: Clip di una battuta, con il suo `BathyLineBehaviour`.
- `Assets/_Project/Code/Prologue/PlayerWakeUpSequence.cs`: Componente per la sequenza di rinvenimento in `SCN_Gameplay.unity`, con il diver agganciato al sedile della capsula: partenza da schermo nero con la testa reclinata, dissolvenza in apertura, prima battuta di H.E.L.M. sullo schermo comunicazioni del casco ([Comms.md](Comms.md)), testa che si rialza ruotando su X attorno al collo, restituzione della visuale con il diver ancora seduto.
- `Assets/_Project/Code/Prologue/SubtitleLine.cs`: ScriptableObject per singola battuta con testi e speaker localizzati tramite Unity Localization.
- `Assets/_Project/Code/Prologue/SubtitlePanel.cs`: MonoBehaviour per visualizzazione UI a schermo delle battute localizzate.
- `Assets/_Project/Code/Prologue/SubtitleTrack.cs`: TrackAsset Timeline custom per il binding con `SubtitlePanel` e la creazione del mixer.
- `Assets/_Project/Code/Prologue/SubtitleClip.cs`: PlayableAsset che incapsula un `SubtitleLine` come clip Timeline.
- `Assets/_Project/Code/Prologue/SubtitleBehaviour.cs`: PlayableBehaviour di runtime associato alla singola clip di sottotitolo.
- `Assets/_Project/Code/Prologue/SubtitleMixerBehaviour.cs`: PlayableBehaviour mixer di traccia per il blending e la visualizzazione/pulizia dei sottotitoli a runtime.

## Dipendenze e flusso dati
- **Unity Localization (`com.unity.localization`)**: `SubtitleLine` e `SubtitlePanel` utilizzano `LocalizedString` e `LocalizeStringEvent`.
- **Unity Playables & Timeline (`UnityEngine.Timeline`, `UnityEngine.Playables`)**:
  - `SubtitleTrack` produce `SubtitleMixerBehaviour` che pilota `SubtitlePanel.Show()` e `SubtitlePanel.Clear()`.
  - `CinematicControlGate` monitora gli stati `played`, `stopped` e lo stato runtime di `PlayableDirector`.
  - `CinemachineTrack` controlla la transizione continua tra la camera cinematica (`Prologue_IntroCamera`) e la camera gameplay (`PlayerFollowCamera`).
- **Player & Input**:
  - `CinematicControlGate` congela `CharacterController.enabled`, disabilita la lista `controls` (`PlayerInput`, `DiverController`, `PlayerInteraction`, `PlayerHands`, `DiverFlashlight`), azzera gli assi di `StarterAssetsInputs` e invoca `DiverController.ResetMotion()`.

```mermaid
flowchart TD
    Director[PlayableDirector: Intro_Blockout] -->|CinemachineTrack| CM[Cinemachine 2.x Blend: IntroCam -> PlayerFollowCam]
    Director -->|AnimationTrack| Anim[IntroCam_Animation: 78s 7 Beat]
    Director -->|SubtitleTrack| Mixer[SubtitleMixerBehaviour]
    Director -->|played / stopped| Gate[CinematicControlGate]
    Director -->|SignalTrack 78s| Hatch[Prologue_Hatch SimpleInteractable Enable]
    
    Mixer -->|ProcessFrame: Show / Clear| Panel[SubtitlePanel UI]
    Panel -->|LocalizedString| Loc[Unity Localization View]
    
    Gate -->|Freeze CC & Controls| Player["Player (CharacterController, DiverController, PlayerInput, Hands, Flashlight)"]
    Gate -->|ResetMotion| Diver[DiverController]
```

## Componenti

### CinematicControlGate
- **Responsabilità e ciclo di vita**:
  - Cancello di sincronizzazione tra cutscene su `PlayableDirector` e libertà d'azione del player.
  - `Awake()`: Valida che `director`, `diver`, `input`, `subtitles` e l'array `controls` siano assegnati e privi di null o riferimenti circolari. Valida che `controls` contenga `PlayerInput`, `DiverController`, `PlayerInteraction`, `PlayerHands` e `DiverFlashlight`. Risolve e memorizza il riferimento al `CharacterController` del diver.
  - `OnEnable()`: Sottoscrive `director.played += OnPlayed` e `director.stopped += OnStopped`. Se il director è già in esecuzione (`PlayState.Playing`), invoca immediatamente `Lock()`.
  - `OnDisable()`: Rimuove i listener su `director` ed esegue `Unlock()` di sicurezza.
  - `Start()` e `Update()`: Controllo difensivo per intercettare l'avvio della Timeline in modalità `playOnAwake = true` qualora l'evento `director.played` venga emesso prima della sottoscrizione.
- **Campi Inspector**:
  - `PlayableDirector director` (default: `null`): Director della sequenza narrativa o cutscene da ascoltare.
  - `DiverController diver` (default: `null`): Riferimento al controller del player per l'azzeramento della dinamica.
  - `StarterAssetsInputs input` (default: `null`): Riferimento agli input per l'azzeramento di assi e trigger.
  - `SubtitlePanel subtitles` (default: `null`): Riferimento al visualizzatore dei sottotitoli per la pulizia a fine riproduzione.
  - `Behaviour[] controls` (default: `new Behaviour[0]`): Componenti del player da disabilitare durante la cutscene.
- **API pubbliche**:
  - `public bool IsLocked { get; private set; }`: Stato corrente del cancello cinematico.
  - `public void Lock()`: Snapshot dello stato di abilitazione di ogni elemento in `controls`, disabilitazione di tutti i comportamenti, disabilitazione del `CharacterController` (per prevenire cadute/compenetrazioni fisiche durante animazioni della camera), azzeramento degli input e invocazione di `diver.ResetMotion()`. Chiamate ripetute non sovrascrivono lo snapshot iniziale.
  - `public void Unlock()`: Ripristino dello stato originale di ciascun componente tramite lo snapshot salvato, riabilitazione del `CharacterController`, azzeramento degli input residui, nuovo `ResetMotion()` e invocazione di `subtitles.Clear()`.
- **Riferimenti obbligatori e comportamento se mancanti**:
  - `director`, `diver`, `input`, `subtitles` e `controls` non nulli; `controls` deve contenere tutti i componenti chiave del diver. Se mancanti, il componente registra un errore critico e si disabilita in `Awake()`.

### ElevatorPrologueSequence
- **Responsabilità e ciclo di vita**:
  - Coordina la discesa della cabina ascensore nella scena `SCN_Intro.unity`.
  - `Awake()`: Risolve i riferimenti al diver, al `cameraTarget` (`PlayerCameraRoot`) e inizializza l'alpha del `fadeOverlay` a 0.
  - `Start()`: Imposta `diver.LockMovement = true` per bloccare la traslazione orizzontale preservando il freelook con mouse/stick, e genera i cubi procedurali del treadmill esterno.
  - `Update()`: Avanza il timer della discesa, attiva le battute di dialogo (`dialogueCues`) su `SubtitlePanel` nei timestamp prefissati, aggiorna la posizione dei cubi esterni (wrap-around ciclico) e gestisce il decadimento dello screenshake.
  - `LateUpdate()`: Applica lo screenshake procedurale continuo su `cameraTarget` (rumore Perlin a frequenza calibrata) e lo scossone violento ad alta frequenza al momento dell'impatto (`TriggerImpact`).
  - Coroutine `FadeAndLoadSceneRoutine`: Dissolve a nero il `fadeOverlay` e carica la scena target (`SCN_Gameplay`).
- **Campi Inspector**:
  - `DiverController diver`: Riferimento al diver per il lock del moto.
  - `Transform cameraTarget`: Riferimento alla camera del player per l'applicazione degli offset di screenshake.
  - `SubtitlePanel subtitlePanel`: Pannello UI per mostrare le battute narrative.
  - `CanvasGroup fadeOverlay`: Overlay a schermo intero per la dissolvenza a nero.
  - `List<DialogueCue> dialogueCues`: Lista di battute temporizzate con timestamp, durata e `SubtitleLine`.
  - `int cubeCount` (default: 14): Numero di cubi generati all'esterno dell'oblò.
  - `float cubeSpeed` (default: 9.0f): Velocità di scorrimento verticale dei cubi.
  - `bool invertCubeDirection` (default: false): Inverte la direzione di moto dei cubi.
  - `float descentShakePos` (default: 0.025f) / `descentShakeRot` (default: 0.45f): Intensità dello screenshake continuo durante la discesa.
  - `float impactTimestamp` (default: 30.0f): Secondo in cui si verifica l'impatto sul fondale.
  - `float impactShakePos` (default: 0.40f) / `impactShakeRot` (default: 4.0f): Intensità del trauma da impatto.
  - `float fadeDuration` (default: 1.8f): Durata della dissolvenza prima del cambio scena.
  - `string nextSceneName` (default: `"SCN_Gameplay"`): Scena di gameplay da caricare all'impatto.
- **API pubbliche**:
  - `public void TriggerImpact()`: Innesca immediatamente il trauma da impatto e la coroutine di dissolvenza/caricamento scena.

### PlayerWakeUpSequence
- **Responsabilità e ciclo di vita**:
  - Esegue il rinvenimento del giocatore in `SCN_Gameplay.unity` con il diver seduto e agganciato al sedile della capsula schiantata. `[DefaultExecutionOrder(100)]`: scrive `PlayerCameraRoot` in `LateUpdate` dopo `DiverController` (0) e prima di `RotationalFollowThrough` (200), vedi [CameraFollowThrough.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/CameraFollowThrough.md).
  - Dal 2026-10-13 in `SCN_Gameplay` la posa da svenuto è scritta nei campi (`readPoseFromTransform` spento, `slumpPitch` 25.76, `slumpRoll` 13.57) e il Player in scena è dritto: inclinare tutto il diver per authorare la posa lasciava storta l'intera gerarchia in Editor. La modalità che legge la posa dalla scena resta disponibile. Con `readPoseFromTransform`, in `Awake()` la rotazione del diver si scompone rispetto al solo yaw: la componente su X diventa `slumpPitch` (testa reclinata), quella su Z `slumpRoll` (corpo inclinato con il sedile). Poi il diver torna a solo yaw, perché `DiverController` e `CharacterController` lavorano dritti. Siccome la posa authorata ruota il diver attorno ai piedi, raddrizzandolo il corpo viene anche spostato di `rotazione * (0, neckHeight, 0) - (0, neckHeight, 0)`: il collo resta dove è stato messo in scena e il primo frame in Play coincide con la vista dell'editor (senza questa correzione la testa scivolava di circa 35 cm a destra e 48 cm indietro).
  - `Awake()`: risolve i riferimenti (`cameraTarget` da `DiverController.CameraTarget`, `fadeOverlay` da `FadeOverlay`, `comms` da `HelmetComms` in scena), forza il nero, spegne il `CharacterController` (non entra nella capsula), imposta `LockMovement = true`, disabilita `DiverController` (niente visuale finché la testa non è su), poi legge e applica la posa.
  - Posa della testa: rotazione `Euler(pitch, 0, roll)` attorno al perno del collo a `neckHeight`. La camera si sposta anche in posizione: `neck + rot * (0, eyeHeight - neckHeight, 0)`.
  - `Update()`: dissolvenza dal nero (`SmoothStep`), completamento quando sono finiti sia il sollevamento sia la dissolvenza.
  - Battuta di avvio (dal 2026-11-25, richiesta di Manu: «prima wake up, poi accensione strumenti con qualche secondo di delay»): `CompleteWakeUp()` avvia la coroutine `BootAfterDelay`, che dopo `bootDelay` manda `wakeUpSubtitle` a `HelmetComms.Say` (in `SCN_Gameplay` `HELM_BOOT_01`: jingle, schermata THALADYNE e accensione a cascata degli strumenti, vedi `HelmetInstruments.powerUpLine` in [SuitFeedback.md](SuitFeedback.md)) e solo dopo invoca `onCompleted`, così il briefing non precede l'avvio. La coroutine continua anche con il componente disabilitato. Prima la battuta partiva da `Update()` a `subtitleDelay` (1.2 s), durante il sollevamento della testa. Verificato in Play il 2026-11-25: testa su a 3.8 s, `HELM_BOOT_01` a 6.80 s, poi `HELM_WAKE_01`, `HELM_WAKE_02`, `HELM_BRIEF_01`, `HELM_LEVER_01` in ordine.
  - `LateUpdate()`: solo l'asse X cambia. Il pitch va da `slumpPitch` a 0 secondo `liftCurve`, tra `liftDelay` e `liftDelay + liftDuration`; il roll resta `slumpRoll`.
  - `CompleteWakeUp()`: posa con pitch 0 e roll `slumpRoll`. Sul diver: `CameraBasePosition` = posizione corrente della camera, `ViewRoll = slumpRoll`, `enabled = true`, `SetViewPitch(0)`, `ResetMotion()`, `LockMovement = true`. Il diver resta seduto: visuale libera con il roll del sedile, locomozione bloccata, `CharacterController` spento. Lo porta fuori `HatchExit` (vedi [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md)). Nasconde l'overlay e si disabilita.
  - `public void Skip()` (dal 2026-11-14): ferma sempre le coroutine (dal 2026-11-25 anche a risveglio finito, così un warp durante `bootDelay` non fa partire avvio e briefing dopo); se il risveglio non è già finito: overlay ad alpha 0 senza raycast, toglie il sottotitolo se era partito, si disabilita. Non tocca la posa del diver: la rimette chi chiama (`CheatMenu` con `DiverController.PlaceStanding`). In `SCN_Gameplay` il `FadeOverlay` è inattivo, quindi il nero oggi non si vede comunque.
- **Campi Inspector**:
  - `DiverController diver`, `Transform cameraTarget`, `CanvasGroup fadeOverlay`, `HelmetComms comms` (tutti `null` → cercati in `Awake()`), `SubtitleLine wakeUpSubtitle` (in `SCN_Gameplay`: `Comms/Lines/HELM_BOOT_01.asset`, verificato il 2026-11-25; `onCompleted` chiama anche `Comms_Z0/Comms_Brief.Play`).
  - `bool readPoseFromTransform` (default: `true`): legge la posa dalla rotazione del diver in scena. Spento in `SCN_Gameplay` dal 2026-10-13.
  - `float slumpPitch` (default: `25`): testa reclinata in avanti su X (positivo = in basso). Sovrascritto se `readPoseFromTransform`.
  - `float slumpRoll` (default: `17`): inclinazione laterale sul sedile, resta anche da sveglio finché il diver è seduto. Sovrascritto se `readPoseFromTransform`.
  - `float eyeHeight` (default: `1.375`): altezza occhi nello spazio locale del diver.
  - `float neckHeight` (default: `1.2`): altezza del perno del collo.
  - `float liftDelay` (default: `1.2`), `float liftDuration` (default: `2.6`): inizio e durata del sollevamento.
  - `AnimationCurve liftCurve` (default: chiavi (0,0), (0.4,0.34), (0.55,0.38), (1,1)): andamento del sollevamento, con una breve esitazione a metà.
  - `float fadeDelay` (default: `0.4`), `float fadeDuration` (default: `2.0`).
  - `float bootDelay` (default: `3`, dal 2026-11-25; sostituisce `subtitleDelay`, il cui valore 1.2 resta orfano nella scena): attesa fra la testa rialzata e `wakeUpSubtitle`.
  - `UnityEvent onCompleted` (dal 2026-11-22): invocato dopo la battuta di avvio, `bootDelay` secondi dopo `CompleteWakeUp()` (fino al 2026-11-25 subito alla fine di `CompleteWakeUp()`), non da `Skip()`. In `SCN_Gameplay` chiama `Comms_Brief` `CommsTrigger.Play`; fino al 2026-11-25 chiamava anche `HelmetInstruments.ShowLightsNotice`, ora legato all'inizio di `HELM_FISH_01` (vedi `SuitFeedback.md`).
- **API pubbliche**: nessuna.
- **Riferimenti obbligatori**: `DiverController` in scena. Senza diver o `cameraTarget` la posa non si applica; senza overlay o pannello mancano dissolvenza o battuta, senza errori.

### IntroDescent
- **Responsabilità e ciclo di vita** (dal 2026-12-15, `[DefaultExecutionOrder(50)]`: dopo `DiverController`, prima di `CinemachineBrain`):
  - La capsula e il diver non si spostano mai. La Timeline `Intro_Descent` anima i campi di «Regia» e `LateUpdate()` li applica: si muove e si inclina solo l'esterno visto dall'oblò. Tutto deriva dalla profondità, quindi pausa, salto e spostamenti sulla Timeline restano coerenti. La velocità non è un campo: è la pendenza della curva `depth`.
  - `Start()`: limita la visuale attorno allo yaw del diver in scena (`DiverController.LimitView`) e la porta a `restPitch`.
  - `Update()`: comando di salto. Un tasto qualsiasi (non il mouse, non Esc) lo mostra per `skipPromptSeconds`; Spazio tenuto per `skipSeconds` salta. A `timeScale` 0 o a schermo nero non legge tasti.
  - Uscita: a fine Timeline (`director.stopped`) o al salto tace la voce, va a nero, aspetta due frame e carica `nextScene`.
- **Campi Inspector**:
  - Regia, animati: `float depth` (0, metri), `roll` (0, gradi), `nose` (0, gradi, positivo = muso in basso), `sway` (0, metri), `shake` (0), `cabinLight` (1), `emergencyLight` (0), `daylight` (1), `cables` (4: tre principali e uno di sicurezza), `black` (0).
  - Vista: `DiverController diver`, `float restPitch` (-17), `float yawLimit` (20), `Vector2 pitchLimits` (-22, -6; negativo = in alto), `float shakePosition` (0.02), `shakeRotation` (1.6), `shakeFrequency` (14).
  - Abitacolo: `BathyScreen screen`, `Light cabin`, `Light emergency`, `Transform hangingTag` (resta a piombo).
  - Esterno: `DescentSnow snow`, `Transform exterior` (pivot inclinato), `TMP_Text[] markers` (segnali del cavo guida, riusati in ciclo), `float markerSpacing` (10), `Transform severedCable`, `float severedCableDepth` (1420), `Transform seabed`, `float seabedDepth` (2000), `Light surfaceLight`, `Camera view`, `Color surfaceWater`, `Color deepWater` (nebbia e sfondo).
  - Uscita: `CanvasGroup blackout`, `float skipSeconds` (1.5), `float skipPromptSeconds` (3), `string nextScene` (`"SCN_Gameplay"`).
- **API pubbliche**:
  - `public bool IsPlaying { get; }`: discesa in corso e ancora visibile. `HelmetMenu.CanPause` lo usa al posto degli strumenti accesi.
  - `public static bool ConsumeArrival()`: vero una volta sola nella scena caricata dall'intro. `HelmetMenu` lo legge per saltare il menu e far partire subito il risveglio.
- **Riferimenti obbligatori**: tutti. Se ne manca uno il componente lancia un'eccezione al primo uso, senza ripieghi.

### DescentSnow
- **Responsabilità e ciclo di vita**: particelle ferme in un volume; chi esce da un lato rientra dall'altro. Il `ParticleSystem` è in pausa e serve solo a disegnare (rendering allungato, atlante 4 x 4 con fotogramma casuale). A capsula ferma la velocità passata al rendering resta 0.01 m/s, perché a zero il rendering allungato non disegna nulla.
- **Campi Inspector**: `int count` (900), `Vector3 size` (9, 9, 10; non deve entrare nell'abitacolo), `Vector2 grain` (0.008, 0.03; in `SCN_Intro` 0.015, 0.05).
- **API pubbliche**: `public void Move(Vector3 delta, float seconds)`: sposta la neve in spazio locale; con `seconds` 0 non fa nulla.

### BathyScreen
- **Responsabilità e ciclo di vita**: schermo in world space sopra l'oblò. Versione di graybox: al posto del volto c'è il nome, radar e conto alla rovescia non ci sono.
- **Campi Inspector**: `TMP_Text depthText`, `Image[] cableBars` (tre principali, poi sicurezza), `TMP_Text subtitle`, `GameObject skip`, `Image skipFill` (si allarga con `anchorMax.x`), `AudioSource voice`, `float voiceTail` (0.1 s: silenzio in coda ai file della voce).
- **API pubbliche**:
  - `public SubtitleLine Current { get; }`: battuta in onda, `null` se tace.
  - `public void Say(SubtitleLine line, float time)`: chiamata a ogni frame dalla clip. La prima volta fa partire la voce (volume da `GameSettings.VoiceVolume`), poi scrive il testo seguendo il tempo della Timeline.
  - `public void EndLine(SubtitleLine line)`, `public void Silence()`.
  - `public void SetStatus(float depth, int cables)`, `public void ShowSkip(bool visible, float fill)`: il comando di salto prende il posto del sottotitolo.

### BathyLineTrack, BathyLineClip
- `BathyLineTrack`: `TrackAsset` legato a un `BathyScreen`. Nessun mixer: le battute non si sovrappongono mai.
- `BathyLineClip`: `SubtitleLine line`; la durata predefinita della clip è quella della voce. `BathyLineBehaviour`, nello stesso file, chiama `Say` a ogni frame ed `EndLine` quando la clip finisce. È l'unica fonte di voce e testo: non serve una traccia audio.

### SubtitleLine
- **Responsabilità e ciclo di vita**:
  - `ScriptableObject` serializzato come asset `.asset`. Contiene i riferimenti alle stringhe localizzate per la battuta narrativa.
- **Campi Inspector**:
  - `LocalizedString speaker`: LocalizedString per il nome del parlante (es. BATHY, H.E.L.M., Ascensore).
  - `LocalizedString text`: LocalizedString per il corpo del testo della battuta.
  - `AudioClip voice` (default `null`, dal 2026-11-24): voce della battuta, opzionale. La usano `HelmetComms` ([Comms.md](Comms.md)) e `BathyScreen`; `SubtitleTrack` la ignora.
- **API pubbliche**:
  - `public LocalizedString speaker`
  - `public LocalizedString text`
- **Riferimenti obbligatori e comportamento se mancanti**:
  - Se `text == null` o `text.IsEmpty`, `SubtitlePanel.Show()` rifiuta la battuta registrando un errore.

### SubtitlePanel
> **Deprecato dal 2026-11-24.** Le battute in gioco passano dallo schermo comunicazioni del casco (`HelmetComms`, [Comms.md](Comms.md)). Il pannello resta finché il prologo di `SCN_Intro` e quello dentro `SCN_Gameplay` non sono migrati: non usarlo per battute nuove.

- **Responsabilità e ciclo di vita**:
  - Componente UI MonoBehaviour agganciato all'overlay dei sottotitoli (`PrologueCanvas`).
  - `Awake()`: Valida la gerarchia UI (`view`, `speaker`, `body`). In caso di incongruenze disabilita il componente con `Debug.LogError`. Esegue `Clear()`.
  - `OnDisable()`: Esegue `Clear()` per nascondere la vista e azzerare i binding.
- **Campi Inspector**:
  - `GameObject view` (default: `null`): Contenitore visuale del pannello dei sottotitoli.
  - `LocalizeStringEvent speaker` (default: `null`): Componente evento per l'aggiornamento dello speaker.
  - `LocalizeStringEvent body` (default: `null`): Componente evento per l'aggiornamento del testo.
  - `Text speakerText` (default: `null`): Riferimento opzionale al componente Text dello speaker.
  - `Text bodyText` (default: `null`): Riferimento opzionale al componente Text del testo.
- **API pubbliche**:
  - `public void Show(SubtitleLine line)`: Se `isActiveAndEnabled`, esegue `Clear()`, valida `line` e `line.text`, assegna `speaker.StringReference` (o svuota esplicitamente se assente/vuoto), assegna `body.StringReference` e attiva `view`.
  - `public void Clear()`: Azzera i riferimenti `StringReference`, notifica stringa vuota `OnUpdateString.Invoke(string.Empty)`, svuota i campi di testo e spegne `view`.
  - `public void SetSpeakerText(string text)`: Aggiorna direttamente `speakerText.text`.
  - `public void SetBodyText(string text)`: Aggiorna direttamente `bodyText.text`.
- **Riferimenti obbligatori e comportamento se mancanti**:
  - `view`, `speaker` e `body` devono essere non nulli; `view` non può coincidere con `gameObject` e sia `speaker` che `body` devono essere nodi figli di `view`.

### SubtitleTrack
> **Deprecato dal 2026-11-24**, insieme a `SubtitlePanel`: la migrazione del prologo allo schermo comunicazioni è da fare.

- **Responsabilità e ciclo di vita**:
  - `TrackAsset` custom derivato da Unity Timeline, marcato con `[TrackColor(0.2f, 0.8f, 1f)]`, `[TrackClipType(typeof(SubtitleClip))]` e `[TrackBindingType(typeof(SubtitlePanel))]`.
  - Istanziato all'interno di un PlayableAsset Timeline per legare clip di sottotitoli all'istanza di scena del `SubtitlePanel`.
- **API pubbliche**:
  - `public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)`: Crea e restituisce un'istanza di `ScriptPlayable<SubtitleMixerBehaviour>`.

### SubtitleClip
- **Responsabilità e ciclo di vita**:
  - `PlayableAsset` serializzabile che implementa `ITimelineClipAsset`.
- **Campi Inspector**:
  - `SubtitleLine line` (default: `null`): Riferimento allo ScriptableObject della linea da mostrare.
- **API pubbliche**:
  - `public SubtitleLine Line { get; set; }`: Proprietà di accesso alla linea.
  - `public ClipCaps clipCaps => ClipCaps.None`: Disabilita blending/looping non necessari.
  - `public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)`: Crea un `ScriptPlayable<SubtitleBehaviour>` e vi inietta il riferimento a `line`.

### SubtitleBehaviour
- **Responsabilità e ciclo di vita**:
  - `PlayableBehaviour` leggero associato al runtime della singola clip.
- **API pubbliche**:
  - `public SubtitleLine Line { get; set; }`: Linea di sottotitolo trasportata dalla clip.

### SubtitleMixerBehaviour
- **Responsabilità e ciclo di vita**:
  - `PlayableBehaviour` di mixer associato alla `SubtitleTrack`.
  - Valuta a ogni frame (`ProcessFrame`) tutti gli input attivi sulla traccia. Individua la clip con il peso maggiore (`maxWeight`). Se la clip attiva differisce dalla linea precedentemente visualizzata (`activeLine != currentLine`), comanda `panel.Show(activeLine)` o `panel.Clear()` quando nessun sottotitolo ha peso maggiore di zero.
  - `OnPlayableDestroy()`: Azzera il puntatore alla riga corrente per evitare residui a playback concluso.
- **API pubbliche**:
  - `public override void ProcessFrame(Playable playable, FrameData info, object playerData)`
  - `public override void OnPlayableDestroy(Playable playable)`

> Dal 2026-12-14 `PlayerWakeUpSequence` espone `public CanvasGroup FadeOverlay { get; }`: `HelmetMenu` lo usa per i passaggi dal nero e gli toglie `blocksRaycasts`, altrimenti copre il menu. Il risveglio conta su `Time.deltaTime`, quindi a menu aperto (`timeScale` 0) resta fermo e parte con New game.

## Setup in Unity
- **`SCN_Intro` (graybox, 2026-12-15)**:
  - `Intro`: `PlayableDirector` (`Intro_Descent.playable`, 212 s, GameTime: il menu a `timeScale` 0 lo ferma), `Animator`, `IntroDescent`. Tracce: «Regia» (`Intro_Descent.anim`, le curve dei campi) e «BATHY» (23 clip).
  - `Intro_Cabin`: luce di cabina, luce d'emergenza, cartellino appeso, `BathyScreen` nell'incasso 16:9 di `MSH_Hatch_Latch`.
  - `Intro_Exterior`: `Tilt` (cavo guida, 5 segnali, cavo tranciato, fondale), `MarineSnow`, `Headlight`, `SurfaceLight`. Nebbia esponenziale 0.02.
  - Fondale `Tilt/Seabed` (2026-12-16): `Ground` (piano 160 x 160 m) con `MeshCollider`, `GroundMaterialPublisher` e `M_Intro_Seafloor_Mud` (copia di `M_Seafloor_Mud` con `_Brightness` 0.35: con 1 il faro a 2000 cd lo brucia). 44 rocce dai prefab del gameplay (`SM_SmallRock`, `SM_PillowSlope`, `SM_MediumRock`, `SM_LargeRock`, `SM_Slope` in `Prefabs/Rocks`), con `GroundBlendProbe`: si fondono col fango come in gioco. World UV: durante un'inclinazione a fondale in vista la texture scorre di poco.
  - `Intro_PostFX`: `VP_Base_Helmet` (0) e `VP_Style_Analog` (10). `Intro_Blackout`: nero a schermo intero.
  - Player seduto: occhio a (0, 1.325, 0.145), yaw 180, `CharacterController` spento, `lockMovement` vero. Spenti ossigeno, stress, idrofono, idropropulsori, mani, torcia e bolle del respiro (la cabina è asciutta). `HelmetVisualPivot` z 0.168 invece di 0.238: senza, la cornice del casco copre lo schermo di BATHY.
  - Il vetro dell'oblò è nascosto: il materiale attuale è opaco.
- **Cambiare i tempi**: spostare le clip sulla traccia «BATHY» e le chiavi in `Intro_Descent.anim`. La profondità a fine discesa deve coincidere con `seabedDepth`.
- **Rig Regia Cinematica (Cinemachine 2.10.7)**:
  - GameObject `Prologue_IntroCamera` (figlio di `01_CrashElevator`), dotato di `CinemachineVirtualCamera` (Priority = 0, FOV = 32.9, NearClip = 0.14, FarClip = 800) e `Animator`.
  - Animazione `IntroCam_Animation.anim` (durata 78 secondi) che guida posizione e rotazione attraverso i 7 beat narrativi e si allinea alla posizione e rotazione world di `PlayerCameraRoot` (`PlayerFollowCamera`).
- **Timeline `Intro_Blockout.playable` (78 secondi)**:
  1. `CinemachineTrack`: Shot 1 associato a `Prologue_IntroCamera` (0-78s, easeOut 4s) e Shot 2 associato a `PlayerFollowCamera` (74-78s, easeIn 4s). Al termine dei 78s, la priorità naturale di `PlayerFollowCamera` (10 > 0) garantisce la restituzione trasparente del controllo visivo senza scatti.
  2. `AnimationTrack` (`IntroCamTrack`): associata a `Prologue_IntroCamera` con clip `IntroCam_Animation.anim`.
  3. `SubtitleTrack`: associata al `SubtitlePanel` di `PrologueCanvas`, contenente le 7 clip `Subtitle_Beat_1` .. `Subtitle_Beat_7`.
  4. `SignalTrack`: marker a 78s con emitter `OnIntroFinished.signal` che sblocca il portello.
- **Setup Fisico & Collisioni Ascensore (`01_CrashElevator`)**:
  - Eliminato componente `Rigidbody` orfano su `PlayerCapsule` che provocava caduta nel vuoto durante l'avvio in Play Mode.
  - Spessore pavimento ascensore (`Floor`) esteso verso il basso a 10 metri (`center = (0, -4.5, 0)`, `size = (1, 10, 1)`) eliminando qualsiasi tunneling da pendenza o sovrapposizione.
  - Sigillatura frontale: aggiunti colliders `Wall_Front_Left`, `Wall_Front_Right`, `Wall_Front_Top` attorno al vano porta per prevenire la fuoriuscita laterale della capsula del player.
  - Corretto fallback `cameraBasePosition` in `DiverController` ad altezza occhi `(0, 1.375, 0)` per impedire l'abbassamento della telecamera ai piedi del diver durante `ResetMotion()`.

## Configurazione verificata in prefab e scene
Stato al 2026-10-09 in `SCN_Gameplay.unity`:
- `Prologue_WakeUp_Manager` con `PlayerWakeUpSequence` (2026-10-13): `readPoseFromTransform` spento, `slumpPitch` 25.76, `slumpRoll` 13.57, Player dritto in (-3.925, 0.101, -3.328) con yaw 206.2, cioè la posizione in cui `Awake` raddrizzava il diver inclinato: risultato in Play identico. Prima (storico): la posa veniva dal `PlayerCapsule` a `(-4.08, 0.26, -2.75)` ruotato `(24.62, 202.63, 16.77)`, cioè testa reclinata di 24.6° e corpo inclinato di 16.8°, quasi come la capsula schiantata (`UnderwaterLander_Crashed`, inclinata di 14.1°). In Play il corpo raddrizzato parte a `(-3.94, 0.10, -3.33)`, con l'occhio a `(-3.920, 1.454, -3.413)` come in editor (verificato al primo frame, anche la direzione dello sguardo coincide).
- `Prologue_IntroDirector` **disattivato** (non cancellato). La timeline `Intro_Blockout` (78 s, play on awake) aveva tutte le tracce senza binding, perché `Prologue_IntroCamera` e l'ascensore non sono più in questa scena (la discesa è in `SCN_Intro`). Non mostrava nulla, ma il suo `CinematicControlGate` teneva spenti `PlayerInput`, `DiverController`, `PlayerInteraction`, `PlayerHands` e `DiverFlashlight` per 78 s: il portellone non rispondeva.
- `Prologue_ExitDirector` (`ExitTitle_Blockout`, non in play on awake) attivo con il suo gate; nessun evento persistente di `HatchExit` lo avvia.

Le note sotto sulla timeline intro descrivono la configurazione del 2026-09-13 e non valgono più per `SCN_Gameplay`:
- Scena `Assets/_Project/Scenes/SCN_Gameplay.unity` completamente allestita e verificata in Play Mode con Unity 6000.3.19f1.
- Esecuzione fluida della Timeline introduttiva: la camera si risveglia a terra, segue l'arco narrativo e consegna la visuale alla telecamera in prima persona esattamente sulla posa a terra del player a 78 secondi.
- Durante l'intro: controlli player disabilitati, `CharacterController` congelato, nessun accumulo di gravità o slittamento fisico.
- Al termine dei 78 secondi: controlli restituiti al giocatore, portello ascensore interagibile via [E] con avvio della sequenza di uscita e titolo `ExitTitle_Blockout`.

## Estensione del sistema
- Aggiunta di audio diegetico associato allo speaker (sintetizzatore radio di BATHY, annunci cabina ascensore) sincronizzato tramite AudioTrack sulla Timeline.
- Integrazione di eventi sonori FMOD o Unity AudioSource direttamente sui marker dei beat.

## Limiti e problemi noti
- **Pianificato (2026-12-15), non implementato in `SCN_Intro`**: schermo definitivo di BATHY (volto, radar, conto alla rovescia), suoni della capsula e verso della Magnapinna, fondale e luci definitivi, vetro dell'oblò, menu principale spostato in questa scena. Storyboard nel vault, `Storyboard-Intro.md` nella cartella Deeplonauts.
- La scritta «Hold SPACE to skip» è fissa in inglese nella scena: va localizzata con lo schermo definitivo.
- `SCN_Intro` è spenta in Build Settings: in una build la discesa non si raggiunge ancora.
- Il fondale si riconosce da circa 3:16 (3:14 nello storyboard): a 3:14 mancano 60 m e il faro non ci arriva.
- `ElevatorPrologueSequence`, `SubtitlePanel` e `SubtitleTrack` verranno rimossi: non estenderli. `PrologueElevatorSceneBuilder` ricostruirebbe la vecchia scena sopra quella nuova: non lanciarlo.
- Dal 2026-11-25 `PrologueCanvas/FadeOverlay` in `SCN_Gameplay` non ha più il figlio `TitleText` («Deeplonauts» sul nero del risveglio), tolto su richiesta di Manu: resta la dissolvenza pura, senza canvas aggiuntivi. `PrologueWave1Builder` lo ricrea se rilanciato: va tolto di nuovo a mano.
- **Sottotitoli deprecati (2026-11-24)**: `SubtitlePanel` e `SubtitleTrack` restano solo per il prologo esistente; le battute nuove usano `HelmetComms`. `SubtitleLine` invece resta il dato delle battute per entrambi.
- **Cinemachine Versioning**: Il progetto adotta Cinemachine 2.10.7 (`CinemachineTrack` e `CinemachineShot` nel namespace globale); vietato l'aggiornamento a Cinemachine 3.x.
- **Pausa Director**: Durante `director.Pause()`, il cancello mantiene lo stato bloccato finché non viene invocato esplicitamente `director.Stop()`.

## Verifica
Il 2026-12-15 su `SCN_Intro` (Unity 6000.3.19f1, Play Mode, prova automatica `Assets/_TempProbe/IntroProbe.cs` con tastiera e mouse simulati):
- discesa intera in tempo reale: 23 battute su 23 senza sovrapposizioni, nero a 200 s a 2000 m, 212.3 s in tutto, ossigeno fermo a 400, nessun errore in console, frame peggiore 57 ms in Editor;
- discesa ferma a menu aperto e da zero con New game; visuale chiusa fra yaw 160 e 200 e pitch -22 e -6; pausa e ripresa con voce e Timeline allineate;
- comando di salto nascosto col mouse, visibile dopo un tasto, annullato al rilascio; Spazio tenuto carica `SCN_Gameplay`, che parte a nero, senza menu, e si sveglia;
- menu in `SCN_Gameplay` dopo le modifiche a `HelmetMenu` e `DiverController`: `MenuProbe` 86 controlli su 86;
- non verificati: prova di una persona con tastiera e mouse veri, sottotitoli italiani a schermo, build, formati diversi da 16:9.

Il 2026-10-09 in Play Mode su `SCN_Gameplay` (Unity 6000.3.19f1, interazioni chiamate da codice, non con tastiera):
- con `Prologue_IntroDirector` attivo, dopo 9 s il gate risultava ancora bloccato e `PlayerInteraction` spento: è la causa del portellone che non rispondeva;
- risveglio: pitch della testa da 24.6° a 0 tra 1.2 e 3.8 s, con l'esitazione a 16–15° a metà; roll fisso a 16.8°; corpo dritto e fermo sul sedile, `CharacterController` spento; poi `DiverController` attivo con `ViewRoll` 16.8, `LockMovement` vero, nessuno scatto di posizione o rotazione della camera nel passaggio;
- da seduto il raggio di `PlayerInteraction` trova `SimpleInteractable` del portellone, poi `HatchExit` a portellone aperto; uscita completa (vedi [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md));
- non verificato con input reale da tastiera e mouse; non verificata la battuta `Subtitle_Beat_7` nel replay (sottotitolo escluso).

Verifica precedente (2026-09-13):
- `python documentation/check_catalog.py`: codice 0, 61/61 script catalogati con reference valide.
- Compilazione Unity (Unity MCP bridge): 0 errori.
- `PrologueSmokeCheck`: eseguito in Play Mode con esito positivo (`PASS: controllo Diver e reset input`, `SMOKE_CHECK_PASSED`).
- Verifica runtime in Play Mode su `SCN_Gameplay.unity`:
  1. Blocco immediato e congelamento fisico del player con director attivo.
  2. Nessun tunneling o caduta attraverso il pavimento dell'ascensore.
  3. Movimento coerente della camera cinematica e handover senza glitch visivi a `PlayerFollowCamera` a t=78s.
  4. Interazione con il portello [E] e transizione a `ExitTitle_Blockout`.

## Sistemi collegati
- [PlayerInput.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerInput.md)
- [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md)
- [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md)
- [Flashlight.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Flashlight.md)
- [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md)
