using System;
using UnityEngine;

namespace Deeploration.Player
{
    /// <summary>
    /// Disegnatore puro dell'idrofono su buffer 66x70 (y = 0 in basso, +y davanti).
    /// Nessuna dipendenza da scena o GameObject: provabile in isolamento.
    /// </summary>
    public sealed class HydrophoneRaster
    {
        public const int Width = 66;
        public const int Height = 70;
        public const int CenterX = 32;
        public const int CenterY = 34;

        private readonly float[] _values = new float[Width * Height];

        public void Clear()
        {
            Array.Clear(_values, 0, _values.Length);
        }

        public float GetValue(int x, int y)
        {
            if ((uint)x >= Width || (uint)y >= Height)
                return 0f;
            return _values[y * Width + x];
        }

        public void WritePixels(Color32[] target, Color32 ink)
        {
            if (target == null || target.Length < _values.Length)
                throw new ArgumentException("Target buffer too small.", nameof(target));

            for (int i = 0; i < _values.Length; i++)
            {
                float v = Mathf.Clamp01(_values[i]);
                byte a = (byte)Mathf.RoundToInt(v * 255f);
                target[i] = new Color32(ink.r, ink.g, ink.b, a);
            }
        }

        public static float HexDistance(float x, float y)
        {
            float ay = Mathf.Abs(y);
            float ax = Mathf.Abs(x);
            return Mathf.Max(ay * 1.1547f, ax + ay * 0.57735f);
        }

        public void DrawHex(float px, float py, float r, float v, float width = 0f)
        {
            if (r <= 0f || v <= 0f)
                return;

            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX;
                    float h = HexDistance(dx - px, dy - py);
                    if (h <= r && (width <= 0f || h > r - width))
                    {
                        if (v > _values[row + x])
                            _values[row + x] = v;
                    }
                }
            }
        }

        // Alone vuoto sotto le lucertole: senza, il bordo del rumore ne confonde la sagoma.
        public void ClearHex(int px, int py, float r)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (HexDistance(x - CenterX - px, y - CenterY - py) <= r)
                        _values[y * Width + x] = 0f;
        }

        public void DrawSlit(int px, int py, float v)
        {
            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY - py;
                if (Mathf.Abs(dy) > 4)
                    continue;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX - px;
                    if (Mathf.Abs(dx) <= 1)
                        _values[row + x] = v;
                }
            }
        }

        public void DrawNoise(float r, float v)
        {
            if (r < 7f)
                return;

            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX;
                    if (HexDistance(dx, dy) < r - 2f && ((dx + dy * 2) & 3) == 0)
                    {
                        if (0.3f > _values[row + x])
                            _values[row + x] = 0.3f;
                    }
                }
            }

            DrawHex(0f, 0f, r, v, 2f);
        }

        public void DrawStepWave(float r, float u)
        {
            if (r < 7f)
                return;
            u = Mathf.Clamp01(u);
            DrawHex(0f, 0f, 6.5f + u * Mathf.Max(0f, r - 6.5f), (1f - u) * 0.75f, 2f);
        }

        public void DrawLizard(int px, int py, float v)
        {
            DrawHex(px, py, 6.5f, v);
            DrawSlit(px, py, 0f);
        }

        public void DrawTrail(int px, int py, float v)
        {
            DrawHex(px, py, 5f, v);
        }

        public void DrawBuriedLizard(int px, int py, float u)
        {
            u = Mathf.Repeat(u, 1f);
            float v = 0.55f + 0.45f * (1f - u);
            DrawHex(px, py, 6.5f, v, 2f);
            DrawSlit(px, py, v);
            DrawHex(px, py, 7f + u * 6f, 0.55f * (1f - u), 2f);
        }

        // Un esagono pieno per isopode: tre insieme si leggevano come tre bersagli.
        public void DrawIsopod(int px, int py, float v)
        {
            DrawHex(px, py, 3.5f, v);
        }

        public void DrawLure(int px, int py, float u)
        {
            u = Mathf.Repeat(u, 1f);
            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY - py;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX - px;
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 5 && 1f > _values[row + x])
                        _values[row + x] = 1f;
                }
            }

            DrawHex(px, py, 7f + u * 8f, 0.7f * (1f - u), 2f);
        }

        public void DrawRemoteNoise(int px, int py, float r, float u)
        {
            u = Mathf.Repeat(u, 1f);
            DrawHex(px, py, r, 0.7f, 2f);
            DrawHex(px, py, r * u, 0.6f * (1f - u), 2f);
            DrawHex(px, py, 2f, 1f);
        }

        public void DrawPingWave(float ox, float oy, float u)
        {
            u = Mathf.Clamp01(u);
            float r = 5f + u * 80f;
            float v = 1f - u * 0.7f;
            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX;
                    float h = HexDistance(dx - ox, dy - oy);
                    if (h <= r && h > r - 4f && v > _values[row + x])
                        _values[row + x] = v;
                }
            }
        }

        public void DrawPlayer()
        {
            DrawHex(0f, 0f, 6f, 1f, 2f);
            DrawHex(0f, 0f, 1.5f, 1f);

            // Freccia in alto (+y = davanti)
            for (int y = 0; y < Height; y++)
            {
                int dy = y - CenterY;
                if (dy < 8 || dy > 11)
                    continue;
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int dx = x - CenterX;
                    if (Mathf.Abs(dx) <= 11 - dy)
                        _values[row + x] = 1f;
                }
            }
        }
    }
}
