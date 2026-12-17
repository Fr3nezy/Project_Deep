# HelmetMenu
Ultima verifica: 2026-12-17

## Scopo e confini
Menu H.E.L.M. sul display collassabile del casco: avviso di fotosensibilità, titolo, avvio, menu principale, impostazioni (incluso selettore lingua EN/IT), crediti, pausa e supporto gamepad Xbox / PlayStation. Principale e pausa sono lo stesso strato. Fuori da qui: salvataggio (la voce Continue è spenta), riassegnazione dei tasti, video del prologo. Intento e casi limite: `docs/specs/HelmetMenu.md`.

## File e componenti
- Codice: `Assets/_Project/Code/Menu/` (`HelmetMenu`, `HelmetDisplay`, `MenuRow`, `GameSettings`, `GameText`), namespace `Deeploration.HelmMenu`. Non `Deeploration.Menu`: coprirebbe la classe `UnityEditor.Menu` negli script Editor.
- Cursore: `GameCursor`, in [PlayerInput.md](PlayerInput.md).
- Prefab: righe `Assets/_Project/Prefabs/UI/Row_Action.prefab` e `Row_Setting.prefab`; tutto il resto in `Player.prefab`.
- Modello: dal 2026-12-17 i pezzi di `SM_Helmet.obj` (casco texturizzato, vedi [SuitFeedback.md](SuitFeedback.md)), in posa aperta: `DisplayHinge/Display_Top` (`MSH_ScreenChassist.001`, `MSH_Glass.001`, clone di `MSH_Screen_Top`), `DisplayHinge/Display_Middle` (`MSH_ScreenChassist.002`, `MSH_Glass.003`, clone di `MSH_Screen_Middle`), fissi sotto `DisplayHinge`: `MSH_ScreenChassist`, `MSH_Glass.002`, `MSH_CommsHinge`, clone di `MSH_Screen_Bottom`. Il vecchio `SM_HelmetDisplay.fbx` (7 mesh) resta sotto `DisplayHinge/SM_HelmetDisplay` con tutti i figli disattivati. Il telaio basso è un po' più largo in fondo (modifica di Manu). Dal 2026-12-17 sera i pezzi comms hanno il materiale `MTL_Coms` in Blender e un Texture Set suo in Painter (`Textures/Helmet_MTL_Coms_*`): telai e cerniera usano `M_Helmet_Coms` (opaco), i tre vetri `M_Helmet_Coms_Glass` (trasparente, alpha ≈ 23–29, render queue 3060 e `sortingOrder` 2 sui renderer: con coda 3000 e ordine 0 come `MenuCanvas` e i testi, Unity li ordinava per distanza dei centri e da certe posizioni della camera il canvas copriva lo sporco dei vetri alto e basso; ora i vetri vengono sempre dopo canvas, testi e `ScreenGlass` (3050, ordine 1)).
- Materiali dei testi: `Assets/_Project/Assets/Fonts/<font> - Menu.mat`, con Perspective Correction a 0. Con il valore di default (0.875) i testi del canvas 3D escono sfocati.
- Volume: `Assets/_Project/Rendering/PostFX/VP_Menu.asset`.
- Vetro CRT: `Assets/_Project/Rendering/Shaders/HelmetScreenGlass.shader` (`Deeplonauts/HelmetScreenGlass`), materiale `Models/Helmet/Materials_Placeholder/M_HelmetScreenGlass.mat`.
- Prova automatica: `Assets/_TempProbe/MenuProbe.cs`.

## Dipendenze e flusso dati
```mermaid
graph LR
    Esc --> HelmetMenu
    HelmetMenu -->|Open / Close| HelmetDisplay
    HelmetMenu -->|Request / Release| GameCursor
    HelmetMenu -->|timeScale, AudioListener.pause| Gioco
    HelmetMenu -->|FadeOverlay| PlayerWakeUpSequence
    HelmetDisplay -->|Suspended, Openness| HelmetComms
    HelmetDisplay -->|posa, near clip| Casco
    MenuRow --> HelmetMenu --> GameSettings
    GameSettings -->|ReduceFlashing, volumi, sensibilità| Effetti
```
A menu aperto il gioco è fermo: `Time.timeScale` 0, `AudioListener.pause` vero, cursore libero. Il tempo riparte solo a display richiuso. Il risveglio conta su `Time.deltaTime`, quindi aspetta New game senza altri comandi.

## Componenti
### HelmetMenu
- **Responsabilità e ciclo di vita**: pila delle schermate, avvio, pausa. In `Awake` collega le voci e, se deve mostrarsi, ferma il tempo e apre il display dal primo frame: il gioco comincia già davanti allo schermo. Sequenza d'avvio: nero (in build aspetta `SplashScreen.isFinished`, perché la scena gira già sotto il logo Unity), accensione (luce neutra sul telaio e una riga ambra che si allarga), avviso in dissolvenza, titolo in dissolvenza, avvio Thaladyne, principale. New game richiude il display nel nero e il diver si sveglia. Avviso, titolo e avvio si vedono una volta per avvio del programma (`introSeen`, statico); tornando al menu dalla pausa la scena si ricarica ed entra diretta nel principale. Se `CheatMenu.StartsOutside` è vero si parte in gioco. Su PC, in build, perdere il focus apre la pausa.
- **Campi Inspector**:
  - `bool showAtStart` (`true`): spento, si parte in gioco e la pausa funziona lo stesso.
  - Riferimenti: `HelmetDisplay display`, `GraphicRaycaster raycaster`, `HelmetInstruments instruments`, `OxygenBlackout blackout`.
  - Accensione e avviso: `GameObject[] offUntilStart` (luci della scena spente fino a New game, in scena la luce rossa della cabina), `CanvasGroup powerLine`, `CanvasGroup notice`, `MenuRow noticeFlashing`, `MenuRow noticeContinue`, `float noticeSeconds` (`2`): attesa prima che Continue risponda, `float powerSeconds` (`1.2`), `float fadeSeconds` (`0.7`).
  - Cornice: `GameObject frame`, `TMP_Text header`, `TMP_Text footer`, `RectTransform content` (segue il cursore di pochi pixel).
  - Schermate: `CanvasGroup title`, `GameObject boot`, `TMP_Text bootProgress`, `float bootSeconds` (`2.6`), `MenuScreen main`, `pause`, `settings`, `credits`, `dialog` (ognuna: `root`, `title`, `rows` dall'alto), `TMP_Text dialogText`.
  - Voci: un `MenuRow` per ogni voce. Impostazioni: `Section[] sections` (`root`, `tab`, `rows`) e un `MenuRow` per valore.
  - Suoni, tutti da pack scaricati (dettagli in [Audio.md](Audio.md)): `AudioSource sounds` (ignora la pausa dell'audio), `moveClip` (`SFX_Menu_Move`), `submitClip` (`SFX_Menu_Select`), `openClip` (`SFX_Lever_Clunk`).
- **API pubbliche**: `bool IsOpen`, `bool IsPause`, `string CurrentScreen`, `bool CanPause`, `void OpenPause()`, `void Back()`. `CanPause` è falso a strumenti spenti, con un `CinematicControlGate` chiuso, durante `HatchExit`, a blackout completo e con un altro menu aperto. Dal 2026-12-15, se in scena c'è `IntroDescent` (cercato in `Awake()`), al posto degli strumenti conta `IntroDescent.IsPlaying`: nella discesa la tuta è spenta.
- **Arrivo dall'intro** (dal 2026-12-15): se `IntroDescent.ConsumeArrival()` è vero il menu non si apre e parte subito il risveglio. «Main menu» è disattivato nelle scene fuori da Build Settings, che non si possono ricaricare.
- **Riferimenti obbligatori**: tutti, tranne `blackout`. `PlayerWakeUpSequence`, `HatchExit` e i `CinematicControlGate` si cercano in scena e possono mancare.

### HelmetDisplay
- **Responsabilità e ciclo di vita**: ribalta il pannello comunicazioni, fa salire le due fasce e porta il casco verso la camera finché lo schermo riempie la vista. La camera non si muove. Ordine di esecuzione 300: dopo `CinemachineBrain` (100) e `RotationalFollowThrough` (200), perché corregge posa e near clip scritti da loro. Usa il tempo reale e un solo valore 0-1, quindi `Open` e `Close` si invertono a metà corsa.
- **Campi Inspector**: `HelmetComms comms`, `Camera view`, `Renderer glass` (vetro CRT davanti alla UI), `CanvasRenderer background` (fondo della UI, sfuma sopra lo schermo delle comunicazioni), `Light screenLight` e `float screenLightIntensity` (`0.02` nel codice; `0.05` nel `Player.prefab` dal 2026-12-17, luce sul telaio), `Transform helmetPivot`, `Transform screen` (centro dello schermo aperto, avanti verso dentro), `Transform[] topPieces`, `Transform[] middlePieces`, `Vector2 screenSize` (`0.09528 × 0.05359` m nel codice; `0.09528 × 0.05459` nel `Player.prefab` dal 2026-12-17, altezza dei tre vetri nuovi), `float topTravel` (`0.019874`), `float middleTravel` (`0.009937`), `float viewFill` (`0.94` nel codice; `0.8` nel `Player.prefab` dal 2026-12-16, richiesta di Manu: camera più indietro, più bordo attorno allo schermo per scriverci sopra), `float seconds` (`1.1`), `float nearClip` (`0.07`; sotto 0.06 si vede il guscio), `Canvas canvas`, `RectTransform mask` (scopre la UI insieme alle fasce), `CanvasGroup content`, `Volume menuVolume`, `GameObject[] hideWhileOpen`.
- **API pubbliche**: `void Open(bool instant = false)`, `void Close()`, `void SetPower(float)` (luce dello schermo 0-1, per l'accensione), `bool IsOpen`, `bool IsClosed`.
- **Riferimenti obbligatori**: tutti, tranne gli elementi di `hideWhileOpen`.

### HelmetScreenGlass (shader)
- **Responsabilità**: un quad trasparente che scurisce la UI dietro (righe CRT, banda lenta che scorre, ombra del telaio) e ci somma fondo acceso e riflesso di una finestra, che scorre con l'angolo di vista. Nessuna curvatura: il cursore deve coincidere con le voci. Le righe svaniscono quando sono più fitte dei pixel, quindi niente moiré in transizione.
- **Proprietà**: `_Glow` (fondo), `_LineCount` (254), `_Lines` (0.42), `_Roll` (0.05), `_Shade` (0.6), `_ShadeWidth` (0.09), `_Reflection`, `_Parallax` (0.6), `_Rim` (1). `_Reveal`, `_Strength` e `_Clock` li scrive `HelmetDisplay` con un `MaterialPropertyBlock`; `_Clock` è tempo reale, perché `_Time` in pausa è fermo.

### MenuRow
- **Responsabilità e ciclo di vita**: `Selectable`, riga del menu. Senza `value` è una voce semplice; con `value` ha un riquadro con le frecce. Il mouse la seleziona quando si muove, non quando la riga gli compare sotto: così non ruba la selezione alla tastiera.
- **Campi Inspector**: `TMP_Text label`, `TMP_Text value`, `RectTransform valueBox`, `Image fill` (barra della selezione), `Image activeMark` (bordo della sezione attiva), `Color ink`, `Color inkOnFill`, `float disabledAlpha` (`0.35`).
- **API pubbliche**: `event Action Submitted`, `event Action<int> Stepped` (-1 o +1), `SetLabel(string)`, `Bind(Func<string> read, Action<int> step)`, `RefreshValue()`, `SetActiveMark(bool)`.

### GameSettings
- **Responsabilità e ciclo di vita**: classe statica, applica subito e conserva in `PlayerPrefs` (chiavi `Settings.*`), carica prima della scena. Risoluzione e modalità schermo le conserva Unity. Dal 2026-12-17 sincronizza bidirezionalmente anche la lingua attiva (`"en"` / `"it"`) con `LocalizationSettings.SelectedLocale` (default dalla lingua di sistema al primo avvio) e separa sensibilità e inversione asse Y fra mouse e controller.
- **API pubbliche**: `bool ReduceFlashing` (`false`), `bool VSync` (`true`), `float MasterVolume` (`1`, su `AudioListener`), `float VoiceVolume` (`1`, voci di `HelmetComms` e `BathyScreen`), `float MouseSensitivity` (`1`, 0.2-3, solo mouse), `float PadSensitivity` (`1`, 0.2-3, moltiplica la base `0.5×` dello stick destro in `DiverController`), `bool InvertMouseY` (`false`), `bool InvertPadY` (`false`), `int PadIconsMode` (`0` = auto dal pad collegato, `1` = Xbox, `2` = PlayStation), `string Language` (`"en"` o `"it"`), `bool IsItalian`, `void ToggleLanguage()`, `event Action LanguageChanged`, `float BlinkRate(float rate)` (al massimo 2 Hz con Reduce flashing), `void Load()`.
- Un effetto nuovo che lampeggia deve passare da `BlinkRate` o leggere `ReduceFlashing`. Lo fanno già `LightLure`, `ShortedCable`, `PhotocellScreen`, `O2StationScreen`, `SocketGroupScreen`, `DiverFlashlight`, `HelmetInstruments`, `SonarStun`.

### GameText
- **Responsabilità e ciclo di vita** (2026-12-17): helper statico per la localizzazione EN/IT di testi UI del menu, avvisi sul CRT, pagina `Keyboard / Tastiera` e cartelli testuali del mondo (`LIGHTS` ↔ `LUCI`, `RED LIGHT` ↔ `LUCE ROSSA`, `FAUNA PROTOCOL` ↔ `PROTOCOLLO FAUNA`, `POWER GENERATOR` ↔ `GENERATORE`, `DISCARICA`, `TORRE RADIO`, `ZONA MINERARIA`, `CAMPO PETROLIFERO`, `Z2 MINIERA`, `Z3 AVAMPOSTO`, `Z4 TORRE`, `ZONA`). Si aggancia in `AfterSceneLoad` a `SceneManager.sceneLoaded` e `GameSettings.LanguageChanged`. `HelmetMenu` crea inoltre in `Awake`:
  - `Row_MouseInvertY` nella tab `Keyboard / Tastiera`;
  - la tab dedicata `Controller` (`Section_Controller`) con `SENSITIVITY`, `INVERT Y`, `PRESET / SCHEMA` (`DEFAULT`, `DEFAULT (XBOX)`, `DEFAULT (PS)`) e il diagramma CRT `ControllerDiagram` (`RawImage` `784 × 364`, texture `Resources/InputIcons/T_PadMap_{Xbox|PS}_{EN|IT}` da `1568 × 728` generate da `Code/Editor/Screens/gen_controller_diagrams.py` a partire dagli SVG `Code/Editor/Screens/svg/xbox_controller.svg` e `ps_controller.svg` + icone `T_Input_*`);
  - la riga `Row_Language` (`LANGUAGE` / `LINGUA`: `ENGLISH` / `ITALIANO`) nella tab `Accessibility`.
- **API pubbliche**: `string Pick(string en, string it)`, `string Notice(string title)`, `string ScreenTitle(string title)`, `string ControlsTable()`, `void ApplyWorldSigns()`.

## Setup in Unity
1. Il canvas lo disegna la camera di gioco, a 0.05 mm dal vetro della mesh: il telaio, che sporge di 2.3 mm, gli copre bordi e angoli. Davanti sta `ScreenGlass` (quad grande quanto lo schermo, `sortingOrder` del canvas + 1). Un testo nuovo usa il materiale `- Menu` del suo font.
2. Canvas del display in world space, 1920 × 1080, figlio di `DisplayHinge/ScreenAnchor`, scala X e Y `0.09528 / 1920` e **scala Z 1**. Con tutti e tre gli assi a 0,00005 la matrice inversa si annulla e i testi TextMeshPro spariscono.
3. Ogni schermata è un `Horizontal Layout Group` con `Nav` (512) e `Content` (784), spazio 32. Le colonne sono `Vertical Layout Group` con spazio 8 e righe alte 64. Cornice: margini 160 e 128, barre da 80 e 72, corpo rientrato di 136.
4. Voce nuova: trascinare `Row_Action` o `Row_Setting` nella colonna, aggiungerla a `rows` della schermata e collegarla in `HelmetMenu.BindRows`.
5. `UI_EventSystem`: `Deselect On Background Click` spento.
6. Font: Jersey25 per i titoli, Jersey15 per voci e testi, VT323 solo per la barra di avvio.

## Configurazione verificata in prefab e scene
- `Player.prefab`: `HelmetMenu` (con `MenuVolume`, priorità 200), `MainCamera/ScreenLight` (dal 2026-12-17, richiesta di Manu: calda `(1, 0.72, 0.45)`, range 0.5, posizione locale `(0, 0.10, −0.03)`; a `(0, 0.03, 0)` il vetro dello schermo la rifletteva come un punto bianco al centro del menu; alzata di 7 cm e arretrata di 3, il riflesso esce dall'inquadratura, verificato in Play) e `MainCamera/HelmetVisualPivot/Helmet/SM_CommsPanel/DisplayHinge`.
- `SCN_Gameplay`: `hideWhileOpen` = `InteractionCrosshair`, `HelmetMarkers`; `offUntilStart` = `CabinLight_Amber`.
- Player Settings: sfondo del logo Unity nero, così passa senza stacco al nero del menu.
- `VP_Menu` (post della UI): distorsione, aberrazione e vignetta a 0, saturazione -30, esposizione 0.1, contrasto 5, bloom 0.8, grana 0.15, `AnalogLook` con pixel 1, 32 livelli, dither 0.5, righe a 0 (le fa il vetro). Il peso sale lineare da 0 a 1 mentre le fasce si aprono (primo 60% della corsa). I testi restano `#FFB040`: l'ambra spenta che si vede (circa `#D6B67B`) viene dal post, come sullo schermo delle comunicazioni.
- Titolo: nome a 160, «PRESS ANY KEY» a 44, alle stesse quote di marchio e barra dell'avvio Thaladyne. Risponde a qualsiasi tasto e ai due tasti del mouse.

## Estensione del sistema
- Sezione nuova nelle impostazioni: un elemento in `sections` e le sue righe.
- Continue: `continueGame.interactable` in `BindRows`, quando esisterà il salvataggio.

## Limiti e problemi noti
- Testi del pannello comms (`CommsTexts/Speaker` e `Body`): dal 2026-12-17 sera `fontSize` 0.072 invece di 0.08 e 1.5 mm più in alto (`Speaker` y 0.017, `Body` y 0.008), perché la terza riga finiva sotto il labbro del telaio basso; verificato in Play con `HELM_FISH_01` (tre righe con margine sopra e sotto).
- Dal 2026-12-17 i vetri nuovi stanno 2.3 mm più in profondità dei vecchi schermi: `ScreenAnchor`, `CommsTexts` e i tre cloni di `MSH_Screen_*` sono stati spinti di 3 mm lungo l'avanti dello schermo (0.7 mm dietro il vetro più profondo) e `ScreenAnchor` alzato di 0.5 mm al centro della pila di vetri. `topTravel` e `middleTravel` non sono cambiati: la posa chiusa (stato di gioco) delle fasce nuove è stata verificata in Play il 2026-12-17 con una battuta di H.E.L.M. (`HELM_FISH_01`: titolo e tre righe dentro lo schermo), ma non ancora guardata da Manu; il telaio alto passa davanti a quello medio (fronte −1.35 mm contro 0.86 mm), quello medio dietro al basso.
- Testi in inglese scritti in scena e nel codice, non nelle tabelle di Localization.
- Master agisce su tutto, Voice solo sulle voci: non c'è un `AudioMixer`, quindi niente volumi per musica ed effetti.
- L'elenco dei tasti in Controls è testo fisso.
- In Editor `Esc` libera comunque il cursore della Game View: è dell'Editor, non del gioco.
- Materiali del display segnaposto (`PH_Metal`, `PH_Screen`), in attesa dell'unwrap del casco.

## Verifica
`MenuProbe` percorre tutti i flussi con tastiera e mouse simulati. Da uno script Editor: `SessionState.SetBool("MenuProbe", true)`, Game View a 1920 × 1080, poi Play. Esito in `Temp/probe.txt`, schermate in `Temp/shots/`.

Verificato il 2026-12-14, 86 controlli su 86: display aperto dal primo frame e mai richiuso fino a New game, avviso con attesa di 2 s, titolo, avvio, voci colpite agli angoli col mouse, tutte le sezioni di Settings, conferme, New game e risveglio, pausa a camera ferma, inversione in chiusura, `Esc` ripetuto, oggetto in mano rilasciato in pausa, W e Shift premuti durante la chiusura, ritorno al menu e seconda partita. Schermo intero in vista a 16:9, 16:10, 21:9 e 4:3. Il codice compila per la build Windows.

Di nuovo 86 su 86 in serata, dopo mesh con smussi a 3 segmenti, vetro CRT, post della UI e titolo nuovo; resa guardata nelle schermate. Questa versione non è ancora stata provata in build.

Build Windows `Builds/Gameplay_Only_2026-12-14_v2`, provata il 2026-12-14 con tasti veri: logo, nero, accensione, avviso, titolo, menu; BORDERLESS, FULLSCREEN e WINDOWED; risoluzioni 1680 × 1050 e 1600 × 1024 in finestra; Quit; modalità schermo, Reduce flashing e Master conservati dopo il riavvio; pausa, `Esc` ripetuto 10 volte, ritorno al menu e seconda partita. Nessun errore nel log.

Perdita del focus: apre la pausa a comandi sbloccati (durante il risveglio no, come previsto da `CanPause`). Nella prima prova non l'ha aperta una volta; mai più riprodotto nelle 17 prove successive, causa non trovata.

Non verificato: conteggio dei lampeggi sui singoli effetti con Reduce flashing.

## Sistemi collegati
[Comms.md](Comms.md), [PlayerInput.md](PlayerInput.md), [SuitFeedback.md](SuitFeedback.md), [CameraFollowThrough.md](CameraFollowThrough.md), [Rendering.md](Rendering.md), [Prologue.md](Prologue.md), [DevTools.md](DevTools.md).
