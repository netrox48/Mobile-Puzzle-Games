using UnityEngine;

public class Tile : MonoBehaviour
{
    public int row;
    public int col;
    public int colorId;

    BoardManager bm;
    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Init(BoardManager board, int r, int c, int id, Sprite sprite)
    {
        bm = board;
        row = r;
        col = c;
        colorId = id;
        SetSprite(sprite);
        gameObject.SetActive(true);
    }

    public void SetSprite(Sprite s)
    {
        sr.sprite = s;
    }

    public void ResetTile()
    {
        row = -1;
        col = -1;
        colorId = -1;
        SetSprite(null);
    }

    void OnMouseDown()
    {
        if (bm != null)
            bm.TryBlast(row, col);
    }
}
