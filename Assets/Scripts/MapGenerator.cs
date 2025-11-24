using UnityEngine;
using UnityEngine.Tilemaps;

public class MapGenerator : MonoBehaviour {
    public Tilemap tilemap;
    public TileBase waterTile;
    public TileBase grassTile;

    int[,] mapData = {
        { 1, 1, 1, 1, 1 },
        { 1, 0, 0, 0, 1 },
        { 1, 0, 1, 0, 1 }, // 0 = Grass, 1 = Water
        { 1, 0, 0, 0, 1 },
        { 1, 1, 1, 1, 1 }
    };

    void Start() {
        PopulateMap();
    }
        
    void PopulateMap() {
        // Iterate through rows (y) and columns (x)
        for (int x = 0; x < mapData.GetLength(0); x++) {
            for (int y = 0; y < mapData.GetLength(1); y++) {
                int tileType = mapData[x, y];
                TileBase tileToPlace = (tileType == 1) ? waterTile : grassTile;
                tilemap.SetTile(new Vector3Int(x, y, 0), tileToPlace);
            }
        }
    }
}