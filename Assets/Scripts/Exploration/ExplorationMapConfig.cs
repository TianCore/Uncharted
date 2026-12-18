using System;
using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// The one coordinate contract shared by exploration data, fog textures and saves.
    /// originXZ is the minimum world XZ corner of the map.
    /// </summary>
    [Serializable]
    public sealed class ExplorationMapConfig
    {
        [SerializeField] private string worldId = "world_01";
        [SerializeField] private int mapRevision = 1;
        [SerializeField] private Vector2 originXZ = new Vector2(-1000f, -1000f);
        [SerializeField] private Vector2 sizeXZ = new Vector2(2000f, 2000f);
        [SerializeField, Min(0.01f)] private float cellSize = 4f;

        public string WorldId => worldId;
        public int MapRevision => mapRevision;
        public Vector2 OriginXZ => originXZ;
        public Vector2 SizeXZ => sizeXZ;
        public float CellSize => cellSize;
        public int Width => Mathf.CeilToInt(sizeXZ.x / cellSize);
        public int Height => Mathf.CeilToInt(sizeXZ.y / cellSize);
        public Vector2 GridExtent => new Vector2(Width * cellSize, Height * cellSize);

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(worldId))
                throw new InvalidOperationException("ExplorationMapConfig.worldId is required.");
            if (mapRevision < 1)
                throw new InvalidOperationException("ExplorationMapConfig.mapRevision must be at least 1.");
            if (sizeXZ.x <= 0f || sizeXZ.y <= 0f)
                throw new InvalidOperationException("ExplorationMapConfig.sizeXZ must be positive.");
            if (cellSize <= 0f)
                throw new InvalidOperationException("ExplorationMapConfig.cellSize must be positive.");
            if (Width <= 0 || Height <= 0)
                throw new InvalidOperationException("ExplorationMapConfig produces an empty grid.");
        }

        public bool ContainsWorldXZ(Vector2 worldXZ)
        {
            Vector2 local = worldXZ - originXZ;
            return local.x >= 0f && local.y >= 0f
                && local.x < sizeXZ.x && local.y < sizeXZ.y;
        }

        public bool TryWorldToCell(Vector3 worldPosition, out Vector2Int cell)
        {
            Vector2 local = new Vector2(worldPosition.x, worldPosition.z) - originXZ;
            cell = new Vector2Int(
                Mathf.FloorToInt(local.x / cellSize),
                Mathf.FloorToInt(local.y / cellSize));

            return local.x >= 0f && local.y >= 0f
                && local.x < sizeXZ.x && local.y < sizeXZ.y
                && cell.x >= 0 && cell.y >= 0
                && cell.x < Width && cell.y < Height;
        }

        public bool IsValidCell(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0
                && cell.x < Width && cell.y < Height;
        }

        public int CellToIndex(Vector2Int cell)
        {
            if (!IsValidCell(cell))
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "Cell is outside the exploration map.");

            return cell.y * Width + cell.x;
        }

        public Vector2Int IndexToCell(int index)
        {
            int count = Width * Height;
            if (index < 0 || index >= count)
                throw new ArgumentOutOfRangeException(nameof(index));

            return new Vector2Int(index % Width, index / Width);
        }

        public Vector3 CellToWorldCenter(Vector2Int cell, float worldY = 0f)
        {
            if (!IsValidCell(cell))
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "Cell is outside the exploration map.");

            Vector2 xz = originXZ + (new Vector2(cell.x + 0.5f, cell.y + 0.5f) * cellSize);
            return new Vector3(xz.x, worldY, xz.y);
        }

        public bool TryWorldToMaskUV(Vector3 worldPosition, out Vector2 uv)
        {
            Vector2 local = new Vector2(worldPosition.x, worldPosition.z) - originXZ;
            uv = new Vector2(local.x / GridExtent.x, local.y / GridExtent.y);
            return ContainsWorldXZ(new Vector2(worldPosition.x, worldPosition.z));
        }
    }
}
