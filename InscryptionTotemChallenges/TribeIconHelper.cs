using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionAPI.Card;
using UnityEngine;

namespace TotemChallenges
{
    internal static class TribeIconHelper
    {
        private const int IconSize = 49;
        private const int Padding = 2;

        public static Texture2D CreateIcon(Tribe tribe)
        {
            if (tribe == Tribe.Squirrel)
            {
                Texture2D squirrelSource = LoadSquirrelIcon();

                try
                {
                    return Normalize(
                        squirrelSource,
                        new Rect(
                            0,
                            0,
                            squirrelSource.width,
                            squirrelSource.height));
                }
                finally
                {
                    UnityEngine.Object.Destroy(squirrelSource);
                }
            }

            Sprite source = GetSourceSprite(tribe);

            if (source == null)
            {
                Plugin.Log.LogWarning(
                    $"No source sprite for {tribe}; using default tribe icon.");

                Texture2D fallback = LoadEmbeddedTexture("default_tribe.png");

                try
                {
                    return Normalize(
                        fallback,
                        new Rect(0, 0, fallback.width, fallback.height));
                }
                finally
                {
                    UnityEngine.Object.Destroy(fallback);
                }
            }

            return Normalize(source.texture, source.rect);
        }

        private static Sprite GetSourceSprite(Tribe tribe)
        {
            if (TribeManager.IsCustomTribe(tribe))
                return TribeManager.GetCustomTribeInfo(tribe)?.icon;

            return ResourceBank.Get<Sprite>("Art/Cards/TribeIcons/tribeicon_" + tribe.ToString().ToLowerInvariant());
        }

        private static Texture2D Normalize(
            Texture2D source,
            Rect sourceRect)
        {
            Texture2D readable = MakeReadable(source);

            int x = Mathf.RoundToInt(sourceRect.x);
            int y = Mathf.RoundToInt(sourceRect.y);
            int sourceWidth = Mathf.RoundToInt(sourceRect.width);
            int sourceHeight = Mathf.RoundToInt(sourceRect.height);

            int maxDimension = IconSize - Padding * 2;

            float scale = Mathf.Min(
                maxDimension / (float)sourceWidth,
                maxDimension / (float)sourceHeight);

            int targetWidth = Mathf.Max(
                1, Mathf.RoundToInt(sourceWidth * scale));

            int targetHeight = Mathf.Max(
                1, Mathf.RoundToInt(sourceHeight * scale));

            var result = new Texture2D(
                IconSize, IconSize,
                TextureFormat.RGBA32, false);

            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;

            var output = new Color32[IconSize * IconSize];

            Color32[] input = readable.GetPixels32();

            int offsetX = (IconSize - targetWidth) / 2;
            int offsetY = (IconSize - targetHeight) / 2;

            for (int dy = 0; dy < targetHeight; dy++)
            {
                int sy = y + Mathf.Min(
                    sourceHeight - 1,
                    (int)((dy + 0.5f) * sourceHeight / targetHeight));

                for (int dx = 0; dx < targetWidth; dx++)
                {
                    int sx = x + Mathf.Min(
                        sourceWidth - 1,
                        (int)((dx + 0.5f) * sourceWidth / targetWidth));

                    Color32 sourcePixel =
                        input[sy * readable.width + sx];

                    output[(offsetY + dy) * IconSize + offsetX + dx] =
                        new Color32(
                            255,
                            255,
                            255,
                            sourcePixel.a);
                }
            }

            result.SetPixels32(output);
            result.Apply();

            UnityEngine.Object.Destroy(readable);

            return result;
        }

        private static Texture2D MakeReadable(Texture2D source)
        {
            RenderTexture rt = RenderTexture.GetTemporary(
                source.width,
                source.height,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default);

            RenderTexture previous = RenderTexture.active;
            Texture2D readable = null;

            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;

                readable = new Texture2D(
                    source.width,
                    source.height,
                    TextureFormat.RGBA32,
                    false);

                readable.ReadPixels(
                    new Rect(0, 0, source.width, source.height),
                    0, 0);

                readable.Apply();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }

            return readable;
        }

        private static Texture2D LoadSquirrelIcon()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            string resource = assembly.GetManifestResourceNames()
                .FirstOrDefault(r =>
                    r.EndsWith(
                        "squirrel_tribe.png",
                        StringComparison.OrdinalIgnoreCase));

            if (resource == null)
                throw new FileNotFoundException(
                    "Embedded Squirrel icon was not found.");

            using (Stream stream =
                   assembly.GetManifestResourceStream(resource))
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);

                var texture = new Texture2D(
                    2, 2, TextureFormat.RGBA32, false);

                ImageConversion.LoadImage(
                    texture, memory.ToArray());

                texture.filterMode = FilterMode.Point;
                texture.name = "squirrel_tribe";

                return texture;
            }
        }

        public static Texture2D CreateActivatedIcon(Tribe tribe)
        {
            string tribeName;

            if (TribeManager.IsCustomTribe(tribe))
            {
                tribeName = TribeManager.GetCustomTribeInfo(tribe)?.name
                    ?? tribe.ToString();
            }
            else
            {
                tribeName = tribe.ToString();
            }

            string fileName =
                $"ascensionicon_activated_{tribeName.ToLowerInvariant()}_totem.png";

            Sprite source = null;

            if (tribe != Tribe.Squirrel)
            {
                source = GetSourceSprite(tribe);

                if (source == null)
                {
                    return CreateFallbackActivatedIcon(
                        tribe,
                        "No source sprite available");
                }
            }

            Texture2D overlay;

            try
            {
                overlay = LoadEmbeddedTexture(fileName);
            }
            catch (FileNotFoundException)
            {
                return CreateFallbackActivatedIcon(
                    tribe,
                    $"No activated overlay found ({fileName})");
            }

            try
            {
                // Squirrel has no ResourceBank sprite.
                if (tribe == Tribe.Squirrel)
                {
                    return Normalize(
                        overlay,
                        new Rect(0, 0, overlay.width, overlay.height));
                }

                Texture2D aligned = AlignOverlayToSprite(overlay, source);

                try
                {
                    return Normalize(
                        aligned,
                        new Rect(0, 0, aligned.width, aligned.height));
                }
                finally
                {
                    UnityEngine.Object.Destroy(aligned);
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(overlay);
            }
        }

        private static Texture2D CreateFallbackActivatedIcon(Tribe tribe, string reason)
        {
            Plugin.Log.LogWarning(
                $"[TotemIcons] {reason} for {tribe}; " +
                "using default activated icon.");

            Texture2D fallback = LoadEmbeddedTexture(
                "ascensionicon_activated_default_totem.png");

            try
            {
                return Normalize(
                    fallback,
                    new Rect(0, 0, fallback.width, fallback.height));
            }
            finally
            {
                UnityEngine.Object.Destroy(fallback);
            }
        }


        private static Texture2D AlignOverlayToSprite(
    Texture2D overlay,
    Sprite sprite)
        {
            int canvasWidth = sprite.texture.width;
            int canvasHeight = sprite.texture.height;

            // Already matches the original texture dimensions.
            // This is the expected case for Bundle of Totems.
            if (overlay.width == canvasWidth &&
                overlay.height == canvasHeight)
            {
                return CloneTexture(overlay);
            }

            // Otherwise, the overlay should match the trimmed sprite region.
            int expectedWidth =
                Mathf.RoundToInt(sprite.textureRect.width);

            int expectedHeight =
                Mathf.RoundToInt(sprite.textureRect.height);

            if (overlay.width != expectedWidth ||
                overlay.height != expectedHeight)
            {
                throw new InvalidOperationException(
                    $"Activated overlay for {sprite.name} has dimensions " +
                    $"{overlay.width}x{overlay.height}; expected either " +
                    $"{canvasWidth}x{canvasHeight} or " +
                    $"{expectedWidth}x{expectedHeight}.");
            }

            int offsetX =
                Mathf.RoundToInt(sprite.textureRectOffset.x);

            int offsetY =
                Mathf.RoundToInt(sprite.textureRectOffset.y);

            if (offsetX < 0 ||
                offsetY < 0 ||
                offsetX + overlay.width > canvasWidth ||
                offsetY + overlay.height > canvasHeight)
            {
                throw new InvalidOperationException(
                    $"Activated overlay for {sprite.name} exceeds " +
                    "the original sprite canvas.");
            }

            var result = new Texture2D(
                canvasWidth,
                canvasHeight,
                TextureFormat.RGBA32,
                false);

            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels =
                new Color32[canvasWidth * canvasHeight];

            Color32[] overlayPixels = overlay.GetPixels32();

            for (int y = 0; y < overlay.height; y++)
            {
                for (int x = 0; x < overlay.width; x++)
                {
                    pixels[
                        (offsetY + y) * canvasWidth + offsetX + x
                    ] = overlayPixels[y * overlay.width + x];
                }
            }

            result.SetPixels32(pixels);
            result.Apply();

            return result;
        }

        private static Texture2D CloneTexture(Texture2D source)
        {
            var result = new Texture2D(
                source.width,
                source.height,
                TextureFormat.RGBA32,
                false);

            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;
            result.SetPixels32(source.GetPixels32());
            result.Apply();

            return result;
        }

        private static Texture2D LoadEmbeddedTexture(string fileName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            string resource = assembly.GetManifestResourceNames()
                .FirstOrDefault(r =>
                    r.EndsWith(
                        fileName,
                        StringComparison.OrdinalIgnoreCase));

            if (resource == null)
                throw new FileNotFoundException($"Embedded resource not found: {fileName}");

            using (Stream stream =
                   assembly.GetManifestResourceStream(resource))
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);

                var texture = new Texture2D(
                    2, 2, TextureFormat.RGBA32, false);

                ImageConversion.LoadImage(texture, memory.ToArray());
                texture.filterMode = FilterMode.Point;
                texture.name = fileName;

                return texture;
            }
        }
    }
}