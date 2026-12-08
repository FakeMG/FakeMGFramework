using System.Collections.Generic;
using FakeMG.Framework;
using UnityEngine;

namespace FakeMG.GodCamera
{
    /// <summary>
    /// Writes the global shader state read by CameraDitherFade.hlsl. The camera rig publishes how objects fade; whoever owns
    /// the ground that must stay visible publishes the cutaway areas.
    /// </summary>
    public static class CameraDitherFadeGlobals
    {
        // Must match CAMERA_CUTAWAY_MAX_AREA_COUNT in CameraDitherFade.hlsl.
        public const int MAX_CUTAWAY_AREA_COUNT = 8;

        private static readonly int NEAR_FADE_PLANE_ID = Shader.PropertyToID("_NearCameraFadePlane");
        private static readonly int NEAR_FADE_BAND_METERS_ID = Shader.PropertyToID("_NearCameraFadeBandMeters");
        private static readonly int CUTAWAY_AREAS_ID = Shader.PropertyToID("_CameraCutawayAreasXZ");
        private static readonly int CUTAWAY_AREA_COUNT_ID = Shader.PropertyToID("_CameraCutawayAreaCount");
        private static readonly int CUTAWAY_IS_ENABLED_ID = Shader.PropertyToID("_CameraCutawayIsEnabled");
        private static readonly int CUTAWAY_MINIMUM_HEIGHT_METERS_ID = Shader.PropertyToID("_CameraCutawayMinimumHeightMeters");
        private static readonly int CUTAWAY_MINIMUM_HIDDEN_SIZE_METERS_ID = Shader.PropertyToID("_CameraCutawayMinimumHiddenSizeMeters");
        private static readonly int CUTAWAY_FOCUS_POSITION_XZ_ID = Shader.PropertyToID("_CameraCutawayFocusPositionXZ");
        private static readonly int CUTAWAY_FOCUS_RADIUS_METERS_ID = Shader.PropertyToID("_CameraCutawayFocusRadiusMeters");
        private static readonly int CUTAWAY_FOCUS_FADE_METERS_ID = Shader.PropertyToID("_CameraCutawayFocusFadeMeters");

        // Unity fixes a global array's length on its first upload, so the full capacity is always sent.
        private static readonly Vector4[] _cutawayAreasXZ = new Vector4[MAX_CUTAWAY_AREA_COUNT];

        #region Public Methods

        public static void PublishFadeSettings(Plane nearFadePlane, Vector3 focusPositionMeters, CameraProfileSO profileSO)
        {
            Vector3 normal = nearFadePlane.normal;
            Shader.SetGlobalVector(NEAR_FADE_PLANE_ID, new Vector4(normal.x, normal.y, normal.z, nearFadePlane.distance));
            Shader.SetGlobalFloat(NEAR_FADE_BAND_METERS_ID, profileSO.NearFadeBandMeters);
            Shader.SetGlobalFloat(CUTAWAY_IS_ENABLED_ID, profileSO.IsCutawayEnabled ? 1f : 0f);
            Shader.SetGlobalFloat(CUTAWAY_MINIMUM_HEIGHT_METERS_ID, profileSO.CutawayMinimumHeightMeters);
            Shader.SetGlobalFloat(CUTAWAY_MINIMUM_HIDDEN_SIZE_METERS_ID, profileSO.CutawayMinimumHiddenSizeMeters);
            Shader.SetGlobalVector(CUTAWAY_FOCUS_POSITION_XZ_ID, new Vector4(focusPositionMeters.x, focusPositionMeters.z));
            Shader.SetGlobalFloat(CUTAWAY_FOCUS_RADIUS_METERS_ID, profileSO.CutawayFocusRadiusMeters);
            Shader.SetGlobalFloat(CUTAWAY_FOCUS_FADE_METERS_ID, profileSO.CutawayFocusFadeMeters);
        }

        /// <summary>Stops every fade, so objects are not left faded by a camera that no longer drives them.</summary>
        public static void DisableFades()
        {
            Shader.SetGlobalFloat(NEAR_FADE_BAND_METERS_ID, 0f);
            Shader.SetGlobalFloat(CUTAWAY_IS_ENABLED_ID, 0f);
        }

        /// <param name="areasMetersXZ">Rects on the y = 0 ground, with Rect.y as world Z.</param>
        public static void PublishCutawayAreas(IReadOnlyList<Rect> areasMetersXZ)
        {
            if (areasMetersXZ.Count > MAX_CUTAWAY_AREA_COUNT)
            {
                Echo.Error($"Only the first {MAX_CUTAWAY_AREA_COUNT} of {areasMetersXZ.Count} cutaway areas are kept visible.");
            }

            int areaCount = Mathf.Min(areasMetersXZ.Count, MAX_CUTAWAY_AREA_COUNT);
            for (int areaIndex = 0; areaIndex < areaCount; areaIndex++)
            {
                Rect areaMetersXZ = areasMetersXZ[areaIndex];
                _cutawayAreasXZ[areaIndex] = new Vector4(areaMetersXZ.xMin, areaMetersXZ.yMin, areaMetersXZ.xMax, areaMetersXZ.yMax);
            }
            Shader.SetGlobalVectorArray(CUTAWAY_AREAS_ID, _cutawayAreasXZ);
            Shader.SetGlobalFloat(CUTAWAY_AREA_COUNT_ID, areaCount);
        }

        public static void ClearCutawayAreas()
        {
            Shader.SetGlobalFloat(CUTAWAY_AREA_COUNT_ID, 0f);
        }

        #endregion
    }
}
