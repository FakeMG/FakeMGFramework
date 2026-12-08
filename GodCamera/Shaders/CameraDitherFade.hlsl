#ifndef FAKEMG_CAMERA_DITHER_FADE_INCLUDED
#define FAKEMG_CAMERA_DITHER_FADE_INCLUDED

// Published through CameraDitherFadeGlobals. Globals stay out of UnityPerMaterial, which keeps the SRP Batcher working.
// Left unset (near band at 0, cutaway disabled), nothing fades.

// Near fade: objects dissolve as they reach in front of a camera-facing plane, before the near clip plane can slice them.
// xyz: camera forward, w: plane distance, so dot(xyz, positionWS) + w is how far a point lies beyond the plane.
float4 _NearCameraFadePlane;
float _NearCameraFadeBandMeters;

// Cutaway: objects dissolve while they stand between the camera and keep-visible ground near where the camera looks.
// Must match CameraDitherFadeGlobals.MAX_CUTAWAY_AREA_COUNT.
#define CAMERA_CUTAWAY_MAX_AREA_COUNT 8
// xy: minimum XZ corner, zw: maximum XZ corner, in meters, of rects on the y = 0 ground.
float4 _CameraCutawayAreasXZ[CAMERA_CUTAWAY_MAX_AREA_COUNT];
float _CameraCutawayAreaCount;
float _CameraCutawayIsEnabled;
float _CameraCutawayMinimumHeightMeters;
float _CameraCutawayMinimumHiddenSizeMeters;
// xy: the camera rig's focus point on the ground, in meters (world XZ).
float4 _CameraCutawayFocusPositionXZ;
float _CameraCutawayFocusRadiusMeters;
float _CameraCutawayFocusFadeMeters;

static const float BAYER_4X4_THRESHOLDS01[16] =
{
     0.5 / 16.0,  8.5 / 16.0,  2.5 / 16.0, 10.5 / 16.0,
    12.5 / 16.0,  4.5 / 16.0, 14.5 / 16.0,  6.5 / 16.0,
     3.5 / 16.0, 11.5 / 16.0,  1.5 / 16.0,  9.5 / 16.0,
    15.5 / 16.0,  7.5 / 16.0, 13.5 / 16.0,  5.5 / 16.0
};

// The bounds corner nearest the camera decides, so the object is gone before any part of it can reach the near clip plane.
float CalculateNearFadeVisibility01(float3 boundsCenterWS, float3 boundsExtentsWS)
{
    if (_NearCameraFadeBandMeters <= 0.0)
    {
        return 1.0;
    }

    float3 planeNormalWS = _NearCameraFadePlane.xyz;
    float nearestDistanceBeyondPlaneMeters =
        dot(planeNormalWS, boundsCenterWS) + _NearCameraFadePlane.w - dot(boundsExtentsWS, abs(planeNormalWS));
    return saturate(nearestDistanceBeyondPlaneMeters / _NearCameraFadeBandMeters);
}

// The ground an object hides is approximated by the box from its footprint to where its top projects onto y = 0 along the
// view direction. The box is tightest while the camera yaw is a multiple of 90 degrees and slightly generous in between.
// Where it overlaps the keep-visible areas is the ground the object hides. Objects lower than the minimum height never
// fade, so ground cover such as grass stays even where it hides the edge.
// Which objects hide that ground depends only on yaw and pitch in orthographic mode, so on its own it would remove them
// for good. Fading by the distance along the view from that hidden ground to the focus point keeps the forest standing
// until the camera looks toward the ground it hides, and dissolves it as the camera pans in.
float CalculateCutawayVisibility01(float3 boundsCenterWS, float3 boundsExtentsWS)
{
    if (_CameraCutawayIsEnabled < 0.5 || _CameraCutawayAreaCount < 0.5)
    {
        return 1.0;
    }

    float topHeightMeters = boundsCenterWS.y + boundsExtentsWS.y;
    float3 viewDirectionWS = -GetWorldSpaceNormalizeViewDir(boundsCenterWS);
    if (topHeightMeters < _CameraCutawayMinimumHeightMeters || viewDirectionWS.y > -0.01)
    {
        return 1.0;
    }

    float2 topShiftMetersXZ = viewDirectionWS.xz * (topHeightMeters / -viewDirectionWS.y);
    float2 footprintMinMetersXZ = boundsCenterWS.xz - boundsExtentsWS.xz;
    float2 footprintMaxMetersXZ = boundsCenterWS.xz + boundsExtentsWS.xz;
    // Trees and rocks peak near their middle, so only the top center is projected; the full top face would claim ground
    // a canopy's width beyond what the object really covers.
    float2 topCenterOnGroundMetersXZ = boundsCenterWS.xz + topShiftMetersXZ;
    float2 hiddenMinMetersXZ = min(footprintMinMetersXZ, topCenterOnGroundMetersXZ);
    float2 hiddenMaxMetersXZ = max(footprintMaxMetersXZ, topCenterOnGroundMetersXZ);

    // The hidden patch counts by its smaller side measured along and across the view: a tree in front of the edge hides a
    // patch that is deep and wide, while a tree beside a side edge whose canopy pokes over it hides only a long thin strip.
    float2 alongViewWeightsXZ = abs(normalize(viewDirectionWS.xz));
    float2 acrossViewWeightsXZ = alongViewWeightsXZ.yx;
    float2 focusPositionMetersXZ = _CameraCutawayFocusPositionXZ.xy;
    float nearestHiddenGroundToFocusMeters = 1.0e6;
    uint areaCount = min((uint)_CameraCutawayAreaCount, (uint)CAMERA_CUTAWAY_MAX_AREA_COUNT);
    for (uint areaIndex = 0u; areaIndex < areaCount; areaIndex++)
    {
        float4 areaMetersXZ = _CameraCutawayAreasXZ[areaIndex];
        float2 overlapMeters = min(hiddenMaxMetersXZ, areaMetersXZ.zw) - max(hiddenMinMetersXZ, areaMetersXZ.xy);
        float hiddenAlongViewMeters = dot(alongViewWeightsXZ, overlapMeters);
        float hiddenAcrossViewMeters = dot(acrossViewWeightsXZ, overlapMeters);
        if (overlapMeters.x > 0.0 && overlapMeters.y > 0.0
            && min(hiddenAlongViewMeters, hiddenAcrossViewMeters) > _CameraCutawayMinimumHiddenSizeMeters)
        {
            float2 hiddenGroundMinMetersXZ = max(hiddenMinMetersXZ, areaMetersXZ.xy);
            float2 hiddenGroundMaxMetersXZ = min(hiddenMaxMetersXZ, areaMetersXZ.zw);
            // Looking past the edge at the forest itself still counts as looking at the edge it hides.
            float2 focusInAreaMetersXZ = clamp(focusPositionMetersXZ, areaMetersXZ.xy, areaMetersXZ.zw);
            float2 focusOutsideMetersXZ = max(max(hiddenGroundMinMetersXZ - focusInAreaMetersXZ, focusInAreaMetersXZ - hiddenGroundMaxMetersXZ), 0.0);
            // Only the distance along the view counts, so the whole row of trees across the screen fades together.
            nearestHiddenGroundToFocusMeters = min(nearestHiddenGroundToFocusMeters, dot(alongViewWeightsXZ, focusOutsideMetersXZ));
        }
    }

    return saturate((nearestHiddenGroundToFocusMeters - _CameraCutawayFocusRadiusMeters) / max(_CameraCutawayFocusFadeMeters, 0.001));
}

// Every vertex of one object carries the same bounds, so the whole object gets one visibility instead of being sliced.
float CalculateCameraFadeVisibility01(float3 fadeBoundsCenterOS, float3 fadeBoundsExtentsOS)
{
    float3 boundsCenterWS = TransformObjectToWorld(fadeBoundsCenterOS);
    float3 boundsExtentsWS = mul(abs((float3x3)GetObjectToWorldMatrix()), fadeBoundsExtentsOS);
    return min(
        CalculateNearFadeVisibility01(boundsCenterWS, boundsExtentsWS),
        CalculateCutawayVisibility01(boundsCenterWS, boundsExtentsWS));
}

float GetBayerThreshold01(float2 pixelPosition)
{
    uint2 cell = uint2(pixelPosition) % 4u;
    return BAYER_4X4_THRESHOLDS01[cell.y * 4u + cell.x];
}

// pixelPosition is the fragment's SV_POSITION.xy.
void ClipCameraDither(float visibility01, float2 pixelPosition)
{
    clip(visibility01 - GetBayerThreshold01(pixelPosition));
}

#endif
