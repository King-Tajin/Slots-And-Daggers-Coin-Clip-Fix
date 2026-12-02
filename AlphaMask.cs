using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace CoinClipFix
{
    internal class AlphaMask
    {
        private const int MaxSize = 64;

        private static readonly Dictionary<Sprite, AlphaMask> Cache = new Dictionary<Sprite, AlphaMask>();

        private readonly byte[] alpha;
        private readonly int width;
        private readonly int height;
        private readonly float rectWidth;
        private readonly float rectHeight;
        private readonly float pixelsPerUnit;
        private readonly Vector2 pivot;
        private readonly Vector2 offset;

        private AlphaMask(byte[] alpha, int width, int height, float rectWidth, float rectHeight, float pixelsPerUnit, Vector2 pivot, Vector2 offset)
        {
            this.alpha = alpha;
            this.width = width;
            this.height = height;
            this.rectWidth = rectWidth;
            this.rectHeight = rectHeight;
            this.pixelsPerUnit = pixelsPerUnit;
            this.pivot = pivot;
            this.offset = offset;
        }

        internal static AlphaMask Get(Sprite sprite, ManualLogSource log)
        {
            if (Cache.TryGetValue(sprite, out AlphaMask cached))
            {
                return cached;
            }

            AlphaMask mask = null;

            try
            {
                mask = Build(sprite);
            }
            catch (Exception e)
            {
                log.LogWarning("Reading sprite \"" + sprite.name + "\" failed: " + e.Message);
            }

            Cache[sprite] = mask;

            if (mask == null)
            {
                log.LogWarning("Could not read the shape of sprite \"" + sprite.name + "\", using its bounding box instead.");
            }

            return mask;
        }

        internal float Sample(Vector2 local)
        {
            float x = local.x * pixelsPerUnit + pivot.x - offset.x;
            float y = local.y * pixelsPerUnit + pivot.y - offset.y;

            if (x < 0f || y < 0f || x >= rectWidth || y >= rectHeight)
            {
                return 0f;
            }

            int column = Mathf.Min((int)(x / rectWidth * width), width - 1);
            int row = Mathf.Min((int)(y / rectHeight * height), height - 1);
            return alpha[row * width + column] / 255f;
        }

        private static AlphaMask Build(Sprite sprite)
        {
            Texture2D texture = sprite.texture;
            if (texture == null)
            {
                return null;
            }

            Rect rect;
            Vector2 rectOffset;

            try
            {
                rect = sprite.textureRect;
                rectOffset = sprite.textureRectOffset;
            }
            catch (Exception)
            {
                return null;
            }

            if (rect.width < 1f || rect.height < 1f)
            {
                return null;
            }

            int width = Mathf.Clamp(Mathf.RoundToInt(rect.width), 1, MaxSize);
            int height = Mathf.Clamp(Mathf.RoundToInt(rect.height), 1, MaxSize);

            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            Texture2D readable = null;

            try
            {
                Vector2 scale = new Vector2(rect.width / texture.width, rect.height / texture.height);
                Vector2 uvOffset = new Vector2(rect.x / texture.width, rect.y / texture.height);
                Graphics.Blit(texture, target, scale, uvOffset);

                RenderTexture.active = target;
                readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                Color32[] pixels = readable.GetPixels32();
                byte[] alpha = new byte[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    alpha[i] = pixels[i].a;
                }

                return new AlphaMask(alpha, width, height, rect.width, rect.height, sprite.pixelsPerUnit, sprite.pivot, rectOffset);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);

                if (readable != null)
                {
                    UnityEngine.Object.Destroy(readable);
                }
            }
        }
    }
}
