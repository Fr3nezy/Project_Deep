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
        private static readonly string[] ModeNames = { "BORDERLESS", "FULLSCREEN", "WINDOWED" };

        // Avviso, titolo e avvio si vedono una volta per avvio del programma, non a ogni ritorno al menu.
        private static bool introSeen;

        private readonly Stack<MenuScreen> stack = new();
        private readonly List<Vector2Int> resolutions = new();
        private int mode, resolutionIndex, activeSection;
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
            BindRows();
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
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (!IsOpen)
            {
                if (escape && CanPause) OpenPause();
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
                // Esc mentre la pausa si richiude: ci ripensa, il display torna indietro da dov'è.
                else if (escape && IsPause) OpenPause();
                return;
            }

            if (starting) return;
            if (escape) Back();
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
            Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);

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
            header.text = screen.title;
            footer.text = stack.Count > 1 || IsPause ? "ENTER SELECT   ESC BACK" : "ENTER SELECT";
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

        private void Ask(string title, string text, Action confirmed)
        {
            dialog.title = title;
            dialogText.text = text;
            onConfirmed = confirmed;
            Push(dialog);
        }

        private void AskQuit() => Ask("QUIT", "SHUT DOWN H.E.L.M. AND LEAVE THE GAME?", Quit);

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
            On(toMainMenu, () => Ask("MAIN MENU", "UNSAVED PROGRESS WILL BE LOST. CONTINUE?", () => StartCoroutine(LoadMain())));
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
            displayMode.Bind(() => ModeNames[mode], step => { mode = Wrap(mode + step, Modes.Length); ApplyScreen(); });
            resolution.Bind(() => $"{resolutions[resolutionIndex].x} x {resolutions[resolutionIndex].y}",
                step => { resolutionIndex = Wrap(resolutionIndex + step, resolutions.Count); ApplyScreen(); });
            vSync.Bind(() => OnOff(GameSettings.VSync), _ => GameSettings.VSync = !GameSettings.VSync);
            master.Bind(() => Bar(GameSettings.MasterVolume), step => GameSettings.MasterVolume = Tenths(GameSettings.MasterVolume, step));
            voice.Bind(() => Bar(GameSettings.VoiceVolume), step => GameSettings.VoiceVolume = Tenths(GameSettings.VoiceVolume, step));
            sensitivity.Bind(() => GameSettings.MouseSensitivity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                step => GameSettings.MouseSensitivity = Tenths(GameSettings.MouseSensitivity, step));
            foreach (MenuRow row in new[] { flashing, noticeFlashing })
                row.Bind(() => OnOff(GameSettings.ReduceFlashing), _ => GameSettings.ReduceFlashing = !GameSettings.ReduceFlashing);
            foreach (MenuRow row in new[] { displayMode, resolution, vSync, master, voice, sensitivity, flashing, noticeFlashing })
                row.Stepped += _ => sounds.PlayOneShot(submitClip);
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
