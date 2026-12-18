using UnityEngine;
using UnityEngine.UI;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Optional UGUI binding for the shared mask. Assign a base minimap texture to RawImage.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class ExplorationMinimapView : MonoBehaviour
    {
        [SerializeField] private ExplorationSystem explorationSystem;
        [SerializeField] private RawImage rawImage;
        [SerializeField] private Material fogMaterial;
        [SerializeField] private Texture baseMap;
        [SerializeField] private Color fogColor = new Color(0.02f, 0.06f, 0.07f, 1f);
        [SerializeField, Range(0f, 1f)] private float fogOpacity = 0.95f;

        private bool ownsMaterial;

        private void Awake()
        {
            if (rawImage == null)
                rawImage = GetComponent<RawImage>();
            if (explorationSystem == null)
                explorationSystem = FindAnyObjectByType<ExplorationSystem>();
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (ownsMaterial && fogMaterial != null)
            {
                if (Application.isPlaying)
                    Destroy(fogMaterial);
                else
                    DestroyImmediate(fogMaterial);
            }
        }

        public void Refresh()
        {
            if (rawImage == null || explorationSystem == null || explorationSystem.FogMask == null)
                return;

            if (fogMaterial != null && !ownsMaterial)
            {
                fogMaterial = new Material(fogMaterial) { hideFlags = HideFlags.DontSave };
                ownsMaterial = true;
            }
            else if (fogMaterial == null)
            {
                Shader shader = Shader.Find("Uncharted/UI/Minimap Fog");
                if (shader == null)
                {
                    Debug.LogWarning("Could not find Uncharted/UI/Minimap Fog shader.", this);
                    return;
                }
                fogMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
                ownsMaterial = true;
            }

            rawImage.texture = baseMap;
            fogMaterial.SetTexture("_MainTex", baseMap);
            fogMaterial.SetTexture("_FogMaskTex", explorationSystem.FogMask);
            fogMaterial.SetColor("_FogColor", fogColor);
            fogMaterial.SetFloat("_FogOpacity", fogOpacity);
            rawImage.material = fogMaterial;
        }
    }
}
