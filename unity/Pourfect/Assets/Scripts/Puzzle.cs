using System.Collections.Generic;

// Board = tubes + fog state. 'lo[t]' is the index of the lowest VISIBLE ball in tube t.
// Without fog lo is 0 (everything visible). With fog only the top ball starts visible and a
// ball becomes visible once it is exposed on top. Mirrors levelforge/bot.py.
public class Board
{
    public List<List<int>> tubes = new List<List<int>>();
    public int[] lo;

    public Board Clone()
    {
        var b = new Board();
        foreach (var t in tubes) b.tubes.Add(new List<int>(t));
        b.lo = (int[])lo.Clone();
        return b;
    }

    public static Board Parse(string[] src, bool fog)
    {
        var b = new Board();
        foreach (var s in src)
        {
            var t = new List<int>();
            foreach (char ch in s) t.Add(ch - '0');
            b.tubes.Add(t);
        }
        b.lo = new int[b.tubes.Count];
        for (int i = 0; i < b.lo.Length; i++)
            b.lo[i] = fog ? System.Math.Max(b.tubes[i].Count - 1, 0) : 0;
        return b;
    }

    public bool IsHidden(int tube, int slot) { return slot < lo[tube]; }
}

public static class Puzzle
{
    public static void TopRun(List<int> tube, out int colour, out int run)
    {
        if (tube.Count == 0) { colour = -1; run = 0; return; }
        colour = tube[tube.Count - 1];
        run = 1;
        while (run < tube.Count && tube[tube.Count - 1 - run] == colour) run++;
    }

    public static bool CanPour(Board b, int from, int to, int cap)
    {
        if (from == to) return false;
        var a = b.tubes[from];
        var d = b.tubes[to];
        if (a.Count == 0 || d.Count >= cap) return false;
        TopRun(a, out int c, out _);
        return d.Count == 0 || d[d.Count - 1] == c;
    }

    // Returns the number of balls moved.
    public static int Pour(Board b, int from, int to, int cap)
    {
        var a = b.tubes[from];
        var d = b.tubes[to];
        TopRun(a, out int c, out int run);
        int k = System.Math.Min(run, cap - d.Count);
        bool dstWasEmpty = d.Count == 0;
        for (int n = 0; n < k; n++)
        {
            a.RemoveAt(a.Count - 1);
            d.Add(c);
        }
        b.lo[from] = a.Count == 0 ? 0 : System.Math.Min(b.lo[from], a.Count - 1); // expose new top
        if (dstWasEmpty) b.lo[to] = 0;
        return k;
    }

    public static bool IsSolved(Board b, int cap)
    {
        foreach (var t in b.tubes)
        {
            if (t.Count == 0) continue;
            if (!IsDone(t, cap)) return false;
        }
        return true;
    }

    public static bool IsDone(List<int> t, int cap)
    {
        if (t.Count != cap) return false;
        foreach (int x in t) if (x != t[0]) return false;
        return true;
    }
}
