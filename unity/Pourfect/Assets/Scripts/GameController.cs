using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Self-bootstrapping: no scene wiring needed. Press Play in any scene.
public class GameController : MonoBehaviour
{
    // ---- layout (world units) ----
    const float Ball = 0.8f, Gap = 0.08f, TubeW = 1.0f, ColStep = 1.35f, Wall = 0.08f;
    const float TopMargin = 1.2f, BottomMargin = 2.4f, Lift = 0.35f;
    const float AnimDur = 0.28f, Stagger = 0.06f;

    static bool booted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { booted = false; } // needed when domain reload is disabled

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (booted) return;
        booted = true;
        new GameObject("Pourfect").AddComponent<GameController>();
    }

    class Mover { public Transform t; public Vector3 a, b; public float delay; }
    class Particle { public Transform t; public Vector3 v; public float life, max, size; }

    // ---- game state ----
    LevelPack pack;
    int idx, cap;
    Board board;
    readonly Stack<Board> history = new Stack<Board>();
    int sel = -1;
    bool won, pendingWin, showMenu, showSettings, onTitle = true;
    int lastStars;

    // ---- settings ----
    int themeIdx;
    bool symbols, sound;
    Theme th;

    // ---- rendering ----
    Camera cam;
    Sprite circle, roundSq, square;
    Sprite[] symbolSprites;
    Texture2D starTex;
    readonly List<GameObject> spawned = new List<GameObject>();
    Vector3[] tubePos;
    float tubeH;
    int lastW, lastH;

    // ---- animation / fx ----
    readonly List<Mover> movers = new List<Mover>();
    readonly List<Particle> parts = new List<Particle>();
    float animT, animTotal;
    int hideTube = -1, hideCount;
    AudioSource audioSrc;
    AudioClip sClick, sPour, sWin, sBad;

    // ---- IMGUI styles ----
    GUIStyle label, titleStyle, button, accentButton, box;
    int styleTheme = -1;
    float W, H;

    // =====================================================================
    void Start()
    {
        var ta = Resources.Load<TextAsset>("levels_unity");
        if (ta == null)
        {
            Debug.LogError("Missing Assets/Resources/levels_unity.json");
            enabled = false;
            return;
        }
        pack = JsonUtility.FromJson<LevelPack>(ta.text);
        cap = pack.capacity;

        themeIdx = Mathf.Clamp(PlayerPrefs.GetInt("pourfect.theme", 0), 0, Theme.All.Length - 1);
        symbols = PlayerPrefs.GetInt("pourfect.sym", 0) == 1;
        sound = PlayerPrefs.GetInt("pourfect.snd", 1) == 1;

        cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
        }
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;

        circle = Gfx.Circle();
        roundSq = Gfx.RoundSquare();
        square = Gfx.Square();
        starTex = Gfx.Star();
        symbolSprites = new Sprite[10];
        for (int i = 0; i < 10; i++) symbolSprites[i] = Gfx.Symbol(i);

        audioSrc = gameObject.AddComponent<AudioSource>();
        sClick = Sfx.Tone(660f, 0.08f, 0.2f);
        sPour = Sfx.Tone(420f, 0.22f, 0.22f, 380f);
        sBad = Sfx.Tone(160f, 0.14f, 0.25f, -60f);
        sWin = Sfx.Arpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f);

        th = Theme.All[themeIdx];
        Load(Mathf.Clamp(PlayerPrefs.GetInt("pourfect.level", 0), 0, pack.levels.Length - 1));
    }

    void Play(AudioClip c)
    {
        if (sound && c != null) audioSrc.PlayOneShot(c);
    }

    void SetTheme(int i)
    {
        themeIdx = (i + Theme.All.Length) % Theme.All.Length;
        th = Theme.All[themeIdx];
        PlayerPrefs.SetInt("pourfect.theme", themeIdx);
        Rebuild();
    }

    // ---------- level flow ----------
    LevelDef Cur { get { return pack.levels[idx]; } }
    int Goal(LevelDef L) { return L.par + L.slack; }

    void Load(int i)
    {
        idx = Mathf.Clamp(i, 0, pack.levels.Length - 1);
        PlayerPrefs.SetInt("pourfect.level", idx);
        board = Board.Parse(Cur.tubes, Cur.fog == 1);
        history.Clear();
        ClearAnim();
        sel = -1;
        won = false;
        pendingWin = false;
        showMenu = false;
        showSettings = false;
        Rebuild();
    }

    void ClearAnim()
    {
        foreach (var m in movers) if (m.t != null) Destroy(m.t.gameObject);
        movers.Clear();
        hideTube = -1;
        hideCount = 0;
    }

    void Tap(int i)
    {
        if (sel < 0)
        {
            if (board.tubes[i].Count > 0) { sel = i; Play(sClick); Rebuild(); }
            return;
        }
        if (sel == i) { sel = -1; Rebuild(); return; }
        if (Puzzle.CanPour(board, sel, i, cap))
        {
            history.Push(board.Clone());
            int src = sel;
            int srcLen = board.tubes[src].Count, dstLen = board.tubes[i].Count;
            Puzzle.TopRun(board.tubes[src], out int colour, out _);
            int k = Puzzle.Pour(board, src, i, cap);
            sel = -1;
            StartPourAnim(src, i, srcLen, dstLen, k, colour);
            Play(sPour);
            if (Puzzle.IsSolved(board, cap)) pendingWin = true;
        }
        else
        {
            Play(sBad);
            sel = board.tubes[i].Count > 0 ? i : -1;
            Rebuild();
        }
    }

    void StartPourAnim(int src, int dst, int srcLen, int dstLen, int k, int colour)
    {
        hideTube = dst;
        hideCount = k;
        Rebuild(); // draws the final state without the k moving balls
        Vector3 sp = tubePos[src] + Vector3.up * Lift;
        for (int n = 0; n < k; n++)
        {
            var go = Make(th.squareBalls ? roundSq : circle, Vector3.zero, new Vector3(Ball, Ball, 1), th.palette[colour % th.palette.Length], 6);
            movers.Add(new Mover
            {
                t = go.transform,
                a = BallPos(sp, srcLen - 1 - n),
                b = BallPos(tubePos[dst], dstLen + n),
                delay = n * Stagger
            });
        }
        animT = 0f;
        animTotal = AnimDur + (k - 1) * Stagger;
        Animate(0f);
    }

    void Animate(float dt)
    {
        if (movers.Count == 0) return;
        animT += dt;
        foreach (var m in movers)
        {
            float t = Mathf.Clamp01((animT - m.delay) / AnimDur);
            float e = t * t * (3f - 2f * t);
            m.t.position = Vector3.Lerp(m.a, m.b, e) + Vector3.up * Mathf.Sin(Mathf.PI * e) * 0.5f;
        }
        if (animT >= animTotal)
        {
            ClearAnim();
            Rebuild();
            if (pendingWin) { pendingWin = false; Win(); }
        }
    }

    void Win()
    {
        won = true;
        var L = Cur;
        int m = history.Count, goal = Goal(L);
        lastStars = m <= goal ? 3 : (m <= goal + 3 ? 2 : 1);
        string key = "pourfect.stars." + L.id;
        if (PlayerPrefs.GetInt(key, 0) < lastStars) PlayerPrefs.SetInt(key, lastStars);
        PlayerPrefs.Save();
        Play(sWin);
        Burst();
    }

    void Undo()
    {
        if (history.Count == 0 || won || movers.Count > 0) return;
        board = history.Pop();
        sel = -1;
        Rebuild();
    }

    // ---------- input ----------
    static bool TryPress(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) { pos = m.position.ReadValue(); return true; }
        var t = Touchscreen.current;
        if (t != null && t.primaryTouch.press.wasPressedThisFrame) { pos = t.primaryTouch.position.ReadValue(); return true; }
        pos = default;
        return false;
#else
        if (Input.GetMouseButtonDown(0)) { pos = Input.mousePosition; return true; }
        pos = default;
        return false;
#endif
    }

    void Update()
    {
        if (pack == null) return;
        if (Screen.width != lastW || Screen.height != lastH) Rebuild();
        Animate(Time.deltaTime);
        UpdateParticles(Time.deltaTime);
        if (onTitle || won || showMenu || showSettings || movers.Count > 0) return;
        if (!TryPress(out Vector2 sp)) return;
        if (sp.y < Screen.height * 0.14f) return; // button strip

        Vector3 w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
        for (int i = 0; i < tubePos.Length; i++)
        {
            Vector3 p = tubePos[i];
            if (Mathf.Abs(w.x - p.x) <= TubeW * 0.7f && Mathf.Abs(w.y - p.y) <= tubeH * 0.5f + 0.35f)
            {
                Tap(i);
                return;
            }
        }
    }

    // ---------- rendering ----------
    Vector3 BallPos(Vector3 tubeCenter, int slot)
    {
        return new Vector3(tubeCenter.x, tubeCenter.y - tubeH / 2f + Wall + Gap + Ball / 2f + slot * (Ball + Gap), 0f);
    }

    void Rebuild()
    {
        lastW = Screen.width;
        lastH = Screen.height;
        foreach (var g in spawned) if (g != null) Destroy(g);
        spawned.Clear();

        cam.backgroundColor = th.bg;

        int n = board.tubes.Count;
        int perRow = n <= 6 ? n : (n + 1) / 2;
        int rows = (n + perRow - 1) / perRow;
        tubeH = cap * (Ball + Gap) + 0.3f;
        float rowStep = tubeH + 0.7f;

        tubePos = new Vector3[n];
        for (int k = 0; k < n; k++)
        {
            int row = k / perRow, col = k % perRow;
            int inRow = Mathf.Min(perRow, n - row * perRow);
            float x = (col - (inRow - 1) / 2f) * ColStep;
            float y = ((rows - 1) / 2f - row) * rowStep;
            tubePos[k] = new Vector3(x, y, 0);
        }

        float contentW = (perRow - 1) * ColStep + TubeW + 1f;
        float contentH = (rows - 1) * rowStep + tubeH;
        float totalH = contentH + TopMargin + BottomMargin;
        cam.orthographicSize = Mathf.Max(totalH / 2f, contentW / (2f * cam.aspect));
        cam.transform.position = new Vector3(0, (TopMargin - BottomMargin) / 2f, -10f);

        var ballSprite = th.squareBalls ? roundSq : circle;
        for (int k = 0; k < n; k++)
        {
            Vector3 p = tubePos[k];
            if (k == sel) p.y += Lift;
            var tube = board.tubes[k];
            bool done = Puzzle.IsDone(tube, cap);
            Color wall = k == sel ? th.accent : (done ? new Color(0.29f, 0.87f, 0.5f) : th.wall);

            Spr(square, new Vector3(p.x, p.y - tubeH / 2f, 0), new Vector3(TubeW + Wall, Wall, 1), wall, 1);
            Spr(square, new Vector3(p.x - TubeW / 2f, p.y, 0), new Vector3(Wall, tubeH, 1), wall, 1);
            Spr(square, new Vector3(p.x + TubeW / 2f, p.y, 0), new Vector3(Wall, tubeH, 1), wall, 1);

            for (int j = 0; j < tube.Count; j++)
            {
                if (k == hideTube && j >= tube.Count - hideCount) continue; // being animated
                Vector3 bp = BallPos(p, j);
                if (board.IsHidden(k, j))
                {
                    Spr(ballSprite, bp, new Vector3(Ball, Ball, 1), th.hiddenBall, 2);
                    Spr(circle, bp, new Vector3(Ball * 0.28f, Ball * 0.28f, 1), th.hiddenDot, 3);
                }
                else
                {
                    int c = tube[j];
                    Spr(ballSprite, bp, new Vector3(Ball, Ball, 1), th.palette[c % th.palette.Length], 2);
                    if (symbols)
                        Spr(symbolSprites[c % 10], bp, new Vector3(Ball * 0.55f, Ball * 0.55f, 1), new Color(0, 0, 0, 0.5f), 3);
                }
            }
        }
    }

    GameObject Make(Sprite s, Vector3 pos, Vector3 scale, Color c, int order)
    {
        var g = new GameObject("s");
        g.transform.SetParent(transform, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = s;
        r.color = c;
        r.sortingOrder = order;
        return g;
    }

    void Spr(Sprite s, Vector3 pos, Vector3 scale, Color c, int order)
    {
        spawned.Add(Make(s, pos, scale, c, order));
    }

    // ---------- win particles ----------
    void Burst()
    {
        for (int i = 0; i < 44; i++)
        {
            Color c = th.palette[Random.Range(0, th.palette.Length)];
            float s = Random.Range(0.12f, 0.28f);
            var g = Make(circle, new Vector3(0, 0.5f, 0), new Vector3(s, s, 1), c, 9);
            float ang = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(3f, 9f);
            float life = Random.Range(0.8f, 1.4f);
            parts.Add(new Particle { t = g.transform, v = new Vector3(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp + 3f, 0), life = life, max = life, size = s });
        }
    }

    void UpdateParticles(float dt)
    {
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            var p = parts[i];
            p.life -= dt;
            if (p.life <= 0f || p.t == null)
            {
                if (p.t != null) Destroy(p.t.gameObject);
                parts.RemoveAt(i);
                continue;
            }
            p.v.y -= 9f * dt;
            p.t.position += p.v * dt;
            float k = p.life / p.max;
            float sc = p.size * (0.4f + 0.6f * k);
            p.t.localScale = new Vector3(sc, sc, 1f);
        }
    }

    // ---------- UI (IMGUI) ----------
    void EnsureStyles()
    {
        if (styleTheme == themeIdx && label != null) return;
        styleTheme = themeIdx;

        Texture2D rBtn = Gfx.Rounded(th.button, 64, 22f);
        Texture2D rHover = Gfx.Rounded(Color.Lerp(th.button, th.accent, 0.25f), 64, 22f);
        Texture2D rAcc = Gfx.Rounded(th.accent, 64, 22f);
        Texture2D rPanel = Gfx.Rounded(th.panel, 64, 26f);

        label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        label.normal.textColor = th.text;
        titleStyle = new GUIStyle(label) { fontSize = 54 };
        titleStyle.normal.textColor = th.accent;

        button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        button.border = new RectOffset(24, 24, 24, 24);
        button.normal.background = rBtn;
        button.hover.background = rHover;
        button.active.background = rAcc;
        button.focused.background = rBtn;
        button.normal.textColor = th.text;
        button.hover.textColor = th.text;
        button.active.textColor = th.bg;
        button.focused.textColor = th.text;

        accentButton = new GUIStyle(button);
        accentButton.normal.background = rAcc;
        accentButton.hover.background = rAcc;
        accentButton.focused.background = rAcc;
        accentButton.normal.textColor = th.bg;
        accentButton.hover.textColor = th.bg;
        accentButton.active.textColor = th.bg;
        accentButton.focused.textColor = th.bg;

        box = new GUIStyle(GUI.skin.box);
        box.border = new RectOffset(26, 26, 26, 26);
        box.normal.background = rPanel;
    }

    void DrawStars(Rect area, int filled, float size)
    {
        float total = size * 3f + 4f * 2f;
        float x = area.x + (area.width - total) / 2f;
        for (int i = 0; i < 3; i++)
        {
            Color c = i < filled ? th.accent : new Color(th.text.r, th.text.g, th.text.b, 0.2f);
            GUI.color = c;
            GUI.DrawTexture(new Rect(x + i * (size + 4f), area.y, size, size), starTex);
        }
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (pack == null) return;
        EnsureStyles();
        float s = Mathf.Max(1f, Screen.height / 800f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        W = Screen.width / s;
        H = Screen.height / s;

        if (onTitle) { DrawTitle(); return; }
        DrawHud();
        DrawBottomButtons();
        if (won) DrawWin();
        if (showMenu) DrawMenu();
        if (showSettings) DrawSettings();
    }

    void DrawTitle()
    {
        Rect r = new Rect(W / 2 - 190, H / 2 - 200, 380, 400);
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(new Rect(r.x, r.y + 24, r.width, 80), "Pourfect", titleStyle);
        GUI.Label(new Rect(r.x, r.y + 100, r.width, 60), "Solver-verified sort puzzle\n" + pack.levels.Length + " levels", label);
        bool cont = idx > 0;
        if (GUI.Button(new Rect(r.x + 60, r.y + 190, r.width - 120, 62), cont ? "Continue" : "Play", accentButton)) onTitle = false;
        if (GUI.Button(new Rect(r.x + 60, r.y + 268, r.width - 120, 56), "Settings", button)) { onTitle = false; showSettings = true; }
    }

    void DrawHud()
    {
        var L = Cur;
        string fog = L.fog == 1 ? "   FOG" : "";
        GUI.Label(new Rect(0, 8, W, 32), "Level " + L.id + "    Moves " + history.Count + " / " + Goal(L) + "    Diff " + Mathf.RoundToInt(L.difficulty) + fog, label);
    }

    void DrawBottomButtons()
    {
        float bw = 96, bh = 52, gap = 8, y = H - bh - 14;
        float x0 = (W - (bw * 4 + gap * 3)) / 2f;
        bool free = !won && !showMenu && !showSettings && movers.Count == 0;
        GUI.enabled = free && history.Count > 0;
        if (GUI.Button(new Rect(x0, y, bw, bh), "Undo", button)) Undo();
        GUI.enabled = free;
        if (GUI.Button(new Rect(x0 + (bw + gap), y, bw, bh), "Restart", button)) Load(idx);
        if (GUI.Button(new Rect(x0 + 2 * (bw + gap), y, bw, bh), "Levels", button)) showMenu = true;
        if (GUI.Button(new Rect(x0 + 3 * (bw + gap), y, bw, bh), "Menu", button)) showSettings = true;
        GUI.enabled = true;
    }

    void DrawWin()
    {
        var L = Cur;
        Rect r = new Rect(W / 2 - 170, H / 2 - 140, 340, 280);
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 40), "Solved!", label);
        DrawStars(new Rect(r.x, r.y + 64, r.width, 50), lastStars, 46f);
        GUI.Label(new Rect(r.x, r.y + 126, r.width, 30), history.Count + " moves (goal " + Goal(L) + ")", label);
        bool last = idx >= pack.levels.Length - 1;
        if (GUI.Button(new Rect(r.x + 60, r.y + 180, r.width - 120, 62), last ? "Level select" : "Next level", accentButton))
        {
            if (last) { won = false; showMenu = true; } else Load(idx + 1);
        }
    }

    void DrawMenu()
    {
        Rect r = new Rect(W / 2 - 200, H / 2 - 270, 400, 540);
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(new Rect(r.x, r.y + 10, r.width, 36), "Levels", label);
        int perRow = 5;
        float cw = (r.width - 40) / perRow;
        for (int i = 0; i < pack.levels.Length; i++)
        {
            int row = i / perRow, col = i % perRow;
            var L = pack.levels[i];
            int st = PlayerPrefs.GetInt("pourfect.stars." + L.id, 0);
            Rect b = new Rect(r.x + 20 + col * cw, r.y + 54 + row * 66, cw - 6, 60);
            if (GUI.Button(new Rect(b.x, b.y, b.width, b.height), GUIContent.none, i == idx ? accentButton : button)) Load(i);
            GUI.Label(new Rect(b.x, b.y + 2, b.width, 30), L.id + (L.fog == 1 ? "?" : ""), i == idx ? AccentLabel() : label);
            DrawStars(new Rect(b.x, b.y + 36, b.width, 16), st, 14f);
        }
        if (GUI.Button(new Rect(r.x + 120, r.yMax - 64, 160, 50), "Close", button)) showMenu = false;
    }

    GUIStyle accentLabel;
    int accentLabelTheme = -1;
    GUIStyle AccentLabel()
    {
        if (accentLabel == null || accentLabelTheme != themeIdx)
        {
            accentLabel = new GUIStyle(label);
            accentLabel.normal.textColor = th.bg;
            accentLabelTheme = themeIdx;
        }
        return accentLabel;
    }

    void DrawSettings()
    {
        Rect r = new Rect(W / 2 - 180, H / 2 - 210, 360, 420);
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(new Rect(r.x, r.y + 12, r.width, 36), "Settings", label);

        GUI.Label(new Rect(r.x, r.y + 62, r.width, 28), "Theme", label);
        if (GUI.Button(new Rect(r.x + 24, r.y + 94, 60, 50), "<", button)) SetTheme(themeIdx - 1);
        GUI.Label(new Rect(r.x + 90, r.y + 94, r.width - 180, 50), th.name, label);
        if (GUI.Button(new Rect(r.xMax - 84, r.y + 94, 60, 50), ">", button)) SetTheme(themeIdx + 1);

        if (GUI.Button(new Rect(r.x + 40, r.y + 168, r.width - 80, 54), "Symbols: " + (symbols ? "On" : "Off"), button))
        {
            symbols = !symbols;
            PlayerPrefs.SetInt("pourfect.sym", symbols ? 1 : 0);
            Rebuild();
        }
        if (GUI.Button(new Rect(r.x + 40, r.y + 234, r.width - 80, 54), "Sound: " + (sound ? "On" : "Off"), button))
        {
            sound = !sound;
            PlayerPrefs.SetInt("pourfect.snd", sound ? 1 : 0);
        }
        if (GUI.Button(new Rect(r.x + 80, r.yMax - 84, r.width - 160, 58), "Close", accentButton)) showSettings = false;
    }
}
