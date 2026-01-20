using System.Collections.Generic;
using UnityEngine;

public class BoardManager : MonoBehaviour
{
    [Header("Board")]
    public int rows = 10;
    public int cols = 110;
    public int colorCount = 6;

    [Header("Icon thresholds")]
    public int A = 4;
    public int B = 7;
    public int C = 9;

    [Header("Cell Size")]
    public float cellSizeX = 2.6f;
    public float cellSizeY = 2.6f;

    [Header("Prefab")]
    public Tile tilePrefab;

    [Header("Sprites (0=Default, 1=A, 2=B, 3=C)")]
    public Sprite[] Blue;
    public Sprite[] Green;
    public Sprite[] Pink;
    public Sprite[] Purple;
    public Sprite[] Red;
    public Sprite[] Yellow;

    [Header("Pooling")]
    public int initialPoolSize = 150;

    [Header("Camera (optional)")]
    public bool autoFitCamera = true;
    public float camPadding = 1.5f;

    Tile[,] grid;
    Queue<Tile> tilePool = new Queue<Tile>();

    void Start()
    {
        InitPool();
        CreateBoard();
        UpdateAllGroupIcons();

        if (autoFitCamera)
            FitCamera();

        if (IsDeadlocked())
            SolveDeadlockGuaranteed();
    }

    void InitPool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            Tile t = Instantiate(tilePrefab, transform);
            t.gameObject.SetActive(false);
            tilePool.Enqueue(t);
        }
    }

    Tile GetTile(Vector3 pos)
    {
        Tile t = tilePool.Count > 0
            ? tilePool.Dequeue()
            : Instantiate(tilePrefab, transform);

        t.transform.position = pos;
        t.gameObject.SetActive(true);
        return t;
    }

    void ReturnTile(Tile t)
    {
        t.ResetTile();
        t.gameObject.SetActive(false);
        tilePool.Enqueue(t);
    }


    void CreateBoard()
    {
        grid = new Tile[rows, cols];

        float startX = -(cols - 1) * cellSizeX * 0.5f;
        float startY = (rows - 1) * cellSizeY * 0.5f;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int id = Random.Range(0, colorCount);

                Vector3 pos = new Vector3(
                    startX + c * cellSizeX,
                    startY - r * cellSizeY,
                    0f
                );

                Tile t = GetTile(pos);
                t.Init(this, r, c, id, GetSprite(id, 0));
                grid[r, c] = t;
            }
        }
    }

    public void TryBlast(int r, int c)
    {
        if (!InBounds(r, c)) return;
        if (grid[r, c] == null) return;

        List<Tile> group = CollectGroup(r, c);
        if (group.Count < 2) return;

        foreach (Tile t in group)
        {
            grid[t.row, t.col] = null;
            ReturnTile(t);
        }

        CollapseAndRefill();
        UpdateAllGroupIcons();

        if (IsDeadlocked())
            SolveDeadlockGuaranteed();

    }

    void CollapseAndRefill()
    {
        float startX = -(cols - 1) * cellSizeX * 0.5f;
        float startY = (rows - 1) * cellSizeY * 0.5f;

        for (int c = 0; c < cols; c++)
        {
            int writeRow = rows - 1;

            for (int r = rows - 1; r >= 0; r--)
            {
                if (grid[r, c] != null)
                {
                    Tile t = grid[r, c];
                    grid[r, c] = null;

                    grid[writeRow, c] = t;
                    t.row = writeRow;
                    t.col = c;

                    t.transform.position = new Vector3(
                        startX + c * cellSizeX,
                        startY - writeRow * cellSizeY,
                        0f
                    );

                    writeRow--;
                }
            }

            for (int r = writeRow; r >= 0; r--)
            {
                int id = Random.Range(0, colorCount);

                Vector3 spawnPos = new Vector3(
                    startX + c * cellSizeX,
                    startY + cellSizeY * 2f,
                    0f
                );

                Tile t = GetTile(spawnPos);
                t.Init(this, r, c, id, GetSprite(id, 0));

                t.transform.position = new Vector3(
                    startX + c * cellSizeX,
                    startY - r * cellSizeY,
                    0f
                );

                grid[r, c] = t;
            }
        }
    }

    void UpdateAllGroupIcons()
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (grid[r, c] != null)
                    grid[r, c].SetSprite(GetSprite(grid[r, c].colorId, 0));

        bool[,] visited = new bool[rows, cols];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (visited[r, c] || grid[r, c] == null) continue;

                List<Tile> group = CollectGroup(r, c, visited);
                int tier = TierFromGroupSize(group.Count);

                if (tier == 0) continue;

                foreach (Tile t in group)
                    t.SetSprite(GetSprite(t.colorId, tier));
            }
        }
    }

    int TierFromGroupSize(int size)
    {
        if (size > C) return 3;
        if (size > B) return 2;
        if (size > A) return 1;
        return 0;
    }

    bool IsDeadlocked()
    {
        bool[,] visited = new bool[rows, cols];

        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (!visited[r, c] && grid[r, c] != null)
                    if (CollectGroup(r, c, visited).Count >= 2)
                        return false;

        return true;
    }

    void SolveDeadlockGuaranteed()
    {

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols - 1; c++)
            {
                if (grid[r, c] == null || grid[r, c + 1] == null)
                    continue;

                int id = grid[r, c].colorId;

                grid[r, c + 1].colorId = id;
                grid[r, c + 1].SetSprite(GetSprite(id, 0));

                UpdateAllGroupIcons();
                return;
            }
        }
    }

    Sprite GetSprite(int id, int tier)
    {
        Sprite[] arr = id switch
        {
            0 => Blue,
            1 => Green,
            2 => Pink,
            3 => Purple,
            4 => Red,
            5 => Yellow,
            _ => null
        };

        if (arr == null || arr.Length == 0) return null;
        return arr[Mathf.Clamp(tier, 0, arr.Length - 1)];
    }

    List<Tile> CollectGroup(int sr, int sc)
    {
        bool[,] visited = new bool[rows, cols];
        return CollectGroup(sr, sc, visited);
    }

    List<Tile> CollectGroup(int sr, int sc, bool[,] visited)
    {
        List<Tile> group = new List<Tile>();
        if (!InBounds(sr, sc)) return group;

        int id = grid[sr, sc].colorId;
        Queue<(int r, int c)> q = new Queue<(int, int)>();

        q.Enqueue((sr, sc));
        visited[sr, sc] = true;

        while (q.Count > 0)
        {
            var (r, c) = q.Dequeue();
            Tile t = grid[r, c];
            if (t == null || t.colorId != id) continue;

            group.Add(t);

            Try(r + 1, c);
            Try(r - 1, c);
            Try(r, c + 1);
            Try(r, c - 1);
        }

        return group;

        void Try(int r, int c)
        {
            if (!InBounds(r, c)) return;
            if (visited[r, c]) return;
            if (grid[r, c] == null) return;
            if (grid[r, c].colorId != id) return;

            visited[r, c] = true;
            q.Enqueue((r, c));
        }
    }

    bool InBounds(int r, int c)
        => r >= 0 && r < rows && c >= 0 && c < cols;

    void FitCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        cam.orthographic = true;

        float w = cols * cellSizeX;
        float h = rows * cellSizeY;
        float aspect = (float)Screen.width / Screen.height;

        cam.orthographicSize = Mathf.Max(h * 0.5f, (w * 0.5f) / aspect) + camPadding;
        cam.transform.position = new Vector3(0f, 0f, -10f);
    }
}
