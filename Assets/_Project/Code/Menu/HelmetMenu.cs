using System;
using System.Collections;
using System.Collections.Generic;
using Deeploration.DevTools;
using Deeploration.Environment;
using Deeploration.Player;
using Deeploration.Prologue;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deeploration.HelmMenu
{
    /// <summary>
    /// Menu H.E.L.M. sul display del casco: avviso di fotosensibilità, titolo, avvio, menu principale e pausa.
    /// Le schermate sono una pila: Esc toglie quella in cima. Finché il menu è aperto il gioco è fermo
    /// (Time.timeScale e AudioListener) e il cursore è libero (GameCursor).
    /// </summary>
    public sealed class HelmetMenu : MonoBehaviour
    {
        [Serializable]
        public sealed class MenuScreen
        {
            public GameObject root;
            public string title;
            [Tooltip("Voci della navigazione, dall'alto. La prima disponibile è quella selezionata all'apertura.")]
            public MenuRow[] rows = new MenuRow[0];
            [NonSerialized] public MenuRow Last;
        }

        [Serializable]
        public sealed class Section
        {
            public GameObject root;
            public MenuRow tab;
            public MenuRow[] rows = new MenuRow[0];
        }

        [Tooltip("Spento: si parte subito in gioco, la pausa funziona lo stesso.")]
        [SerializeField] private bool showAtStart = true;

        [Header("Riferimenti")]
        [SerializeField] private HelmetDisplay display;
        [SerializeField] private GraphicRaycaster raycaster;
        [SerializeField] private HelmetInstruments instruments;
        [SerializeField] private OxygenBlackout blackout;

        [Header("Accensione e avviso")]
        [Tooltip("Luci della scena sul casco da spegnere finché non parte la partita (cabina rossa): resta quella dello schermo.")]
        [SerializeField] private GameObject[] offUntilStart = new GameObject[0];
        [Tooltip("Riga che attraversa lo schermo mentre si accende.")]
        [SerializeField] private CanvasGroup powerLine;
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private MenuRow noticeFlashing;
        [SerializeField] private MenuRow noticeContinue;
        [SerializeField, Min(0f)] private float noticeSeconds = 2f;
        [SerializeField, Min(0.1f)] private float powerSeconds = 1.2f;
        [Tooltip("Dissolvenza di avviso e titolo.")]
        [SerializeField, Min(0.1f)] private float fadeSeconds = 0.7f;

        [Header("Cornice comune")]
        [SerializeField] private GameObject frame;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text footer;
        [Tooltip("Contenuto che segue il cursore con un piccolo ritardo.")]
        [SerializeField] private RectTransform content;

        [Header("Schermate")]
        [SerializeField] private CanvasGroup title;
        [SerializeField] private GameObject boot;
        [SerializeField] private TMP_Text bootProgress;
        [SerializeField, Min(0.1f)] private float bootSeconds = 2.6f;
        [SerializeField] private MenuScreen main;
        [SerializeField] private MenuScreen pause;
        [SerializeField] private MenuScreen settings;
        [SerializeField] private MenuScreen credits;
        [SerializeField] private MenuScreen dialog;
        [SerializeField] private TMP_Text dialogText;

        [Header("Voci")]
        [SerializeField] private MenuRow newGame;
        [SerializeField] private MenuRow continueGame;
        [SerializeField] private MenuRow mainSettings;
        [SerializeField] private MenuRow mainCredits;
        [SerializeField] private MenuRow quit;
        [SerializeField] private MenuRow resume;
        [SerializeField] private MenuRow pauseSettings;
        [SerializeField] private MenuRow toMainMenu;
        [SerializeField] private MenuRow creditsBack;
        [SerializeField] private MenuRow dialogNo;
        [SerializeField] private MenuRow dialogYes;

        [Header("Impostazioni")]
        [SerializeField] private Section[] sections = new Section[0];
        [SerializeField] private MenuRow displayMode;
        [SerializeField] private MenuRow resolution;
        [SerializeField] private MenuRow vSync;
        [SerializeField] private MenuRow master;
        [SerializeField] private MenuRow voice;
        [SerializeField] private MenuRow sensitivity;
        [SerializeField] private MenuRow flashing;

        [Header("Suoni (registrazioni)")]
        [Tooltip("Sorgente 2D del menu: suona anche a gioco in pausa.")]
        [SerializeField] private AudioSource sounds;
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip submitClip;
        [SerializeField] private AudioClip openClip;

        private static readonly FullScreenMode[] Modes =
            { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed };
        private static readonly string[] ModeNamesEn = { "BORDERLESS", "FULLSCREEN", "WINDOWED" };
        private static readonly string[] ModeNamesIt = { "SENZA BORDI", "SCHERMO INTERO", "FINESTRA" };

        // Avviso, titolo e avvio si vedono una volta per avvio del programma, non a ogni ritorno al menu.
        private static bool introSeen;

        private readonly Stack<MenuScreen> stack = new();
        private readonly List<Vector2Int> resolutions = new();
        private int mode, resolutionIndex, activeSection;
        private int shownInputStyle = -1, shownDiagramStyle = -1, shownLang = -1;
        private MenuRow languageRow, mouseInvertRow, padSensitivityRow, padInvertRow, padPresetRow;
        private RawImage controllerDiagram;
        private TMP_Text titlePromptText, controlsBodyText, creditsBodyText;
        private TMP_Text noticeHeaderText, noticeBodyText, accessHintText;
        private Func<string> activeDialogBody;
        private PlayerWakeUpSequence wakeUp;
        private HatchExit hatchExit;
        private IntroDescent descent;
        private CinematicControlGate[] gates;
        private GameObject selected;
        private Action onClosed, onConfirmed;
        private Vector2 contentVelocity;
        private bool starting;

        /// <summary>Menu principale o pausa aperti, anche mentre il display si muove.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Aperto come pausa di una partita in corso.</summary>
        public bool IsPause { get; private set; }
        /// <summary>Titolo della schermata in cima, vuoto se nessuna.</summary>
        public string CurrentScreen => stack.Count > 0 ? stack.Peek().title : string.Empty;

        // Senza domain reload lo stato statico sopravvive fra un Play e l'altro.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => introSeen = false;

        private void Awake()
        {
            sounds.ignoreListenerPause = true;
            wakeUp = FindFirstObjectByType<PlayerWakeUpSequence>();
            hatchExit = FindFirstObjectByType<HatchExit>();
            descent = FindFirstObjectByType<IntroDescent>();
            gates = FindObjectsByType<CinematicControlGate>(FindObjectsSortMode.None);
            CacheStaticTexts();
            CreateControllerSection();
            CreateLanguageRow();
            BindRows();
            RefreshLocalization();
            HideScreens();

            CheatMenu cheat = FindFirstObjectByType<CheatMenu>();
            // Dalla discesa si arriva svenuti, a nero: niente menu, parte il risveglio.
            bool show = !IntroDescent.ConsumeArrival() && showAtStart && (cheat == null || !cheat.StartsOutside);
            if (!show) return;

            // Tempo fermo dal primo frame: il risveglio conta su Time.deltaTime e aspetta da solo New game.
            Freeze(true);
            IsOpen = true;
            starting = true;
            SetStartLights(false);
            // Si comincia già davanti allo schermo, spento.
            if (!introSeen) display.SetPower(0f);
            display.Open(true);
        }

        private void SetStartLights(bool on)
        {
            foreach (GameObject light in offUntilStart) if (light != null) light.SetActive(on);
        }

        private void Start()
        {
            if (IsOpen) StartCoroutine(introSeen ? ReturnToMain() : Intro());
        }

        private void OnDestroy()
        {
            if (IsOpen) Freeze(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            // In Editor no: ogni clic sull'Inspector metterebbe in pausa.
            if (!focused && !Application.isEditor && CanPause) OpenPause();
        }

        private void Update()
        {
            SyncInputAndLanguage();
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool padPause = PadInput.Pressed(PadInput.Pause);
            bool padBack = PadInput.Pressed(PadInput.Back);
            if (!IsOpen)
            {
                if ((escape || padPause) && CanPause) OpenPause();
                return;
            }

            if (onClosed != null)
            {
                if (display.IsClosed)
                {
                    Action done = onClosed;
                    onClosed = null;
                    done();
                }
                // Esc o Start mentre la pausa si richiude: ci ripensa, il display torna indietro da dov'è.
                else if ((escape || padPause) && IsPause) OpenPause();
                return;
            }

            if (starting) return;
            if (IsPause && stack.Count == 1 && padPause) CloseThen(Finish);
            else if (escape || padBack) Back();
            KeepSelection();
            FollowCursor();
        }

        /// <summary>La pausa si può aprire: strumenti accesi, diver in mano al giocatore, nessun altro menu.</summary>
        public bool CanPause
        {
            get
            {
                if (IsOpen || GameCursor.IsFree) return false;
                // Nella discesa la tuta è spenta per tutto il tempo.
                if (descent != null ? !descent.IsPlaying : !instruments.CrtOn) return false;
                if (hatchExit != null && hatchExit.IsExiting) return false;
                if (blackout != null && blackout.Darkness >= 0.99f) return false;
                foreach (CinematicControlGate gate in gates) if (gate != null && gate.IsLocked) return false;
                return true;
            }
        }

        public void OpenPause()
        {
            onClosed = null;
            IsOpen = IsPause = true;
            Freeze(true);
            raycaster.enabled = true;
            display.Open();
            sounds.PlayOneShot(openClip);
            stack.Clear();
            Push(pause);
        }

        /// <summary>Torna indietro di un livello. Sulla radice: la pausa si chiude, il menu principale chiede se uscire.</summary>
        public void Back()
        {
            if (stack.Count > 1)
            {
                sounds.PlayOneShot(moveClip);
                // Dal contenuto di Settings si torna prima alla navigazione.
                if (stack.Peek() == settings && Array.Exists(sections[activeSection].rows, row => row.gameObject == selected))
                {
                    Select(sections[activeSection].tab);
                    return;
                }
                stack.Pop();
                Show(stack.Peek());
            }
            else if (IsPause) CloseThen(Finish);
            else AskQuit();
        }

        private void Finish()
        {
            IsOpen = IsPause = false;
            HideScreens();
            Freeze(false);
        }

        private void CloseThen(Action done)
        {
            onClosed = done;
            raycaster.enabled = false;
            EventSystem.current.SetSelectedGameObject(null);
            selected = null;
            display.Close();
            sounds.PlayOneShot(openClip);
        }

        private void Freeze(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            if (on) GameCursor.Request(this);
            else GameCursor.Release(this);
        }

        // ---- Avvio ----

        private IEnumerator Intro()
        {
            SetFade(1f);
            // In build la scena gira già sotto il logo Unity, che coprirebbe l'accensione.
            while (!display.IsOpen || !SplashScreen.isFinished) yield return null;
            SetFade(0f);

            // Accensione: luce sul telaio e una riga che si allarga. Lenta e una volta sola: viene prima dell'avviso.
            sounds.PlayOneShot(openClip);
            powerLine.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t = Mathf.MoveTowards(t, 1f, Time.unscaledDeltaTime / powerSeconds))
            {
                float on = Mathf.SmoothStep(0f, 1f, t);
                display.SetPower(on);
                powerLine.transform.localScale = new Vector3(on, 1f, 1f);
                powerLine.alpha = on;
                yield return null;
            }
            display.SetPower(1f);
            yield return FadeGroup(powerLine, 0f, fadeSeconds);
            powerLine.gameObject.SetActive(false);

            notice.alpha = 0f;
            notice.gameObject.SetActive(true);
            noticeFlashing.RefreshValue();
            noticeContinue.interactable = false;
            LinkColumn(new[] { noticeFlashing, noticeContinue });
            Select(noticeFlashing);
            yield return FadeGroup(notice, 1f, fadeSeconds);
            yield return new WaitForSecondsRealtime(noticeSeconds);
            noticeContinue.interactable = true;
            LinkColumn(new[] { noticeFlashing, noticeContinue });
            bool accepted = false;
            void Accept() => accepted = true;
            noticeContinue.Submitted += Accept;
            while (!accepted)
            {
                KeepSelection();
                yield return null;
            }
            noticeContinue.Submitted -= Accept;
            introSeen = true;
            notice.interactable = notice.blocksRaycasts = false;
            EventSystem.current.SetSelectedGameObject(null);
            selected = null;

            yield return FadeGroup(notice, 0f, fadeSeconds);
            notice.gameObject.SetActive(false);
            title.alpha = 0f;
            title.gameObject.SetActive(true);
            yield return FadeGroup(title, 1f, fadeSeconds);
            while (!AnyPress()) yield return null;

            sounds.PlayOneShot(submitClip);
            yield return FadeGroup(title, 0f, fadeSeconds * 0.5f);
            title.gameObject.SetActive(false);
            boot.SetActive(true);
            yield return null;
            for (float t = 0f; t < bootSeconds && !AnyPress(); t += Time.unscaledDeltaTime)
            {
                // A scatti di 5%, più lento all'inizio: stesso caricamento finto dello schermo comunicazioni.
                int cells = Mathf.FloorToInt(Mathf.Pow(t / bootSeconds, 1.6f) * 20f);
                bootProgress.SetText($"[{new string('#', cells)}{new string('.', 20 - cells)}] {cells * 5}%");
                yield return null;
            }
            yield return null; // il tasto che salta l'avvio non deve premere anche New game
            boot.SetActive(false);
            EnterMain();
        }

        private IEnumerator ReturnToMain()
        {
            SetFade(1f);
            while (!display.IsOpen) yield return null;
            EnterMain();
            yield return Fade(0f, 0.5f);
        }

        private void EnterMain()
        {
            starting = false;
            stack.Clear();
            Push(main);
        }

        private static bool AnyPress() =>
            Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame ||
            Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame) ||
            PadInput.AnyPressed;

        private void StartGame()
        {
            // Il display si richiude mentre torna il nero: a tempo ripartito il risveglio comincia da lì.
            starting = true;
            StartCoroutine(Fade(1f, 1f));
            CloseThen(() =>
            {
                StopAllCoroutines();
                SetFade(1f);
                SetStartLights(true);
                starting = false;
                Finish();
            });
        }

        private IEnumerator LoadMain()
        {
            starting = true;
            raycaster.enabled = false;
            yield return Fade(1f, 0.5f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SetFade(float alpha)
        {
            if (wakeUp == null || wakeUp.FadeOverlay == null) return;
            wakeUp.FadeOverlay.alpha = alpha;
            // Il risveglio lo accende in Start e sta sopra a tutto: anche trasparente si prenderebbe il mouse.
            wakeUp.FadeOverlay.blocksRaycasts = false;
        }

        private IEnumerator Fade(float to, float duration) =>
            wakeUp != null && wakeUp.FadeOverlay != null ? FadeGroup(wakeUp.FadeOverlay, to, duration) : FadeNothing();

        private static IEnumerator FadeNothing() { yield break; }

        private static IEnumerator FadeGroup(CanvasGroup group, float to, float duration)
        {
            while (!Mathf.Approximately(group.alpha, to))
            {
                group.alpha = Mathf.MoveTowards(group.alpha, to, Time.unscaledDeltaTime / duration);
                yield return null;
            }
        }

        // ---- Schermate ----

        private void Push(MenuScreen screen)
        {
            screen.Last = null;
            stack.Push(screen);
            Show(screen);
        }

        private void Show(MenuScreen screen)
        {
            HideScreens();
            frame.SetActive(true);
            screen.root.SetActive(true);
            header.text = GameText.ScreenTitle(screen.title);
            footer.text = FormatFooter();
            LinkColumn(screen.rows);
            if (screen == settings) ShowSection(0);
            Select(screen.Last != null ? screen.Last : First(screen.rows));
        }

        private void HideScreens()
        {
            frame.SetActive(false);
            title.gameObject.SetActive(false);
            notice.gameObject.SetActive(false);
            powerLine.gameObject.SetActive(false);
            boot.SetActive(false);
            foreach (MenuScreen screen in new[] { main, pause, settings, credits, dialog }) screen.root.SetActive(false);
        }

        private void ShowSection(int index)
        {
            activeSection = index;
            for (int i = 0; i < sections.Length; i++)
            {
                sections[i].root.SetActive(i == index);
                sections[i].tab.SetActiveMark(i == index);
            }
            LinkColumn(sections[index].rows);
            foreach (MenuRow row in sections[index].rows) row.RefreshValue();
        }

        private void EnterSection(int index)
        {
            ShowSection(index);
            Select(First(sections[index].rows));
        }

        private void Ask(string title, Func<string> text, Action confirmed)
        {
            dialog.title = title;
            activeDialogBody = text;
            dialogText.text = text();
            onConfirmed = confirmed;
            Push(dialog);
        }

        private void AskQuit() => Ask("QUIT", () => GameText.Pick(
            "SHUT DOWN H.E.L.M. AND LEAVE THE GAME?",
            "SPEGNERE H.E.L.M. E USCIRE DAL GIOCO?"), Quit);

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static MenuRow First(MenuRow[] rows) => Array.Find(rows, r => r.interactable);

        // Su e giù restano nella colonna e girano in tondo; le voci spente si saltano.
        private static void LinkColumn(MenuRow[] rows)
        {
            MenuRow[] active = Array.FindAll(rows, r => r.interactable);
            for (int i = 0; i < active.Length; i++)
                active[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = active[(i + active.Length - 1) % active.Length],
                    selectOnDown = active[(i + 1) % active.Length]
                };
        }

        private void Select(MenuRow row)
        {
            selected = row.gameObject; // selezione del menu, non del giocatore: niente suono
            EventSystem.current.SetSelectedGameObject(selected);
        }

        // Una sola voce sempre selezionata: se qualcosa la toglie (clic nel vuoto) torna l'ultima.
        private void KeepSelection()
        {
            GameObject now = EventSystem.current.currentSelectedGameObject;
            if (now == selected) return;
            if (now == null || !now.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(selected);
                return;
            }
            selected = now;
            sounds.PlayOneShot(moveClip, 0.6f);
            if (stack.Count == 0) return;
            MenuRow row = Array.Find(stack.Peek().rows, r => r.gameObject == now);
            if (row != null) stack.Peek().Last = row;
        }

        // Molla smorzata verso il cursore: pochi pixel, il puntatore resta sopra la voce che indica.
        private void FollowCursor()
        {
            if (Mouse.current == null) return;
            Vector2 mouse = Mouse.current.position.ReadValue();
            var offset = new Vector2(mouse.x / Screen.width - 0.5f, mouse.y / Screen.height - 0.5f);
            Vector2 target = Vector2.ClampMagnitude(offset, 0.7f) * 16f;
            content.anchoredPosition = Vector2.SmoothDamp(content.anchoredPosition, target, ref contentVelocity, 0.18f,
                float.PositiveInfinity, Time.unscaledDeltaTime);
        }

        // ---- Voci ----

        private void BindRows()
        {
            continueGame.interactable = false; // shortcut: si accende quando esiste il salvataggio
            // Una scena fuori dalle Build Settings non si può ricaricare.
            toMainMenu.interactable = SceneManager.GetActiveScene().buildIndex >= 0;
            On(newGame, StartGame);
            On(mainSettings, () => Push(settings));
            On(mainCredits, () => Push(credits));
            On(quit, AskQuit);
            On(resume, () => CloseThen(Finish));
            On(pauseSettings, () => Push(settings));
            On(toMainMenu, () => Ask("MAIN MENU", () => GameText.Pick(
                "UNSAVED PROGRESS WILL BE LOST. CONTINUE?",
                "I PROGRESSI NON SALVATI ANDRANNO PERSI. CONTINUARE?"), () => StartCoroutine(LoadMain())));
            On(creditsBack, Back);
            On(dialogNo, Back);
            On(dialogYes, () => onConfirmed?.Invoke());

            for (int i = 0; i < sections.Length; i++)
            {
                int index = i;
                On(sections[i].tab, () => EnterSection(index));
                sections[i].tab.Stepped += step => { if (step > 0) EnterSection(index); };
            }

            ReadScreen();
            displayMode.Bind(() => (GameSettings.IsItalian ? ModeNamesIt : ModeNamesEn)[mode],
                step => { mode = Wrap(mode + step, Modes.Length); ApplyScreen(); });
            resolution.Bind(() => $"{resolutions[resolutionIndex].x} x {resolutions[resolutionIndex].y}",
                step => { resolutionIndex = Wrap(resolutionIndex + step, resolutions.Count); ApplyScreen(); });
            vSync.Bind(() => OnOff(GameSettings.VSync), _ => GameSettings.VSync = !GameSettings.VSync);
            master.Bind(() => Bar(GameSettings.MasterVolume), step => GameSettings.MasterVolume = Tenths(GameSettings.MasterVolume, step));
            voice.Bind(() => Bar(GameSettings.VoiceVolume), step => GameSettings.VoiceVolume = Tenths(GameSettings.VoiceVolume, step));
            sensitivity.Bind(() => GameSettings.MouseSensitivity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                step => GameSettings.MouseSensitivity = Tenths(GameSettings.MouseSensitivity, step));
            foreach (MenuRow row in new[] { flashing, noticeFlashing })
                row.Bind(() => OnOff(GameSettings.ReduceFlashing), _ => GameSettings.ReduceFlashing = !GameSettings.ReduceFlashing);
            var steppedRows = new List<MenuRow> { displayMode, resolution, vSync, master, voice, sensitivity, flashing, noticeFlashing };
            if (mouseInvertRow != null)
            {
                mouseInvertRow.Bind(() => OnOff(GameSettings.InvertMouseY), _ => GameSettings.InvertMouseY = !GameSettings.InvertMouseY);
                steppedRows.Add(mouseInvertRow);
            }
            if (padSensitivityRow != null)
            {
                padSensitivityRow.Bind(() => GameSettings.PadSensitivity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                    step => GameSettings.PadSensitivity = Tenths(GameSettings.PadSensitivity, step));
                steppedRows.Add(padSensitivityRow);
            }
            if (padInvertRow != null)
            {
                padInvertRow.Bind(() => OnOff(GameSettings.InvertPadY), _ => GameSettings.InvertPadY = !GameSettings.InvertPadY);
                steppedRows.Add(padInvertRow);
            }
            if (padPresetRow != null)
            {
                padPresetRow.Bind(FormatPadPreset, step => { GameSettings.PadIconsMode = Wrap(GameSettings.PadIconsMode + step, 3); SyncInputAndLanguage(); });
                steppedRows.Add(padPresetRow);
            }
            if (languageRow != null)
            {
                languageRow.Bind(() => GameText.Pick("ENGLISH", "ITALIANO"), _ => GameSettings.ToggleLanguage());
                steppedRows.Add(languageRow);
            }
            foreach (MenuRow row in steppedRows)
                row.Stepped += _ => sounds.PlayOneShot(submitClip);
        }

        private static string FormatPadPreset()
        {
            bool it = GameSettings.IsItalian;
            return GameSettings.PadIconsMode switch
            {
                1 => it ? "CLASSICO (XBOX)" : "DEFAULT (XBOX)",
                2 => it ? "CLASSICO (PS)" : "DEFAULT (PS)",
                _ => it ? "CLASSICO" : "DEFAULT",
            };
        }

        private void CreateControllerSection()
        {
            if (sensitivity == null) return;
            int kbIdx = Array.FindIndex(sections, s => Array.IndexOf(s.rows, sensitivity) >= 0);
            if (kbIdx < 0) return;
            Section kb = sections[kbIdx];

            // 1. Aggiunge Inverti Asse Y nella tab Mouse & Tastiera, accorciando il blocco dei tasti sotto.
            mouseInvertRow = Instantiate(sensitivity, kb.root.transform);
            mouseInvertRow.name = "Row_MouseInvertY";
            mouseInvertRow.transform.SetSiblingIndex(sensitivity.transform.GetSiblingIndex() + 1);
            kb.rows = new[] { sensitivity, mouseInvertRow };
            if (controlsBodyText != null)
            {
                controlsBodyText.fontSize = 35f;
                if (controlsBodyText.TryGetComponent(out LayoutElement le))
                    le.minHeight = le.preferredHeight = 392f;
            }

            // 2. Crea la tab Controller subito sotto Tastiera in Nav e la sua sezione con diagramma SVG.
            MenuRow padTab = Instantiate(kb.tab, kb.tab.transform.parent);
            padTab.name = "Row_Controller";
            padTab.transform.SetSiblingIndex(kb.tab.transform.GetSiblingIndex() + 1);
            padTab.SetActiveMark(false);

            int navIdx = Array.IndexOf(settings.rows, kb.tab);
            if (navIdx >= 0)
            {
                var navRows = new List<MenuRow>(settings.rows);
                navRows.Insert(navIdx + 1, padTab);
                settings.rows = navRows.ToArray();
            }

            var padRoot = new GameObject("Section_Controller", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            padRoot.transform.SetParent(kb.root.transform.parent, false);
            padRoot.transform.SetSiblingIndex(kb.root.transform.GetSiblingIndex() + 1);

            var rootLe = padRoot.GetComponent<LayoutElement>();
            rootLe.minWidth = rootLe.preferredWidth = 784f;

            var vlg = padRoot.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            padSensitivityRow = Instantiate(sensitivity, padRoot.transform);
            padSensitivityRow.name = "Row_PadSensitivity";
            padInvertRow = Instantiate(sensitivity, padRoot.transform);
            padInvertRow.name = "Row_PadInvertY";
            padPresetRow = Instantiate(sensitivity, padRoot.transform);
            padPresetRow.name = "Row_PadPreset";

            var diagGo = new GameObject("ControllerDiagram", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(LayoutElement));
            diagGo.transform.SetParent(padRoot.transform, false);
            var diagLe = diagGo.GetComponent<LayoutElement>();
            diagLe.minWidth = diagLe.preferredWidth = 784f;
            diagLe.minHeight = diagLe.preferredHeight = 364f;
            controllerDiagram = diagGo.GetComponent<RawImage>();
            controllerDiagram.raycastTarget = false;
            controllerDiagram.color = new Color(1f, 0.69f, 0.25f, 1f);
            padRoot.SetActive(false);

            var newSections = new List<Section>(sections);
            newSections.Insert(kbIdx + 1, new Section
            {
                root = padRoot,
                tab = padTab,
                rows = new[] { padSensitivityRow, padInvertRow, padPresetRow },
            });
            sections = newSections.ToArray();
        }

        private void CacheStaticTexts()
        {
            if (title != null)
                foreach (TMP_Text t in title.GetComponentsInChildren<TMP_Text>(true))
                    if (t.text.Contains("PRESS")) titlePromptText = t;
            if (notice != null)
                foreach (TMP_Text t in notice.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (t.GetComponentInParent<MenuRow>(true) != null) continue;
                    if (t.text.Contains("PHOTOSENSITIVITY")) noticeHeaderText = t;
                    else if (t.text.Contains("flashing")) noticeBodyText = t;
                }
            if (credits.root != null)
                foreach (TMP_Text t in credits.root.GetComponentsInChildren<TMP_Text>(true))
                    if (t.GetComponentInParent<MenuRow>(true) == null && t.text.Contains("DEEPLONAUTS")) creditsBodyText = t;
            foreach (Section s in sections)
            {
                if (s.root == null) continue;
                foreach (TMP_Text t in s.root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (t.GetComponentInParent<MenuRow>(true) != null) continue;
                    if (t.text.Contains("W A S D")) controlsBodyText = t;
                    else if (t.text.Contains("Flickering")) accessHintText = t;
                }
            }
        }

        private void CreateLanguageRow()
        {
            if (flashing == null) return;
            Section access = Array.Find(sections, s => Array.IndexOf(s.rows, flashing) >= 0);
            if (access == null || access.root == null) return;
            languageRow = Instantiate(flashing, access.root.transform);
            languageRow.name = "Row_Language";
            var rows = new MenuRow[access.rows.Length + 1];
            Array.Copy(access.rows, rows, access.rows.Length);
            rows[access.rows.Length] = languageRow;
            access.rows = rows;
        }

        private void SyncInputAndLanguage()
        {
            int style = PadInput.Style;
            int diag = PadInput.DiagramStyle;
            int lang = GameSettings.IsItalian ? 1 : 0;
            if (style == shownInputStyle && diag == shownDiagramStyle && lang == shownLang) return;
            shownInputStyle = style;
            shownDiagramStyle = diag;
            shownLang = lang;
            RefreshLocalization();
        }

        private string FormatFooter()
        {
            bool it = GameSettings.IsItalian;
            bool canBack = stack.Count > 1 || IsPause;
            string sel = PadInput.Connected
                ? $"[{PadInput.Name(PadInput.Select, it)}] {(it ? "SELEZIONA" : "SELECT")}"
                : (it ? "INVIO SELEZIONA" : "ENTER SELECT");
            if (!canBack) return sel;
            string back = PadInput.Connected
                ? $"[{PadInput.Name(PadInput.Back, it)}] {(it ? "INDIETRO" : "BACK")}"
                : (it ? "ESC INDIETRO" : "ESC BACK");
            return $"{sel}   {back}";
        }

        private void RefreshLocalization()
        {
            bool it = GameSettings.IsItalian;
            bool pad = PadInput.Connected;
            newGame?.SetLabel(it ? "NUOVA PARTITA" : "NEW GAME");
            continueGame?.SetLabel(it ? "CONTINUA - NO SALVATAGGIO" : "CONTINUE - NO SAVE");
            mainSettings?.SetLabel(it ? "IMPOSTAZIONI" : "SETTINGS");
            pauseSettings?.SetLabel(it ? "IMPOSTAZIONI" : "SETTINGS");
            mainCredits?.SetLabel(it ? "CREDITS" : "CREDITS");
            if (it) mainCredits?.SetLabel("CREDITI");
            quit?.SetLabel(it ? "ESCI" : "QUIT");
            resume?.SetLabel(it ? "RIPRENDI" : "RESUME");
            toMainMenu?.SetLabel(it ? "MENU PRINCIPALE" : "MAIN MENU");
            creditsBack?.SetLabel(it ? "INDIETRO" : "BACK");
            dialogNo?.SetLabel("NO");
            dialogYes?.SetLabel(it ? "SÌ" : "YES");

            string[] tabEn = { "VIDEO", "AUDIO", "KEYBOARD", "CONTROLLER", "ACCESSIBILITY" };
            string[] tabIt = { "VIDEO", "AUDIO", "TASTIERA", "CONTROLLER", "ACCESSIBILITÀ" };
            for (int i = 0; i < sections.Length && i < tabEn.Length; i++)
                sections[i].tab?.SetLabel(it ? tabIt[i] : tabEn[i]);

            displayMode?.SetLabel(it ? "SCHERMO" : "DISPLAY");
            resolution?.SetLabel(it ? "RISOLUZIONE" : "RESOLUTION");
            vSync?.SetLabel("VSYNC");
            master?.SetLabel(it ? "GENERALE" : "MASTER");
            voice?.SetLabel(it ? "VOCI" : "VOICE");
            sensitivity?.SetLabel(it ? "SENSIBILITÀ" : "MOUSE");
            mouseInvertRow?.SetLabel(it ? "INVERTI ASSE Y" : "INVERT Y");
            padSensitivityRow?.SetLabel(it ? "SENSIBILITÀ" : "SENSITIVITY");
            padInvertRow?.SetLabel(it ? "INVERTI ASSE Y" : "INVERT Y");
            padPresetRow?.SetLabel(it ? "SCHEMA" : "PRESET");
            flashing?.SetLabel(it ? "RIDUCI LAMPEGGI" : "REDUCE FLASHING");
            noticeFlashing?.SetLabel(it ? "RIDUCI LAMPEGGI" : "REDUCE FLASHING");
            noticeContinue?.SetLabel(it ? "CONTINUA" : "CONTINUE");
            languageRow?.SetLabel(it ? "LINGUA" : "LANGUAGE");

            foreach (MenuRow r in new[] { displayMode, vSync, mouseInvertRow, padSensitivityRow, padInvertRow, padPresetRow, flashing, noticeFlashing, languageRow })
                r?.RefreshValue();

            if (controllerDiagram != null)
            {
                string padTag = PadInput.DiagramStyle == 2 ? "PS" : "Xbox";
                string langTag = it ? "IT" : "EN";
                controllerDiagram.texture = Resources.Load<Texture2D>($"InputIcons/T_PadMap_{padTag}_{langTag}");
            }

            if (titlePromptText != null)
                titlePromptText.text = pad
                    ? (it ? "PREMI UN PULSANTE" : "PRESS ANY BUTTON")
                    : (it ? "PREMI UN TASTO" : "PRESS ANY KEY");
            if (controlsBodyText != null) controlsBodyText.text = GameText.ControlsTable();
            if (creditsBodyText != null)
                creditsBodyText.text = it
                    ? "DEEPLONAUTS\n\nUN GIOCO DI\nMANUEL FRANZÈ\n\nFONT\nJERSEY, VT323 - SIL OPEN FONT LICENSE"
                    : "DEEPLONAUTS\n\nA GAME BY\nMANUEL FRANZÈ\n\nFONTS\nJERSEY, VT323 - SIL OPEN FONT LICENSE";
            if (noticeHeaderText != null)
                noticeHeaderText.text = it ? "AVVISO FOTOSENSIBILITÀ" : "PHOTOSENSITIVITY WARNING";
            if (noticeBodyText != null)
                noticeBodyText.text = it
                    ? "Questo gioco contiene luci lampeggianti e schermi intermittenti che possono provocare crisi nelle persone con epilessia fotosensibile.\n\nIn caso di capogiri, alterazioni della vista o spasmi muscolari, interrompi il gioco e consulta un medico."
                    : "This game contains flashing lights and flickering screens that may trigger seizures in people with photosensitive epilepsy.\n\nIf you feel dizzy, your vision changes or your muscles twitch, stop playing and see a doctor.";
            if (accessHintText != null)
                accessHintText.text = it
                    ? "Luci intermittenti e schermi lampeggianti diventano fissi o lenti."
                    : "Flickering lights and blinking screens become steady or slow.";
            if (stack.Count > 0)
            {
                header.text = GameText.ScreenTitle(stack.Peek().title);
                footer.text = FormatFooter();
                if (stack.Peek() == dialog && activeDialogBody != null) dialogText.text = activeDialogBody();
            }
        }

        private void On(MenuRow row, Action action) => row.Submitted += () =>
        {
            sounds.PlayOneShot(submitClip);
            action();
        };

        private void ReadScreen()
        {
            mode = Mathf.Max(0, Array.IndexOf(Modes, Screen.fullScreenMode));
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!resolutions.Contains(size)) resolutions.Add(size); // stessa misura a frequenze diverse
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!resolutions.Contains(current)) resolutions.Add(current);
            resolutionIndex = resolutions.IndexOf(current);
        }

        // Unity conserva da sé modalità e risoluzione per il prossimo avvio.
        private void ApplyScreen() =>
            Screen.SetResolution(resolutions[resolutionIndex].x, resolutions[resolutionIndex].y, Modes[mode]);

        private static int Wrap(int index, int count) => (index + count) % count;
        private static float Tenths(float value, int step) => Mathf.Round(value * 10f + step) / 10f;
        private static string OnOff(bool on) => on ? "ON" : "OFF";

        private static string Bar(float value)
        {
            int cells = Mathf.RoundToInt(value * 10f);
            return $"[{new string('#', cells)}{new string('.', 10 - cells)}] {cells * 10}";
        }
    }
}
