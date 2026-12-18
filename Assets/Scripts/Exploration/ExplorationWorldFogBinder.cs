using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Binds the shared world-space mask to shader globals. Materials opt in by including ExplorationFog.hlsl.
    /// </summary>
    public static class ExplorationWorldFogBinder
    {
        private static readonly int MaskId = Shader.PropertyToID("_ExplorationMask");
        private static readonly int OriginId = Shader.PropertyToID("_ExplorationOriginXZ");
        private static readonly int SizeId = Shader.PropertyToID("_ExplorationSizeXZ");
        private static readonly int GridExtentId = Shader.PropertyToID("_ExplorationGridExtent");

        public static void Bind(ExplorationMapConfig config, Texture mask)
        {
            if (config == null || mask == null)
                return;

            Shader.SetGlobalTexture(MaskId, mask);
            Shader.SetGlobalVector(OriginId, new Vector4(config.OriginXZ.x, config.OriginXZ.y, 0f, 0f));
            Shader.SetGlobalVector(SizeId, new Vector4(config.SizeXZ.x, config.SizeXZ.y, 0f, 0f));
            Shader.SetGlobalVector(GridExtentId, new Vector4(config.GridExtent.x, config.GridExtent.y, 0f, 0f));
        }

        public static void ClearGlobals()
        {
            Shader.SetGlobalTexture(MaskId, null);
        }
    }
}
