using FakeMG.Framework;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.GodCamera
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.CAMERA + "/Camera Profile SO")]
    public class CameraProfileSO : ScriptableObject
    {
        [Title("Projection")]
        [SerializeField]
        [Tooltip("Determines whether zoom changes orthographic size or perspective camera distance.")]
        private CameraProjectionType _projectionType = CameraProjectionType.Orthographic;

        // [TitleGroup("Projection")]
        [SerializeField]
        [Range(1f, 89f)]
        // [SuffixLabel("degrees", overlay: true)]
        [Tooltip("Downward angle from the horizontal plane. Higher values look more directly at the ground.")]
        private float _pitchDegrees = 40f;

        [FoldoutGroup("Projection/Orthographic")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Distance between the camera and focus point in orthographic mode. This changes perspective depth without changing visible size.")]
        private float _cameraDistanceMeters = 18f;

        [FoldoutGroup("Projection/Orthographic")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Closest orthographic zoom. Orthographic size is half of the visible vertical span.")]
        private float _minimumOrthographicSizeMeters = 3f;

        [FoldoutGroup("Projection/Orthographic")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Farthest orthographic zoom. Orthographic size is half of the visible vertical span.")]
        private float _maximumOrthographicSizeMeters = 10f;

        [FoldoutGroup("Projection/Orthographic")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Orthographic size applied when the camera rig initializes.")]
        private float _defaultOrthographicSizeMeters = 6f;

        [FoldoutGroup("Projection/Orthographic")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Per-edge X/Z allowance beyond the camera bounds in orthographic mode.")]
        private Vector2 _orthographicBoundsOffsetMeters;

        [FoldoutGroup("Projection/Perspective")]
        [SerializeField]
        [Range(1f, 179f)]
        // [SuffixLabel("degrees", overlay: true)]
        [Tooltip("Vertical perspective field of view.")]
        private float _fieldOfViewDegrees = 35f;

        [FoldoutGroup("Projection/Perspective")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Closest perspective zoom, measured from the camera to its focus point.")]
        private float _minimumCameraDistanceMeters = 6f;

        [FoldoutGroup("Projection/Perspective")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Farthest perspective zoom, measured from the camera to its focus point.")]
        private float _maximumCameraDistanceMeters = 20f;

        [FoldoutGroup("Projection/Perspective")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Camera-to-focus distance applied when the camera rig initializes.")]
        private float _defaultCameraDistanceMeters = 12f;

        [FoldoutGroup("Projection/Perspective")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Per-edge X/Z allowance beyond the camera bounds in perspective mode.")]
        private Vector2 _perspectiveBoundsOffsetMeters;

        [FoldoutGroup("Projection/Clipping")]
        [SerializeField]
        [Min(0.001f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Closest distance rendered by the gameplay and Cinemachine cameras.")]
        private float _nearClipPlaneMeters = 0.3f;

        [FoldoutGroup("Projection/Clipping")]
        [SerializeField]
        [Min(0.01f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Farthest distance rendered by the gameplay and Cinemachine cameras.")]
        private float _farClipPlaneMeters = 100f;

        [FoldoutGroup("Projection/Near Fade")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Height above the ground at the bottom screen edge of the camera-facing fade plane. Objects using a camera dither fade material dissolve as they reach in front of it. Lower values fade more. In orthographic mode keep Camera Distance at least near clip + maximum size / tan(pitch) + this height × sin(pitch); otherwise the plane is held at the near clip plane when zoomed out and fades less there.")]
        private float _nearFadeHeightMeters = 8f;

        [FoldoutGroup("Projection/Near Fade")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Distance behind the fade plane over which an object goes from opaque to gone. 0 disables the fade.")]
        private float _nearFadeBandMeters = 0.3f;

        [FoldoutGroup("Projection/Cutaway")]
        [SerializeField]
        [Tooltip("Objects using a camera dither fade material dissolve while they stand between the camera and a cutaway area near the camera's focus point. The game publishes the areas, such as its playable ground.")]
        private bool _isCutawayEnabled = true;

        [FoldoutGroup("Projection/Cutaway")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Objects whose top is lower than this are never cut away, so ground cover such as grass stays.")]
        private float _cutawayMinimumHeightMeters = 2.5f;

        [FoldoutGroup("Projection/Cutaway")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("How much ground of a cutaway area an object must hide, both along and across the view, to be cut away. Keeps trees that only hide a thin strip, such as one beside a side edge whose canopy pokes over it. Avoid values near the width of common trees: those would flip between cut and kept by their random scale.")]
        private float _cutawayMinimumHiddenSizeMeters = 0.75f;

        [FoldoutGroup("Projection/Cutaway")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Objects hiding ground within this distance of the camera's focus point, measured on the ground along the view, are gone. Distance across the view is ignored so a whole row fades together. A focus outside the cutaway area counts from the nearest point inside it. Measured in meters, so the same objects fade at every zoom.")]
        private float _cutawayFocusRadiusMeters = 1.5f;

        [FoldoutGroup("Projection/Cutaway")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m", overlay: true)]
        [Tooltip("Distance past the focus radius over which an object goes from gone back to opaque, so the forest dissolves as the camera pans toward it.")]
        private float _cutawayFocusFadeMeters = 2.5f;

        [Title("Pan")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m/s", overlay: true)]
        [Tooltip("Maximum focus-point movement speed for directional and gamepad drag input.")]
        private float _panSpeedMetersPerSecond = 12f;

        // [TitleGroup("Pan")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("seconds", overlay: true)]
        [Tooltip("Time used to smooth directional pan velocity.")]
        private float _panSmoothingSeconds = 0.12f;

        // [TitleGroup("Pan")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("seconds", overlay: true)]
        [Tooltip("Time used to smooth pointer and gamepad drag movement.")]
        private float _dragPanSmoothingSeconds = 0.04f;

        [Title("Zoom")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m/s", overlay: true)]
        [Tooltip("Continuous zoom speed used by controller input.")]
        private float _zoomSpeedMetersPerSecond = 8f;

        // [TitleGroup("Zoom")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("m/step", overlay: true)]
        [Tooltip("Zoom change produced by one normalized mouse-wheel step.")]
        private float _pointerZoomSizeStepMeters = 1f;

        // [TitleGroup("Zoom")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("seconds", overlay: true)]
        [Tooltip("Time used to smooth zoom and its focus-position correction.")]
        private float _zoomSmoothingSeconds = 0.1f;

        [FoldoutGroup("Zoom/Anchoring")]
        [SerializeField]
        [Tooltip("World-space point kept stationary while zooming with the mouse wheel.")]
        private CameraZoomAnchorMode _mouseZoomAnchorMode = CameraZoomAnchorMode.PointerGroundPoint;

        [FoldoutGroup("Zoom/Anchoring")]
        [SerializeField]
        [Tooltip("World-space point kept stationary while zooming with a controller.")]
        private CameraZoomAnchorMode _controllerZoomAnchorMode = CameraZoomAnchorMode.ScreenCenter;

        [Title("Rotation")]
        [SerializeField]
        [Tooltip("Determines whether rotation input is ignored or applied in fixed steps.")]
        private CameraRotationMode _rotationMode = CameraRotationMode.Step;

        // [TitleGroup("Rotation")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("degrees", overlay: true)]
        [Tooltip("Yaw added for each left or right rotation command.")]
        private float _rotationStepDegrees = 90f;

        // [TitleGroup("Rotation")]
        [SerializeField]
        [Min(0f)]
        // [SuffixLabel("seconds", overlay: true)]
        [Tooltip("Time used to smooth yaw toward the requested rotation step.")]
        private float _rotationSmoothingSeconds = 0.18f;

        public CameraProjectionType ProjectionType => _projectionType;
        public float PitchDegrees => _pitchDegrees;
        public float CameraDistanceMeters => _cameraDistanceMeters;
        public float FieldOfViewDegrees => _fieldOfViewDegrees;
        public float NearClipPlaneMeters => _nearClipPlaneMeters;
        public float FarClipPlaneMeters => _farClipPlaneMeters;
        public float NearFadeHeightMeters => _nearFadeHeightMeters;
        public float NearFadeBandMeters => _nearFadeBandMeters;
        public bool IsCutawayEnabled => _isCutawayEnabled;
        public float CutawayMinimumHeightMeters => _cutawayMinimumHeightMeters;
        public float CutawayMinimumHiddenSizeMeters => _cutawayMinimumHiddenSizeMeters;
        public float CutawayFocusRadiusMeters => _cutawayFocusRadiusMeters;
        public float CutawayFocusFadeMeters => _cutawayFocusFadeMeters;
        public float PanSpeedMetersPerSecond => _panSpeedMetersPerSecond;
        public float PanSmoothingSeconds => _panSmoothingSeconds;
        public float DragPanSmoothingSeconds => _dragPanSmoothingSeconds;
        public float MinimumOrthographicSizeMeters => _minimumOrthographicSizeMeters;
        public float MaximumOrthographicSizeMeters => _maximumOrthographicSizeMeters;
        public float DefaultOrthographicSizeMeters => _defaultOrthographicSizeMeters;
        public float MinimumCameraDistanceMeters => _minimumCameraDistanceMeters;
        public float MaximumCameraDistanceMeters => _maximumCameraDistanceMeters;
        public float DefaultCameraDistanceMeters => _defaultCameraDistanceMeters;
        public Vector2 BoundsOffsetMeters => _projectionType == CameraProjectionType.Perspective
            ? _perspectiveBoundsOffsetMeters
            : _orthographicBoundsOffsetMeters;
        public float MinimumZoomMeters => _projectionType == CameraProjectionType.Perspective
            ? _minimumCameraDistanceMeters
            : _minimumOrthographicSizeMeters;
        public float MaximumZoomMeters => _projectionType == CameraProjectionType.Perspective
            ? _maximumCameraDistanceMeters
            : _maximumOrthographicSizeMeters;
        public float DefaultZoomMeters => _projectionType == CameraProjectionType.Perspective
            ? _defaultCameraDistanceMeters
            : _defaultOrthographicSizeMeters;
        public float ZoomSpeedMetersPerSecond => _zoomSpeedMetersPerSecond;
        public float PointerZoomSizeStepMeters => _pointerZoomSizeStepMeters;
        public float ZoomSmoothingSeconds => _zoomSmoothingSeconds;
        public CameraZoomAnchorMode MouseZoomAnchorMode => _mouseZoomAnchorMode;
        public CameraZoomAnchorMode ControllerZoomAnchorMode => _controllerZoomAnchorMode;
        public CameraRotationMode RotationMode => _rotationMode;
        public float RotationStepDegrees => _rotationStepDegrees;
        public float RotationSmoothingSeconds => _rotationSmoothingSeconds;

        #region Public Methods

        public float GetZoomMeters(CameraRigState cameraRigState)
        {
            return cameraRigState.GetZoomMeters(_projectionType);
        }

        public void SetZoomMeters(ref CameraRigState cameraRigState, float zoomMeters)
        {
            cameraRigState.SetZoomMeters(_projectionType, zoomMeters);
        }

        public float GetCameraDistanceMeters(CameraRigState cameraRigState)
        {
            return _projectionType == CameraProjectionType.Perspective
                ? cameraRigState.CameraDistanceMeters
                : _cameraDistanceMeters;
        }

        #endregion
    }
}
