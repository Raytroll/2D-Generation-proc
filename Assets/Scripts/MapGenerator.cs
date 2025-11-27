using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class WorldGenerator : MonoBehaviour
{
    [Header("References")]
    public Tilemap tilemap;

    [Header("Map Settings")]
    public int width = 1024;
    public int height = 1024;
    public int chunkSize = 100;

    [Header("Noise Settings")]
    public float noiseScale = 300f;
    public int octaves = 4;
    [Range(0, 1)] public float persistence = 0.5f;
    public float lacunarity = 2f;

    [Header("Generation Seed")]
    public int seed = 12345;
    public Vector2 offset;

    [Header("Minecraft Palette (Sprites)")]
    public Sprite deepWaterSprite;
    public Sprite waterSprite;
    public Sprite sandSprite;
    public Sprite grassSprite;
    public Sprite forestSprite;
    public Sprite dirtSprite;
    public Sprite stoneSprite;
    public Sprite snowSprite;

    [Header("Biome Colors (For Blending)")]
    public Color deepWaterColor = new Color(0f, 0f, 0.5f, 1f);
    public Color waterColor = new Color(0f, 0.5f, 1f, 1f);
    public Color sandColor = new Color(1f, 0.9f, 0.6f, 1f);
    // LAND BLEND COLORS
    public Color dirtColor = new Color(0.6f, 0.4f, 0.2f, 1f);   // Desert
    public Color grassColor = new Color(0.4f, 0.8f, 0.4f, 1f);  // Plains
    public Color forestColor = new Color(0.1f, 0.5f, 0.1f, 1f); // Forest
    // MOUNTAIN BLEND COLORS
    public Color stoneColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    public Color snowColor = new Color(1f, 1f, 1f, 1f);

    [Header("Village Settings")]
    public int villageCount = 10;
    public int minHousesPerVillage = 4;
    public int maxHousesPerVillage = 10;
    public int villageRadius = 12; // rayon (en tiles) dans lequel on place les maisons
    public int houseMinSize = 2;
    public int houseMaxSize = 5;
    public TileBase houseTile;     // sprite bois / sol maison
    public TileBase pathTile;      // dirt_Path
    [Range(0f, 1f)]
    public float minLandHeightForVillage = 0.5f; // n'accepter que les positions avec height >= seuil
    [Range(0f, 1f)]
    public float maxLandHeightForVillage = 0.7f;   // au-dessus = trop montagneux
   
    [Header("Special House Settings")] // NOUVEAUX CHAMPS
    public TileBase specialHouseTile; // sprite / sol maison en pierre
    [Range(0f, 1f)]
    public float specialHouseChance = 0.2f; // chance que 1 maison par village soit spéciale
    // NOUVEAUX CHAMPS DE TAILLE
    public int specialHouseMinSize = 4; // Par exemple, une maison spéciale plus grande
    public int specialHouseMaxSize = 6;
    // ... (autres paramètres de hauteur)


    private Tile deepWaterTile, waterTile, sandTile, grassTile, forestTile, dirtTile, stoneTile, snowTile;

    void Start()
    {
        CreateTilesFromSprites();
        if (seed == 0) seed = Random.Range(0, 100000);
        StartCoroutine(GenerateMapRoutine());
    }

    void CreateTilesFromSprites()
    {
        // We create empty white tiles to color them later
        deepWaterTile = CreateTile(deepWaterSprite);
        waterTile = CreateTile(waterSprite);
        sandTile = CreateTile(sandSprite);
        grassTile = CreateTile(grassSprite);
        forestTile = CreateTile(forestSprite);
        dirtTile = CreateTile(dirtSprite);
        stoneTile = CreateTile(stoneSprite);
        snowTile = CreateTile(snowSprite);
    }

    Tile CreateTile(Sprite s)
    {
        if (s == null) return null;
        Tile t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = s;
        t.color = Color.white; // Base color white so tinting works
        return t;
    }

    IEnumerator GenerateMapRoutine()
    {
        Debug.Log("Generating Smooth Biomes...");
        float start = Time.realtimeSinceStartup;

        for (int x = 0; x < width; x += chunkSize)
        {
            for (int y = 0; y < height; y += chunkSize)
            {
                GenerateChunk(x, y);
                yield return null;
            }
        }

        // Creation and call of VillageGenerator after the map drawing
        var vg = new VillageGenerator(tilemap, (xx, yy) => GetFractalNoise(xx, yy, seed, noiseScale), width, height, seed);
        vg.villageCount = villageCount;
        vg.minHousesPerVillage = minHousesPerVillage;
        vg.maxHousesPerVillage = maxHousesPerVillage;
        vg.villageRadius = villageRadius;
        vg.houseMinSize = houseMinSize;
        vg.houseMaxSize = houseMaxSize;
        vg.houseTile = houseTile;
        vg.pathTile = pathTile;
        vg.specialHouseTile = specialHouseTile;
        vg.specialHouseChance = specialHouseChance;
        vg.minLandHeightForVillage = minLandHeightForVillage;
        vg.maxLandHeightForVillage = maxLandHeightForVillage;
        vg.specialHouseMinSize = specialHouseMinSize;
        vg.specialHouseMaxSize = specialHouseMaxSize;

        vg.GenerateVillages();

        Debug.Log($"Finished in {Time.realtimeSinceStartup - start}s");
    }

    void GenerateChunk(int startX, int startY)
    {
        int currentChunkWidth = Mathf.Min(chunkSize, width - startX);
        int currentChunkHeight = Mathf.Min(chunkSize, height - startY);

        int totalTiles = currentChunkWidth * currentChunkHeight;
        Vector3Int[] positions = new Vector3Int[totalTiles];
        TileBase[] tiles = new TileBase[totalTiles];
        Color[] colors = new Color[totalTiles]; // New Array for Colors

        int index = 0;

        for (int x = 0; x < currentChunkWidth; x++)
        {
            for (int y = 0; y < currentChunkHeight; y++)
            {
                int worldX = startX + x;
                int worldY = startY + y;

                float elevation = GetFractalNoise(worldX, worldY, seed, noiseScale);
                float moisture = GetFractalNoise(worldX, worldY, seed + 5000, noiseScale);

                // Decide which Texture to use.
                tiles[index] = GetBiomeTile(elevation, moisture);

                // Decide which Color to use.
                colors[index] = GetSmoothColor(elevation, moisture);

                positions[index] = new Vector3Int(worldX, worldY, 0);
                index++;
            }
        }

        // We apply everything in batches
        tilemap.SetTiles(positions, tiles);

        // Unlock the tile colors for painting
        // TileFlags.None allows script control over color
        for (int i = 0; i < totalTiles; i++)
        {
            tilemap.SetTileFlags(positions[i], TileFlags.None);
            tilemap.SetColor(positions[i], colors[i]);
        }

    }

    // COLOR BLENDING
    Color GetSmoothColor(float height, float moisture)
    {
        // WATER
        if (height < 0.3f) return deepWaterColor;
        if (height < 0.45f) return Color.Lerp(deepWaterColor, waterColor, (height - 0.3f) / 0.15f);
        if (height < 0.5f) return sandColor;

        // MOUNTAINS (Blend Stone -> Snow)
        if (height > 0.7f)
        {
            float t = Mathf.InverseLerp(0.7f, 0.85f, height);
            return Color.Lerp(stoneColor, snowColor, t);
        }

        // LAND (Blend Desert -> Grass -> Forest based on Moisture)
        // Normalized moisture mapping:
        // 0.0 - 0.5 : Desert -> Grass
        // 0.5 - 1.0 : Grass -> Forest

        if (moisture < 0.5f)
        {
            // Blend Desert to Grass
            float t = moisture / 0.5f;
            return Color.Lerp(dirtColor, grassColor, t);
        }
        else
        {
            // Blend Grass to Forest
            float t = (moisture - 0.5f) / 0.5f;
            return Color.Lerp(grassColor, forestColor, t);
        }
    }

    float GetFractalNoise(int x, int y, int seed, float scale)
    {
        float amplitude = 1;
        float frequency = 1;
        float noiseHeight = 0;

        for (int i = 0; i < octaves; i++)
        {
            float xCoord = (x + offset.x) / scale * frequency + seed;
            float yCoord = (y + offset.y) / scale * frequency + seed;
            noiseHeight += Mathf.PerlinNoise(xCoord, yCoord) * amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }
        return Mathf.Clamp01(noiseHeight / 1.5f);
    }

    TileBase GetBiomeTile(float height, float moisture)
    {
        // This selects the SPRITE texture
        if (height < 0.3f) return deepWaterTile;
        if (height < 0.45f) return waterTile;
        if (height < 0.5f) return sandTile;
        if (height > 0.8f) return snowTile;
        if (height > 0.7f) return stoneTile;

        if (moisture < 0.3f) return dirtTile;
        else if (moisture < 0.55f) return grassTile;
        else return forestTile;
    }

}