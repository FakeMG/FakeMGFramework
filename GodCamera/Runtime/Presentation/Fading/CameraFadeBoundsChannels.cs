using System.Collections.Generic;
using UnityEngine;

namespace FakeMG.GodCamera
{
    /// <summary>
    /// Writes the per-vertex object bounds that shaders using CameraDitherFade.hlsl fade by. Give every vertex of
    /// one object the same bounds so the object fades as a whole, which is what lets merged meshes fade per object.
    /// </summary>
    public static class CameraFadeBoundsChannels
    {
        // Shaders using CameraDitherFade.hlsl must read these as their TEXCOORD3 and TEXCOORD4 vertex inputs.
        private const int BOUNDS_CENTER_UV_CHANNEL = 3;
        private const int BOUNDS_EXTENTS_UV_CHANNEL = 4;

        #region Public Methods

        /// <param name="boundsCentersOS">One entry per vertex, in the mesh's object space.</param>
        /// <param name="boundsExtentsOS">One entry per vertex, in the mesh's object space.</param>
        public static void Write(Mesh mesh, List<Vector3> boundsCentersOS, List<Vector3> boundsExtentsOS)
        {
            mesh.SetUVs(BOUNDS_CENTER_UV_CHANNEL, boundsCentersOS);
            mesh.SetUVs(BOUNDS_EXTENTS_UV_CHANNEL, boundsExtentsOS);
        }

        public static void Read(Mesh mesh, List<Vector3> boundsCentersOS, List<Vector3> boundsExtentsOS)
        {
            mesh.GetUVs(BOUNDS_CENTER_UV_CHANNEL, boundsCentersOS);
            mesh.GetUVs(BOUNDS_EXTENTS_UV_CHANNEL, boundsExtentsOS);
        }

        #endregion
    }
}
