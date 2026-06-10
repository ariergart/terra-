using UnityEngine;

[System.Serializable]  // чтобы можно было смотреть в инспекторе
public class Tile
{
    public int type;      // 0 = воздух (пусто), 1 = земля (dirt), 2 = камень (stone), 3 = трава и т.д.
    public int wall;      // фоновая стена (пока 0 = нет)
    public byte liquid;   // 0-255 — сколько жидкости (вода, лава)
    public byte liquidType;

    public Tile(int tileType = 0)
    {
        type = tileType;
        wall = 0;
        liquid = 0;
    }
}