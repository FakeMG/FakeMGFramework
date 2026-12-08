using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FakeMG.GodCamera.Tests
{
    public sealed class NearFadePlaneTests
    {
        private const float ASPECT = 16f / 9f;
        private const float TOLERANCE_METERS = 0.001f;
        // Far enough back that the plane stays clear of the near clip plane at every tested zoom.
        private const float CAMERA_DISTANCE_METERS = 20f;

        private CameraProfileSO _profileSO;
        private CameraVisibleAreaCalculator _calculator;

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _profileSO = ScriptableObject.CreateInstance<CameraProfileSO>();
            var serializedProfile = new SerializedObject(_profileSO);
            serializedProfile.FindProperty("_cameraDistanceMeters").floatValue = CAMERA_DISTANCE_METERS;
            serializedProfile.ApplyModifiedPropertiesWithoutUndo();
            _calculator = new CameraVisibleAreaCalculator();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_profileSO);
        }

        [TestCase(3f, 0f)]
        [TestCase(5.5f, 90f)]
        [TestCase(8f, 180f)]
        public void OrthographicPlane_PassesFadeHeightAboveTheBottomEdgeGround_AtAnyZoomAndYaw(float orthographicSizeMeters, float yawDegrees)
        {
            Plane plane = CalculatePlane(orthographicSizeMeters, yawDegrees, out Vector3 cameraPositionMeters, out Quaternion cameraRotation);

            Vector3 bottomEdgeGroundMeters = ProjectOrthographicBottomEdgeToGround(cameraPositionMeters, cameraRotation, orthographicSizeMeters);
            Vector3 fadeReferenceMeters = bottomEdgeGroundMeters + Vector3.up * _profileSO.NearFadeHeightMeters;

            Assert.That(plane.GetDistanceToPoint(fadeReferenceMeters), Is.EqualTo(0f).Within(TOLERANCE_METERS));
            Assert.That(plane.GetDistanceToPoint(bottomEdgeGroundMeters), Is.GreaterThan(0f), "The ground itself must stay visible.");
            Assert.That(Vector3.Distance(plane.normal, cameraRotation * Vector3.forward), Is.LessThan(TOLERANCE_METERS));
        }

        [Test]
        public void Plane_NeverComesCloserThanTheNearClipPlane()
        {
            const float HUGE_ORTHOGRAPHIC_SIZE_METERS = 100f;
            Plane plane = CalculatePlane(HUGE_ORTHOGRAPHIC_SIZE_METERS, 0f, out Vector3 cameraPositionMeters, out _);

            Assert.That(-plane.GetDistanceToPoint(cameraPositionMeters), Is.EqualTo(_profileSO.NearClipPlaneMeters).Within(TOLERANCE_METERS));
        }

        #endregion

        #region Private Methods

        private Plane CalculatePlane(
            float orthographicSizeMeters,
            float yawDegrees,
            out Vector3 cameraPositionMeters,
            out Quaternion cameraRotation)
        {
            _calculator.GetCameraPose(
                Vector3.zero,
                yawDegrees,
                _profileSO.PitchDegrees,
                _profileSO.CameraDistanceMeters,
                out cameraPositionMeters,
                out cameraRotation);
            return _calculator.CalculateNearFadePlane(cameraPositionMeters, cameraRotation, _profileSO, orthographicSizeMeters, ASPECT);
        }

        private static Vector3 ProjectOrthographicBottomEdgeToGround(
            Vector3 cameraPositionMeters,
            Quaternion cameraRotation,
            float orthographicSizeMeters)
        {
            var bottomEdgeRay = new Ray(
                cameraPositionMeters - cameraRotation * Vector3.up * orthographicSizeMeters,
                cameraRotation * Vector3.forward);
            new Plane(Vector3.up, Vector3.zero).Raycast(bottomEdgeRay, out float groundDistanceMeters);
            return bottomEdgeRay.GetPoint(groundDistanceMeters);
        }

        #endregion
    }
}
