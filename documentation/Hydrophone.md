# Idrofono
Ultima verifica: 2026-12-17

## Scopo e confini
Seconda pagina del CRT sinistro del casco: radar 66x70 che mostra il rumore del sub e le fonti sonore intorno (lucertole, isopodi, esca, cavo, volantino, onda del ping). Legge stimoli e creature esistenti senza modificare il comportamento dell'IA.

## File e componenti
- `Assets/_Project/Code/Player/Feedback/HydrophoneRaster.cs`: disegnatore puro su buffer 66x70 (`y = 0` in basso, `+y` davanti).
- `Assets/_Project/Code/Player/Feedback/HelmetHydrophone.cs`: sblocco, input (Q / croce su), raccolta dati, texture `RGBA32`, colore `_BaseColor` via `MaterialPropertyBlock`.
- `Assets/_Project/Code/Player/Feedback/HelmetInstruments.cs`: campo `radarRoot`, `SetRadarPage(bool)`, `CrtOn`.
- `Assets/_Project/Code/Environment/SonarPing.cs`: `CoverProgress`.
- `Assets/_Project/Code/Creatures/CreatureAmbush.cs`: `IsShuffling`.
- `Assets/_Project/Code/Creatures/Creature.cs`: `Ambush`.
- `Assets/_Project/Code/DevTools/CheatMenu.cs`: pulsante «Dai l'idrofono».

## Dipendenze e flusso dati
`CreatureManager` (`Stimuli`, `ActiveCreatures`) + `SonarPing` (`Covering`, `CoverProgress`) + `DiverController` (`OnFootstep`) + `DiverFlashlight` (`CurrentMode`) + camera -> `HelmetHydrophone` -> `HydrophoneRaster` -> `Texture2D` 66x70 -> quad su `HelmetInstruments.radarRoot`.

## Componenti
### HydrophoneRaster
- Responsabilità e ciclo di vita: classe pura senza stato Unity; disegna primitive esagonali su buffer `float[66 * 70]` e scrive su `Color32[]`.
- Campi Inspector: nessuno.
- API pubbliche: `Clear()`, `GetValue(int x, int y)`, `WritePixels(Color32[] target, Color32 ink)`, `HexDistance(float x, float y)`, `DrawHex(...)`, `ClearHex(...)` (alone sotto le lucertole, tutti prima delle icone), `DrawSlit(...)`, `DrawNoise(...)`, `DrawStepWave(...)`, `DrawLizard(...)`, `DrawTrail(...)`, `DrawBuriedLizard(...)`, `DrawIsopod(...)`, `DrawLure(...)`, `DrawRemoteNoise(...)`, `DrawPingWave(...)`, `DrawPlayer()`.
- Riferimenti obbligatori: nessuno.

### HelmetHydrophone
- Responsabilità e ciclo di vita: `DefaultExecutionOrder(150)`; gestisce sblocco, avviso iniziale (passa `PadInput.Hydrophone` a `HelmetInstruments.ShowNotice` così l'icona commuta tra `T_Input_KeyQ` e `T_Input_Pad_DpadUp` e il verbo tra `"TO LISTEN"` e `"PER\nASCOLTARE"`), toggle pagina radar (`Q` o `PadInput.Hydrophone`), campionamento a `refreshRate` Hz e distruzione della `Texture2D` in `OnDestroy`.
- Campi Inspector: `instruments`, `radarQuad`, `creatures`, `ping`, `diver`, `headingSource`, `flashlight`, `lizardProfile`, `isopodProfile`, `keyIcon`, `noticeTitle` (`"TO LISTEN"`), `noticeSeconds` (`8`), `unlocked` (`false`), `rangeMeters` (`15`), `buriedRange` (`8`), `refreshRate` (`20`), `ownNoiseDistance` (`0.3`).
- API pubbliche: `bool IsUnlocked`, `bool IsOpen`, `void Unlock()`, `void SetOpen(bool open)`.
- Riferimenti obbligatori: `instruments` e `radarQuad` (senza di essi non disegna).

## Setup in Unity
Quad figlio di `CTR_Texts` con materiale Unlit trasparente; collegare `radarRoot` su `HelmetInstruments` e tutti i riferimenti su `HelmetHydrophone` in `Player.prefab`.

## Configurazione verificata in prefab e scene
`Player.prefab` (2026-12-11): quad `Helmet/CTR_Texts/CRT_Radar` (stessa posa di `CRT_Notice`, scala 0.033 × 0.035, spento), materiale `Models/Helmet/M_Hydrophone_Screen.mat` (copia di `M_PhotocellScreen_Icon`, `_BaseColor` bianco), `HelmetInstruments.radarRoot` collegato, `HelmetHydrophone` su `Helmet` con `instruments`, `radarQuad`, `lizardProfile`, `isopodProfile`, `keyIcon` (`T_Input_KeyQ`).

## Estensione del sistema
Aggiungere nuove icone in `HydrophoneRaster` mantenendo `y = 0` in basso e chiamarle da `HelmetHydrophone.RedrawNow()`.

## Limiti e problemi noti
- Attorno alle icone delle lucertole c'è un alone vuoto di 2 texel (non era nel mockup): senza, il bordo del rumore ne confondeva la sagoma.
- L'onda del ping si vede solo se il sub è sotto la copertura (`IsPlayerNoiseMasked`): `Covering` è solo temporale.
- La texture porta solo l'alfa (inchiostro bianco); il colore ambra o rosso è `_BaseColor` del `MaterialPropertyBlock`.
- La scia tiene tre punti campionati ogni 1.2 m e disegna i due precedenti all'ultimo: non ancora vista in Play.
- Puntinato del rumore (1 texel) e filtro `Point`: da giudicare a vista in gioco (T19).
- `ownNoiseDistance` 0.3 m: con frame rate molto basso e sub veloce il rumore proprio potrebbe comparire come sorgente lontana per un aggiornamento.

## Verifica
Play in `SCN_Gameplay`, Z3, da codice (2026-12-11):
- Provato: apertura rifiutata prima dello sblocco (T1); lucertola sepolta invisibile a 11 m e visibile a 6 m (T12, solo sepolta); rumore proprio, sorgente lontana, esca e isopodi disegnati con stimoli iniettati (T13, T14, senza cavo, volantino ed esca veri); avviso a tempo sopra il radar e testi nascosti (T6); inchiostro rosso con torcia `Red` e `CRT_Radar` fra i renderer di `SonarStun` (T16, sfarfallio non guardato).
- Dopo la revisione agy: lucertola sepolta a 6.5 m che sente lampeggia, alone leggibile sopra il bordo del rumore, console senza errori.
- Dopo il pre-passaggio degli aloni: due lucertole a 8 texel restano entrambe piene (raster); con torcia `Red` il `_BaseColor` del quad è `(255, 69, 51)`, lo stesso di `EmergencyRed`.
- Prova in gioco di Manu (2026-12-11): funziona; dopo la prima prova l'icona degli isopodi è diventata un esagono solo. I punti sotto non sono stati confermati uno per uno.
- Non provato: scia, tasto Q e croce su (T2, T3), cammino e Hydropack veri (T9-T11), onda del passo, onda del ping a vista (T15), pulsante cheat (T18), approvazione a vista di Manu (T19).

## Sistemi collegati
- [SuitFeedback](SuitFeedback.md)
- [SonarPing](SonarPing.md)
- [CreatureAmbush](CreatureAmbush.md)
