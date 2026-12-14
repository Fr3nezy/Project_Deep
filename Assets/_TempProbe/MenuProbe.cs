#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Deeploration.Comms;
using Deeploration.HelmMenu;
using Deeploration.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Prova automatica del menu: si accende con SessionState "MenuProbe". Scrive Temp/probe.txt e Temp/shots.
public class MenuProbe : MonoBehaviour
{
    const string Log = "Temp/probe.txt";
    Keyboard kb; Mouse mouse; int fails;
    readonly System.Collections.Generic.List<InputDevice> real = new();
    InputSettings.BackgroundBehavior bg; InputSettings.EditorInputBehaviorInPlayMode ed;
    HelmetMenu M => FindFirstObjectByType<HelmetMenu>();
    HelmetDisplay D => FindFirstObjectByType<HelmetDisplay>();
    static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!SessionState.GetBool("MenuProbe", false)) return;
        SessionState.SetBool("MenuProbe", false);
        File.WriteAllText(Log, ""); Directory.CreateDirectory("Temp/shots");
        var go = new GameObject("MenuProbe"); DontDestroyOnLoad(go); go.AddComponent<MenuProbe>();
    }
    void W(string s) { File.AppendAllText(Log, s + "\n"); }
    void Check(string what, bool ok, string info = "") { if (!ok) fails++; W((ok ? "ok   " : "FAIL ") + what + " " + info); }
    string State() => $"[ts={Time.timeScale} lock={Cursor.lockState} vis={Cursor.visible} free={GameCursor.IsFree} al={AudioListener.pause} near={Camera.main.nearClipPlane:F3} scr={M.CurrentScreen} open={M.IsOpen} D={D.IsOpen}/{D.IsClosed} sel={(EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : "-")}]";
    IEnumerator Key(Key k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null; }
    IEnumerator Move(Vector2 p) { InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return null; yield return null; }
    IEnumerator Click(Vector2 p) { yield return Move(p); InputSystem.QueueStateEvent(mouse, new MouseState { position = p, buttons = 1 }); yield return null; yield return null; InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return null; yield return null; }
    static WaitForSecondsRealtime S(float s) => new(s);
    IEnumerator Until(string what, Func<bool> c, float max) { float t = Time.realtimeSinceStartup; while (!c() && Time.realtimeSinceStartup - t < max) yield return null; Check(what, c(), $"{Time.realtimeSinceStartup - t:F2}s " + State()); }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("Temp/shots/" + n + ".png"); yield return null; yield return null; }
    Vector2 At(RectTransform r, float u, float v) { var c = new Vector3[4]; r.GetWorldCorners(c); var p = Vector3.Lerp(Vector3.Lerp(c[0], c[3], u), Vector3.Lerp(c[1], c[2], u), v); var cv = r.GetComponentInParent<Canvas>().rootCanvas; return cv.renderMode == RenderMode.ScreenSpaceOverlay ? (Vector2)p : (Vector2)Camera.main.WorldToScreenPoint(p); }
    MenuRow Row(string n) => FindObjectsByType<MenuRow>(FindObjectsSortMode.None).First(r => r.name == "Row_" + n);
    RectTransform RT(string n) => (RectTransform)Row(n).transform;

    void Fit(string tag)
    {
        var r = (RectTransform)FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.name == "MenuCanvas").transform; var c4 = new Vector3[4]; r.GetWorldCorners(c4);
        var v = c4.Select(p => Camera.main.WorldToViewportPoint(p)).ToArray(); float x0 = v.Min(p => p.x), x1 = v.Max(p => p.x), y0 = v.Min(p => p.y), y1 = v.Max(p => p.y);
        Check("schermo in vista " + tag, x0 > 0.02f && x1 < 0.98f && y0 > 0.02f && y1 < 0.98f && Mathf.Abs(x0 + x1 - 1) < .01f && Mathf.Abs(y0 + y1 - 1) < .01f, $"x {x0:F3}-{x1:F3} y {y0:F3}-{y1:F3} dist {v[0].z:F4}-{v[1].z:F4}");
    }

    IEnumerator Start()
    {
        bg = InputSystem.settings.backgroundBehavior; ed = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Application.runInBackground = true;
        foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Keyboard) { InputSystem.DisableDevice(d); real.Add(d); }
        kb = InputSystem.AddDevice<Keyboard>("ProbeKb"); mouse = InputSystem.AddDevice<Mouse>("ProbeMouse");
        Application.logMessageReceived += (m, s, t) => { if (t is LogType.Error or LogType.Exception or LogType.Assert) { fails++; W("LOG " + t + " " + m + " @ " + s.Split('\n').FirstOrDefault()); } };
        IEnumerator run = Run();
        while (true) { bool go; try { go = run.MoveNext(); } catch (Exception e) { W("EXC " + e); fails++; break; } if (!go) break; yield return run.Current; }
        W("FINE falliti=" + fails);
    }

    // L'Editor conserva i dispositivi spenti anche fuori dal Play: senza questo mouse e tastiera veri restano morti.
    void OnDestroy()
    {
        if (kb == null) return;
        InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(mouse);
        foreach (var d in real) InputSystem.EnableDevice(d);
        InputSystem.settings.backgroundBehavior = bg; InputSystem.settings.editorInputBehaviorInPlayMode = ed;
    }

    IEnumerator Run()
    {
        yield return Until("display aperto da subito", () => D.IsOpen, 3); for (int i = 0; i < 5; i++) { yield return Shot("power_" + i); yield return S(.25f); }
        var notice = F<CanvasGroup>(M, "notice"); yield return Until("avviso comparso", () => notice.gameObject.activeSelf && notice.alpha >= 1f, 6); yield return Shot("notice"); Fit("avviso");
        Check("avviso: gioco fermo, cursore libero", Time.timeScale == 0 && GameCursor.IsFree && Cursor.lockState == CursorLockMode.None && Cursor.visible && AudioListener.pause, State());
        yield return Key(UnityEngine.InputSystem.Key.DownArrow); Check("avviso: Continue spento nei primi 2 s", EventSystem.current.currentSelectedGameObject.name == "Row_ReduceFlashing", State());
        bool rf = GameSettings.ReduceFlashing; yield return Key(UnityEngine.InputSystem.Key.RightArrow); Check("avviso: Reduce flashing cambia", GameSettings.ReduceFlashing != rf); yield return Key(UnityEngine.InputSystem.Key.RightArrow); Check("e torna", GameSettings.ReduceFlashing == rf);
        yield return S(2.1f);
        yield return Click(At(RT("ReduceFlashing"), .9f, .5f)); Check("avviso: clic sul valore", GameSettings.ReduceFlashing != rf); GameSettings.ReduceFlashing = rf; Row("ReduceFlashing").RefreshValue();
        yield return Key(UnityEngine.InputSystem.Key.DownArrow); Check("Continue selezionabile", EventSystem.current.currentSelectedGameObject.name == "Row_Continue", State());
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return S(.4f); yield return Shot("notice_out"); var title = F<CanvasGroup>(M, "title");
        yield return Until("titolo comparso, display mai chiuso", () => title.gameObject.activeSelf && title.alpha >= 1f && D.IsOpen, 4); yield return Shot("title"); Fit("16:9");
        yield return Key(UnityEngine.InputSystem.Key.G); yield return S(1.3f); yield return Shot("boot");
        yield return Until("menu principale dopo l'avvio", () => M.CurrentScreen == "H.E.L.M.", 4);
        yield return S(.3f); yield return Shot("main");
        Check("New game selezionata", EventSystem.current.currentSelectedGameObject.name == "Row_NewGame", State());

        foreach (var n in new[] { "Quit", "Credits", "Settings", "NewGame" })
            foreach (var uv in new[] { new Vector2(.02f, .1f), new Vector2(.98f, .9f), new Vector2(.5f, .5f) })
            { EventSystem.current.SetSelectedGameObject(null); yield return Move(new Vector2(5, 5)); yield return S(.5f); yield return Move(At(RT(n), uv.x, uv.y)); Check($"hover {n} {uv}", EventSystem.current.currentSelectedGameObject == Row(n).gameObject, State()); }
        yield return Click(At(RT("Continue"), .5f, .5f)); Check("Continue spenta: il clic non fa nulla", M.CurrentScreen == "H.E.L.M.", State());
        yield return Click(new Vector2(5, 5)); Check("clic nel vuoto non perde la selezione", EventSystem.current.currentSelectedGameObject != null, State());
        Select("NewGame"); yield return null; yield return Key(UnityEngine.InputSystem.Key.DownArrow); Check("giù salta Continue", EventSystem.current.currentSelectedGameObject.name == "Row_Settings", State());

        yield return Settings("principale");
        Check("tornati al principale su Settings", M.CurrentScreen == "H.E.L.M." && EventSystem.current.currentSelectedGameObject.name == "Row_Settings", State());
        yield return Click(At(RT("Credits"), .3f, .5f)); Check("crediti", M.CurrentScreen == "CREDITS", State()); yield return Shot("credits"); yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Key(UnityEngine.InputSystem.Key.Escape); Check("Esc sul principale chiede conferma", M.CurrentScreen == "QUIT", State()); yield return S(.2f); yield return Shot("quit");
        Check("No preselezionata", EventSystem.current.currentSelectedGameObject.name == "Row_No"); yield return Key(UnityEngine.InputSystem.Key.Enter); Check("No torna indietro", M.CurrentScreen == "H.E.L.M.", State());
        foreach (var s in new[] { (1728, 1080, "16:10"), (2520, 1080, "21:9"), (1440, 1080, "4:3") }) { PlayModeWindow.SetCustomRenderingResolution((uint)s.Item1, (uint)s.Item2, "probe"); yield return S(.4f); Fit(s.Item3); yield return Shot("main_" + s.Item1); }
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "probe"); yield return S(.4f);

        float nearBefore;
        yield return Click(At(RT("NewGame"), .5f, .5f));
        yield return S(.3f); yield return Shot("newgame_closing_a"); yield return S(.3f); yield return Shot("newgame_closing");
        yield return Until("New game: menu chiuso", () => !M.IsOpen, 4);
        Check("gioco: tempo, cursore e audio ripresi", Time.timeScale == 1 && !GameCursor.IsFree && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible && !AudioListener.pause, State());
        yield return null; yield return null; nearBefore = Camera.main.nearClipPlane; Check("near tornato", nearBefore > .1f, State());
        Check("casco a riposo", (Camera.main.transform.Find("HelmetVisualPivot").localPosition - new Vector3(0, -.196f, .238f)).magnitude < .02f, Camera.main.transform.Find("HelmetVisualPivot").localPosition.ToString("F4"));
        yield return Key(UnityEngine.InputSystem.Key.Escape); Check("Esc durante il risveglio: niente pausa", !M.IsOpen, State());
        yield return S(3); yield return Shot("wakeup");
        yield return Until("pausa permessa dopo il risveglio", () => M.CanPause, 90);
        yield return S(1.5f); yield return Shot("game_before");
        var diver = FindFirstObjectByType<HelmetComms>().transform.root; var cam = Camera.main.transform; var p0 = cam.position; var r0 = cam.rotation;
        yield return Key(UnityEngine.InputSystem.Key.Escape); Check("pausa: stato", M.IsPause && Time.timeScale == 0 && GameCursor.IsFree && Cursor.visible && AudioListener.pause, State());
        for (int i = 0; i < 7; i++) { yield return S(.15f); yield return Shot("pause_opening_" + i); }
        yield return Until("pausa: display aperto", () => D.IsOpen, 5); yield return S(.3f); yield return Shot("pause"); Fit("pausa");
        Check("camera ferma", (cam.position - p0).magnitude < .002f && Quaternion.Angle(cam.rotation, r0) < .3f, $"{(cam.position - p0).magnitude:F4} {Quaternion.Angle(cam.rotation, r0):F3}");
        yield return Key(UnityEngine.InputSystem.Key.F1); Check("F1 ignorato a pausa aperta", !FindFirstObjectByType<Deeploration.DevTools.CheatMenu>() || M.CurrentScreen == "PAUSE", State());
        var look = cam.rotation; InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(400, 400), delta = new Vector2(300, 200) }); yield return S(.2f); Check("il mouse non gira la vista", Quaternion.Angle(look, cam.rotation) < .05f);
        Select("Settings"); yield return null; yield return Settings("pausa");
        yield return Key(UnityEngine.InputSystem.Key.Escape); yield return S(.25f); Check("in chiusura", !D.IsClosed && M.IsOpen, State()); yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Until("Esc in chiusura riapre", () => D.IsOpen && M.CurrentScreen == "PAUSE", 4);
        yield return Click(At(RT("Resume"), .5f, .5f)); yield return Until("ripresa", () => !M.IsOpen, 4); Check("stato di gioco", Time.timeScale == 1 && Cursor.lockState == CursorLockMode.Locked && !AudioListener.pause && !GameCursor.IsFree, State());
        yield return S(.3f); Check("near di gioco", Mathf.Abs(Camera.main.nearClipPlane - nearBefore) < .001f, State()); yield return Shot("game_after");
        Check("vista come prima", Quaternion.Angle(cam.rotation, r0) < 2f, Quaternion.Angle(cam.rotation, r0).ToString("F3"));
        // Presa tenuta attraverso la pausa, tasto rilasciato mentre il gioco è fermo.
        var grab = FindFirstObjectByType<Deeploration.Interaction.PlayerGrab>(); var inputs = FindFirstObjectByType<StarterAssets.StarterAssetsInputs>();
        var obj = FindObjectsByType<Deeploration.Interaction.Grabbable>(FindObjectsSortMode.None).Where(g => g.ThrowSpeed > 0 && g.GetComponent<Rigidbody>()).OrderBy(g => (g.transform.position - cam.position).sqrMagnitude).FirstOrDefault();
        if (obj)
        {
            obj.transform.position = cam.position + cam.forward * 1.2f; Physics.SyncTransforms(); yield return S(.05f);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); yield return null; yield return null; yield return null;
            Check("oggetto in mano", grab.Held != null, obj.name); var h = grab.Held;
            yield return Key(UnityEngine.InputSystem.Key.Escape); yield return Until("pausa con oggetto", () => D.IsOpen, 5); Check("resta in mano in pausa", grab.Held == h);
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.Escape)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift)); yield return null; yield return null;
            Check("W in chiusura non muove", inputs.move == Vector2.zero, State());
            yield return Until("ripresa con W premuto", () => !M.IsOpen, 4); yield return null; yield return null;
            Check("W e Shift già attivi", inputs.move.y > .5f && inputs.sprint, inputs.move + " " + inputs.sprint); Check("oggetto lasciato alla ripresa", grab.Held == null);
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null; Check("W rilasciato", inputs.move == Vector2.zero);
        }
        else W("nota: nessun oggetto da prendere");
        for (int i = 0; i < 9; i++) yield return Key(UnityEngine.InputSystem.Key.Escape); // dispari: resta aperta
        yield return S(2.5f); Check("Esc a raffica: stato coerente", M.IsOpen == GameCursor.IsFree && M.IsOpen == (Time.timeScale == 0) && M.IsOpen == AudioListener.pause && (M.IsOpen ? D.IsOpen : D.IsClosed), State());
        if (!M.IsOpen) yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Until("pausa di nuovo", () => D.IsOpen, 5);
        yield return Click(At(RT("MainMenu"), .5f, .5f)); Check("conferma menu principale", M.CurrentScreen == "MAIN MENU", State()); yield return Shot("tomain");
        var old = M; yield return Key(UnityEngine.InputSystem.Key.DownArrow); yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return Until("scena ricaricata", () => M && M != old, 30);
        yield return Until("diretti al principale", () => M.CurrentScreen == "H.E.L.M.", 5); yield return S(1f); yield return Shot("main_again"); Fit("ritorno");
        Check("stato del menu", Time.timeScale == 0 && GameCursor.IsFree && Cursor.visible && AudioListener.pause, State());
        yield return Click(At(RT("NewGame"), .5f, .5f)); yield return Until("seconda partita", () => !M.IsOpen && Time.timeScale == 1 && Cursor.lockState == CursorLockMode.Locked, 4);
    }
    void Select(string n) => EventSystem.current.SetSelectedGameObject(Row(n).gameObject);

    IEnumerator Settings(string tag)
    {
        yield return Key(UnityEngine.InputSystem.Key.Enter); Check("impostazioni da " + tag, M.CurrentScreen == "SETTINGS", State()); yield return S(.2f); yield return Shot("settings_video_" + tag);
        yield return Key(UnityEngine.InputSystem.Key.DownArrow); yield return Key(UnityEngine.InputSystem.Key.RightArrow); Check("destra entra in Audio", EventSystem.current.currentSelectedGameObject.name == "Row_Master", State());
        float v = GameSettings.MasterVolume; yield return Key(UnityEngine.InputSystem.Key.LeftArrow); Check("Master scende", Mathf.Abs(GameSettings.MasterVolume - (v - .1f)) < .01f && Mathf.Abs(AudioListener.volume - GameSettings.MasterVolume) < .01f, AudioListener.volume.ToString()); yield return S(.1f); yield return Shot("settings_audio_" + tag);
        yield return Key(UnityEngine.InputSystem.Key.RightArrow);
        yield return Key(UnityEngine.InputSystem.Key.Escape); Check("Esc torna alla navigazione", M.CurrentScreen == "SETTINGS" && EventSystem.current.currentSelectedGameObject.name == "Row_Audio", State());
        yield return Click(At(RT("Controls"), .4f, .5f)); Check("clic su Controls", EventSystem.current.currentSelectedGameObject.name == "Row_Sensitivity", State());
        float m = GameSettings.MouseSensitivity; yield return Click(At(RT("Sensitivity"), .95f, .5f)); Check("clic a destra alza la sensibilità", GameSettings.MouseSensitivity > m); yield return Click(At(RT("Sensitivity"), .4f, .5f)); Check("clic a sinistra la riporta", Mathf.Abs(GameSettings.MouseSensitivity - m) < .01f, GameSettings.MouseSensitivity.ToString()); yield return Shot("settings_controls_" + tag);
        yield return Click(At(RT("Accessibility"), .4f, .5f)); bool b = GameSettings.ReduceFlashing; yield return Key(UnityEngine.InputSystem.Key.Enter); Check("Reduce flashing da Settings", GameSettings.ReduceFlashing != b, State()); yield return Shot("settings_access_" + tag); GameSettings.ReduceFlashing = b;
        yield return Key(UnityEngine.InputSystem.Key.Escape); yield return Key(UnityEngine.InputSystem.Key.Escape);
    }
}
#endif
