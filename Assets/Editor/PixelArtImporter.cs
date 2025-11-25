using UnityEngine;
using UnityEditor;

// This script runs automatically whenever you drag a file into Unity
public class PixelArtImporter : AssetPostprocessor
{
    // CHANGE THIS to the exact name of your folder
    const string TARGET_FOLDER_NAME = "Textures";

    void OnPreprocessTexture()
    {
        // Check if the file is inside the specific folder
        if (assetPath.Contains($"/{TARGET_FOLDER_NAME}/"))
        {
            TextureImporter importer = (TextureImporter)assetImporter;

            // 1. Force Point Filter (Crisp pixels)
            importer.filterMode = FilterMode.Point;

            // 2. Set Compression to None (Preserves exact colors)
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // 3. Set Type to Sprite
            importer.textureType = TextureImporterType.Sprite;

            // 4. Optional: Set Pixels Per Unit (PPU)
            // If your tiles are 16x16, set this to 16.
            importer.spritePixelsPerUnit = 16;

            Debug.Log($"Auto-fixed settings for: {assetPath}");
        }
    }
}