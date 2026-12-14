# HelmetMenu

| Versione | Autore | Data | Stato |
|---|---|---|---|
| 1.2 | Orion (Claude) | 2026-12-14 | implementata |

## Overview
Il menu del gioco è il sistema operativo della tuta, mostrato sul display collassabile del casco. Lo stesso strato serve da menu principale e da pausa. All'avvio lo precede un avviso di fotosensibilità. Lo usano il giocatore (mouse, tastiera) e Manu, che compone le schermate dall'editor con righe e colonne già pronte. Base visiva: `UI/Menu-Deeploration.md` nel vault.

## Goals
- `G1` A ogni avvio compare per prima cosa l'avviso di fotosensibilità, su nero, senza lampeggi né animazioni. Si chiude solo con Continue, attivo dopo 2 s.
- `G2` Dall'avviso si può attivare «Reduce flashing» prima di vedere qualunque altra cosa. La stessa opzione sta in Settings.
- `G3` Con «Reduce flashing» attivo nessun effetto del gioco lampeggia più di 3 volte al secondo: i lampeggi veloci diventano luce fissa o dissolvenza.
- `G4` Dopo l'avviso si vede il casco, il display si apre (corse 19,9 e 9,9 mm) e lo schermo arriva a occupare il 94% del lato vincolante della vista.
- `G5` Ogni schermata segue la stessa griglia a 12 colonne e la stessa gerarchia: barra, colonna di navigazione, colonna di contenuto, piede.
- `G6` Tutto si usa solo con la tastiera o solo con il mouse. C'è sempre una e una sola voce selezionata, e `Esc` torna indietro di un livello. Sul menu principale apre la conferma di Quit.
- `G7` `Esc` durante il gioco apre la pausa sullo stesso display, ferma il gioco e lo riprende identico alla chiusura.
- `G8` Le impostazioni si applicano subito e restano al riavvio.
- `G9` New game richiude il display, lo lascia spento e fa partire il risveglio in capsula.

## Non-goals
- Salvataggio e Continue funzionante: spec a parte. La voce Continue c'è, spenta, con «NO SAVE».
- Voce «Save» in pausa: il salvataggio avverrà da solo alle stazioni O₂.
- Riassegnazione dei tasti, gamepad, selezione della lingua. I testi sono in inglese in scena e nel codice; passeranno nelle tabelle di Localization con la selezione della lingua.
- Volumi separati per musica ed effetti: oggi non c'è un AudioMixer e vari suoni usano `PlayClipAtPoint`, che non si può instradare.
- Livelli di qualità: esistono solo «PC» e «Mobile», e il mobile è escluso.

## Vincoli e assunzioni
- Unity 6000.3, URP, Cinemachine 2.10, uGUI 2.0, Input System 1.19. Nessuna dipendenza nuova. Solo desktop.
- Unica scena in build: `SCN_Gameplay`. Il menu vive lì, perché il casco è lì.
- Il casco è figlio della `MainCamera`: lo zoom si fa muovendo il casco verso la camera, non la camera.
- Durante lo zoom il near clip scende da 0,14 a 0,07 sulla camera, riscritto a ogni frame dopo Cinemachine, e torna a 0,14 alla chiusura. Provato in editor a camera ferma: 0,07 pulito, 0,03 mostra il guscio del casco.
- La Lens Distortion (0,12) va a zero a display aperto: altrimenti incurva il menu e il cursore non coincide con le voci.
- `RotationalFollowThrough` usa il tempo di gioco: in pausa il casco resterebbe storto di alcuni gradi. All'apertura `HelmetDisplay` lo riallinea alla camera con il tempo reale.
- `HelmetComms` (portato sul tempo di gioco) riscrive il pannello a ogni frame: serve un modo per sospenderlo, altrimenti contende il display al menu e parla in pausa.
- Con il tempo fermo Cinemachine può non propagare il near clip alla camera: va verificato in pausa, non solo in editor.
- Mirino, marker e crepe del casco stanno tra camera e display: si nascondono a menu aperto.
- A menu aperto un Volume a priorità maggiore degli altri azzera distorsione e scurimento. `AnalogLook` resta, ma la leggibilità del testo più piccolo va provata.
- `PlayerPrefs` dipende da `companyName` e `productName`: se cambiano, le impostazioni salvate si perdono.

## Architettura
- **uGUI su Canvas world space**, figlio del display: i suoi Layout Group sono l'equivalente degli Auto Layout di Figma, e il progetto usa già TextMeshPro.
- **Un solo piano 16:9** davanti ai tre vetri, 1920 × 1080 unità su 95,28 mm. Il vetro centrale è 0,65 mm più indietro: la UI sui singoli vetri si spezzerebbe.
- **Pila di schermate** (push/pop): `Esc` toglie quella in cima. Principale e pausa sono due radici diverse della stessa pila.
- **Avviso su Canvas overlay separato**: non dipende dal casco né dal post-processing.
- **Impostazioni in un solo punto**: chi lampeggia legge il valore a ogni frame, il menu non conosce gli effetti.
- **Il contenuto segue il cursore** di pochi pixel con una molla smorzata, tutto insieme: le righe restano ferme nel layout.

### Alberatura
```
Avvio
└─ Avviso fotosensibilità        [Continue] [Reduce flashing: ON/OFF]
   └─ Titolo                     Space o clic
      └─ Boot H.E.L.M.           saltabile con Space o clic
         └─ MENU PRINCIPALE
            ├─ New game          → display si chiude → risveglio
            ├─ Continue          spenta, «NO SAVE»
            ├─ Settings
            │  ├─ Video          Display mode · Resolution · VSync
            │  ├─ Audio          Master · Voice
            │  ├─ Controls       Mouse sensitivity · elenco tasti
            │  └─ Accessibility  Reduce flashing
            ├─ Credits
            └─ Quit              → conferma

Gioco ── Esc ──> PAUSA
                 ├─ Resume
                 ├─ Settings     (stessa schermata)
                 └─ Main menu    → conferma, avanzamento perso
```
Il ritorno al menu ricarica la scena ed entra direttamente nel menu principale: avviso, titolo e boot si vedono solo all'avvio del programma.

### Griglia (1920 × 1080, passo 8)
| Elemento | Valore |
|---|---|
| Margine laterale | 160 |
| Colonne | 12 da 104, spazio 32 |
| Navigazione | colonne 2-5: x 296, larghezza 512 |
| Contenuto | colonne 6-11: x 840, larghezza 784 |
| Barra alta | y 128, altezza 80, colonne 1-12 |
| Corpo | y 272-816, al massimo 7 righe |
| Barra bassa | y 880, altezza 72, colonne 1-12 |
| Riga | altezza 64, spazio 8, rientro interno 24 |
| Riga di impostazione | etichetta 2 colonne (240), valore 4 colonne (512) |

Spaziature ammesse dentro i gruppi: 8, 16, 24, 32, 64. I margini della cornice (160, 128) e il rientro di una colonna del corpo (136) stanno solo sul `Frame`.

In Settings la sezione attiva nella navigazione resta segnata da un bordo, la voce selezionata è la barra piena. `Enter` o freccia destra entra nel contenuto, `Esc` torna alla navigazione.

Gerarchia, componenti, campi e API: `documentation/HelmetMenu.md`.

## Regole di comportamento
- Avvio (Manu, 14/12): dopo il logo Unity si è già davanti allo schermo della tuta. Accensione finta con luce neutra, avviso in dissolvenza, titolo in dissolvenza. Nessun passaggio fuori dallo schermo fino a New game, che parte dal risveglio. Vale al posto di ogni altro passaggio che descrive l'avviso come schermata a parte.
- Resa (Manu, 14/12 sera, sostituisce «testi senza effetti»): ambra spenta come nel gioco, post dedicato alla UI raggiunto in modo lineare, dither leggero che non mangia i testi, righe CRT e vetro con riflessi sopra la UI.
- Una chiamata opposta a metà corsa inverte il display dal punto in cui si trova.
- La pausa non si apre a strumenti spenti, in cutscene, durante l'uscita dalla capsula, a blackout completo o con un altro menu aperto. Il buio parziale da poco ossigeno non la blocca.
- Il tempo di gioco riparte solo a display richiuso. Finché il menu è aperto i comandi di gioco e il menu cheat non rispondono, e il cursore è libero.
- Il risveglio conta sul tempo di gioco: a menu aperto resta fermo e parte con New game.
- Voice agisce solo sulle voci, non su bip e battitura. La sensibilità è un moltiplicatore: non scrive mai in `DiverProfile`.
- Il cursore è una freccia nera con bordo ambra, 32 × 32.

## Test e casi limite
| ID | Goal | Dato / Quando | Atteso |
|---|---|---|---|
| T1 | G1 | Primo avvio | L'avviso è la prima schermata del gioco |
| T2 | G1 | Continue premuto prima di 2 s | Ignorato, anche se tenuto premuto. Reduce flashing risponde da subito |
| T3 | G2 | Reduce flashing dall'avviso, riavvio | Ancora attivo, avviso mostrato di nuovo |
| T4 | G3 | Opzione attiva, ogni effetto della tabella sotto | Al massimo 3 lampeggi al secondo |
| T5 | G3 | Opzione cambiata in pausa mentre un effetto è nel momento spento | Si applica subito, nessuna luce resta spenta |
| T6 | G4 | 16:9, 16:10, 21:9 | Schermo mai tagliato, proporzioni intatte |
| T7 | G5 | Tutte le schermate con la griglia sovrapposta | Ogni bordo cade su una colonna |
| T8 | G5 | Etichetta lunga il 40% in più | Il testo non esce dalla riga |
| T9 | G6 | Mouse su una voce, poi frecce | Una sola voce selezionata |
| T10 | G6 | Clic nel vuoto | La selezione resta |
| T11 | G6 | Clic agli angoli estremi | La voce colpita è quella sotto il cursore |
| T12 | G7 | `Esc` ripetuto durante l'apertura | Il display si inverte senza scatti, il gioco non resta fermo |
| T13 | G7 | Pausa con creature in attacco e voce di H.E.L.M. in corso | Tutto fermo, poi riprende dallo stesso punto |
| T14 | G7 | `Esc` a tuta spenta, in cutscene, in blackout | Nessuna pausa |
| T15 | G7 | Perdita del focus della finestra | Si apre la pausa, se consentita |
| T16 | G8 | Risoluzione salvata non più disponibile | Si usa quella del monitor |
| T19 | G8 | Ogni impostazione cambiata, poi riavvio | Valore applicato e conservato |
| T20 | G6 | Boot saltato, Credits, Quit annullato | Si torna alla voce di partenza |
| T21 | G4 | Pausa aperta durante una rotazione rapida | Display centrato e non tagliato |
| T22 | G9 | Due minuti fermi sull'avviso o sul menu | Il risveglio non parte e H.E.L.M. non parla |
| T17 | G9 | New game con doppio clic | Una sola partenza |
| T18 | G9 | Pausa → Main menu → New game | Scena pulita, tempo e audio ripartiti |

### Effetti da controllare per G3
Valori predefiniti letti nel codice; quelli in scena vanno misurati.

| Effetto | Predefinito |
|---|---|
| `LightLure.flickerRate` | 12 |
| `PhotocellScreen`, `O2StationScreen`, `SocketGroupScreen` `.blinkRate` | 6 |
| `HelmetInstruments.attentionBlinkHz` | 2,5 |
| `DiverFlashlight`, tremolio della luce rossa | ultimi 4 s, rumore a 18 |
| `SonarStun`, strumenti che si spengono a scatti | rumore a 18 |
| `HelmetInstruments`, accensione degli strumenti | rumore a 30 |
| `ShortedCable`, luce del cavo | rumore a 12 |
| `ScreenFlipbook` | dipende dall'istanza |
| Lampo bianco all'apertura del menu (mockup) | da togliere |

## Domande aperte
Scelte fatte da Orion per procedere, da confermare: palette ambra su nero, niente «Save» in pausa, audio solo Master e Voice.

## Registro
- 1.0 2026-12-14: prima versione, rivista dopo la critica di Antigravity.
- 1.1 2026-12-14: implementata. Testi fuori da Localization, impostazioni senza evento di cambio, avviso dentro `HelmetMenu`, niente `PlayerWakeUpSequence.Begin()`: il tempo fermo basta. Verifica automatica 83 su 83 (`MenuProbe`); restano da provare in build T3, T15, T16, T19 e il conteggio dei lampeggi T4.
- 1.2 2026-12-14: dopo la prova di Manu. Avviso dentro il display, accensione, luce neutra, testi su camera sovrapposta senza post. Verifica automatica 86 su 86.
- 1.3 2026-12-14: UI nella camera di gioco, incassata nel telaio; vetro CRT, post della UI, titolo ricomposto con «press any key».
