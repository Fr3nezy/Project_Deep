# Project Deep — Indice e Catalogo dell'Architettura del Codice
Ultima verifica: 2026-12-17

Benvenuto nell'hub di documentazione tecnica di *Project Deep / Deeplonauts*.  
Questo catalogo mappa ogni singolo script C# presente nella codebase, definisce i confini dei sistemi, le relazioni tra i componenti e le regole tassative per gli agenti AI e gli sviluppatori.

---

## 1. Struttura della Cartella `Assets/_Project/Code`

La codebase è strutturata in aree funzionali ad alta coesione e basso accoppiamento:

```
Assets/_Project/Code/
├── Audio/                     # Effetti sonori one-shot (SfxCue) e suoni del diver legati a eventi di codice
├── Comms/                     # Schermo comunicazioni del casco (pannello a cerniera, coda con priorità) e trigger delle battute
├── Creatures/                 # Fauna: profili di specie, creatura con FSM e moto cinematico, manager con pool e LOD, nidi, stimoli del sub, banco GPU
│   └── Debug/                 # Sonda di benchmark del costo per frame
├── DevTools/                  # Menu cheat, punti di teletrasporto e partenza fuori capsula
├── Editor/                    # Utility e generatori di livello per Unity Editor
│   └── Assembly/              # assembly_export.py (Blender): assembly di Props.blend uniti per materiale → Models/Assembly, vedi [AssemblyExport.md](AssemblyExport.md)
├── Environment/               # Oggetti ambientali (paratie, stazioni ricarica O2, neve marina, luci)
├── Interaction/               # Raycast interazione, trasporto oggetti (mani) e alloggiamenti (socket)
├── Menu/                      # Menu H.E.L.M. sul display del casco: principale, pausa, impostazioni
├── Player/                    # Sistemi dedicati al Diver e alla tuta da palombaro
│   ├── Camera/                # Lag e follow-through rotazionale per casco e torcia
│   ├── Equipment/             # Torcia subacquea modulare e modalità fascio, Hydropack
│   ├── Feedback/              # HUD di debug/diegetico e controllo vignetta post-processing URP
│   ├── Input/                 # Bridge New Input System e gestione cattura cursore
│   ├── Movement/              # Locomozione pesante stile SOMA, inerzia fondale, head-bob
│   ├── Oxygen/                # Gestione riserva O2, consumo basale e drain da sforzo/stress
│   └── Stress/                # Calcolo ansia da buio (Darkness) e rotazioni brusche (Look)
├── Prologue/                  # Dialoghi, sottotitoli e regia narrativa del prologo
├── Quests/                    # Tracciamento obiettivi, profilo missioni e trigger di avanzamento
└── Rendering/                 # Post-processing: override e renderer feature del finish analogico
```

---

## 2. Catalogo Completo degli Script (143 / 143)

| Script C# (Percorso) | Sistema | Documentazione di Riferimento |
|---|---|---|
| `Assets/_Project/Code/Audio/PlayerSfx.cs` | Audio | [Audio.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Audio.md) |
| `Assets/_Project/Code/Audio/SfxCue.cs` | Audio | [Audio.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Audio.md) |
| `Assets/_Project/Code/Comms/CommsTrigger.cs` | Comms | [Comms.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Comms.md) |
| `Assets/_Project/Code/Comms/CommsHint.cs` | Comms | [Comms.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Comms.md) |
| `Assets/_Project/Code/Comms/OxygenComms.cs` | Comms | [Comms.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Comms.md) |
| `Assets/_Project/Code/Comms/FaunaCommsCue.cs` | Comms | [Comms.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Comms.md) |
| `Assets/_Project/Code/Comms/HelmetComms.cs` | Comms | [Comms.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Comms.md) |
| `Assets/_Project/Code/Menu/GameSettings.cs` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Menu/GameText.cs` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Menu/HelmetDisplay.cs` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Menu/HelmetMenu.cs` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Menu/MenuRow.cs` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Creatures/Creature.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/BurrowZone.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureAmbush.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureCrawl.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureEnums.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureEyes.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureGlow.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureJaw.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureLure.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureManager.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureNest.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureProfile.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureStealth.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureStealthAudio.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/CreatureStimulus.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/Debug/CreatureBenchmark.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/DiverBiteReceiver.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/DiverStimulusSource.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/FishSchool.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/Leviathan.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/LeviathanJaw.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/ShelterVolume.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/Creatures/SwimChain.cs` | Creatures | [Creatures.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Creatures.md) |
| `Assets/_Project/Code/DevTools/CheatMenu.cs` | Dev Tools | [DevTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/DevTools.md) |
| `Assets/_Project/Code/DevTools/DevWarpPoint.cs` | Dev Tools | [DevTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/DevTools.md) |
| `Assets/_Project/Code/Editor/DeeplonautsLevelBuilder.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/PrologueElevatorSceneBuilder.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/PrologueSmokeCheck.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/PlayerPrefabValidator.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/PrologueWave1Builder.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/ColliderPrefixPostprocessor.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/CableSplineBaker.cs` | Editor Tools | [EditorTools.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EditorTools.md) |
| `Assets/_Project/Code/Editor/RockBlendDebugMenu.cs` | Environment Shading | [EnvironmentShading.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EnvironmentShading.md) |
| `Assets/_Project/Code/Editor/Scatter/ScatterPipeline.cs` | Scatter | [Scatter.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Scatter.md) |
| `Assets/_Project/Code/Environment/AirlockDoor.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/GroundBlendProbe.cs` | Environment Shading | [EnvironmentShading.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EnvironmentShading.md) |
| `Assets/_Project/Code/Environment/FollowModelPart.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/GroundSnap.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/GroundMaterialPublisher.cs` | Environment Shading | [EnvironmentShading.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/EnvironmentShading.md) |
| `Assets/_Project/Code/Environment/HatchDoor.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/Ladder.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/SonarPing.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/HatchExit.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/MarineSnowFollower.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/NavalMine.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/OxygenRefillStation.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/Photocell.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/PhotocellEye.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/PhotocellScreen.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/O2StationScreen.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/O2StationHose.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Editor/Screens/gen_helmet_o2_dial.py` | SuitFeedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Editor/Screens/gen_input_icons.py` | SuitFeedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Editor/Screens/gen_controller_diagrams.py` | Menu | [HelmetMenu.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/HelmetMenu.md) |
| `Assets/_Project/Code/Editor/Screens/gen_o2_dial.py` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/MachineSpin.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/LampChain.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/LightLure.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/SocketGroupScreen.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/ScreenFlipbook.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/HangingSway.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/ShortedCable.cs` | Environment | [Environment.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Environment.md) |
| `Assets/_Project/Code/Environment/SeaPenTouchGlow.cs` | Coral | [Coral.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Coral.md) |
| `Assets/_Project/Code/Environment/TubeWormDisturbance.cs` | Coral | [Coral.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Coral.md) |
| `Assets/_Project/Code/Environment/StressLightZone.cs` | Darkness Stress | [DarknessStress-docs.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/DarknessStress-docs.md) |
| `Assets/_Project/Code/Environment/Scatter/ScatterPalette.cs` | Scatter | [Scatter.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Scatter.md) |
| `Assets/_Project/Code/Environment/Scatter/ScatterRoot.cs` | Scatter | [Scatter.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Scatter.md) |
| `Assets/_Project/Code/Interaction/IInteractable.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/Grabbable.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/GrabSocket.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/LeverSwitch.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/ValveWheel.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/ItemPickup.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/ItemSocket.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/PlayerHands.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/NoiseLure.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/PlayerGrab.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/PlayerInteraction.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/PhysicsCable.cs` | Cable | [Cable.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Cable.md) |
| `Assets/_Project/Code/Interaction/SocketGroup.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Interaction/SimpleInteractable.cs` | Interaction | [Interaction.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Interaction.md) |
| `Assets/_Project/Code/Player/Camera/RotationalFollowThrough.cs` | Camera / Visuals | [CameraFollowThrough.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/CameraFollowThrough.md) |
| `Assets/_Project/Code/Player/Camera/TorchFollowThrough.cs` | Camera / Visuals | [CameraFollowThrough.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/CameraFollowThrough.md) |
| `Assets/_Project/Code/Player/Equipment/DiverFlashlight.cs` | Equipment | [Flashlight.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Flashlight.md) |
| `Assets/_Project/Code/Player/Equipment/DiverHydropack.cs` | Equipment | [Hydropack.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Hydropack.md) |
| `Assets/_Project/Code/Player/Feedback/HelmetInstruments.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/HydrophoneRaster.cs` | Feedback | [Hydrophone.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Hydrophone.md) |
| `Assets/_Project/Code/Player/Feedback/HelmetHydrophone.cs` | Feedback | [Hydrophone.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Hydrophone.md) |
| `Assets/_Project/Code/Player/Feedback/HelmetMarkers.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/HelmetMarkerTarget.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/HelmetDamage.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/SonarStun.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/InteractionCrosshair.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Feedback/HydropackDial.cs` | Feedback | [Hydropack.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Hydropack.md) |
| `Assets/_Project/Code/Player/Feedback/SuitDebugOverlay.cs` | Feedback | [SuitFeedback.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/SuitFeedback.md) |
| `Assets/_Project/Code/Player/Input/GameCursor.cs` | Input | [PlayerInput.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerInput.md) |
| `Assets/_Project/Code/Player/Input/PadInput.cs` | Input | [PlayerInput.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerInput.md) |
| `Assets/_Project/Code/Player/Input/StarterAssetsInputs.cs` | Input | [PlayerInput.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerInput.md) |
| `Assets/_Project/Code/Player/Movement/BasicRigidBodyPush.cs` | Player Movement | [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md) |
| `Assets/_Project/Code/Player/Movement/DiverController.cs` | Player Movement | [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md) |
| `Assets/_Project/Code/Player/Movement/DiverProfile.cs` | Player Movement | [PlayerMovement.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/PlayerMovement.md) |
| `Assets/_Project/Code/Player/Oxygen/DiverRespawn.cs` | Oxygen | [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md) |
| `Assets/_Project/Code/Player/Oxygen/OxygenBlackout.cs` | Oxygen | [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md) |
| `Assets/_Project/Code/Player/Oxygen/IOxygenDrainSource.cs` | Oxygen | [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md) |
| `Assets/_Project/Code/Player/Oxygen/OxygenProfile.cs` | Oxygen | [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md) |
| `Assets/_Project/Code/Player/Oxygen/OxygenSystem.cs` | Oxygen | [Oxygen.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Oxygen.md) |
| `Assets/_Project/Code/Player/Stress/DarknessStressSource.cs` | Darkness Stress | [DarknessStress-docs.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/DarknessStress-docs.md) |
| `Assets/_Project/Code/Player/Stress/IStressSource.cs` | Stress | [Stress.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Stress.md) |
| `Assets/_Project/Code/Player/Stress/LookStressSource.cs` | Stress | [Stress.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Stress.md) |
| `Assets/_Project/Code/Player/Stress/StressProfile.cs` | Stress | [Stress.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Stress.md) |
| `Assets/_Project/Code/Player/Stress/StressSystem.cs` | Stress | [Stress.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Stress.md) |
| `Assets/_Project/Code/Prologue/BathyFace.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/BathyLineClip.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/BathyLineTrack.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/BathyScreen.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/CinematicControlGate.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/DescentSnow.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/ElevatorPrologueSequence.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/IntroDescent.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/PlayerWakeUpSequence.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitleBehaviour.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitleClip.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitleLine.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitleMixerBehaviour.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitlePanel.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Prologue/SubtitleTrack.cs` | Prologue | [Prologue.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Prologue.md) |
| `Assets/_Project/Code/Quests/QuestManager.cs` | Quests | [Quests.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Quests.md) |
| `Assets/_Project/Code/Quests/QuestObjectiveTrigger.cs` | Quests | [Quests.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Quests.md) |
| `Assets/_Project/Code/Quests/QuestProfile.cs` | Quests | [Quests.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Quests.md) |
| `Assets/_Project/Code/Rendering/AnalogLook.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |
| `Assets/_Project/Code/Rendering/BiomeAtmosphere.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |
| `Assets/_Project/Code/Rendering/BiomeAtmosphereDriver.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |
| `Assets/_Project/Code/Rendering/FogLayerCull.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |
| `Assets/_Project/Code/Rendering/AnalogLookFeature.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |
| `Assets/_Project/Code/Rendering/SonarScanFeature.cs` | Rendering | [Rendering.md](file:///Z:/_PROJECTS/Unity/Project_Deep/documentation/Rendering.md) |

Sistemi senza script C# (solo shader e materiali):
- CherenkovGlow: `Assets/_Project/Rendering/Shaders/CherenkovGlow.shader`, bagliore blu delle celle nucleari: unlit additivo con Fresnel invertito, onde che salgono lungo l'oggetto, mappa d'emissione e maschera opzionali, sfuma al nero nella nebbia; `_Color` scritto da `Grabbable`: celeste spento a riposo, azzurro acceso quando la cella allerta le creature. Materiali `Assets/_Project/Assets/Models/NuclearCell/Materials/M_NuclearCell_Glow.mat` (cella) e `Assets/_Project/Materials/Environment/Props/M_CherenkovGlow.mat` (generico, senza mappe). Reference: [Interaction.md](Interaction.md).
- VisorGlass: `Assets/_Project/Rendering/Shaders/VisorGlass.shader`, vetro del visore visto da dentro: unlit additivo con `Cull Front` e Fresnel ai bordi, centro libero. Reference: [SuitFeedback.md](SuitFeedback.md).
- Landmark: `Assets/_Project/Rendering/Shaders/Landmark.shader`, torre visibile nella nebbia e luci di segnalazione in sequenza. Reference: [Landmark.md](Landmark.md).
- Coral (shader e materiali; l'unico script è `SeaPenTouchGlow`, nel catalogo sopra): `Assets/_Project/Rendering/Shaders/Coral.shader`, organismi sessili procedurali con LOD: corallo bambù (rami con bande dei nodi, polipi su card con alpha clip, glow, ondeggiamento) spugna di vetro tubolare a reticolo (bordo luminoso, interni a doppia faccia) e toppe ibride di penne di mare (steli veri più card con alpha clip, inclinazione e ondeggiamento per stelo con la corrente, bioluminescenza dove passa il sub). Reference: [Coral.md](Coral.md).
- Fish (shader dei pesci senza ossa, usato dalle creature): `Assets/_Project/Rendering/Shaders/Fish.shader`, nuoto come onda nel vertex shader con fase, ampiezza e piega per istanza scritte da `Creature`, pinne con alpha a retino, fotofori emissivi, dissolvenza d'entrata per istanza (`_Fade`) per il paracadute dei nidi; percorso di instancing procedurale per il banco GPU (`FishSchool`); ondulazione delle pinne mascherata dal colore R dei vertici, dall'include `Assets/_Project/Rendering/Shaders/FinFlutter.hlsl` (leviatano). Compute del banco: `Assets/_Project/Rendering/Shaders/FishSchool.compute` (boids, repulsione da sub e fascio, cull e LOD). Reference: [Creatures.md](Creatures.md).

---

## 3. Mappa delle Dipendenze tra Sistemi

```mermaid
flowchart TD
    subgraph Input_Layer [Input Layer]
        Input[PlayerInput / StarterAssetsInputs]
    end

    subgraph Player_Systems [Player & Suit Systems]
        Diver[DiverController]
        Flashlight[DiverFlashlight]
        LookStress[LookStressSource]
        DarkStress[DarknessStressSource]
        Stress[StressSystem]
        Oxygen[OxygenSystem]
        Hands[PlayerHands]
        Interaction[PlayerInteraction]
        FollowThrough[RotationalFollowThrough]
        Feedback[SuitDebugOverlay]
    end

    subgraph World_Systems [World & Environment]
        LightZones[StressLightZone]
        RefillStation[OxygenRefillStation]
        Airlock[AirlockDoor]
        Hatch[HatchDoor]
        HatchExit[HatchExit]
        Snow[MarineSnowFollower]
    end

    subgraph Progression [Progression]
        Quests[QuestManager]
    end

    subgraph Fauna [Creatures]
        Nest[CreatureNest]
        CreatureMgr[CreatureManager]
        Creature[Creature]
        DiverStim[DiverStimulusSource]
        School[FishSchool]
    end

    %% Input Wiring
    Input --> Diver
    Input --> Flashlight
    Input --> Interaction
    Input --> Hands

    %% Player Internal Wiring
    Diver -->|IOxygenDrainSource| Oxygen
    LookStress -->|IStressSource| Stress
    DarkStress -->|IStressSource| Stress
    Stress -->|IOxygenDrainSource| Oxygen
    Flashlight -->|CurrentRelief| DarkStress

    %% World to Player
    LightZones -->|RegisterLightZone| DarkStress
    RefillStation -->|Refill| Oxygen
    RefillStation -->|AdvanceObjective| Quests
    Interaction -->|AdvanceObjective| Quests
    Interaction -->|SimpleInteractable.onInteracted → Open| Hatch
    Interaction -->|Interact| HatchExit
    HatchExit -->|IsOpen| Hatch
    HatchExit -->|disable / ResetMotion| Diver

    %% Progression to World
    Quests -->|OnQuestCompleted| Airlock

    %% Feedback Wiring
    Oxygen --> Feedback
    Stress --> Feedback
    Flashlight --> Feedback
    Interaction --> Feedback
    Hands --> Feedback
    Quests --> Feedback

    %% Fauna
    Nest -->|Spawn / Despawn| CreatureMgr
    CreatureMgr -->|Tick per LOD| Creature
    DiverStim -->|stimoli e posizione| CreatureMgr
    CreatureMgr -->|posizione del sub e fasci| School
    Flashlight -.->|modalità, fascio| DiverStim
    Diver -.->|velocità, atterraggio| DiverStim
```

---

## 4. Linee Guida per Agenti e Sviluppatori

1. **Lettura Obbligatoria**: Prima di apportare qualsiasi modifica a un sistema, leggere questo file e la reference del sistema corrispondente.
2. **Aggiornamento Simultaneo della Documentazione**: Qualsiasi modifica a campi Inspector, firme API pubbliche, logiche di transizione o contratti d'interfaccia deve essere riflessa nella relativa documentazione Markdown nello stesso turno di lavoro.
3. **Integrità dei Metadati Unity (`.meta`)**: Quando si spostano o rinominano file e cartelle, spostare SEMPRE il relativo file `.meta` mantenendo inalterato il GUID per preservare collegamenti in prefab, scene e profili.
4. **Verifica Automatizzata**: Eseguire `python documentation/check_catalog.py` per validare che ogni script `.cs` sia censito e che tutti i file di documentazione esistano.
