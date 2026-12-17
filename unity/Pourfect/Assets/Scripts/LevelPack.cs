using System;

// Matches Assets/Resources/levels_unity.json (written by levelforge/unity_export.py).
// JsonUtility can't read nested arrays, so each tube is a digit string, bottom -> top.
[Serializable]
public class LevelDef
{
    public int id;
    public int par;                 // optimal move count from the A* solver (perfect information)
    public int fog;                 // 1 = hidden balls until exposed
    public int slack;               // extra moves allowed for 3 stars (fog levels can't be played perfectly)
    public float difficulty;        // 0-100 heuristic score
    public string[] tubes;
    public int[] solution;          // flat [from, to, from, to, ...]
}

[Serializable]
public class LevelPack
{
    public int capacity;
    public LevelDef[] levels;
}
