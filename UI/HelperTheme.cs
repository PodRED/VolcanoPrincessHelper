using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal sealed class HelperTheme : IDisposable
    {
        internal static readonly Color Ink = new Color32(63, 34, 22, 255);
        internal static readonly Color Cream = new Color32(255, 236, 190, 255);
        internal readonly Sprite Frame, Paper, Button, Well, Wood;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly HelperConfig options;
        private Font font;
        private bool native;

        internal HelperTheme(HelperConfig config)
        {
            options = config;
            Frame = Carve(18, 0x391e16, 0x5b3423, 0xd19956, 0xffdf91, 0x99582d, 0x70422c, 0x542d1a, 0xc69252, 0x633820, 0xf0cd94);
            Paper = Carve(8, 0x9d6039, 0xfbe2ab, 0xe5b579, 0xf7dba8);
            Button = Carve(9, 0x542d1b, 0xb16e3e, 0xffdf98, 0xca8a50, 0xf0b779);
            Well = Carve(5, 0x714028, 0xb77b49, 0xffeac5);
            Wood = Carve(10, 0x4c2918, 0xe6ae61, 0x6e3921, 0x603621);
        }

        // Nine-sliced, clipped corners and narrow alternating bevels stay crisp at any size.
        private Sprite Carve(int corner, params int[] palette)
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            var grain = new System.Random(113);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int dx = Math.Min(x, n - 1 - x), dy = Math.Min(y, n - 1 - y);
                int d = Math.Min(Math.Min(dx, dy), (int)Math.Floor((dx + dy - corner) * .707));
                if (d < 0) continue;
                int rgb = palette[Math.Min(d, palette.Length - 1)];
                int light = grain.Next(-3, 4) + (y - 32) / 4;
                if (dy < 5 && y < 32) light -= 13;
                byte Tone(int c) => (byte)Mathf.Clamp((c & 255) + light, 0, 255);
                pixels[y * n + x] = new Color32(Tone(rgb >> 16), Tone(rgb >> 8), Tone(rgb), 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            int b = corner + 5;
            var sprite = Sprite.Create(texture, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * b);
            owned.Add(sprite);
            owned.Add(texture);
            return sprite;
        }

        internal Font Font
        {
            get
            {
                if (font != null && native == options.Native.Value) return font;
                native = options.Native.Value;
                if (native)
                {
                    foreach (var text in UiSys.Instan.GetComponentsInChildren<Text>(true))
                        if (text.font != null && text.font.dynamic && text.font.HasCharacter('A')) return font = text.font;
                }
                return font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        internal Sprite Asset(string path)
        {
            if (!options.Native.Value || string.IsNullOrEmpty(path)) return null;
            if (!sprites.TryGetValue(path, out var sprite) || (!ReferenceEquals(sprite, null) && sprite == null))
            {
                sprite = Resources.Load<Sprite>("Img/" + path);
                sprites[path] = sprite;
                if (!sprite) Plugin.Instance.LogWarning("No game sprite for " + path + "; using fallback.");
            }
            return sprite;
        }

        public void Dispose()
        {
            foreach (var obj in owned) UnityEngine.Object.Destroy(obj);
        }
    }
}