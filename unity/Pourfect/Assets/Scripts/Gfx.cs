using UnityEngine;

// Runtime-generated art: no imported assets needed.
public static class Gfx
{
    public static Texture2D Rounded(Color c, int size = 64, float radius = 20f)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                px[y * size + x] = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(0.5f - d));
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    public static Sprite ToSprite(Texture2D t) { return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width); }

    public static Sprite Circle() { return ToSprite(Rounded(Color.white, 64, 32f)); }
    public static Sprite RoundSquare() { return ToSprite(Rounded(Color.white, 64, 16f)); }

    public static Sprite Square()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color[16];
        for (int i = 0; i < 16; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
    }

    // 10 distinct symbols so colours can be told apart without colour vision.
    public static Sprite Symbol(int id)
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                px[y * N + x] = new Color(1, 1, 1, SymbolInside(id, u, v) ? 1f : 0f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return ToSprite(tex);
    }

    static bool SymbolInside(int id, float u, float v)
    {
        float au = Mathf.Abs(u), av = Mathf.Abs(v), r2 = u * u + v * v;
        switch (id % 10)
        {
            case 0: return r2 < 0.30f;
            case 1: return au < 0.5f && av < 0.5f;
            case 2: return v > -0.5f && v < 0.55f && au < (0.55f - v) * 0.6f;
            case 3: return au + av < 0.65f;
            case 4: return (au < 0.18f && av < 0.6f) || (av < 0.18f && au < 0.6f);
            case 5: return r2 > 0.09f && r2 < 0.36f;
            case 6: return (Mathf.Abs(u - v) < 0.2f || Mathf.Abs(u + v) < 0.2f) && au < 0.6f && av < 0.6f;
            case 7: return v < 0.5f && v > -0.55f && au < (v + 0.55f) * 0.6f;
            case 8: { float m = Mathf.Max(au, av); return m < 0.55f && m > 0.3f; }
            default: return au < 0.6f && (Mathf.Abs(v - 0.3f) < 0.14f || Mathf.Abs(v + 0.3f) < 0.14f);
        }
    }

    public static Texture2D Star()
    {
        const int N = 64;
        var verts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0) ? 0.95f : 0.4f;
            verts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);
                px[y * N + x] = new Color(1, 1, 1, Inside(verts, p) ? 1f : 0f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        return inside;
    }
}
