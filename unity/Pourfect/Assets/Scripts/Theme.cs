using UnityEngine;

public class Theme
{
    public string name;
    public Color bg, wall, panel, button, accent, text, hiddenBall, hiddenDot;
    public Color[] palette;
    public bool squareBalls;

    static Color C(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }
    static Color[] P(params string[] h)
    {
        var r = new Color[h.Length];
        for (int i = 0; i < h.Length; i++) r[i] = C(h[i]);
        return r;
    }

    public static readonly Theme[] All =
    {
        new Theme {
            name = "Night", bg = C("#14161f"), wall = C("#3a4054"), panel = C("#1f2330"), button = C("#2c3246"),
            accent = C("#ffd166"), text = C("#eef0f7"), hiddenBall = C("#2a3042"), hiddenDot = C("#4a5470"),
            palette = P("#ef4444","#3b82f6","#22c55e","#f59e0b","#a855f7","#14b8a6","#ec4899","#94a3b8","#f97316","#84cc16"),
            squareBalls = false },
        new Theme {
            name = "Candy", bg = C("#fff1f5"), wall = C("#d6a7bd"), panel = C("#ffffff"), button = C("#ffe0ea"),
            accent = C("#e64980"), text = C("#3b2a33"), hiddenBall = C("#e9d5de"), hiddenDot = C("#c9a6b7"),
            palette = P("#ff6b6b","#4dabf7","#51cf66","#fcc419","#cc5de8","#20c997","#f783ac","#868e96","#ff922b","#94d82d"),
            squareBalls = true },
        new Theme {
            name = "Neon", bg = C("#0d0221"), wall = C("#5a189a"), panel = C("#1a0b3a"), button = C("#2b1260"),
            accent = C("#41ead4"), text = C("#f4eaff"), hiddenBall = C("#24104a"), hiddenDot = C("#5a3a96"),
            palette = P("#ff206e","#41ead4","#fbff12","#9d4edd","#ff7b00","#00b4d8","#80ed99","#ffffff","#f15bb5","#3a86ff"),
            squareBalls = false },
    };
}
