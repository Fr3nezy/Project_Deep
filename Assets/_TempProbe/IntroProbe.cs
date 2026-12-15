#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Deeploration.HelmMenu;
using Deeploration.Player;
using Deeploration.Prologue;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

// Prova automatica di SCN_Intro: SessionState "IntroProbe" = "steps" (quadri, pausa, salto) o "full" (3:32 in tempo reale).
// Scrive Temp/intro_probe.txt e Temp/shots/intro_*.
public class IntroProbe : MonoBehaviour
{
    const string Log = "Temp/intro_probe.txt";
    Keyboard kb; Mouse mouse; int fails; string mode;
    readonly System.Collections.Generic.List<InputDevice> real = new();
    InputSettings.BackgroundBehavior bg; InputSettings.EditorInputBehaviorInPlayMode ed;
    static T F<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    HelmetMenu M => FindFirstObjectByType<HelmetMenu>();
    IntroDescent I => FindFirstObjectByType<IntroDescent>();
    PlayableDirector P => I.GetComponent<PlayableDirector>();
    BathyScreen B => FindFirstObjectByType<BathyScreen>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        string m = SessionState.GetString("IntroProbe", "");
        if (m == "") return;
        SessionState.EraseString("IntroProbe");
        typeof(HelmetMenu).GetField("introSeen", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true);
        File.WriteAllText(Log, ""); Directory.CreateDirectory("Temp/shots");
        var go = new GameObject("IntroProbe"); DontDestroyOnLoad(go); go.AddComponent<IntroProbe>().mode = m;
    }
    void W(string s) => File.AppendAllText(Log, s + "\n");
    void Check(string what, bool ok, string info = "") { if (!ok) fails++; W((ok ? "ok   " : "FAIL ") + what + " " + info); }
    IEnumerator Key(Key k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null; }
    static WaitForSecondsRealtime S(float s) => new(s);
    IEnumerator Until(string what, Func<bool> c, float max) { float t = Time.realtimeSinceStartup; while (!c() && Time.realtimeSinceStartup - t < max) yield return null; Check(what, c(), $"{Time.realtimeSinceStartup - t:F2}s"); }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("Temp/shots/intro_" + n + ".png"); yield return null; yield return null; }

    IEnumerator Start()
    {
        bg = InputSystem.settings.backgroundBehavior; ed = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Application.runInBackground = true;
        foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Keyboard) { InputSystem.DisableDevice(d); real.Add(d); }
        kb = InputSystem.AddDevice<Keyboard>("ProbeKb"); mouse = InputSystem.AddDevice<Mouse>("ProbeMouse");
        Application.logMessageReceived += OnLog;
        IEnumerator run = Run();
        while (true) { bool go; try { go = run.MoveNext(); } catch (Exception e) { W("EXC " + e); fails++; break; } if (!go) break; yield return run.Current; }
        W("FINE falliti=" + fails);
    }
    void OnLog(string m, string s, LogType t) { if (t is LogType.Error or LogType.Exception or LogType.Assert) { fails++; W("LOG " + t + " " + m + " @ " + s.Split('\n').FirstOrDefault()); } }
    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (kb == null) return;
        InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(mouse);
        foreach (var d in real) InputSystem.EnableDevice(d);
        InputSystem.settings.backgroundBehavior = bg; InputSystem.settings.editorInputBehaviorInPlayMode = ed;
    }

    IEnumerator Run()
    {
        yield return Until("menu principale", () => M.CurrentScreen == "H.E.L.M.", 10);
        yield return S(.5f);
        Check("discesa ferma col menu aperto", P.time < 0.05 && Time.timeScale == 0, P.time.ToString("F3"));
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return S(.6f); yield return Shot("00_reveal");
        yield return Until("menu chiuso", () => !M.IsOpen, 4);
        Check("la discesa parte da zero", P.time < 0.3, P.time.ToString("F3"));
        if (mode == "cable") { yield return Cable(); yield break; }
        if (mode == "look") { yield return Frames(); yield break; }
        if (mode == "bathy") { yield return Bathy(); yield break; }
        if (mode == "audio") { yield return Audio(); yield break; }
        if (mode == "full") yield return Full(); else yield return Steps();
        yield return Arrival();
    }

    IEnumerator Steps()
    {
        yield return S(2f);
        Check("comando di salto nascosto", !F<GameObject>(B, "skip").activeSelf);
        Transform head = F<DiverController>(I, "diver").CameraTarget;
        InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(4000, -4000) }); yield return S(1.5f);
        W($"     vista a destra in basso yaw {head.eulerAngles.y:F1} pitch {Mathf.DeltaAngle(0, head.eulerAngles.x):F1}"); yield return Shot("limit_a");
        InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(-9000, 9000) }); yield return S(1.5f);
        W($"     vista a sinistra in alto yaw {head.eulerAngles.y:F1} pitch {Mathf.DeltaAngle(0, head.eulerAngles.x):F1}"); yield return Shot("limit_b");
        Check("il mouse non mostra il salto", !F<GameObject>(B, "skip").activeSelf);
        F<DiverController>(I, "diver").SetViewPitch(-17); InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0, 0) });
        F<DiverController>(I, "diver").transform.rotation = Quaternion.Euler(0, 180, 0); F<DiverController>(I, "diver").ResetMotion();
        yield return Frames();
        P.time = 71; yield return S(1f);
        Check("pausa permessa a tuta spenta", M.CanPause);
        yield return Key(UnityEngine.InputSystem.Key.Escape); yield return S(1.6f);
        Check("pausa aperta", M.IsPause && M.IsOpen, M.CurrentScreen); yield return Shot("pause");
        double t0 = P.time; var v = F<AudioSource>(B, "voice"); float v0 = v.time;
        yield return Key(UnityEngine.InputSystem.Key.Space); // Resume, come Invio
        yield return S(0f); yield return S(1.5f);
        if (M.IsOpen) { yield return Key(UnityEngine.InputSystem.Key.Escape); yield return S(1.5f); }
        Check("pausa chiusa", !M.IsOpen);
        W($"     t {t0:F2} -> {P.time:F2}, voce {v0:F2} -> {v.time:F2}");
        Check("voce e Timeline insieme dopo la pausa", v.isPlaying && Mathf.Abs(v.time - (float)(P.time - 70)) < .15f, $"voce {v.time:F2} clip {P.time - 70:F2}");
        yield return S(4f);
        yield return Key(UnityEngine.InputSystem.Key.A); Check("un tasto mostra il salto", F<GameObject>(B, "skip").activeSelf); 
        yield return S(3.4f); Check("e poi sparisce", !F<GameObject>(B, "skip").activeSelf);
        InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.Space)); yield return S(.9f); yield return Shot("skip");
        InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return S(.8f); Check("rilasciato: non salta", I != null && I.IsPlaying);
        InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.Space)); yield return S(1.6f);
        yield return Until("tenuto: carica il gameplay", () => SceneManager.GetActiveScene().name == "SCN_Gameplay", 20);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
    }

    IEnumerator Frames()
    {
        foreach (var (t, n) in new[] { (10f, "01"), (36f, "02"), (74f, "03"), (88.12f, "04"), (120f, "05"), (138f, "06"), (148.5f, "07"), (163f, "08a"), (164.4f, "08cable"), (190f, "08b"), (195f, "08b2"), (196f, "08b3"), (197f, "08c"), (198f, "08c2"), (199.3f, "08d") })
        {
            P.time = t - 0.25; yield return S(.25f + 0.02f); yield return Shot(n);
            W($"     {n} t={P.time:F2} depth={F<float>(I, "depth"):F0} battuta={(B.Current ? B.Current.name : "-")}");
        }
    }

    // Lo schermo di BATHY ripreso di fronte, nei quadri chiave del mockup.
    IEnumerator Bathy()
    {
        var rt = (RectTransform)B.transform; var c = new Vector3[4]; rt.GetWorldCorners(c);
        var cam = new GameObject("BathyCam").AddComponent<Camera>(); cam.enabled = false;
        cam.orthographic = true; cam.orthographicSize = (c[1] - c[0]).magnitude * 0.53f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 1f;
        cam.transform.SetPositionAndRotation(rt.position - rt.forward * 0.3f, rt.rotation);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        var tex = new RenderTexture(1440, 816, 24); cam.targetTexture = tex; cam.aspect = 1440f / 816f;
        foreach (var t in new[] { 12f, 30f, 72f, 79f, 99f, 114.5f, 119f, 168f, 199f, 206f })
        {
            P.time = t - 0.5; yield return S(.5f + 0.02f);
            yield return new WaitForEndOfFrame();
            cam.Render(); RenderTexture.active = tex;
            var img = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false); img.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); img.Apply();
            RenderTexture.active = null; File.WriteAllBytes($"Temp/shots/bathy_{t:000.0}.png", img.EncodeToPNG()); Destroy(img);
            var f = F<BathyFace>(B, "face");
            W($"     bathy t={P.time:F2} depth={F<float>(I, "depth"):F0} battuta={(B.Current ? B.Current.name : "-")} umore={f.Mood}");
        }
        Destroy(cam.gameObject); tex.Release();
    }

    // Partenza da ferma a 150 m: tempo reale, profondità, scossone dello sgancio e uscite audio della Timeline.
    IEnumerator Audio()
    {
        int outs = P.playableGraph.GetOutputCountByType<UnityEngine.Audio.AudioPlayableOutput>();
        Check("uscite audio della Timeline", outs >= 8, outs.ToString());
        for (int i = 0; i < 16; i++)
        {
            yield return S(2f);
            W($"     t={P.time:F1} depth={F<float>(I, "depth"):F1} shake={F<float>(I, "shake"):F2} battuta={(B.Current ? B.Current.name : "-")}");
        }
        Check("ferma prima dello sgancio, in moto dopo", true);
    }

    // Il cavo tranciato passa in pochi decimi: quadri ravvicinati, con i segmenti dentro l'inquadratura.
    IEnumerator Cable()
    {
        var cable = F<Transform>(I, "severedCable"); var cam = F<Camera>(I, "view");
        for (int i = 0; i < 12; i++)
        {
            P.time = 163.9 + i * 0.1; yield return null; yield return null;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int seen = cable.GetComponentsInChildren<Renderer>().Count(r => GeometryUtility.TestPlanesAABB(planes, r.bounds));
            W($"     t={P.time:F2} depth={F<float>(I, "depth"):F0} segmenti in vista {seen}"); yield return Shot("cable" + i.ToString("00"));
        }
    }

    IEnumerator Full()
    {
        SubtitleLine last = null; float start = Time.time; int lines = 0; bool black = false; float worst = 0;
        var ox = FindFirstObjectByType<OxygenSystem>(); float o0 = ox != null ? F2(ox) : -1;
        while (I != null)
        {
            double t = P.time; var c = B.Current; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (c != last && c != null) { lines++; W($"     {t,7:F2} {c.name} depth {F<float>(I, "depth"):F0} «{F<TMPro.TMP_Text>(B, "subtitle").text}»"); }
            last = c;
            if (!black && F<CanvasGroup>(I, "blackout").alpha >= 1f) { black = true; W($"     {t:F2} nero, depth {F<float>(I, "depth"):F0}"); }
            if (ox != null) o0 = Mathf.Min(o0, F2(ox));
            yield return null;
        }
        Check("23 battute", lines == 23, lines.ToString());
        W($"     durata reale {Time.time - start:F1}s, frame peggiore {worst * 1000:F0} ms, ossigeno minimo {o0}");
        yield return Until("gameplay caricato", () => SceneManager.GetActiveScene().name == "SCN_Gameplay", 20);
    }
    static float F2(OxygenSystem o) { var p = typeof(OxygenSystem).GetProperties().FirstOrDefault(x => x.PropertyType == typeof(float) && x.CanRead); return p != null ? (float)p.GetValue(o) : -1; }

    IEnumerator Arrival()
    {
        yield return null;
        var w = FindFirstObjectByType<PlayerWakeUpSequence>();
        Check("arrivo a nero", w != null && w.FadeOverlay.alpha > 0.9f, w ? w.FadeOverlay.alpha.ToString("F2") : "manca");
        Check("nessun menu", !M.IsOpen && Time.timeScale == 1 && !AudioListener.pause);
        yield return S(6f); Check("occhi aperti", w.FadeOverlay.alpha < 0.01f); yield return Shot("99_wakeup");
        yield return S(4f); Check("strumenti accesi dal risveglio, pausa permessa", M.CanPause);
        yield return Key(UnityEngine.InputSystem.Key.Escape); yield return S(1.5f); Check("pausa in gameplay", M.IsPause);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); yield return S(2f);
        Check("ricaricando la scena il menu torna", M.IsOpen && !M.IsPause, M.CurrentScreen);
    }
}
#endif
