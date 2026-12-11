using UnityEngine;
using UnityEditor;
using System.IO;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Generates stylized background textures for the battle UI bottom panel.
    /// Creates visible but subtle patterns that match each chapter's theme.
    /// </summary>
    public static class GenerateUIBackgrounds
    {
        private const string OutputPath = "Assets/Sprites/UIBackgrounds/";

        [MenuItem("Tools/Orasyon/Generate Styled UI Backgrounds")]
        public static void Generate()
        {
            Directory.CreateDirectory(OutputPath.TrimEnd('/'));

            // Chapter 1: Earthy grass/ground pattern with diagonal streaks
            GenerateEarthPattern("Chapter1_Ground.png");

            // Chapter 2: Wood grain with knots
            GenerateWoodPattern("Chapter2_Bark.png");

            // Chapter 3: Stone brick pattern
            GenerateBrickPattern("Chapter3_Stone.png");

            // Chapter 4: Roof tiles pattern
            GenerateTilePattern("Chapter4_Tiles.png");

            // Chapter 5: Water waves pattern
            GenerateWavePattern("Chapter5_Water.png");

            AssetDatabase.Refresh();
            Debug.Log("[GenerateUIBackgrounds] Created 5 styled background textures in " + OutputPath);
        }

        private static void GenerateEarthPattern(string filename)
        {
            int width = 512, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            // Warm brown base with organic variations
            var baseColor = new Color(0.35f, 0.25f, 0.15f); // Dark brown
            var highlightColor = new Color(0.55f, 0.42f, 0.28f); // Light brown
            var accentColor = new Color(0.25f, 0.32f, 0.18f); // Earthy green

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Organic noise base
                    float noise1 = Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                    float noise2 = Mathf.PerlinNoise(x * 0.05f + 100, y * 0.05f + 100);
                    
                    // Diagonal streaks (grass blades)
                    float diagonal = Mathf.Sin((x + y * 0.5f) * 0.15f) * 0.5f + 0.5f;
                    
                    // Combine
                    float blend = noise1 * 0.6f + noise2 * 0.3f + diagonal * 0.1f;
                    
                    Color pixel = Color.Lerp(baseColor, highlightColor, blend);
                    
                    // Add random green accents
                    if (noise2 > 0.7f)
                    {
                        pixel = Color.Lerp(pixel, accentColor, 0.3f);
                    }
                    
                    tex.SetPixel(x, y, pixel);
                }
            }

            SaveTexture(tex, filename);
        }

        private static void GenerateWoodPattern(string filename)
        {
            int width = 512, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            var darkWood = new Color(0.28f, 0.18f, 0.10f);
            var lightWood = new Color(0.48f, 0.32f, 0.20f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Vertical wood grain
                    float grain = Mathf.Sin(x * 0.3f + Mathf.PerlinNoise(x * 0.01f, y * 0.1f) * 20f) * 0.5f + 0.5f;
                    
                    // Wood rings (knots)
                    float knotX = x - 256f;
                    float knotY = y - 256f;
                    float distToKnot = Mathf.Sqrt(knotX * knotX + knotY * knotY);
                    float ring = Mathf.Sin(distToKnot * 0.15f) * 0.3f + 0.7f;
                    
                    // Noise variation
                    float noise = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                    
                    float blend = grain * 0.5f + ring * 0.3f + noise * 0.2f;
                    Color pixel = Color.Lerp(darkWood, lightWood, blend);
                    
                    tex.SetPixel(x, y, pixel);
                }
            }

            SaveTexture(tex, filename);
        }

        private static void GenerateBrickPattern(string filename)
        {
            int width = 512, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            var stoneBase = new Color(0.45f, 0.45f, 0.48f);
            var stoneLight = new Color(0.60f, 0.60f, 0.62f);
            var mortar = new Color(0.30f, 0.28f, 0.26f);

            int brickWidth = 100;
            int brickHeight = 50;
            int mortarSize = 6;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Offset every other row
                    int row = y / brickHeight;
                    int offsetX = (row % 2) * (brickWidth / 2);
                    int brickX = (x + offsetX) % brickWidth;
                    int brickY = y % brickHeight;
                    
                    // Mortar lines
                    bool isMortar = brickX < mortarSize || brickY < mortarSize;
                    
                    if (isMortar)
                    {
                        tex.SetPixel(x, y, mortar);
                    }
                    else
                    {
                        // Stone texture with noise
                        float noise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                        Color pixel = Color.Lerp(stoneBase, stoneLight, noise);
                        tex.SetPixel(x, y, pixel);
                    }
                }
            }

            SaveTexture(tex, filename);
        }

        private static void GenerateTilePattern(string filename)
        {
            int width = 512, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            var tileBase = new Color(0.55f, 0.35f, 0.25f); // Terracotta
            var tileLight = new Color(0.70f, 0.48f, 0.35f);
            var tileDark = new Color(0.40f, 0.25f, 0.18f);

            int tileWidth = 80;
            int tileHeight = 40;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Offset every other row
                    int row = y / tileHeight;
                    int offsetX = (row % 2) * (tileWidth / 2);
                    int tileX = (x + offsetX) % tileWidth;
                    int tileY = y % tileHeight;
                    
                    // Rounded tile shape
                    float centerX = tileWidth / 2f;
                    float centerY = tileHeight / 2f;
                    float distX = Mathf.Abs(tileX - centerX) / centerX;
                    float distY = Mathf.Abs(tileY - centerY) / centerY;
                    
                    // Curved tile edge
                    float curve = 1f - Mathf.Pow(distY, 2f);
                    float shading = Mathf.Lerp(0.3f, 1f, curve);
                    
                    // Add texture
                    float noise = Mathf.PerlinNoise(x * 0.04f, y * 0.04f);
                    
                    Color pixel = Color.Lerp(tileDark, tileLight, shading * noise);
                    
                    // Tile gaps
                    if (tileX < 3 || tileY < 3)
                    {
                        pixel = tileDark * 0.5f;
                    }
                    
                    tex.SetPixel(x, y, pixel);
                }
            }

            SaveTexture(tex, filename);
        }

        private static void GenerateWavePattern(string filename)
        {
            int width = 512, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            var waterDark = new Color(0.15f, 0.25f, 0.40f);
            var waterBase = new Color(0.25f, 0.40f, 0.60f);
            var waterLight = new Color(0.40f, 0.55f, 0.75f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Horizontal waves
                    float wave1 = Mathf.Sin(y * 0.08f + x * 0.02f) * 0.5f + 0.5f;
                    float wave2 = Mathf.Sin(y * 0.15f - x * 0.03f + 50f) * 0.3f + 0.7f;
                    
                    // Ripple effect
                    float ripple = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                    
                    float blend = wave1 * 0.4f + wave2 * 0.4f + ripple * 0.2f;
                    
                    Color pixel = Color.Lerp(waterDark, waterLight, blend);
                    
                    // Add sparkle highlights
                    if (ripple > 0.75f && wave1 > 0.7f)
                    {
                        pixel = Color.Lerp(pixel, waterLight, 0.5f);
                    }
                    
                    tex.SetPixel(x, y, pixel);
                }
            }

            SaveTexture(tex, filename);
        }

        private static void SaveTexture(Texture2D tex, string filename)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = OutputPath + filename;
            File.WriteAllBytes(path, bytes);
            Debug.Log($"[GenerateUIBackgrounds] Saved {filename} ({bytes.Length / 1024}KB)");
            Object.DestroyImmediate(tex);
        }
    }
}
