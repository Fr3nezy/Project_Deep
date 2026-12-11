# Idrofono

| Versione | Autore | Data | Stato |
|---|---|---|---|
| 1.2 | Orion | 2026-12-11 | implementata, provata da Manu |

## Overview
Strumento diegetico del diver: una seconda pagina del CRT sinistro del casco, un radar che mostra il rumore del sub e le fonti sonore intorno. Serve nella Z3 Lizardfish per attraversare il campo delle lucertole sepolte («scendere costa silenzio») ed è il premio della Z2 Viperfish. Consultarlo costa attenzione: lo schermo è nell'angolo e si guarda al posto della strada. Mostra ciò che viene sentito **in questo istante**: la lucertola ricorda un rumore per qualche secondo (`noiseMemory`) e il radar questo non lo mostra. Aspetto di riferimento, approvato da Manu: `docs/specs/Hydrophone-mockup.html`.

## Goals
- `G1` Dopo lo sblocco, **Q** (gamepad: croce su) alterna la pagina LUCE/PROFONDITÀ e la pagina radar. Prima dello sblocco, a CRT non ancora acceso, con il gioco in pausa o con il controllo del diver tolto non succede nulla.
- `G2` Gli avvisi del CRT (a tempo e a sguardo) restano sopra il radar; finiti, il radar torna.
- `G3` Il radar occupa tutto lo schermo (campo quadrato, 15 m dal centro ai lati, circa 22 m negli angoli), il sub è al centro e davanti è sempre in alto: girando, le fonti ruotano attorno al centro.
- `G4` Il rumore del sub è un esagono puntinato il cui raggio è la distanza orizzontale a cui la lucertola lo sente (portata dello stimolo × `hearingSensitivity`). Fermo non c'è. Ogni passo lancia un'onda esagonale fino al perimetro del rumore.
- `G5` Una lucertola lampeggia nell'istante in cui sente: stessa regola dell'IA (rumore del sub, compresi cavo e volantino, ed esca, entro portata × sensibilità).
- `G6` Fonti con icone distinte: lucertola che si muove davvero (esagono pieno con pupilla verticale), lucertola sepolta (esagono vuoto, pupilla accesa, pulsa; solo entro 8 m; vale anche per i piccoli spostamenti silenziosi sotto il fango), isopodi (un esagono piccolo pieno per ciascuno), esca (rombo con anello), rumore del sub lontano da lui, cioè cavo e volantino (esagono di portata con onde attorno al loro punto).
- `G7` Durante la copertura del ping della Vedetta il rumore del sub sparisce dal radar e un'onda attraversa lo schermo dalla direzione della torre.
- `G8` Allo sblocco il CRT mostra l'avviso con l'icona del tasto Q («TO LISTEN»). Il cheat menu può dare l'idrofono.

## Non-goals
- Audio dell'idrofono (suoni solo da registrazioni, giro di chiusura dei puzzle) e battute di H.E.L.M.
- Oggetto da raccogliere in Z2 e suo posto in scena: si ripassa dopo il puzzle della Z3.
- Viperfish, lanternfish, leviatano e vulcani di fango sul radar, neanche quando cacciano e fanno rumore.
- Salvataggio dello sblocco, localizzazione.
- Qualsiasi cambiamento a come le creature sentono o si muovono: il radar legge soltanto.

## Vincoli e assunzioni
- Unity 6000.3.19f1, URP. Nessun pacchetto nuovo, nessuno schermo né Canvas nuovo.
- Il filtro `AnalogLook` (pixel 3, 20 livelli, dithering, scanline) si applica già a tutto lo schermo: la texture del radar **non** simula il filtro.
- Misurato il 2026-12-11: il quad 33 × 35 mm sul piano di `CRT_Notice` copre circa 200 × 200 px a 1080p, cioè **66 × 68 celle** del filtro, ed è ruotato di circa 17° rispetto alla griglia. Texture 66 × 70.
- Il bordo basso sinistro del CRT esce dall'inquadratura di pochi pixel (di più col casco in ritardo sulla rotazione).
- Niente tratti sotto i 2 texel. Ambra; con torcia `Red` tutto ciò che disegna il quad è rosso d'emergenza (il fondo dello schermo resta quello del materiale, come nella pagina testi). Mai verde.
- Non verificato: che il puntinato del rumore (1 texel) non faccia moiré. Ripiego: riempimento pieno e fioco. Filtro `Point` o `Bilinear` sul quad: si sceglie guardandolo in Play.

## Architettura
- **Lettura dagli stimoli esistenti:** `CreatureManager.Stimuli` contiene già i rumori di sub, cavo, volantino ed esca. Il radar non aggiunge sorgenti né eventi alle sorgenti.
- **Disegno separato dalla lettura:** un disegnatore puro (buffer di texel) e un componente che raccoglie i dati e carica la texture. Il disegnatore si prova senza scena.
- **Visibilità in un solo punto:** `HelmetInstruments` decide già cosa mostra il CRT, quindi decide anche la pagina radar.

Flusso: `CreatureManager` (stimoli, creature) + `SonarPing` + camera → `HelmetHydrophone` → `HydrophoneRaster` → texture → quad sul CRT.

## Componenti

### `HydrophoneRaster`
- **Responsabilità:** disegnare nel buffer le primitive e le icone del mockup (metrica esagonale: `max(|y|·1.1547, |x| + |y|·0.57735)`). Nel buffer **y = 0 è in basso** e +y è davanti, come in `Texture2D`; il mockup HTML ha y verso il basso, quindi le y vanno invertite. Posizioni arrotondate a texel interi.
- **Riferimenti:** nessuno.

### `HelmetHydrophone`
- **Responsabilità:** sblocco, tasto, raccolta dati, caricamento della texture, colore dell'inchiostro. Sta sull'istanza `Helmet` del `Player.prefab` e gira dopo la camera (`DefaultExecutionOrder` sopra 100).
- **Dati configurabili:** `instruments` (`HelmetInstruments`), `radarQuad` (`Renderer`), `creatures` (`CreatureManager`, vuoto = cercato), `ping` (`SonarPing`, vuoto = cercato, può mancare), `diver` (`DiverController`, vuoto = cercato), `headingSource` (`Transform`, vuoto = camera principale), `lizardProfile`, `isopodProfile` (`CreatureProfile`), `keyIcon` (`Texture2D`, `T_Input_KeyQ`, nuova), `noticeTitle` (`"TO LISTEN"`), `noticeSeconds` (8), `unlocked` (falso), `rangeMeters` (15), `buriedRange` (8), `refreshRate` (20), `ownNoiseDistance` (0.3 m, in 3D).
- **Riferimenti:** legge manager, ping, diver, torcia; comanda la pagina di `HelmetInstruments`.

Regole non ovvie:
- Distanze sul piano XZ, come `CreatureAmbush` quando sente.
- Rumore proprio = portata massima fra gli stimoli `Noise` con `FromPlayer` a meno di `ownNoiseDistance` (3D) dal diver. Nessuno smorzamento: il raggio è quello dello stimolo (l'atterraggio scende già da sé in 1 s). Sotto il raggio dell'icona del sub non si disegna.
- Gli altri stimoli `Noise` con `FromPlayer` = esagono di portata × sensibilità sul loro punto.
- Rombo solo per `Noise` senza `FromPlayer` con `OnlySpecies` = lucertola (esca). Ogni altro rumore non del sub si ignora (i predatori in caccia ne emettono).
- I rumori del sub con `creatures.IsPlayerNoiseMasked(posizione)` si scartano anche se sono ancora nella lista (il ping può partire dopo la raccolta del frame).
- Lampeggio: per ogni lucertola, stessi filtri e stessa distanza di `CreatureAmbush.Listen`.
- Lucertola «sepolta» = fase `Buried` oppure spostamento breve silenzioso. Tutte le altre fasi usano l'icona piena, con scia di due posizioni campionate ogni 1.2 m percorsi, azzerata quando torna sepolta.
- Isopodi: tutti gli attivi non inghiottiti (in gioco non stanno mai fermi). Un'icona di isopode a meno di 8 texel da un'altra di isopode si salta; lo scarto non vale per nessun'altra icona.
- Scie e onde si azzerano all'apertura della pagina e se il diver si sposta di oltre 5 m in un aggiornamento (respawn, warp). L'apertura ridisegna subito, senza aspettare il prossimo aggiornamento.
- Onda dei passi da `DiverController.OnFootstep`.
- Onda del ping: avanzamento dalla copertura di `SonarPing`; se il diver è sotto la torre (distanza XZ quasi nulla) l'onda arriva dall'alto dello schermo.
- Se manca `lizardProfile`: moltiplicatore 1, nessuna lucertola, nessuna esca.
- Q e croce su ignorati con `Time.timeScale` a 0 o `diver` disabilitato. L'avviso di sblocco aspetta CRT acceso e tempo non fermo (il cheat menu ferma il tempo).
- Texture `RGBA32` senza mip, `Clamp`, scritta senza allocazioni, colore in `_BaseColor` via `MaterialPropertyBlock`, distrutta in `OnDestroy`.

### `HelmetInstruments` (modifica)
- Nuovo campo `radarRoot` (`GameObject`). Testi del CRT visibili se non c'è né avviso né radar; radar visibile se è aperto e non c'è avviso. `CrtOn` è vero a accensione del CRT completata. Il renderer del radar va escluso dalla gestione dei materiali emissivi, come le icone.

### Modifiche piccole altrove
- `SonarPing`: espone la durata della copertura (o il suo avanzamento 0-1).
- `CreatureAmbush`: espone se si sta solo spostando di poco sotto il fango (sola lettura).
- `CheatMenu`: pulsante «Dai l'idrofono». Il componente sta sotto la camera, non sul diver: si cerca in scena.
- `SCN_Gameplay`: `SonarStun` (aggiunto solo in scena) deve spegnere anche il quad; basta che `radarRoot` sia figlio di `CTR_Texts`, già fra le sue radici. Da verificare.

## API pubblica ed eventi
- `HelmetHydrophone.Unlock()`: sblocca una volta sola; chiamate successive non fanno nulla.
- `HelmetHydrophone.IsUnlocked`, `IsOpen`: sola lettura.
- `HelmetHydrophone.SetOpen(bool)`: l'apertura è ignorata se non sbloccato o CRT non acceso.
- `HelmetInstruments.SetRadarPage(bool)`, `HelmetInstruments.CrtOn`.

## Test e casi limite

| ID | Goal | Dato / Quando | Atteso |
|---|---|---|---|
| T1 | G1 | Q prima di `Unlock` | nessun cambio |
| T2 | G1 | `Unlock`, Q, Q | radar, poi pagina normale con testi e icona torcia intatti |
| T3 | G1 | Q prima dell'accensione degli strumenti, col cheat menu aperto, in una sequenza | nessun cambio |
| T4 | G1, G8 | `Unlock` due volte | un solo avviso |
| T5 | G2 | radar aperto, mirino su un trascinabile, poi via | «GRAB» sopra, poi radar |
| T6 | G2 | avviso a tempo in corso e Q | l'avviso resta; alla fine si vede la pagina scelta |
| T7 | G3 | fonte 10 m a est, sguardo a nord poi a est | prima a destra, poi in alto |
| T8 | G3 | fonte a 18 m in diagonale poi di fronte; fonte a 14 m alle spalle | nell'angolo poi fuori; quella alle spalle visibile sul CRT |
| T9 | G4 | fermo; cammina (2 m/s); corre (2.8 m/s) | niente; 7.5 m (16 texel); 10.5 m (23 texel); un'onda a passo |
| T10 | G4 | atterraggio; Hydropack acceso | colpo a 12 m che si spegne in 1 s; esagono oltre i lati, angoli ancora scoperti |
| T11 | G5 | lucertola sepolta a 6 m, il sub cammina e poi si ferma | lampeggia mentre arriva lo stimolo, smette quando il sub è fermo |
| T12 | G6 | lucertola sepolta a 9 m ferma; spostamento breve; poi caccia | invisibile; invisibile; icona piena |
| T13 | G5, G6 | cavo trascinato e volantino girato, anche a meno di 1 m dal sub | esagono sul punto del cavo e sul volantino; lampeggio se la lucertola è dentro |
| T14 | G6 | esca lanciata; viperfish a caccia; isopodi | rombo; nessun rombo; un'icona per isopode |
| T15 | G7 | ping mentre il sub cammina, anche sotto la torre | onda dalla torre, rumore del sub sparito, nessun errore |
| T16 | G2 | pagina aperta, torcia in `Red`; colpo di `SonarStun` | quad tutto rosso; il radar sfarfalla con il resto |
| T17 | G3 | scena senza manager o ping; respawn; scena ricaricata | solo il sub; nessuna scia vecchia; nessuna eccezione |
| T18 | G8 | pulsante cheat col menu aperto | avviso che compare alla chiusura del menu e dura 8 s |
| T19 | G3, G4 | Game view 1920×1080 e 1280×720 | Manu approva a vista: icone distinguibili, niente sfarfallio del puntinato |

## Piano
1. `HydrophoneRaster` in `Code/Player/Feedback/`. Verifica: compila; da `execute_code` si disegna e si controllano texel campione (punta della freccia sopra il centro, pupilla vuota, centro del grappolo vuoto).
2. `HelmetInstruments`: `radarRoot`, `SetRadarPage`, `CrtOn`. `SonarPing` e `CreatureAmbush`: le due proprietà. Verifica: compila; da codice in Play avvisi e pagina normale invariati, `SetRadarPage` con un oggetto fittizio.
3. `HelmetHydrophone`, icona `T_Input_KeyQ` nello stile di `T_Input_KeyR`, quad sotto `CTR_Texts` con materiale Unlit trasparente, riferimenti nel `Player.prefab`, pulsante nel `CheatMenu`. Verifica: `Deeplonauts/Validate Player`, console senza errori.
4. Prove in `SCN_Gameplay`: T1-T10, T14, T18 da codice o a mano.
5. Prove in Z3 Lizardfish: T11-T13, T15-T17, T19 con catture della Game view.
6. Documentazione: `documentation/Hydrophone.md`, catalogo in `documentation/README.md`, sezione CRT di `documentation/SuitFeedback.md`, note su `SonarPing` e `CreatureAmbush`. Verifica: `python documentation/check_catalog.py` a 0.

## Domande aperte
Nessuna. Risposte di Manu (2026-12-11): in Z3 non ci sono tubicoli, quindi nessuna eccezione per «HIDDEN»; niente oggetto da raccogliere in questo giro.

## Registro
- 1.0 2026-12-11: prima versione, dopo critica di agy (gemini-4-carbon-high).
- 1.1 2026-12-11: costruita e rivista contro la spec. Cambi rispetto alla 1.0: alone vuoto attorno alle lucertole; la lucertola sepolta che sente lampeggia (entro 8 m); l'onda del ping compare solo se il sub è sotto la copertura; onda del passo 0.3 s; scia = due punti precedenti all'ultimo campionato.
- 1.2 2026-12-11: dopo la prova di Manu, un solo esagono pieno per isopode (il grappolo di tre sembrava tre bersagli).
