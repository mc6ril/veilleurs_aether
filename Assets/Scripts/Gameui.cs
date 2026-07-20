using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// =====================================================================
// INTERFACE DE JEU (OnGUI, mode immediat)
//
// MISE EN PAGE : des bandes reservees, rien ne recouvre la carte.
//
//   +----+----------------------------+---------+
//   |    |  AETHER : une seule piste  |         |
//   | R  +----------------------------+ JOURNAL |
//   | O  |                            |         |
//   | U  |          CARTE             |         |
//   | I  |                            |         |
//   | L  +----------------------------+         |
//   | L  | Objectif | Veilleurs | Actions       |
//   +----+----------------------------+---------+
// =====================================================================
public class GameUI : MonoBehaviour
{
    [HideInInspector] public GameState state;
    [HideInInspector] public TurnController turns;
    [HideInInspector] public MapView map;

    // ---- Dimensions des bandes ----
    private const float RUST_W    = 52f;
    private const float AETHER_H  = 50f;
    private const float JOURNAL_W = 300f;
    private const float BOTTOM_H  = 158f;
    private const float PAD       = 8f;

    // ---- Palette, tiree de la carte de Thera ----
    private static readonly Color C_VOID      = new Color(0.055f, 0.065f, 0.098f, 0.96f);
    private static readonly Color C_PANEL     = new Color(0.086f, 0.102f, 0.157f, 0.96f);
    private static readonly Color C_EDGE      = new Color(0.16f, 0.19f, 0.28f);
    private static readonly Color C_AETHER    = new Color(0.37f, 0.83f, 0.91f);
    private static readonly Color C_AETHER_D  = new Color(0.09f, 0.24f, 0.29f);
    private static readonly Color C_RUST      = new Color(0.85f, 0.44f, 0.22f);
    private static readonly Color C_RUST_D    = new Color(0.20f, 0.10f, 0.06f);
    private static readonly Color C_FAILLE    = new Color(0.61f, 0.43f, 0.84f);
    private static readonly Color C_FAILLE_D  = new Color(0.18f, 0.13f, 0.26f);
    private static readonly Color C_GOLD      = new Color(0.88f, 0.71f, 0.32f);
    private static readonly Color C_TEXT      = new Color(0.90f, 0.88f, 0.84f);
    private static readonly Color C_DIM       = new Color(0.52f, 0.56f, 0.65f);

    public static readonly Color[] HERO_COLORS = {
        new Color(0.42f, 0.78f, 1.00f),
        new Color(0.55f, 0.88f, 0.55f),
        new Color(0.88f, 0.60f, 0.95f),
        new Color(1.00f, 0.78f, 0.42f)
    };

    private string selectedHeroId;
    private Vector2 logScroll;
    private List<string> displayLog = new List<string>();

    private GUIStyle boxStyle, titleStyle, logStyle, objStyle, smallStyle, btnStyle;
    private Texture2D _px;

    // ================== INITIALISATION ==================

    public void Init(GameState state, TurnController turns, MapView map)
    {
        this.state = state;
        this.turns = turns;
        this.map = map;

        selectedHeroId = state.heroes.Count > 0 ? state.heroes[0].heroId : null;
        map.onRegionClicked += OnRegionClicked;

        ApplyCameraViewport();
        RefreshView();
    }

    // La camera ne dessine que dans la zone centrale libre.
    // Unity gere alors tout seul le cadrage : plus aucun risque
    // qu'un element d'interface recouvre la carte.
    private void ApplyCameraViewport()
    {
        if (Camera.main == null) return;

        // On raisonne en PIXELS, puis on convertit en fractions.
        // Camera.rect attend des valeurs 0-1 avec l'origine en BAS a gauche,
        // alors qu'OnGUI a son origine en HAUT a gauche : d'ou l'inversion.
        float sw = Screen.width;
        float sh = Screen.height;

        float left   = RUST_W + PAD;
        float right  = JOURNAL_W + PAD;
        float top    = AETHER_H + PAD;
        float bottom = BOTTOM_H;

        float wpx = sw - left - right;
        float hpx = sh - top - bottom;

        if (wpx < 50f || hpx < 50f) return;   // fenetre trop petite

        Camera.main.rect = new Rect(
            left / sw,
            bottom / sh,          // origine en bas
            wpx / sw,
            hpx / sh);

        map.FrameToViewport();
    }

    public Color HeroColor(int i) => HERO_COLORS[i % HERO_COLORS.Length];

    private int HeroIndex(string heroId)
    {
        for (int i = 0; i < state.heroes.Count; i++)
            if (state.heroes[i].heroId == heroId) return i;
        return 0;
    }

    // ================== INTERACTION ==================

    private void OnRegionClicked(string regionId)
    {
        if (turns.phase != GamePhase.Day || selectedHeroId == null) return;

        HeroState h = state.GetHero(selectedHeroId);
        if (h == null || h.currentRegionId == regionId) return;

        ActionResult r = turns.MoveHero(selectedHeroId, regionId);
        if (!r.success) AddLog($"· {r.message}");

        RefreshView();
    }

    private void RefreshView()
    {
        map.selectedHeroId = selectedHeroId;
        map.RefreshTokens(state, turns.creatures);
        HighlightForSelected();
        FlushTurnLog();
    }

    private void HighlightForSelected()
    {
        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        if (h == null) { map.HighlightReachable(null); return; }

        var adj = state.GetAdjacency();
        var reachable = new HashSet<string> { h.currentRegionId };
        if (adj.ContainsKey(h.currentRegionId))
            foreach (string n in adj[h.currentRegionId]) reachable.Add(n);

        map.HighlightReachable(reachable);
    }

    private void FlushTurnLog()
    {
        foreach (string l in turns.log) AddLog(l);
        turns.log.Clear();
    }

    private void AddLog(string line)
    {
        displayLog.Add(line);
        if (displayLog.Count > 150) displayLog.RemoveAt(0);
        logScroll.y = float.MaxValue;
    }

    // ================== DESSIN ==================

    private int lastW, lastH;

    void OnGUI()
    {
        InitStyles();

        // Le viewport doit suivre les changements de taille de fenetre
        if (Screen.width != lastW || Screen.height != lastH)
        {
            lastW = Screen.width;
            lastH = Screen.height;
            ApplyCameraViewport();
        }

        DrawRustColumn();
        DrawAetherBar();
        DrawJournal();
        DrawBottomBar();

        if (turns.phase == GamePhase.AwaitingCombatParticipants) DrawParticipationDialog();
        if (turns.phase == GamePhase.Combat) DrawCombatDialog();
        if (turns.phase == GamePhase.GameOver) DrawGameOver();

        if (showDebugOverlay) DrawDebugOverlay();
    }

    // Diagnostic : affiche les dimensions reelles pour comprendre
    // les ecarts entre pixels ecran et coordonnees OnGUI.
    [Tooltip("Affiche les cadres de zones et les dimensions reelles")]
    public bool showDebugOverlay = false;

    private void DrawDebugOverlay()
    {
        var cam = Camera.main;
        if (cam == null) return;

        float x = RUST_W + PAD;
        float y = AETHER_H + PAD;
        float w = Screen.width - RUST_W - JOURNAL_W - PAD * 3f;
        float h = Screen.height - AETHER_H - BOTTOM_H - PAD * 2f;

        // Cadre rouge : la zone OU JE CROIS que la carte est dessinee
        Frame(new Rect(x, y, w, h), Color.red, 2f);

        // Cadre vert : la zone REELLE du viewport camera, convertie en OnGUI
        Rect vp = cam.rect;
        var real = new Rect(
            vp.x * Screen.width,
            (1f - vp.y - vp.height) * Screen.height,
            vp.width * Screen.width,
            vp.height * Screen.height);
        Frame(real, Color.green, 2f);

        var info = new Rect(x + 10, y + 10, 460, 130);
        Fill(info, new Color(0, 0, 0, 0.85f));

        GUI.color = Color.white;
        GUI.Label(new Rect(info.x + 8, info.y + 6, 440, 120),
            $"Screen      : {Screen.width} x {Screen.height}\n" +
            $"cam.pixelRect: {cam.pixelWidth} x {cam.pixelHeight}\n" +
            $"cam.rect     : x{vp.x:F3} y{vp.y:F3} w{vp.width:F3} h{vp.height:F3}\n" +
            $"cam.aspect   : {cam.aspect:F3}\n" +
            $"orthoSize    : {cam.orthographicSize:F2}\n" +
            $"ROUGE = zone OnGUI attendue | VERT = viewport reel",
            logStyle);
        GUI.color = Color.white;
    }

    private void InitStyles()
    {
        if (boxStyle != null) return;

        boxStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };

        titleStyle = new GUIStyle(GUI.skin.label)
        { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = C_TEXT } };

        logStyle = new GUIStyle(GUI.skin.label)
        { fontSize = 11, wordWrap = true, normal = { textColor = C_DIM } };

        objStyle = new GUIStyle(GUI.skin.label)
        { fontSize = 13, fontStyle = FontStyle.Italic, wordWrap = true, normal = { textColor = C_GOLD } };

        smallStyle = new GUIStyle(GUI.skin.label)
        { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = C_DIM } };

        btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12 };
    }

    private Texture2D Px
    {
        get
        {
            if (_px == null)
            {
                _px = new Texture2D(1, 1);
                _px.SetPixel(0, 0, Color.white);
                _px.Apply();
            }
            return _px;
        }
    }

    private void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Px);
        GUI.color = old;
    }

    private void Frame(Rect r, Color c, float t = 1f)
    {
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    // ---------- COLONNE DE ROUILLE (gauche) ----------

    private void DrawRustColumn()
    {
        int max = state.rustLossThreshold;
        int cur = Mathf.Clamp(state.rustLevel, 0, max);

        var col = new Rect(0, 0, RUST_W, Screen.height);
        Fill(col, C_VOID);
        Fill(new Rect(RUST_W - 1, 0, 1, Screen.height), C_EDGE);

        // Titre vertical simplifie
        GUI.color = C_RUST;
        GUI.Label(new Rect(0, 8, RUST_W, 16), "RUST", smallStyle);
        GUI.color = Color.white;

        float top = 30f;
        float bot = Screen.height - 34f;
        float h = bot - top;
        float cellH = h / max;

        for (int i = max; i >= 1; i--)
        {
            int fromTop = max - i;
            var cell = new Rect(9, top + fromTop * cellH + 1, RUST_W - 18, cellH - 2);

            bool filled = i <= cur;
            bool isEvent = turns.eventEngine != null && turns.eventEngine.HasRustEventAt(i);
            bool isLast = i == max;

            Color bg;
            if (isLast) bg = filled ? C_FAILLE : C_FAILLE_D;
            else if (filled) bg = Color.Lerp(C_RUST, new Color(0.60f, 0.15f, 0.10f), (float)i / max);
            else bg = C_RUST_D;

            Fill(cell, bg);

            if (isEvent) Frame(cell, C_GOLD);
        }

        GUI.color = C_RUST;
        GUI.Label(new Rect(0, bot + 6, RUST_W, 18), $"{cur}/{max}", smallStyle);
        GUI.color = Color.white;
    }

    // ---------- BANDEAU D'ÆTHER (haut) ----------
    // UNE SEULE piste. Les jetons des heros y avancent, chacun de sa couleur.

    private void DrawAetherBar()
    {
        float x = RUST_W + PAD;
        float w = Screen.width - RUST_W - JOURNAL_W - PAD * 3f;

        var band = new Rect(x, 0, w, AETHER_H);
        Fill(band, C_VOID);
        Fill(new Rect(x, AETHER_H - 1, w, 1), C_EDGE);

        int maxC = turns.cyclesPerDay;
        int maxB = turns.bonusCyclesPerDay;
        int total = maxC + maxB;

        // Libelles
        GUI.color = C_AETHER;
        GUI.Label(new Rect(x + 6, 6, 70, 16), "ÆTHER", titleStyle);
        GUI.color = Color.white;

        GUI.color = C_DIM;
        GUI.Label(new Rect(x + w - 130, 6, 124, 16), $"JOUR {turns.day}", titleStyle);
        GUI.color = Color.white;

        // La piste
        float trackX = x + 74f;
        float trackW = w - 210f;
        float trackY = 12f;
        float trackH = 20f;
        float slotW = trackW / total;

        for (int i = 0; i < total; i++)
        {
            bool isBonus = i >= maxC;
            var cell = new Rect(trackX + i * slotW + 1.5f, trackY, slotW - 3f, trackH);

            Fill(cell, isBonus ? C_FAILLE_D : C_AETHER_D);
            Frame(cell, isBonus ? new Color(C_FAILLE.r, C_FAILLE.g, C_FAILLE.b, 0.45f)
                                : new Color(C_AETHER.r, C_AETHER.g, C_AETHER.b, 0.35f));

            // Numero du cran
            GUI.color = new Color(1, 1, 1, 0.35f);
            GUI.Label(new Rect(cell.x, cell.y + 2, cell.width, 14),
                      isBonus ? "◆" : (maxC - i).ToString(), smallStyle);
            GUI.color = Color.white;
        }

        // Separation Cycles / bonus
        Fill(new Rect(trackX + maxC * slotW - 1f, trackY - 3f, 2f, trackH + 6f), C_GOLD);

        // Les jetons des heros
        for (int i = 0; i < state.heroes.Count; i++)
        {
            HeroState h = state.heroes[i];
            Color hc = h.IsDown ? Color.gray : HeroColor(i);

            // Position : combien de crans lui reste-t-il ?
            int remaining = h.cyclesRemaining + h.bonusCyclesLeft;
            int slot = Mathf.Clamp(total - remaining, 0, total - 1);

            float cx = trackX + slot * slotW + slotW * 0.5f;
            float cy = trackY + trackH + 8f;

            // Empiler si plusieurs heros au meme cran
            int stack = 0;
            for (int j = 0; j < i; j++)
            {
                HeroState o = state.heroes[j];
                int oRem = o.cyclesRemaining + o.bonusCyclesLeft;
                if (Mathf.Clamp(total - oRem, 0, total - 1) == slot) stack++;
            }

            var tok = new Rect(cx - 5f + stack * 11f, cy, 10f, 10f);
            Fill(tok, hc);
            Frame(tok, C_VOID);

            if (h.heroId == selectedHeroId)
                Frame(new Rect(tok.x - 2, tok.y - 2, tok.width + 4, tok.height + 4), C_GOLD);
        }
    }

    // ---------- JOURNAL (droite) ----------

    private void DrawJournal()
    {
        float x = Screen.width - JOURNAL_W;
        var panel = new Rect(x, 0, JOURNAL_W, Screen.height);
        Fill(panel, C_VOID);
        Fill(new Rect(x, 0, 1, Screen.height), C_EDGE);

        GUILayout.BeginArea(new Rect(x + 10, 10, JOURNAL_W - 20, Screen.height - 20));
        GUI.color = C_TEXT;
        GUILayout.Label("JOURNAL", titleStyle);
        GUI.color = Color.white;

        logScroll = GUILayout.BeginScrollView(logScroll);
        foreach (string line in displayLog) GUILayout.Label(line, logStyle);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ---------- BANDE DE CONTROLE (bas) ----------

    private void DrawBottomBar()
    {
        float x = RUST_W + PAD;
        float y = Screen.height - BOTTOM_H;
        float w = Screen.width - RUST_W - JOURNAL_W - PAD * 3f;

        var band = new Rect(x, y, w, BOTTOM_H);
        Fill(band, C_VOID);
        Fill(new Rect(x, y, w, 1), C_EDGE);

        // --- Objectif, en haut de la bande ---
        var objRect = new Rect(x + 12, y + 6, w - 24, 28);
        Fill(objRect, C_PANEL);
        Fill(new Rect(objRect.x, objRect.y, 3, objRect.height), C_GOLD);

        string objective = turns.eventEngine != null ? turns.eventEngine.currentObjective : "";
        GUI.Label(new Rect(objRect.x + 12, objRect.y + 5, objRect.width - 20, 20), objective, objStyle);

        // --- Trois colonnes : Veilleurs | Actions | Etat ---
        float colY = y + 40;
        float colH = BOTTOM_H - 48;
        float colW = (w - 36) / 3f;

        DrawHeroesColumn(new Rect(x + 12, colY, colW, colH));
        DrawActionsColumn(new Rect(x + 12 + colW + 6, colY, colW, colH));
        DrawStatusColumn(new Rect(x + 12 + (colW + 6) * 2, colY, colW, colH));
    }

    private void DrawHeroesColumn(Rect r)
    {
        Fill(r, C_PANEL);
        GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));

        GUI.color = C_TEXT;
        GUILayout.Label("VEILLEURS", titleStyle);
        GUI.color = Color.white;

        for (int i = 0; i < state.heroes.Count; i++)
        {
            HeroState h = state.heroes[i];
            bool sel = h.heroId == selectedHeroId;

            GUI.color = h.IsDown ? Color.gray : (sel ? HeroColor(i) : Color.white);

            string inv = h.inventory.Count > 0 ? $"  [{h.inventory.Count}]" : "";
            string label = $"{(sel ? "▸ " : "  ")}{h.heroId}   ♥{h.willpower}{inv}";

            if (GUILayout.Button(label, btnStyle, GUILayout.Height(26)) && !h.IsDown)
            {
                selectedHeroId = h.heroId;
                RefreshView();
            }
            GUI.color = Color.white;
        }

        GUILayout.EndArea();
    }

    private void DrawActionsColumn(Rect r)
    {
        Fill(r, C_PANEL);
        GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));

        GUI.color = C_TEXT;
        GUILayout.Label("ACTIONS", titleStyle);
        GUI.color = Color.white;

        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;

        if (turns.phase == GamePhase.Day && h != null)
        {
            var here = turns.CreaturesAt(h.currentRegionId);
            foreach (var c in here)
            {
                if (GUILayout.Button($"Attaquer {c.displayName} ({c.willpower})", btnStyle, GUILayout.Height(24)))
                {
                    turns.AttackCreature(c.instanceId);
                    RefreshView();
                }
            }

            foreach (string item in turns.ItemsAt(h.currentRegionId))
            {
                if (GUILayout.Button($"Ramasser {item}", btnStyle, GUILayout.Height(24)))
                {
                    turns.PickUpItem(selectedHeroId, item);
                    RefreshView();
                }
            }

            if (GUILayout.Button("Passer le tour", btnStyle, GUILayout.Height(24)))
            {
                turns.PassHero(selectedHeroId);
                RefreshView();
            }
        }
        else if (turns.phase == GamePhase.Night)
        {
            GUI.color = C_GOLD;
            GUILayout.Label("La nuit tombe...", titleStyle);
            GUI.color = Color.white;

            if (GUILayout.Button("Résoudre la nuit", btnStyle, GUILayout.Height(32)))
            {
                turns.RunNight();
                RefreshView();
            }
        }

        GUILayout.EndArea();
    }

    private void DrawStatusColumn(Rect r)
    {
        Fill(r, C_PANEL);
        GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));

        GUI.color = C_TEXT;
        GUILayout.Label("POSITION", titleStyle);
        GUI.color = Color.white;

        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        if (h != null)
        {
            GUILayout.Label(h.currentRegionId, logStyle);
            GUILayout.Space(4);
            GUILayout.Label($"Cycles {h.cyclesRemaining}  ·  Bonus {h.bonusCyclesLeft}", logStyle);

            if (h.inventory.Count > 0)
            {
                GUILayout.Space(4);
                GUI.color = C_GOLD;
                GUILayout.Label("Sac : " + string.Join(", ", h.inventory), logStyle);
                GUI.color = Color.white;
            }
        }

        GUILayout.EndArea();
    }

    // ---------- DIALOGUES ----------

    private Rect CenterRect(float w, float h)
    {
        float cx = RUST_W + (Screen.width - RUST_W - JOURNAL_W) / 2f;
        return new Rect(cx - w / 2f, (Screen.height - BOTTOM_H) / 2f - h / 2f, w, h);
    }

    private void DrawParticipationDialog()
    {
        var r = CenterRect(380, 170);
        Fill(r, C_VOID);
        Frame(r, C_GOLD);

        GUILayout.BeginArea(new Rect(r.x + 16, r.y + 14, r.width - 32, r.height - 28));
        GUI.color = C_RUST;
        GUILayout.Label($"COMBAT — {turns.combatTarget?.displayName}", titleStyle);
        GUI.color = Color.white;
        GUILayout.Space(6);

        string next = turns.pendingParticipants.FirstOrDefault();
        if (next != null)
        {
            GUILayout.Label($"{next} participe-t-il ?", objStyle);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Combattre", btnStyle, GUILayout.Height(34)))
            { turns.SetParticipation(next, true); RefreshView(); }
            if (GUILayout.Button("Rester en retrait", btnStyle, GUILayout.Height(34)))
            { turns.SetParticipation(next, false); RefreshView(); }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndArea();
    }

    private void DrawCombatDialog()
    {
        var c = turns.activeCombat;
        if (c == null) return;

        var r = CenterRect(430, 250);
        Fill(r, C_VOID);
        Frame(r, C_RUST);

        GUILayout.BeginArea(new Rect(r.x + 16, r.y + 14, r.width - 32, r.height - 28));

        GUI.color = C_RUST;
        GUILayout.Label($"{c.enemy.name}  —  {Mathf.Max(0, c.enemy.willpower)} PV", titleStyle);
        GUI.color = Color.white;
        GUILayout.Space(6);

        foreach (var ch in c.heroes)
        {
            string st = ch.IsDown ? "à terre" : ch.retired ? "retiré" : "au combat";
            GUI.color = ch.IsDown ? Color.gray : C_TEXT;
            GUILayout.Label($"{ch.name}  ♥{ch.willpower}  ·  {ch.cyclesRemaining} cycles  ·  {st}", logStyle);
            GUI.color = Color.white;
        }

        GUILayout.Space(8);

        if (c.status == CombatStatus.AwaitingDecisions)
        {
            string hero = c.pendingDecisions.FirstOrDefault();
            if (hero != null)
            {
                GUI.color = C_GOLD;
                GUILayout.Label($"{hero} n'a plus de Cycle.", objStyle);
                GUI.color = Color.white;

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Puiser (−1 ♥)", btnStyle, GUILayout.Height(32)))
                { turns.CombatUseBonusCycle(hero); RefreshView(); }
                if (GUILayout.Button("Se retirer", btnStyle, GUILayout.Height(32)))
                { turns.CombatRetire(hero); RefreshView(); }
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndArea();
    }

    private void DrawGameOver()
    {
        bool win = turns.endReason == GameEndReason.Victory;
        var r = CenterRect(400, 140);

        Fill(r, C_VOID);
        Frame(r, win ? C_GOLD : C_RUST, 2f);

        GUILayout.BeginArea(new Rect(r.x + 20, r.y + 20, r.width - 40, r.height - 40));
        GUI.color = win ? C_GOLD : C_RUST;
        GUILayout.Label(win ? "CHRONIQUE ACCOMPLIE" : "LA ROUILLE L'EMPORTE", titleStyle);
        GUI.color = Color.white;
        GUILayout.Space(8);
        GUILayout.Label(win
            ? "La Relique rejoint le Cœur. Théra respire encore."
            : $"Défaite — {turns.endReason}", objStyle);
        GUILayout.Space(6);
        GUILayout.Label($"Jour {turns.day}  ·  Rouille {state.rustLevel}/{state.rustLossThreshold}", logStyle);
        GUILayout.EndArea();
    }
}