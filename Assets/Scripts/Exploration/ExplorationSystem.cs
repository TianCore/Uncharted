using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Scene lifetime owner for the exploration grid, CPU mask and save scheduling.
    /// </summary>
    public sealed class ExplorationSystem : MonoBehaviour
    {
        [SerializeField] private ExplorationMapConfig mapConfig = new ExplorationMapConfig();
        [SerializeField, Min(0f)] private float revealRadius = 20f;
        [SerializeField, Min(0f)] private float transitionDuration = 0.3f;
        [SerializeField] private string saveSlotId = "default";
        [SerializeField, Min(1f)] private float autoSaveInterval = 15f;
        [SerializeField] private bool loadOnStart = true;
        [SerializeField] private bool bindWorldShaderGlobals = true;

        private readonly List<int> dirtyIndices = new List<int>(256);
        private ExplorationGrid grid;
        private CpuFogMaskRenderer maskRenderer;
        private string savePath;
        private float saveTimer;
        private bool saveDirty;
        private bool initialized;

        public ExplorationMapConfig MapConfig => mapConfig;
        public ExplorationGrid Grid => grid;
        public Texture FogMask => maskRenderer != null ? maskRenderer.Mask : null;
        public float RevealRadius => revealRadius;
        public event Action<IReadOnlyList<int>> CellsRevealed;

        private void Awake()
        {
            Initialize();
        }

        private void Update()
        {
            if (!initialized)
                return;

            maskRenderer.Tick(Time.unscaledDeltaTime);
            if (!saveDirty)
                return;

            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer >= autoSaveInterval)
                SaveNow();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void OnDestroy()
        {
            SaveNow();
            maskRenderer?.Dispose();
            ExplorationWorldFogBinder.ClearGlobals();
        }

        public void Initialize()
        {
            if (initialized)
                return;

            mapConfig.Validate();
            grid = new ExplorationGrid(mapConfig);
            maskRenderer = new CpuFogMaskRenderer(transitionDuration);
            maskRenderer.Initialize(mapConfig);
            savePath = ExplorationSave.GetPath(saveSlotId, mapConfig);

            if (loadOnStart)
            {
                ExplorationLoadResult loadResult = ExplorationSave.TryLoad(savePath, mapConfig, grid, out _);
                if (loadResult == ExplorationLoadResult.Loaded || loadResult == ExplorationLoadResult.BackupLoaded)
                    maskRenderer.Rebuild(grid);
            }

            if (bindWorldShaderGlobals)
                ExplorationWorldFogBinder.Bind(mapConfig, maskRenderer.Mask);
            initialized = true;
        }

        public int RevealAt(Vector3 worldPosition)
        {
            EnsureInitialized();
            int count = grid.RevealCircle(worldPosition, revealRadius, dirtyIndices);
            if (count == 0)
                return 0;

            maskRenderer.Reveal(dirtyIndices);
            saveDirty = true;
            saveTimer = 0f;
            CellsRevealed?.Invoke(dirtyIndices);
            return count;
        }

        public int RevealCircle(Vector3 worldPosition, float radius)
        {
            EnsureInitialized();
            int count = grid.RevealCircle(worldPosition, radius, dirtyIndices);
            if (count == 0)
                return 0;

            maskRenderer.Reveal(dirtyIndices);
            saveDirty = true;
            saveTimer = 0f;
            CellsRevealed?.Invoke(dirtyIndices);
            return count;
        }

        public void RevealAll()
        {
            EnsureInitialized();
            grid.RevealAll();
            dirtyIndices.Clear();
            maskRenderer.Rebuild(grid);
            saveDirty = true;
            saveTimer = 0f;
        }

        public void ClearExploration()
        {
            EnsureInitialized();
            grid.Clear();
            dirtyIndices.Clear();
            maskRenderer.Rebuild(grid);
            saveDirty = true;
            saveTimer = 0f;
        }

        public void RebuildMask()
        {
            EnsureInitialized();
            maskRenderer.Rebuild(grid);
            if (bindWorldShaderGlobals)
                ExplorationWorldFogBinder.Bind(mapConfig, maskRenderer.Mask);
        }

        public void SaveNow()
        {
            if (!initialized || !saveDirty)
                return;

            try
            {
                ExplorationSave.Save(savePath, mapConfig, grid);
                saveDirty = false;
                saveTimer = 0f;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Exploration save failed for '{savePath}': {exception.Message}", this);
            }
        }

        public bool TryLoad(out ExplorationLoadResult result, out string message)
        {
            EnsureInitialized();
            result = ExplorationSave.TryLoad(savePath, mapConfig, grid, out message);
            if (result == ExplorationLoadResult.Loaded || result == ExplorationLoadResult.BackupLoaded)
            {
                maskRenderer.Rebuild(grid);
                saveDirty = false;
                return true;
            }
            return false;
        }

        private void EnsureInitialized()
        {
            if (!initialized)
                Initialize();
        }
    }
}
