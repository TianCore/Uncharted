using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Authoritative permanent exploration state. It does not know about textures or GameObjects.
    /// </summary>
    public sealed class ExplorationGrid
    {
        private readonly byte[] cells;
        private readonly ExplorationMapConfig config;

        public ExplorationMapConfig Config => config;
        public int Width => config.Width;
        public int Height => config.Height;
        public int CellCount => cells.Length;
        public int ExploredCount { get; private set; }

        public ExplorationGrid(ExplorationMapConfig mapConfig)
        {
            config = mapConfig ?? throw new ArgumentNullException(nameof(mapConfig));
            config.Validate();
            cells = new byte[checked(Width * Height)];
        }

        public byte Get(int x, int y)
        {
            return IsValidCell(x, y) ? cells[y * Width + x] : (byte)0;
        }

        public byte Get(int index)
        {
            return index >= 0 && index < cells.Length ? cells[index] : (byte)0;
        }

        public bool IsValidCell(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsExplored(int x, int y)
        {
            return IsValidCell(x, y) && cells[y * Width + x] != 0;
        }

        public bool RevealCell(Vector2Int cell)
        {
            return config.IsValidCell(cell) && RevealIndex(config.CellToIndex(cell));
        }

        public bool RevealIndex(int index)
        {
            if (index < 0 || index >= cells.Length || cells[index] != 0)
                return false;

            cells[index] = 1;
            ExploredCount++;
            return true;
        }

        /// <summary>
        /// Reveals cells whose centers are inside the circle and appends only 0 -> 1 changes.
        /// The caller owns the reusable dirty list and may pass it to renderers after this call.
        /// </summary>
        public int RevealCircle(Vector3 worldPosition, float radius, List<int> dirtyIndices)
        {
            if (dirtyIndices == null)
                throw new ArgumentNullException(nameof(dirtyIndices));

            dirtyIndices.Clear();
            if (radius < 0f || !config.TryWorldToCell(worldPosition, out Vector2Int center))
                return 0;

            int radiusInCells = Mathf.CeilToInt(radius / config.CellSize);
            float radiusSquared = radius * radius;
            Vector2 worldXZ = new Vector2(worldPosition.x, worldPosition.z);

            for (int y = center.y - radiusInCells; y <= center.y + radiusInCells; y++)
            {
                for (int x = center.x - radiusInCells; x <= center.x + radiusInCells; x++)
                {
                    if (!IsValidCell(x, y))
                        continue;

                    Vector3 cellCenter = config.CellToWorldCenter(new Vector2Int(x, y));
                    Vector2 delta = new Vector2(cellCenter.x, cellCenter.z) - worldXZ;
                    if (delta.sqrMagnitude > radiusSquared)
                        continue;

                    int index = y * Width + x;
                    if (RevealIndex(index))
                        dirtyIndices.Add(index);
                }
            }

            // A player close to an edge can be inside a valid cell while the cell center is
            // outside the radius. Always keep the player's current cell visible.
            int centerIndex = config.CellToIndex(center);
            if (RevealIndex(centerIndex) && !dirtyIndices.Contains(centerIndex))
                dirtyIndices.Add(centerIndex);

            return dirtyIndices.Count;
        }

        public void Clear()
        {
            Array.Clear(cells, 0, cells.Length);
            ExploredCount = 0;
        }

        public void RevealAll()
        {
            for (int i = 0; i < cells.Length; i++)
                cells[i] = 1;
            ExploredCount = cells.Length;
        }

        public void CopyStateTo(byte[] destination)
        {
            if (destination == null || destination.Length < cells.Length)
                throw new ArgumentException("Destination must contain one byte for every cell.", nameof(destination));

            Buffer.BlockCopy(cells, 0, destination, 0, cells.Length);
        }

        public void LoadState(byte[] source)
        {
            if (source == null || source.Length != cells.Length)
                throw new ArgumentException("Source must contain one byte for every cell.", nameof(source));

            ExploredCount = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = source[i] == 0 ? (byte)0 : (byte)1;
                if (cells[i] != 0)
                    ExploredCount++;
            }
        }

        public byte[] ExportState()
        {
            byte[] copy = new byte[cells.Length];
            CopyStateTo(copy);
            return copy;
        }
    }
}
