using System;
using System.IO;
using UnityEngine;

namespace Uncharted.Exploration
{
    [Serializable]
    internal sealed class ExplorationSaveFile
    {
        public int version = 1;
        public string worldId;
        public int mapRevision;
        public float originX;
        public float originZ;
        public float sizeX;
        public float sizeZ;
        public float cellSize;
        public int width;
        public int height;
        public string bits;
        public uint crc32;
    }

    public enum ExplorationLoadResult
    {
        Missing,
        Loaded,
        BackupLoaded,
        Invalid,
        Failed
    }

    /// <summary>
    /// Bit-packed, versioned save format with temporary-file and backup handling.
    /// </summary>
    public static class ExplorationSave
    {
        private const int CurrentVersion = 1;
        private const float FloatTolerance = 0.0001f;

        public static string GetPath(string slotId, ExplorationMapConfig config)
        {
            if (string.IsNullOrWhiteSpace(slotId))
                slotId = "default";
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            string folder = Path.Combine(Application.persistentDataPath, "Exploration", SafePathPart(slotId));
            return Path.Combine(folder, SafePathPart(config.WorldId) + ".sav");
        }

        public static void Save(string path, ExplorationMapConfig config, ExplorationGrid grid)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A save path is required.", nameof(path));
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (grid.Config.Width != config.Width || grid.Config.Height != config.Height)
                throw new InvalidOperationException("The grid and map configuration do not match.");

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            byte[] state = grid.ExportState();
            ExplorationSaveFile save = CreateSaveFile(config, state);
            string temporary = path + ".tmp";
            string backup = path + ".bak";

            File.WriteAllText(temporary, JsonUtility.ToJson(save, false));
            ReplaceWithBackup(temporary, path, backup);
        }

        public static ExplorationLoadResult TryLoad(
            string path,
            ExplorationMapConfig config,
            ExplorationGrid grid,
            out string message)
        {
            message = string.Empty;
            if (!File.Exists(path))
            {
                message = "Save file does not exist.";
                return ExplorationLoadResult.Missing;
            }

            ExplorationLoadResult result = TryLoadFile(path, config, grid, out message);
            if (result == ExplorationLoadResult.Loaded)
                return result;

            string backupPath = path + ".bak";
            if (File.Exists(backupPath))
            {
                ExplorationLoadResult backupResult = TryLoadFile(backupPath, config, grid, out string backupMessage);
                if (backupResult == ExplorationLoadResult.Loaded)
                {
                    message = "Primary save was invalid. Loaded the backup instead.";
                    return ExplorationLoadResult.BackupLoaded;
                }
                message += " Backup also failed: " + backupMessage;
            }
            return result;
        }

        public static byte[] PackBits(byte[] state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            byte[] bits = new byte[(state.Length + 7) / 8];
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] != 0)
                    bits[i >> 3] |= (byte)(1 << (i & 7));
            }
            return bits;
        }

        public static byte[] UnpackBits(byte[] bits, int cellCount)
        {
            if (bits == null)
                throw new ArgumentNullException(nameof(bits));
            if (cellCount < 0 || bits.Length != (cellCount + 7) / 8)
                throw new ArgumentException("Packed state length does not match the grid.", nameof(bits));

            byte[] state = new byte[cellCount];
            for (int i = 0; i < cellCount; i++)
                state[i] = (bits[i >> 3] & (1 << (i & 7))) != 0 ? (byte)1 : (byte)0;
            return state;
        }

        private static ExplorationLoadResult TryLoadFile(
            string path,
            ExplorationMapConfig config,
            ExplorationGrid grid,
            out string message)
        {
            message = string.Empty;
            try
            {
                ExplorationSaveFile save = JsonUtility.FromJson<ExplorationSaveFile>(File.ReadAllText(path));
                if (!MatchesConfig(save, config, grid.CellCount))
                {
                    message = "Save metadata does not match the active map.";
                    return ExplorationLoadResult.Invalid;
                }

                byte[] bits = Convert.FromBase64String(save.bits);
                if (Crc32(bits) != save.crc32)
                {
                    message = "Save checksum is invalid.";
                    return ExplorationLoadResult.Invalid;
                }

                grid.LoadState(UnpackBits(bits, grid.CellCount));
                return ExplorationLoadResult.Loaded;
            }
            catch (Exception exception) when (exception is IOException || exception is FormatException || exception is ArgumentException)
            {
                message = exception.Message;
                return ExplorationLoadResult.Failed;
            }
        }

        private static ExplorationSaveFile CreateSaveFile(ExplorationMapConfig config, byte[] state)
        {
            byte[] bits = PackBits(state);
            return new ExplorationSaveFile
            {
                worldId = config.WorldId,
                mapRevision = config.MapRevision,
                originX = config.OriginXZ.x,
                originZ = config.OriginXZ.y,
                sizeX = config.SizeXZ.x,
                sizeZ = config.SizeXZ.y,
                cellSize = config.CellSize,
                width = config.Width,
                height = config.Height,
                bits = Convert.ToBase64String(bits),
                crc32 = Crc32(bits)
            };
        }

        private static bool MatchesConfig(ExplorationSaveFile save, ExplorationMapConfig config, int cellCount)
        {
            return save != null && save.version == CurrentVersion
                && save.worldId == config.WorldId && save.mapRevision == config.MapRevision
                && save.width == config.Width && save.height == config.Height
                && Mathf.Abs(save.originX - config.OriginXZ.x) < FloatTolerance
                && Mathf.Abs(save.originZ - config.OriginXZ.y) < FloatTolerance
                && Mathf.Abs(save.sizeX - config.SizeXZ.x) < FloatTolerance
                && Mathf.Abs(save.sizeZ - config.SizeXZ.y) < FloatTolerance
                && Mathf.Abs(save.cellSize - config.CellSize) < FloatTolerance
                && !string.IsNullOrEmpty(save.bits)
                && cellCount > 0;
        }

        private static void ReplaceWithBackup(string temporary, string path, string backup)
        {
            try
            {
                if (File.Exists(path))
                    File.Replace(temporary, path, backup, true);
                else
                    File.Move(temporary, path);
            }
            catch (PlatformNotSupportedException)
            {
                FallbackReplace(temporary, path, backup);
            }
            catch (IOException)
            {
                FallbackReplace(temporary, path, backup);
            }
        }

        private static void FallbackReplace(string temporary, string path, string backup)
        {
            if (File.Exists(path))
                File.Copy(path, backup, true);
            if (File.Exists(path))
                File.Delete(path);
            File.Move(temporary, path);
        }

        private static string SafePathPart(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "default";

            foreach (char invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');
            return value;
        }

        private static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
            }
            return ~crc;
        }
    }
}
