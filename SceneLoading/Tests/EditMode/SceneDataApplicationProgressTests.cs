using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FakeMG.SceneLoading.Tests.EditMode
{
    public sealed class SceneDataApplicationProgressTests
    {
        private const float TOLERANCE = 0.001f;

        private SceneDataApplicationCoordinator _coordinator;
        private readonly LoadedSceneContext _sceneContext = new(1, "test-scene");

        [SetUp]
        public void SetUp()
        {
            _coordinator = new SceneDataApplicationCoordinator(
                new SceneDataApplicationExecutionPlanBuilder(),
                new SceneDataApplicationConfiguration(2f));
        }

        [TearDown]
        public void TearDown() => _coordinator.Dispose();

        [UnityTest]
        public IEnumerator Progress_WeighsSlowAppliersMoreThanQuickOnes()
        {
            var slow = new GatedProgressApplier("slow", 3f);
            _coordinator.Register(_sceneContext, new InstantApplier("quick"));
            _coordinator.Register(_sceneContext, slow);
            var observer = new RecordingProgress();

            UniTask<SceneDataApplicationResult> application = Apply(observer);
            Assert.That(observer.Last, Is.EqualTo(0.25f).Within(TOLERANCE));

            slow.Progress.Report(0.5f);
            Assert.That(observer.Last, Is.EqualTo(0.625f).Within(TOLERANCE));

            slow.Complete();
            yield return application.ToCoroutine();
            Assert.That(observer.Last, Is.EqualTo(1f).Within(TOLERANCE));
        }

        [UnityTest]
        public IEnumerator Progress_NeverGoesBackwards()
        {
            var slow = new GatedProgressApplier("slow", 3f);
            _coordinator.Register(_sceneContext, slow);
            var observer = new RecordingProgress();
            UniTask<SceneDataApplicationResult> application = Apply(observer);

            slow.Progress.Report(0.8f);
            slow.Progress.Report(0.3f);
            slow.Complete();
            yield return application.ToCoroutine();

            Assert.That(observer.Values, Is.Ordered);
        }

        /// <remarks>The scene starts applying its own data before the loader asks for it, so the loader always joins late.</remarks>
        [UnityTest]
        public IEnumerator Progress_ObserverJoiningARunningApplication_GetsTheCurrentValueThenTheRest()
        {
            var slow = new GatedProgressApplier("slow", 3f);
            _coordinator.Register(_sceneContext, slow);
            UniTask<SceneDataApplicationResult> firstApplication = Apply(null);
            slow.Progress.Report(0.5f);

            var lateObserver = new RecordingProgress();
            UniTask<SceneDataApplicationResult> joinedApplication = Apply(lateObserver);
            Assert.That(lateObserver.Last, Is.EqualTo(0.5f).Within(TOLERANCE));

            slow.Complete();
            yield return UniTask.WhenAll(firstApplication, joinedApplication).ToCoroutine();
            Assert.That(lateObserver.Last, Is.EqualTo(1f).Within(TOLERANCE));
        }

        [UnityTest]
        public IEnumerator Progress_SceneWithoutAppliers_IsComplete()
        {
            var observer = new RecordingProgress();

            yield return Apply(observer).ToCoroutine();

            Assert.That(observer.Last, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Progress_AlreadyAppliedScene_IsComplete()
        {
            _coordinator.Register(_sceneContext, new InstantApplier("quick"));
            yield return Apply(null).ToCoroutine();
            var observer = new RecordingProgress();

            yield return Apply(observer).ToCoroutine();

            Assert.That(observer.Last, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Progress_FailedApplication_IsNotReportedAsComplete()
        {
            var failing = new GatedProgressApplier("failing", 3f);
            _coordinator.Register(_sceneContext, failing);
            var observer = new RecordingProgress();
            LogAssert.Expect(LogType.Error, new Regex("Scene data applier 'failing' failed"));

            UniTask<SceneDataApplicationResult> application = Apply(observer);
            failing.Fail();
            yield return application.ToCoroutine();

            Assert.That(observer.Last, Is.LessThan(1f));
        }

        private UniTask<SceneDataApplicationResult> Apply(IProgress<float> observer)
        {
            return _coordinator.ApplyLoadedDataAsync(_sceneContext, CancellationToken.None, observer).Preserve();
        }

        private sealed class RecordingProgress : IProgress<float>
        {
            public List<float> Values { get; } = new();
            public float Last => Values[^1];

            public void Report(float value) => Values.Add(value);
        }

        private sealed class InstantApplier : ILoadedSceneDataApplier
        {
            public string DataApplierId { get; }

            public InstantApplier(string dataApplierId)
            {
                DataApplierId = dataApplierId;
            }

            public UniTask ApplyLoadedDataAsync(CancellationToken cancellationToken) => UniTask.CompletedTask;
        }

        private sealed class GatedProgressApplier : ILoadedSceneDataApplier, ILoadedSceneDataApplierProgress
        {
            private readonly UniTaskCompletionSource _completionSource = new();

            public string DataApplierId { get; }
            public float ProgressWeight { get; }
            public IProgress<float> Progress { get; private set; }

            public GatedProgressApplier(string dataApplierId, float progressWeight)
            {
                DataApplierId = dataApplierId;
                ProgressWeight = progressWeight;
            }

            public UniTask ApplyLoadedDataAsync(CancellationToken cancellationToken) =>
                throw new InvalidOperationException("The coordinator must pass progress to an applier that reports it.");

            public UniTask ApplyLoadedDataAsync(CancellationToken cancellationToken, IProgress<float> progress01)
            {
                Progress = progress01;
                return _completionSource.Task;
            }

            public void Complete() => _completionSource.TrySetResult();

            public void Fail() => _completionSource.TrySetException(new InvalidOperationException("Broken"));
        }
    }
}
