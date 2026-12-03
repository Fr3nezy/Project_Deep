# Rendering — post-processing e finish analogico
Ultima verifica: 2026-12-02

## Scopo e confini
Il look finale del gioco in due strati, entrambi sul Volume stack di URP:
- **A, base "casco"**: sempre attivo. Bloom, vignette, distorsione e aberrazione leggere, grana fine e un lieve grading freddo.
- **B, finish analogico**: opzionale, sopra A. Grana più pesante e, con l'override `AnalogLook`, pixel grossi, posterizzazione con dither Bayer e scanline (riferimento: Iron Lung, Buckshot Roulette).

È una scelta di stile non diegetica (decisa il 2026-10-07): niente lore del visore a telecamere e nessuna meccanica legata al degrado del segnale.

Terzo pezzo, separato dal look: la **scansione del sonar** (`SonarScanFeature`, dal 2026-12-02), un anello che si allarga sulle superfici a ogni ping della Vedetta (Z3).

Non coperto: gli shader dell'ambiente (vedi [EnvironmentShading.md](EnvironmentShading.md)) e la vignette dinamica legata allo stress (vedi [SuitFeedback.md](SuitFeedback.md)).

Stato: **implementato e verificato in Play Mode** in `SCN_EnvDemo`. **Pianificato**: confronto per il relatore (solo A contro A+B), eventuale integrazione dei Volume in `SCN_Intro`. In `SCN_Gameplay` i Volume sono configurati ma il look non è ancora verificato in Play Mode.

## File e componenti
- `Assets/_Project/Code/Rendering/AnalogLook.cs`: override di Volume.
- `Assets/_Project/Code/Rendering/AnalogLookFeature.cs`: `ScriptableRendererFeature` che applica l'override.
- `Assets/_Project/Rendering/Shaders/AnalogLook.shader` (`Hidden/Deeplonauts/AnalogLook`): shader a schermo intero.
- `Assets/_Project/Rendering/PostFX/VP_Base_Helmet.asset`: profilo A.
- `Assets/_Project/Rendering/PostFX/VP_Style_Analog.asset`: profilo B.
- `Assets/_Project/Code/Rendering/SonarScanFeature.cs`: `ScriptableRendererFeature` della scansione del sonar.
- `Assets/_Project/Rendering/Shaders/SonarScan.shader` (`Hidden/Deeplonauts/SonarScan`): scansione a schermo intero dalla depth.
- `Assets/Settings/PC_Renderer.asset`: contiene le istanze di `AnalogLookFeature` e `SonarScanFeature` (dopo `ScreenSpaceAmbientOcclusion`).

## Dipendenze e flusso dati
In scena due GameObject con `Volume` globale: `PostFX_Base_Helmet` (profilo A, priorità 0) e `PostFX_Style_Analog` (profilo B, priorità 10). B ha priorità maggiore, quindi **per gli override che definisce sostituisce A, non si somma**. Disattivando il GameObject `PostFX_Style_Analog` resta solo A.

```mermaid
flowchart TD
    A[PostFX_Base_Helmet prio 0] --> Stack[Volume stack]
    B[PostFX_Style_Analog prio 10] --> Stack
    Stack --> PP[Post-processing URP: bloom, vignette, grain, grading]
    Stack -->|AnalogLook| Feat[AnalogLookFeature]
    PP --> Feat
    Feat -->|blit + AnalogLook.shader| Out[Immagine finale]
```

`AnalogLookFeature` accoda il pass `AfterRenderingPostProcessing` solo se la camera ha il post-processing attivo e `AnalogLook.IsActive()` (override attivo e `intensity > 0`). Il pass usa Render Graph: legge `activeColorTexture`, lo copia con il materiale in una texture temporanea e la imposta come `cameraColor`. Se il target attivo è il back buffer il pass non fa nulla.

`SonarScanFeature` non legge il Volume stack: legge i globali shader `_SonarColor`, `_SonarCenter`, `_SonarShape`, `_SonarGrid` scritti da `SonarPing` ([Environment.md](Environment.md)) mentre l'onda corre. Accoda il pass `BeforeRenderingPostProcessing` (quindi dopo la nebbia dei materiali e prima di bloom e finish analogico) solo se `_SonarColor.a > 0`; chiede la depth texture (`ConfigureInput(Depth)`), copia `activeColorTexture` con il materiale in una texture temporanea e la imposta come `cameraColor`.

## Componenti

### AnalogLook
- Responsabilità: parametri del finish analogico, `[VolumeComponentMenu("Deeplonauts/Analog Look")]`.
- Campi Inspector:

| Campo | Tipo | Default | Significato |
|---|---|---|---|
| `intensity` | `ClampedFloatParameter` 0–1 | 0 | Miscela tra immagine originale e finish; 0 spegne l'effetto |
| `pixelSize` | `ClampedFloatParameter` 1–8 | 3 | Lato del pixel virtuale a 1080p; scala con l'altezza del target e viene arrotondato a intero |
| `colorLevels` | `ClampedIntParameter` 2–64 | 12 | Livelli per canale colore |
| `dither` | `ClampedFloatParameter` 0–1 | 1 | Forza del dither ordinato Bayer 4×4 |
| `scanlines` | `ClampedFloatParameter` 0–1 | 0.15 | Oscuramento delle righe alterne |

- API pubbliche: `public bool IsActive()`.
- Riferimenti: nessuno; è un dato letto dal Volume stack.

### AnalogLookFeature
- Responsabilità: inserire il pass nel renderer.
- Ciclo di vita: `Create()` carica lo shader (`Hidden/Deeplonauts/AnalogLook` se il campo è vuoto) e crea il materiale; `AddRenderPasses()` accoda il pass se serve; `Dispose()` distrugge il materiale.
- Campi Inspector: `shader` (`Shader`, default `null` → `Shader.Find`), `passEvent` (`RenderPassEvent`, default `AfterRenderingPostProcessing`).
- API pubbliche: gli override di `ScriptableRendererFeature`.
- Riferimenti obbligatori: lo shader. Se non viene trovato (non incluso in una build) la feature non fa nulla senza errori.

### SonarScanFeature *(2026-12-02)*
- Responsabilità: scansione del sonar sulle superfici. Lo shader ricostruisce la posizione mondo di ogni pixel dalla depth (`ComputeWorldSpacePosition`), misura la distanza dalla sorgente e aggiunge colore in una banda attorno al raggio del fronte: bordo d'attacco netto (`1.5 · exp(-|d|/edge)`), coda che sfuma verso la sorgente (`(1 - dietro/coda)²`) con riempimento pieno e griglia in coordinate mondo (passo fisso, linee antialias con `fwidth`, l'asse lungo la normale scartato per non riempire la faccia). Indipendente dalla topologia delle mesh. Dal 2026-12-03 la coda (riempimento + griglia) non è più additiva: tinge il pixel verso `_SonarColor.rgb` (`lerp`, peso saturato), così funzionano anche colori scuri come il cabernet; il bordo resta additivo con intensità `_SonarColor.a`. Svanisce con la distanza dalla camera. Pixel senza geometria (acqua aperta) restano intatti.
- Ciclo di vita: `Create()` carica lo shader (`Hidden/Deeplonauts/SonarScan` se il campo è vuoto) e crea il materiale; `AddRenderPasses()` salta le camere di anteprima e accoda il pass solo con `_SonarColor.a > 0`; `Dispose()` distrugge il materiale.
- Campi Inspector: `shader` (`Shader`, default `null` → `Shader.Find`), `passEvent` (`RenderPassEvent`, default `BeforeRenderingPostProcessing`).
- Globali letti dallo shader:

| Globale | Componenti |
|---|---|
| `_SonarCenter` | xyz sorgente, w raggio attuale del fronte (m) |
| `_SonarColor` | rgb colore lineare (tinta della coda e del bordo), a intensità del bordo; 0 = pass spento |
| `_SonarShape` | x lunghezza della coda (m), y spessore del bordo (m), z distanza massima dalla camera (m) |
| `_SonarGrid` | x passo della griglia (m), y spessore delle linee (frazione del passo), z quantità della griglia, w riempimento della coda |

- API pubbliche: gli override di `ScriptableRendererFeature`.
- Riferimenti obbligatori: lo shader e la depth texture (`PC_RPAsset` ha `Depth Texture` attiva). Senza shader la feature non fa nulla. Colore, spessori e griglia si regolano sul `SonarPing`, non sulla feature.

## Setup in Unity
1. `PC_Renderer` → Add Renderer Feature → `AnalogLookFeature` (già presente).
2. Una scena con due Volume globali: A a priorità 0, B a priorità 10, con i profili in `Assets/_Project/Rendering/PostFX/`.
3. La camera deve avere il post-processing attivo.
4. Il profilo B contiene l'override `Analog Look` con `intensity` 1.
5. Scansione del sonar: `PC_Renderer` → `SonarScanFeature` (già presente, shader assegnato); i parametri sul `SonarPing` della scena.

Valori dei profili al 2026-10-07 (misurati con una luminosità media pari a quella della scena prima dei filtri, entro il 3%):
- A: contrasto 0, saturazione −10, post exposure +0.11, vignette 0.24, lens distortion 0.12, aberrazione cromatica 0.12, grana `Thin1` 0.2, split toning con ombre ciano.
- B: contrasto 5, saturazione −40, post exposure +0.52, vignette 0.32, aberrazione cromatica 0.35, grana `Medium3` 0.6; `Analog Look` con pixel 3, 24 livelli, dither 0.6, scanline 0.15.

## Configurazione verificata in prefab e scene
`SCN_EnvDemo`: i due Volume sopra, con i due `Global Volume` originali (solo Bloom e solo Vignette) disattivati ma non cancellati.

`SCN_Gameplay` (al 2026-10-09): gli stessi due Volume (`PostFX_Base_Helmet` priorità 0, `PostFX_Style_Analog` priorità 10); i vecchi Volume globali sono stati rimossi. Camera e luci allineate a `SCN_EnvDemo`: sfondo a tinta unita uguale al colore della nebbia (0, 0.057, 0.113) al posto dello skybox procedurale, nebbia Exponential Squared con densità 0.065, Directional Light a 0.03. Far clip della camera del player a 800, per tenere nel frustum la torre-landmark a circa 600 m (vedi [Landmark.md](Landmark.md)).

`SCN_Intro` non usa ancora questi profili.

## Estensione del sistema
- Altre varianti di stile: un nuovo profilo con priorità maggiore di A.
- Per un'esposizione che non si sommi in modo inatteso ricordare che l'override di priorità maggiore sostituisce quello di A.

## Limiti e problemi noti
- Il pixel virtuale è arrotondato a intero: a risoluzioni che non sono multipli di 1080 le celle sono comunque uniformi, ma la dimensione effettiva può differire da quella impostata.
- Le righe verticali molto deboli osservate in Play Mode anche con solo A sono forse dovute a `LensDistortion` con certe risoluzioni della Game View: **non verificato**.
- La posterizzazione schiaccia le ombre: con `colorLevels` bassi il buio perde gradazioni. 24 livelli è il compromesso corrente.
- `Camera.Render` da script nell'Editor fermo non rende la torcia: le catture per giudicare il look vanno fatte in Play Mode.
- Il confronto tra A e A+B per il relatore non è ancora catturato.
- `SonarScanFeature` gira su ogni camera non di anteprima mentre l'onda corre, comprese Scene View e camere secondarie; con un solo ping per volta i globali sono unici (un secondo `SonarPing` sovrascriverebbe il primo).
- La scansione attraversa la geometria come una sfera: colora anche superfici che la sorgente non "vede" (dietro rocce). Voluto per leggibilità, non coerente con l'ombra del riparo.
- Superfici trasparenti (neve marina, vetri) non scrivono depth: la scansione le salta e colora ciò che sta dietro.

## Verifica
Eseguita il 2026-10-07 in Unity 6000.3.19f1 (URP 17.3.0):
- compilazione senza errori, shader senza messaggi;
- primo render con celle non intere: strisce verticali; corretto arrotondando il pixel, rivisto dopo il merge;
- Game View in Play Mode con A+B e con solo A: entrambi leggibili, rocce e neve marina distinguibili con la posterizzazione accesa.

Scansione del sonar, 2026-12-02 (Unity 6000.3.19f1, edit mode): compilazione e shader senza messaggi; feature aggiunta a `PC_Renderer`; `Camera.Render` della camera del player vicino alla Vedetta con fronte a 30 m: con la scansione cambia il 21% dei pixel (7727 di 230400 con scarto forte). **Non visto in Play Mode** né giudicato da Manu.

## Sistemi collegati
- [EnvironmentShading.md](EnvironmentShading.md): shader che questi effetti elaborano.
- [Landmark.md](Landmark.md): torre visibile nella nebbia e luci di segnalazione.
- [Environment.md](Environment.md): neve marina.
- [SuitFeedback.md](SuitFeedback.md): vignette dinamica dello stress.
