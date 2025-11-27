using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class VillageGenerator
{
    // Settings
    public int villageCount = 10;
    public int minHousesPerVillage = 4;
    public int maxHousesPerVillage = 10;
    public int villageRadius = 12;
    public int houseMinSize = 2;
    public int houseMaxSize = 5;
    public TileBase houseTile;
    public TileBase pathTile;
    public float minLandHeightForVillage = 0.5f;
    public float maxLandHeightForVillage = 0.7f;

    public TileBase specialHouseTile;
    public float specialHouseChance = 0.2f;
    public int specialHouseMinSize = 4;
    public int specialHouseMaxSize = 6;

    private readonly Tilemap tilemap;
    private readonly Func<int, int, float> getElevation; // delegate pour récupérer l'elevation (x,y) -> [0,1]
    private readonly int worldWidth;
    private readonly int worldHeight;
    private readonly int seed;

    public VillageGenerator(Tilemap tilemap,
                           Func<int, int, float> getElevation,
                           int worldWidth,
                           int worldHeight,
                           int seed)
    {
        this.tilemap = tilemap;
        this.getElevation = getElevation;
        this.worldWidth = worldWidth;
        this.worldHeight = worldHeight;
        this.seed = seed;
    }

    public void GenerateVillages()
    {
        Debug.Log("Generating villages (modular)...");
        System.Random rng = new System.Random(seed + 9999);

        var centers = new List<Vector2Int>();
        int attempts = 0;
        int maxAttempts = villageCount * 15;

        while (centers.Count < villageCount && attempts < maxAttempts)
        {
            attempts++;
            int x = rng.Next(0, worldWidth);
            int y = rng.Next(0, worldHeight);

            float h = getElevation(x, y);
            if (h < minLandHeightForVillage || h > maxLandHeightForVillage) continue;

            bool tooClose = false;
            foreach (var c in centers)
                if (Vector2Int.Distance(c, new Vector2Int(x, y)) < villageRadius * 1.5f)
                { tooClose = true; break; }
            if (tooClose) continue;

            var center = new Vector2Int(x, y);
            centers.Add(center);
            CreateVillage(center, rng);
        }
        Debug.Log($"Placed {centers.Count} villages.");
    }

    void CreateVillage(Vector2Int center, System.Random rng)
    {
        int houseCount = rng.Next(minHousesPerVillage, maxHousesPerVillage + 1);
        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
        List<Vector2Int> houseCenters = new List<Vector2Int>();

        occupied.Add(center);

        // 1. Déterminer si une maison spéciale doit être construite et, si oui, laquelle.
        int specialHouseIndex = -1;
        if (specialHouseTile != null && rng.NextDouble() < specialHouseChance)
        {
            // Tirer au sort l'index de la maison qui sera spéciale (entre 0 et houseCount-1)
            specialHouseIndex = rng.Next(0, houseCount);
            Debug.Log($"Village à {center}: Maison spéciale à l'index {specialHouseIndex}");
        }


        // On accumule en batches pour limiter les appels SetTiles
        var batchPositions = new List<Vector3Int>();
        var batchTiles = new List<TileBase>();

        for (int i = 0; i < houseCount; i++)
        {
            
            TileBase currentHouseTile = houseTile;
            int minSize = houseMinSize;
            int maxSize = houseMaxSize;
            int zLayer = 0; // Couche Z par défaut (pour être sous les maisons spéciales)

            if (i == specialHouseIndex)
            {
                currentHouseTile = specialHouseTile;
                minSize = specialHouseMinSize; // Utilisation des bornes spécifiques
                maxSize = specialHouseMaxSize;
                zLayer = 1; // Dessiner la maison spéciale sur une couche Z supérieure (pour être au-dessus des chemins/maisons normales)
            }


            bool placed = false;
            for (int attempt = 0; attempt < 30 && !placed; attempt++)
            {
                // Calcul des coordonnées du centre de la maison (hx, hy) dans le rayon (r)
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float r = (float)(rng.NextDouble() * villageRadius);
                int hx = center.x + Mathf.RoundToInt(Mathf.Cos(angle) * r);
                int hy = center.y + Mathf.RoundToInt(Mathf.Sin(angle) * r);

                // Utiliser les bornes de taille déterminées (minSize, maxSize)
                int w = rng.Next(minSize, maxSize + 1);
                int h = rng.Next(minSize, maxSize + 1);

                int left = hx - w / 2;
                int bottom = hy - h / 2;

                if (left < 1 || bottom < 1 || left + w >= worldWidth - 1 || bottom + h >= worldHeight - 1) continue;

                // Test elevation + pente simple : min/max dans le rect
                bool canBuild = true;
                float minE = 1f, maxE = 0f;
                for (int px = left; px < left + w && canBuild; px++)
                    for (int py = bottom; py < bottom + h && canBuild; py++)
                    {
                        float elev = getElevation(px, py);
                        if (elev < minLandHeightForVillage || elev > maxLandHeightForVillage) { canBuild = false; break; }
                        minE = Mathf.Min(minE, elev);
                        maxE = Mathf.Max(maxE, elev);
                    }

                if (!canBuild) continue;
                // Optionnel : éviter pente trop forte
                if (maxE - minE > 0.12f) continue;

                // Test d'overlap
                bool overlap = false;
                for (int px = left; px < left + w && !overlap; px++)
                    for (int py = bottom; py < bottom + h && !overlap; py++)
                        // On vérifie l'overlap sur la couche Z=0 car les bâtiments normaux et spéciaux partagent cet espace X/Y.
                        if (occupied.Contains(new Vector2Int(px, py))) overlap = true;
                if (overlap) continue;

                // Ajouter au batch
                for (int px = left; px < left + w; px++)
                    for (int py = bottom; py < bottom + h; py++)
                    {
                        // Utiliser la zLayer déterminée (0 ou 1)
                        batchPositions.Add(new Vector3Int(px, py, zLayer));
                        batchTiles.Add(currentHouseTile);
                        // Marquer l'espace X/Y comme occupé, quelle que soit la Z.
                        occupied.Add(new Vector2Int(px, py));
                    }

                houseCenters.Add(new Vector2Int(hx, hy));
                placed = true;
            }
        }

        // Appliquer les maisons en une fois
        if (batchPositions.Count > 0)
            tilemap.SetTiles(batchPositions.ToArray(), batchTiles.ToArray());

        // Carve paths (les chemins sont dessinés à Z=0 par CarvePath)
        foreach (var hc in houseCenters) CarvePath(hc, center);
        for (int i = 0; i < houseCenters.Count - 1; i++) CarvePath(houseCenters[i], houseCenters[i + 1]);
    }

    void CarvePath(Vector2Int from, Vector2Int to)
    {
        int x = from.x;
        int y = from.y;
        // On mélange axe X / Y pour varier (évite lignes trop droites)
        bool doXFirst = ((x + y) % 2 == 0);
        if (doXFirst)
        {
            while (x != to.x) { SetPathTileSafe(new Vector3Int(x, y, 0)); x += (to.x > x) ? 1 : -1; }
            while (y != to.y) { SetPathTileSafe(new Vector3Int(x, y, 0)); y += (to.y > y) ? 1 : -1; }
        }
        else
        {
            while (y != to.y) { SetPathTileSafe(new Vector3Int(x, y, 0)); y += (to.y > y) ? 1 : -1; }
            while (x != to.x) { SetPathTileSafe(new Vector3Int(x, y, 0)); x += (to.x > x) ? 1 : -1; }
        }
        SetPathTileSafe(new Vector3Int(to.x, to.y, 0));
    }

    void SetPathTileSafe(Vector3Int pos)
    {
        if (pos.x < 0 || pos.x >= worldWidth || pos.y < 0 || pos.y >= worldHeight) return;

        pos.z = 0; // S'assurer que le chemin est à Z=0

        TileBase current = tilemap.GetTile(pos);
        if (current == houseTile || current == specialHouseTile) return; // Évite d'écraser n'importe quelle maison par un chemin
        tilemap.SetTile(pos, pathTile);
    }
}
