using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uncharted.Exploration
{
    public interface IFogMaskRenderer : IDisposable
    {
        Texture Mask { get; }
        void Initialize(ExplorationMapConfig config);
        void Reveal(IReadOnlyList<int> newCells);
        void Rebuild(ExplorationGrid grid);
        void Tick(float deltaTime);
    }
}
