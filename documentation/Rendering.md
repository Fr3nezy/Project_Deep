# Rendering — post-processing e finish analogico
Ultima verifica: 2026-12-16

## Scopo e confini
Il look finale del gioco in due strati, entrambi sul Volume stack di URP:
- **A, base "casco"**: sempre attivo. Bloom, vignette, distorsione e aberrazione leggere, grana fine e un lieve grading freddo. Dal 2026-12-16 anche lo sporco di visiera e lente (dirt mask), in due modi sommati: la `dirtTexture` del Bloom URP (si accende solo sugli emissivi che fanno bloom) e lo sporco di `AnalogLook` (si accende sulla luminosità sfocata dell'immagine finale, lens flare comprese, che URP 17 disegna dopo il Bloom).
- **B, finish analogico**: opzionale, sopra A. Grana più pesante e, con l'override `AnalogLook`, pixel grossi, posterizzazione con dither Bayer e scanline (riferimento: Iron Lung, Buckshot Roulette).

È una scelta di stile non diegetica (decisa il 2026-10-07): niente lore del visore a telecamere e nessuna meccanica legata al degrado del segnale.

Terzo pezzo, separato dal look: la **scansione del sonar** (`SonarScanFeature`, dal 2026-12-02), un anello che si allarga sulle superfici a ogni ping della Vedetta (Z3).

Non coperto: gli shader dell'ambiente (vedi [EnvironmentShading.md](EnvironmentShading.md)) e la vignette dinamica legata allo stress (vedi [SuitFeedback.md](SuitFeedback.md)).

Stato: **implementato e verificato in Play Mode** in `SCN_EnvDemo` (scena eliminata il 2026-12-14). **Pianificato**: confronto per il relatore (solo A contro A+B), eventuale integrazione dei Volume in `SCN_Intro`. In `SCN_Gameplay` i Volume sono configurati ma il look non è ancora verificato in Play Mode.

## File e componenti
- `Assets/_Project/Code/Rendering/AnalogLook.cs`: override di Volume.
- `Assets/_Project/Code/Rendering/AnalogLookFeature.cs`: `ScriptableRendererFeature` che applica l'override.
- `Assets/_Project/Rendering/Shaders/AnalogLook.shader` (`Hidden/Deeplonauts/AnalogLook`): shader a schermo intero.
- `Assets/_Project/Rendering/PostFX/VP_Base_Helmet.asset`: profilo A.
- `Assets/_Project/Rendering/PostFX/VP_Style_Analog.asset`: profilo B.
- `Assets/_Project/Assets/Textures/PostFX/TX_LensDirt.png` (2026-12-16): dirt mask 2048², grigi (nero = pulito), centro quasi pulito e sporco verso bordi e angoli. Composta da due texture CC0 di ShareTextures: macchie da `Decal 17` (mappa opacity, 16 bit normalizzata, 5 copie ruotate verso i bordi) e graffi da `Scratches 1` (al 60%), il tutto moltiplicato per una maschera radiale (15% al centro, 100% agli angoli). Segnaposto: in futuro una texture fatta a mano. Import: compressione HQ, wrap Clamp.
- `Assets/_Project/Code/Rendering/SonarScanFeature.cs`: `ScriptableRendererFeature` della scansione del sonar.
- `Assets/_Project/Rendering/Shaders/SonarScan.shader` (`Hidden/Deeplonauts/SonarScan`): scansione a schermo intero dalla depth.
- `Assets/_Project/Code/Rendering/BiomeAtmosphere.cs` (2026-12-03): override di Volume con nebbia e luce ambiente di un bioma.
- `Assets/_Project/Code/Rendering/BiomeAtmosphereDriver.cs` (2026-12-03): scrive su `RenderSettings` e sullo sfondo della camera l'atmosfera dei Volume dei biomi in cui si trova la camera.
- `Assets/_Project/Rendering/PostFX/VP_Biome_Z0Z1_Center.asset`, `VP_Biome_Z2_Viperfish.asset`, `VP_Biome_Z3_Lizardfish.asset`, `VP_Biome_Z4_Leviathan.asset` (2026-12-03): profili dei biomi, con `BiomeAtmosphere` e il grading della zona (`ColorAdjustments`, `SplitToning`; in Z2 e Z4 anche `Vignette` e `FilmGrain`, in Z4 `AnalogLook`).
- `Assets/_Project/Rendering/PostFX/VP_Biome_Z4_Core.asset` (2026-12-03): nucleo della Z4, solo grading e `AnalogLook` più degradati, nessun `BiomeAtmosphere`.
- `Assets/_Project/Code/Rendering/FogLayerCull.cs` (2026-12-10): sulla camera del giocatore, non disegna i layer indicati oltre la distanza in cui la nebbia li copre.
- `Assets/Settings/PC_Renderer.asset`: contiene le istanze di `AnalogLookFeature` e `SonarScanFeature` (dopo `ScreenSpaceAmbientOcclusion`).

## Dipendenze e flusso dati
In scena due GameObject con `Volume` globale: `PostFX_Base_Helmet` (profilo A, priorità 0) e `PostFX_Style_Analog` (profilo B, priorità 10). B ha priorità maggiore, quindi **per gli override che definisce sostituisce A, non si somma**. Disattivando il GameObject `PostFX_Style_Analog` resta solo A.

Dal 2026-12-03 si aggiungono i Volume dei biomi (layer `Ignore Raycast`, compreso nel `Volume Mask` della camera del Player): `Atmo_Z0Z1_Center` globale a priorità 5 (sopra A, sotto B), i box `Atmo_Z2/Z3/Z4` a priorità 20 e `Atmo_Z4_Core` a 21. La fusione è per parametro: un bioma cambia solo i parametri che spunta. Nessun profilo dei biomi spunta `postExposure`, così resta il +0.52 di B tarato sulla luminosità della scena.

```mermaid
flowchart TD
    A[PostFX_Base_Helmet prio 0] --> Stack[Volume stack]
    B[PostFX_Style_Analog prio 10] --> Stack
    Stack --> PP[Post-processing URP: bloom, vignette, grain, grading]
    Stack -->|AnalogLook| Feat[AnalogLookFeature]
    PP --> Feat
    Feat -->|blit + AnalogLook.shader| Out[Immagine finale]
```

`AnalogLookFeature` accoda il pass `AfterRenderingPostProcessing` solo se la camera ha il post-processing attivo e `AnalogLook.IsActive()` (override attivo e `intensity > 0`, oppure sporco attivo: `dirtIntensity > 0` con `dirtTexture` assegnata). Il pass usa Render Graph: legge `activeColorTexture`, lo copia con il materiale in una texture temporanea e la imposta come `cameraColor`. Se il target attivo è il back buffer il pass non fa nulla.

Con lo sporco attivo, prima del pass principale dimezza `activeColorTexture` 5 volte con blit bilineari (`_AnalogDirtGlow0…4`, fino a 1/32: a 1080p 60×34 texel, cioè la luminosità già sfocata; ogni passo media 2×2 texel, così una luce piccola non sfarfalla). La prima versione usava i mip automatici di una copia a 1/4: con Render Graph restavano neri e lo sporco non compariva (misurato: 0 px di differenza; con la catena 7112 px a parità di valori). Lo shader legge l'ultima copia e somma `dirtTexture × glow × dirtIntensity` all'immagine, prima della posterizzazione: lo sporco prende il colore della luce che lo illumina. Se `intensity > 0` lo sporco è campionato sulla griglia dei pixel virtuali, altrimenti a piena risoluzione. La texture copre la larghezza dello schermo e viene tagliata in alto e in basso (cover-fit, valido solo per texture quadrate).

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
| `dirtTexture` | `TextureParameter` | `null` | Sporco di visiera e lente, nero = pulito (2026-12-16) |
| `dirtIntensity` | `ClampedFloatParameter` 0–20 | 0 | Forza dello sporco, moltiplica la luminosità sfocata; indipendente da `intensity` (2026-12-16) |

- API pubbliche: `public bool IsActive()` (vero con `intensity > 0` o con lo sporco attivo), `public bool HasDirt` (`dirtIntensity > 0` e `dirtTexture` assegnata).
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

### BiomeAtmosphere *(2026-12-03)*
- Responsabilità: dati dell'atmosfera di un bioma, `[VolumeComponentMenu("Deeplonauts/Biome Atmosphere")]`. Nessuna render feature lo disegna: lo legge `BiomeAtmosphereDriver`.
- Campi: `ColorParameter fogColor` (default (0, 0.057, 0.113), la nebbia della scena di gioco), `ClampedFloatParameter fogDensity` (0.065, 0–0.3, nebbia `ExponentialSquared`), `ColorParameter ambientColor` (default (0.005, 0.01, 0.018)). Dal 2026-12-03 anche la neve marina: `ColorParameter snowTint` (bianco, con alpha: moltiplica il `_BaseColor` del materiale), `ClampedFloatParameter snowAmount` (1, 0–4: moltiplica emissione e `maxParticles`), `ClampedFloatParameter snowSpeed` (1, 0.1–3: `simulationSpeed`). I default lasciano la neve com'è.

### BiomeAtmosphereDriver *(2026-12-03)*
- Responsabilità e ciclo di vita: solo in Play (niente `ExecuteAlways`: in edit mode scriverebbe i `RenderSettings` della scena). In `LateUpdate`, quando `VolumeManager.instance.isInitialized`, crea al primo frame uno stack suo (`VolumeManager.CreateStack`), lo aggiorna con `VolumeManager.instance.Update(stack, camera.transform, volumeMask)` e copia `fogColor` in `RenderSettings.fogColor` e `Camera.backgroundColor`, `fogDensity` in `RenderSettings.fogDensity`, `ambientColor` in `RenderSettings.ambientLight`. Con `marineSnow` assegnato: in `Awake` legge `_BaseColor` del materiale, `rateOverTimeMultiplier` e `maxParticles` iniziali; ogni frame scrive `_BaseColor × snowTint` con un `MaterialPropertyBlock` (il colore cambia subito; `startColor` aspetterebbe la vita delle particelle, 24 s), emissione e `maxParticles` × `snowAmount` (il tetto va alzato insieme: 45/s × 24 s supera già gli 800), `simulationSpeed` = `snowSpeed`. La densità si assesta in circa una vita (24 s, 60 s a velocità 0.4). Stack proprio perché quello condiviso in Editor lo aggiorna anche la Scene view. `OnDestroy` distrugge lo stack.
- Campi Inspector: `Camera targetCamera` (vuoto = `Camera.main`, risolta al primo frame), `LayerMask volumeMask` (default `1` nel codice; in scena `Ignore Raycast`), `ParticleSystem marineSnow` (default vuoto = neve non toccata; in scena `MarineSnowParticles`).
- API pubbliche: nessuna.
- Senza Volume dei biomi lo stack dà i default di `BiomeAtmosphere`, cioè la nebbia di sempre.

### FogLayerCull *(2026-12-10)*
- Responsabilità e ciclo di vita: sulla `MainCamera` del prefab `Player` (`[RequireComponent(Camera)]`). Il cull è sul piano di vista, non sferico: `Camera.layerCullSpherical` in URP non è supportato (warning in console, tolto il 2026-12-10). La nebbia di URP usa la profondità di vista, quindi cull e nebbia misurano la stessa distanza. In `LateUpdate`, solo quando cambia `RenderSettings.fogDensity` (scritta da `BiomeAtmosphereDriver`), imposta `Camera.layerCullDistances` dei layer scelti a `margin × √3 / densità`: per la nebbia `ExponentialSquared` √3/densità è la distanza in cui la nebbia arriva al 95%. Gli altri layer restano a 0 (usano il far plane, 800 m, che resta lungo per i landmark). Nebbia spenta o densità 0 = nessun cull. `OnDisable` azzera le distanze.
- Campi Inspector: `LayerMask layers` (default vuoto nel codice; nel prefab `Player` = `FogCull`, layer 11), `float margin` (default 1.2, minimo 1).
- API pubbliche: nessuna.
- Distanze risultanti con margine 1.2: Z0/Z1 (0.065) 32.0 m, Z2 (0.085) 24.5 m, Z3 (0.06) 34.6 m, Z4 (0.075) 27.7 m.
- Regola d'uso: sul layer `FogCull` vanno solo oggetti con renderer e **senza collider**. Le maschere esplicite del codice (`CreatureManager.obstacleMask` = Default, Obstacle, Seafloor; `CheatMenu.groundMask` = Seafloor) non vedono il layer 11: un collider spostato lì sparirebbe per le creature. Con i collider a prefisso (`UBX_` ecc., vedi [EditorTools.md](EditorTools.md)) collider e renderer sono oggetti separati, quindi i pezzi del kit possono andare tutti su `FogCull` tranne i figli collider.
- Verificato in Play (2026-12-10): densità Z0 0.065 → `layerCullDistances[11]` = 31.98 m, nessun errore in console. Con distanza forzata a 5 m e render manuale della camera a 12 m dalla chiusa, i pezzi su `FogCull` spariscono (1310 px diversi). Non ancora misurato il guadagno in fps.
- **Incompatibile col GPU Resident Drawer**: col GRD acceso `layerCullDistances` viene ignorato (0 px di differenza nello stesso test).

## Setup in Unity
1. `PC_Renderer` → Add Renderer Feature → `AnalogLookFeature` (già presente).
2. Una scena con due Volume globali: A a priorità 0, B a priorità 10, con i profili in `Assets/_Project/Rendering/PostFX/`.
3. La camera deve avere il post-processing attivo.
4. Il profilo B contiene l'override `Analog Look` con `intensity` 1.
5. Scansione del sonar: `PC_Renderer` → `SonarScanFeature` (già presente, shader assegnato); i parametri sul `SonarPing` della scena.
6. Atmosfere dei biomi: un GameObject con `BiomeAtmosphereDriver` e figli con `Volume` sul layer `Ignore Raycast` (`volumeMask` dello stesso layer): uno globale a priorità 0 per la base, gli altri locali con `BoxCollider` trigger, priorità 1 e `blendDistance`. Il layer tiene i box fuori dai raycast di gioco: l'unico che colpiva i trigger su tutti i layer era `PlayerInteraction`, a cui `Ignore Raycast` è stato tolto. Un nuovo bioma: duplicare un `Atmo_*`, nuovo profilo `VP_Biome_*`, box e colori. La camera del Player (`Player.prefab`, `MainCamera`) ha `Volume Mask` = `Default` + `Ignore Raycast` (5): senza `Ignore Raycast` il grading dei biomi non arriva al post-processing (la nebbia sì, perché il driver ha la sua mask).

Ritoccare i colori di una zona: profilo `VP_Biome_*` → `Biome Atmosphere` (acqua, luce ambiente, neve), `Split Toning` (la tinta del bioma, soprattutto nelle ombre), `Color Adjustments` (`saturation`, `contrast`, `colorFilter`). Regola: tinta nelle ombre, luci quasi neutre e `colorFilter` leggero, perché il grading colora anche CRT e strumenti del casco, che devono restare ambra. Niente `White Balance`: agisce su tutta la gamma e nella prima prova portava l'ambra al rosa in Z3 (tint +10) e al giallo-verde in Z4 (temperatura −10).

Valori dei profili al 2026-10-07 (misurati con una luminosità media pari a quella della scena prima dei filtri, entro il 3%):
- A: contrasto 0, saturazione −10, post exposure +0.11, vignette 0.24, lens distortion 0.12, aberrazione cromatica 0.12, grana `Thin1` 0.2, split toning con ombre ciano. Dal 2026-12-16: Bloom `dirtTexture` = `TX_LensDirt`, `dirtIntensity` 4; override `Analog Look` con solo `dirtTexture` = `TX_LensDirt` e `dirtIntensity` 10 spuntati (`intensity` non spuntata: la decide B). In `VP_Menu` (priorità 200) Bloom `dirtIntensity` e `AnalogLook` `dirtIntensity` a 0: nel menu il bordo chiaro dello schermo del casco accendeva lo sporco agli angoli (screenshot di Manu). A 1.5/1.5 lo sporco non si vedeva: una luce sottile come il cavo energia, mediata su 1/32 di schermo, accende poco; a 6/20 è già pesante. L'override `AnalogLook` va aggiunto al profilo come sotto-asset (`AssetDatabase.AddObjectToAsset`, o dall'Inspector): `VolumeProfile.Add` da script da solo non lo salva e al reload sparisce.
- B: contrasto 5, saturazione −40, post exposure +0.52, vignette 0.32, aberrazione cromatica 0.35, grana `Medium3` 0.6; `Analog Look` con pixel 3, 24 livelli, dither 0.6, scanline 0.15.

## Configurazione verificata in prefab e scene
`SCN_EnvDemo` (scena eliminata il 2026-12-14): i due Volume sopra, con i due `Global Volume` originali (solo Bloom e solo Vignette) disattivati ma non cancellati.

`SCN_Gameplay` (al 2026-10-09): gli stessi due Volume (`PostFX_Base_Helmet` priorità 0, `PostFX_Style_Analog` priorità 10); i vecchi Volume globali sono stati rimossi. Camera e luci allineate all'allora `SCN_EnvDemo`: sfondo a tinta unita uguale al colore della nebbia (0, 0.057, 0.113) al posto dello skybox procedurale, nebbia Exponential Squared con densità 0.065, Directional Light a 0.03. Far clip della camera del player a 800, per tenere nel frustum la torre-landmark a circa 600 m (vedi [Landmark.md](Landmark.md)).

`SCN_Intro` non usa ancora questi profili.

`SCN_Gameplay`, atmosfere dei biomi (2026-12-03): `World/BiomeAtmosphere` con `BiomeAtmosphereDriver` (`volumeMask` = `Ignore Raycast`) e 4 figli sul layer `Ignore Raycast`. Ambiente = nebbia × 0.16 (rapporto della scena di prima). Colori più saturi di quanto servirebbe perché il grading toglie 50 di saturazione.

| Volume | Profilo | Forma | Nebbia (lineare) | Densità | Blend |
|---|---|---|---|---|---|
| `Atmo_Z0Z1_Center` | `VP_Biome_Z0Z1_Center` | globale, priorità 5 (era 0) | blu chiaro (0.035, 0.085, 0.165) | 0.065 | — |
| `Atmo_Z2_Viperfish` | `VP_Biome_Z2_Viperfish` | box centro (77.5, 40, −125), 115 × 200 × 90, priorità 20 | verde smorzato (0.062, 0.096, 0.066) | 0.085 | 20 m |
| `Atmo_Z3_Lizardfish` | `VP_Biome_Z3_Lizardfish` | box centro (−92.5, 40, −183.5), 115 × 200 × 97 (fino a z −232, Vedetta compresa), priorità 20 | viola cupo (0.05, 0.046, 0.068) | 0.06 | 20 m |
| `Atmo_Z4_Leviathan` | `VP_Biome_Z4_Leviathan` | box centro (−20, 40, −292.5), 200 × 200 × 95 (da z −245), priorità 20 | grigio-blu (0.127, 0.127, 0.151) | 0.075 | 10 m (non arriva alla Vedetta) |
| `Atmo_Z4_Core` | `VP_Biome_Z4_Core` | box centro (−20, 40, −305), 160 × 200 × 60 (da z −275), priorità 21 | — (resta quella della Z4) | — | 30 m (parte da z −245) |

Grading e neve per zona, rivisti il 2026-12-04 dopo il giro in Play di Manu (Z0/Z1 troppo luminosa, tinte di Z2 e Z3 troppo forti, Z4 troppo scura e rumorosa). Le sue modifiche erano fatte in Play sui componenti e sono andate perse: i profili vanno ritoccati in Edit mode. Saturazione e contrasto dove non indicati restano quelli di B (−40, 5); lo split toning della Z0Z1 vale ovunque un bioma non lo sostituisca. Luce ambiente: Z0Z1, Z3 ≈ nebbia × 0.16; Z2 (0.014, 0.022, 0.015); Z4 (0.012, 0.012, 0.016), era 1/100 della nebbia.

| Profilo | Saturazione / contrasto | `colorFilter` | Split toning ombre / luci, balance | Altro | Neve tinta, quantità, velocità |
|---|---|---|---|---|---|
| Z0Z1 | (B) | (0.94, 1, 1) | ciano (0.18, 0.42, 0.55) / (0.54, 0.52, 0.48), −15 | — | default |
| Z2 | −28 / 3 | (0.96, 1, 0.92) | oliva smorzato (0.31, 0.37, 0.21) / (0.58, 0.55, 0.48), −35 | vignette 0.38, grana 0.8 | (0.95, 0.95, 0.7), ×1.8, 1 |
| Z3 | −63.1 / 6 | (0.98, 0.96, 1) | viola smorzato (0.44, 0.38, 0.48) / (0.55, 0.53, 0.5), −30 | — | (0.9, 0.85, 1), ×0.6, 0.8 |
| Z4 | −50 / 9 | (0.96, 0.96, 0.98) | blu notte (0.3, 0.32, 0.42) / (0.55, 0.5, 0.48), −40 | vignette 0.36, grana 0.4, `AnalogLook` pixel 3, 20 livelli, dither 0.6, scanline 0.2 | (0.7, 0.75, 0.9, a 0.8), ×0.45, 0.4 |
| Z4 Core | −58 / 11 | — | — | vignette 0.42, grana 0.45, `AnalogLook` 16 livelli, dither 0.6, scanline 0.3 (pixel resta 3) | — |

Con 14 e 7 livelli e dither 1 (valori del 2026-12-03) la Z4 era quasi solo rumore: sotto i 16 livelli il buio diventa illeggibile.

Il degrado dell'`AnalogLook` verso il fondo della Z4 è solo stile visivo della zona, nessuna meccanica (coerente con la scelta del 2026-10-07).

### Prestazioni, GRD, luci e GI *(2026-12-10)*
- **Misura di riferimento** (Play, diver a 30 m dalla chiusa Z0, media di 60 frame, valori che oscillano coi pesci): 3.3k-3.6k batch, 530-600 SetPass, circa 2.7M triangoli. Manu in gioco ha visto 3.9k batch, 748 SetPass, 3.2M triangoli, CPU 19.9 ms.
- **Da dove vengono i batch**: 9.9k `MeshRenderer` attivi. 8.0k usano `Deeplonauts/Coral` (scatter della flora, vedi [Coral.md](Coral.md)), 1.2k hanno un `MaterialPropertyBlock` (600 sotto `Creatures`, 569 sotto `World`), 128 `Deeplonauts/Landmark`, 52 TextMeshPro. Solo 618 sono compatibili col GPU Resident Drawer.
- **GPU Resident Drawer provato e scartato.** Acceso in `PC_RPAsset` (`gpuResidentDrawerMode` = `InstancedDrawing`, con `BatchRendererGroup Variants` = Keep All, `m_BrgStripping` 2) e riportato com'era (`Disabled`, `m_BrgStripping` 0). Motivi, da render manuale della camera a 12 m dalla chiusa: (1) `layerCullDistances` ignorato, quindi niente `FogLayerCull`; (2) `MeshRenderer.forceMeshLod` senza effetto, mentre senza GRD cambia l'immagine (248 px), quindi le Mesh LOD non sono verificabili; (3) spariscono i gusci 3D degli strumenti del casco (restano solo testi e schermi); (4) i batch scendono poco (3.27k contro 3.35-3.58k) perché `Coral.shader` non ha la variante `DOTS_INSTANCING_ON` e 8k renderer restano fuori. Alternativa scelta con Manu e fatta: muro unito in Blender all'export (vedi [Environment.md](Environment.md), "Muro unito").
- **Leva più grossa rimasta**: gli 8k renderer di `Coral.shader`. Strade da valutare: unirli a celle (static batching o mesh combinate per zona; prima controllare che `_CORAL_RETRACT` e il glow al tocco non usino lo spazio oggetto, che lo static batching porta in spazio mondo) oppure instancing esplicito da un componente di scatter.
- **Catalogo luci** (78 `Light` in scena, tutte `Realtime`, `shadows` = None ovunque; interattiva = un componente la referenzia). Interattive, restano realtime: torcia ed `EmergencyLight` (`DiverFlashlight`), `GateStatusLight` (`AirlockDoor`), `IndicatorLight` (`Photocell`), `SafeBeaconLight` delle 4 stazioni O₂ (`StressLightZone`, `OxygenRefillStation`), `CellGlowLight` delle celle (`Grabbable`, si spostano), `SocketStatusLight` (`GrabSocket`), `Luce_Hydropack` (`LeverSwitch`), `Spia_Ping_Luce` (`SonarPing`), `CentraleOnlineLight` (`SocketGroup`), `Lampada_Cantiere/Luce` (`LightLure`), luce del Leviatano, `Luce_Braccio`/`Luce_Casa`/`Luce_Ruota` (`FollowModelPart`, seguono parti che si muovono). Statiche, candidate a Baked/Mixed: `CabinLight_Amber` del lander, `Luce_Porta_Luce` e `Luce_Nastro_A|B` della Z3, `BeaconLight` dei `Beacon_Unpowered`, i `ScreenGlow` dei CRT fissi, `RedLightModule/ModuleLight`, i `Luce_Beacon_*` delle torri (oggi spenti). Da confermare a mano: `Beacon_Unpowered` (il nome fa pensare a un'accensione) e lo `ScreenGlow` della fotocellula (lo schermo cambia stato). Le luci delle torri e del radar sono soprattutto emissivi di `Landmark.shader` (128 renderer), non `Light`. Le luci "da display" di cui parla Manu (frecce dei cavi, luci a terra, luci della chiusa) non sono `Light` ma materiali emissivi.
- **Emissivi**: 17 materiali URP Lit con emissione. `MTL_TrimA..E`, `M_NuclearCell_Rods` e i `PH_*` hanno `globalIlluminationFlags` = `RealtimeEmissive`, che con il GI realtime spento non contribuisce a niente; solo `MTL_Lander` è `BakedEmissive`. Nessun renderer ha `ContributeGI`. Per un bake vanno messi `BakedEmissive` i trim e `ContributeGI` sulle architetture ferme, con UV2 da `Generate Lightmap UVs`. Test GI non ancora fatto.
- **Luci da lavoro baked della chiusa Z0** (2026-12-10, notte): `Zones/Z0_Tutorial/Chiusa1_Gate/TEST_GI_WorkLights` contiene 8 `Point` `Baked` (range 6, intensità 2, colore (1, 0.72, 0.4), ombre soft raggio 0.1) sulle teste `KS_Testa_Luce_Lavoro` del gate e, nel figlio `Walls`, 48 `Point` `Baked` uguali ma a intensità 1.5, una per ogni lente dei 4 `SM_GateWall_*` (le teste lì sono fuse nella mesh del muro). Ogni luce sta 5 cm fuori dal centro della lente, che guarda in basso (normale circa (0, −0.94, ±0.34)); i centri sono stati trovati dai triangoli di `MTL_TrimB` dove la mappa `TrimThaladyne_T_B_Dettagli_Emission` supera 0.2. Costo a runtime nullo (solo lightmap). Gli emissivi da soli nel bake non bastavano a illuminare il muro: lenti da 0.02 m².
- **Livelli di qualità** (pianificato, non implementato): oggi `Mobile` (`Mobile_RPAsset`, nessun probe) e `PC` (`PC_RPAsset`, `m_LightProbeSystem` 1). Struttura proposta: Basso = `Mobile` (niente APV, nebbia e `FogLayerCull` invariati, `lodBias` più basso, ombre spente), Medio = `PC` con `lodBias` 1 e meno luci aggiuntive, Alto = `PC` attuale. Il codice non legge i livelli per nome.

## Estensione del sistema
- Altre varianti di stile: un nuovo profilo con priorità maggiore di A.
- Per un'esposizione che non si sommi in modo inatteso ricordare che l'override di priorità maggiore sostituisce quello di A.

## Limiti e problemi noti
- Il pixel virtuale è arrotondato a intero: a risoluzioni che non sono multipli di 1080 le celle sono comunque uniformi, ma la dimensione effettiva può differire da quella impostata.
- Le righe verticali molto deboli osservate in Play Mode anche con solo A sono forse dovute a `LensDistortion` con certe risoluzioni della Game View: **non verificato**.
- La posterizzazione schiaccia le ombre: con `colorLevels` bassi il buio perde gradazioni. 24 livelli è il compromesso corrente.
- `Camera.Render` da script nell'Editor fermo non rende la torcia: le catture per giudicare il look vanno fatte in Play Mode.
- Il confronto tra A e A+B per il relatore non è ancora catturato.
- Modificare un `VolumeProfile` da script in Play cambia l'asset e la modifica resta: il 2026-12-16 i test hanno lasciato il Bloom di A a intensità 0 (sistemato). Nei test salvare e rimettere i valori.
- Sporco (2026-12-16): le due versioni si sommano sugli emissivi, che quindi ricevono sporco due volte; tenerle basse. Il pass in più (copia a 1/4 con mip) costa solo con `dirtIntensity > 0`. `TX_LensDirt` è 2048² composta da texture CC0 a 2K: da vicino resta morbida. Cover-fit solo per texture quadrate su schermo più largo che alto.
- `SonarScanFeature` gira su ogni camera non di anteprima mentre l'onda corre, comprese Scene View e camere secondarie; con un solo ping per volta i globali sono unici (un secondo `SonarPing` sovrascriverebbe il primo).
- La scansione attraversa la geometria come una sfera: colora anche superfici che la sorgente non "vede" (dietro rocce). Voluto per leggibilità, non coerente con l'ombra del riparo.
- Superfici trasparenti (neve marina, vetri) non scrivono depth: la scansione le salta e colora ciò che sta dietro.

- Atmosfere dei biomi: `Landmark.shader` sfuma verso un `_FarColor` fisso per materiale, quindi da lontano torri e luci non prendono il colore della nebbia del bioma (in Z4 la differenza col nero pece è massima). I box sono rettangoli a occhio sulle zone del 2026-12-03: se la mappa cambia vanno spostati a mano. La nebbia cambia con la camera, non con ciò che si guarda: da Z1 la Z4 si vede con la nebbia della Z1.

## Verifica
- Sporco (2026-12-16), in Play su `SCN_Gameplay`, menu e casco nascosti, camera davanti a `CavoEnergia_Z0_Hub` acceso, render 960×540: rispetto a sporco spento, Bloom dirt 1.5 → 7080 px cambiati, `AnalogLook` dirt 1.5 → 7112 px, 5 → 16692 px. Confronto a occhio 0, 4/10, 6/20: scelto 4/10. Non visto davanti a una lens flare né a schermo intero in partita.
Eseguita il 2026-10-07 in Unity 6000.3.19f1 (URP 17.3.0):
- compilazione senza errori, shader senza messaggi;
- primo render con celle non intere: strisce verticali; corretto arrotondando il pixel, rivisto dopo il merge;
- Game View in Play Mode con A+B e con solo A: entrambi leggibili, rocce e neve marina distinguibili con la posterizzazione accesa.

Scansione del sonar, 2026-12-02 (Unity 6000.3.19f1, edit mode): compilazione e shader senza messaggi; feature aggiunta a `PC_Renderer`; `Camera.Render` della camera del player vicino alla Vedetta con fronte a 30 m: con la scansione cambia il 21% dei pixel (7727 di 230400 con scarto forte). **Non visto in Play Mode** né giudicato da Manu.

Atmosfere dei biomi, 2026-12-03 (Play, da codice): compilazione senza errori; `BiomeAtmosphereDriver.LateUpdate` chiamato con una camera sonda in 9 punti. Z0 (−18, −8, −85) base; Z2 ai tubi d'ingresso e al centro verde 0.085; 10 m fuori dal box Z2 a metà sfumatura ((0.023, 0.083, 0.055), 0.080); bunker, Vedetta e O₂ d'ingresso della Z3 viola 0.06; Z4 al leviatano e in fondo pece 0.075; sfondo della camera sempre uguale alla nebbia. **Non visto a schermo**: resa dei colori dopo il grading, da giudicare in Play.

Grading e neve dei biomi, 2026-12-03 (edit mode, da codice): stack creato con la mask della camera (5) in 8 punti: Z0Z1 saturazione −40 di B con lo split toning della Z0Z1; Z2, Z3 e Vedetta con i valori della tabella; Z4 a z −260 già a metà verso il nucleo (8 livelli, saturazione −56), nucleo pieno a z −310. In Play: `MainCamera` con mask 5, compilazione senza errori, console senza errori. Catture 640 × 360 ai warp `Stazione_O2_1`, `Z2_Escavatore`, `Chiusa_1_oltre (1)`, `Z4_Leviatano`, giudicate da un subagente: zone distinte (Z0/Z1 blu navy, Z2 oliva scuro, Z3 viola-indaco con ombre magenta, Z4 blu-nero con pixel e scanline più marcati); bioluminescenza dei crinoidi visibile e bloom non bruciato; schermo del casco ambra in Z0/Z1 e Z3, spento ma non verde in Z2, ocra scuro in Z4. Al warp Z4 una fascia scura a bordo verticale ancorata al mondo, presente anche con `Atmo_Z4_Core` spento: non è il grading, oggetto non identificato. Neve marina poco visibile a questa risoluzione: tinta e densità per zona **non giudicate a schermo**. **Non giudicato da Manu.**

Ritaratura dei biomi, 2026-12-04 (Play, catture 640 × 360 della camera del Player, luminanza media sRGB 0–255): Z0 alla `Stazione O₂ 1` 13.6 (15.2 con `Atmo_Z0Z1_Center` spento, cioè la scena prima delle zone; 10.1 col primo tentativo a luminanza di nebbia pari), Z2 all'escavatore 5.6, Z3 all'entrata 9.2 (20.5 prima di scurirla), Z4 al bacino del leviatano 8.6 (con grana 0.5/0.65 e dither 0.7/0.8). Giudizio di un subagente sulle catture: Z0 indaco poco saturo e leggibile; Z2 quasi nera verso l'acqua aperta; Z3 viola tenue, bagliore della flora non distinguibile a 640 × 360; Z4 forme grossolane leggibili ma rumore ancora forte al centro, quindi grana e dither abbassati ancora (valori in tabella, **non ricatturati**); schermi del casco ambra in tutte le zone.

## Sistemi collegati
- [EnvironmentShading.md](EnvironmentShading.md): shader che questi effetti elaborano.
- [Landmark.md](Landmark.md): torre visibile nella nebbia e luci di segnalazione.
- [Environment.md](Environment.md): neve marina.
- [SuitFeedback.md](SuitFeedback.md): vignette dinamica dello stress.
