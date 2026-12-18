using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Uncharted.Exploration.Tests
{
    public sealed class ExplorationGridTests
    {
        private ExplorationMapConfig config;

        [SetUp]
        public void SetUp()
        {
            config = new ExplorationMapConfig();
        }

        [Test]
        public void WorldOriginMapsToExpectedCellAndIndex()
        {
            Assert.That(config.TryWorldToCell(Vector3.zero, out Vector2Int cell), Is.True);
            Assert.That(cell, Is.EqualTo(new Vector2Int(250, 250)));
            Assert.That(config.CellToIndex(cell), Is.EqualTo(125250));
            Assert.That(config.CellToWorldCenter(cell), Is.EqualTo(new Vector3(2f, 0f, 2f)));
        }

        [TestCase(0f, 0f, 4)] // The world origin is a corner shared by four cells.
        [TestCase(2f, 2f, 5)] // At a cell center, the four adjacent centers lie on the circle.
        public void RevealCircleReturnsOnlyNewCells(float x, float z, int expected)
        {
            ExplorationGrid grid = new ExplorationGrid(config);
            var dirty = new System.Collections.Generic.List<int>();
            Vector3 position = new Vector3(x, 0f, z);

            Assert.That(grid.RevealCircle(position, 4f, dirty), Is.EqualTo(expected));
            Assert.That(grid.ExploredCount, Is.EqualTo(expected));
            Assert.That(grid.RevealCircle(position, 4f, dirty), Is.EqualTo(0));
            Assert.That(dirty, Is.Empty);
            Assert.That(grid.ExploredCount, Is.EqualTo(expected));
        }

        [Test]
        public void PackAndUnpackPreservesExplorationState()
        {
            byte[] state = { 0, 1, 1, 0, 1, 0, 0, 1, 1 };
            byte[] packed = ExplorationSave.PackBits(state);

            Assert.That(packed, Is.EqualTo(new byte[] { 0b10010110, 0b00000001 }));
            Assert.That(ExplorationSave.UnpackBits(packed, state.Length), Is.EqualTo(state));
        }

        [Test]
        public void SaveRoundTripRestoresGrid()
        {
            ExplorationGrid source = new ExplorationGrid(config);
            source.RevealCell(new Vector2Int(250, 250));
            source.RevealCell(new Vector2Int(3, 7));
            string path = Path.Combine(Application.temporaryCachePath, "exploration-grid-test.sav");

            try
            {
                ExplorationSave.Save(path, config, source);
                ExplorationGrid restored = new ExplorationGrid(config);
                ExplorationLoadResult result = ExplorationSave.TryLoad(path, config, restored, out string message);

                Assert.That(result, Is.EqualTo(ExplorationLoadResult.Loaded), message);
                Assert.That(restored.ExploredCount, Is.EqualTo(2));
                Assert.That(restored.IsExplored(250, 250), Is.True);
                Assert.That(restored.IsExplored(3, 7), Is.True);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
        }
    }
}
