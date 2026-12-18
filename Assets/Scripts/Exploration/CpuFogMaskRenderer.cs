using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// P0 CPU renderer. It changes only the visual texture, while ExplorationGrid stays authoritative.
    /// A later GPU renderer can implement IFogMaskRenderer without changing gameplay or saves.
    /// </summary>
    public sealed class CpuFogMaskRenderer : IFogMaskRenderer
    {
        private struct Transition
        {
            public int Index;
            public float StartTime;
        }

        private readonly List<Transition> transitions = new List<Transition>(256);
        private bool[] queued;
        private byte[] visualBytes;
        private Color32[] fallbackPixels;
        private TextureFormat format;
        private ExplorationMapConfig config;
        private Texture2D texture;
        private float elapsed;
        private float duration;
        private bool initialized;

        public Texture Mask => texture;
        public Texture2D Texture => texture;
        public float TransitionDuration
        {
            get => duration;
            set => duration = Mathf.Max(0f, value);
        }

        public CpuFogMaskRenderer(float transitionDuration = 0.3f)
        {
            duration = Mathf.Max(0f, transitionDuration);
        }

        public void Initialize(ExplorationMapConfig mapConfig)
        {
            if (mapConfig == null)
                throw new ArgumentNullException(nameof(mapConfig));

            mapConfig.Validate();
            DisposeTexture();
            config = mapConfig;
            format = SystemInfo.SupportsTextureFormat(TextureFormat.R8)
                ? TextureFormat.R8
                : TextureFormat.RGBA32;

            texture = new Texture2D(config.Width, config.Height, format, false, true)
            {
                name = "ExplorationFogMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
                hideFlags = HideFlags.DontSave
            };
            texture.ClearTexturePixels(0);
            queued = new bool[config.Width * config.Height];
            visualBytes = new byte[queued.Length];
            fallbackPixels = format == TextureFormat.RGBA32 ? new Color32[queued.Length] : null;
            transitions.Clear();
            elapsed = 0f;
            initialized = true;
            Apply();
        }

        public void Reveal(IReadOnlyList<int> newCells)
        {
            EnsureInitialized();
            if (newCells == null)
                return;

            for (int i = 0; i < newCells.Count; i++)
            {
                int index = newCells[i];
                if (index < 0 || index >= visualBytes.Length || visualBytes[index] >= byte.MaxValue || queued[index])
                    continue;

                queued[index] = true;
                transitions.Add(new Transition { Index = index, StartTime = elapsed });
            }
        }

        public void Rebuild(ExplorationGrid grid)
        {
            EnsureInitialized();
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (grid.CellCount != visualBytes.Length)
                throw new InvalidOperationException("The grid dimensions do not match the fog texture.");

            transitions.Clear();
            Array.Clear(queued, 0, queued.Length);
            byte[] state = grid.ExportState();
            for (int i = 0; i < visualBytes.Length; i++)
                visualBytes[i] = state[i] == 0 ? (byte)0 : byte.MaxValue;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            EnsureInitialized();
            if (transitions.Count == 0)
                return;

            elapsed += Mathf.Max(0f, deltaTime);
            bool changed = false;
            int write = 0;
            for (int read = 0; read < transitions.Count; read++)
            {
                Transition transition = transitions[read];
                float progress = duration <= Mathf.Epsilon
                    ? 1f
                    : Mathf.Clamp01((elapsed - transition.StartTime) / duration);
                byte value = (byte)Mathf.RoundToInt(progress * byte.MaxValue);
                if (visualBytes[transition.Index] != value)
                {
                    visualBytes[transition.Index] = value;
                    changed = true;
                }

                if (progress >= 1f)
                {
                    queued[transition.Index] = false;
                    visualBytes[transition.Index] = byte.MaxValue;
                    changed = true;
                }
                else
                {
                    transitions[write++] = transition;
                }
            }

            if (write < transitions.Count)
                transitions.RemoveRange(write, transitions.Count - write);
            if (changed)
                Apply();
        }

        public void Dispose()
        {
            initialized = false;
            transitions.Clear();
            queued = null;
            visualBytes = null;
            fallbackPixels = null;
            config = null;
            DisposeTexture();
        }

        private void Apply()
        {
            if (format == TextureFormat.R8)
            {
                texture.SetPixelData(visualBytes, 0);
            }
            else
            {
                for (int i = 0; i < visualBytes.Length; i++)
                    fallbackPixels[i] = new Color32(visualBytes[i], visualBytes[i], visualBytes[i], byte.MaxValue);
                texture.SetPixels32(fallbackPixels);
            }
            texture.Apply(false, false);
        }

        private void EnsureInitialized()
        {
            if (!initialized || texture == null)
                throw new InvalidOperationException("CpuFogMaskRenderer must be initialized first.");
        }

        private void DisposeTexture()
        {
            if (texture == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(texture);
            else
                UnityEngine.Object.DestroyImmediate(texture);
            texture = null;
        }
    }

    internal static class Texture2DExtensions
    {
        public static void ClearTexturePixels(this Texture2D texture, byte value)
        {
            if (texture.format == TextureFormat.R8)
            {
                texture.SetPixelData(new byte[texture.width * texture.height], 0);
            }
            else
            {
                Color32[] pixels = new Color32[texture.width * texture.height];
                if (value != 0)
                {
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(value, value, value, byte.MaxValue);
                }
                texture.SetPixels32(pixels);
            }
            texture.Apply(false, false);
        }
    }
}
