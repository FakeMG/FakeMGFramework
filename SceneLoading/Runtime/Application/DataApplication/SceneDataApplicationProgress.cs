using System;
using System.Collections.Generic;

namespace FakeMG.SceneLoading
{
    /// <summary>
    /// Combines the progress of a scene's data appliers into one value from 0 to 1, each counting by its weight.
    /// The loader usually joins after the scene has started applying its own data, so a new observer first gets the current value.
    /// </summary>
    internal sealed class SceneDataApplicationProgress
    {
        private const float DEFAULT_WEIGHT = 1f;

        private readonly List<IProgress<float>> _observers = new();
        private readonly Dictionary<string, ApplierProgress> _progressByApplierId = new(StringComparer.Ordinal);
        private float _totalWeight;
        private float _current01;

        #region Public Methods

        public void Begin(IReadOnlyList<ILoadedSceneDataApplier> dataAppliers)
        {
            foreach (ILoadedSceneDataApplier dataApplier in dataAppliers)
            {
                float weight = dataApplier is ILoadedSceneDataApplierProgress weighted ? weighted.ProgressWeight : DEFAULT_WEIGHT;
                _progressByApplierId.Add(dataApplier.DataApplierId, new ApplierProgress(weight));
                _totalWeight += weight;
            }
        }

        public void AddObserver(IProgress<float> observer)
        {
            _observers.Add(observer);
            observer.Report(_current01);
        }

        /// <remarks>Going backwards is ignored, so the combined value only ever grows.</remarks>
        public void Report(string dataApplierId, float progress01)
        {
            ApplierProgress applier = _progressByApplierId[dataApplierId];
            float clamped01 = Math.Clamp(progress01, 0f, 1f);
            if (clamped01 <= applier.Current01)
            {
                return;
            }

            applier.Current01 = clamped01;
            float finishedWeight = 0f;
            foreach (ApplierProgress progress in _progressByApplierId.Values)
            {
                finishedWeight += progress.Weight * progress.Current01;
            }

            Publish(finishedWeight / _totalWeight);
        }

        public void Complete() => Publish(1f);

        #endregion

        #region Private Methods

        private void Publish(float current01)
        {
            _current01 = current01;
            foreach (IProgress<float> observer in _observers)
            {
                observer.Report(current01);
            }
        }

        private sealed class ApplierProgress
        {
            public float Weight { get; }
            public float Current01 { get; set; }

            public ApplierProgress(float weight)
            {
                Weight = weight;
            }
        }

        #endregion
    }
}
