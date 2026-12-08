using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FakeMG.GodCamera.Tests
{
    public sealed class CameraDitherFadeGlobalsTests
    {
        private const string AREAS_PROPERTY = "_CameraCutawayAreasXZ";
        private const string AREA_COUNT_PROPERTY = "_CameraCutawayAreaCount";

        #region Public Methods

        [TearDown]
        public void TearDown()
        {
            CameraDitherFadeGlobals.ClearCutawayAreas();
        }

        [Test]
        public void PublishCutawayAreas_SendsEachRectAsMinAndMaxCorners()
        {
            var areasMetersXZ = new List<Rect> { Rect.MinMaxRect(-20f, -20f, 21f, 21f), Rect.MinMaxRect(-6f, 21f, 7f, 29.5f) };

            CameraDitherFadeGlobals.PublishCutawayAreas(areasMetersXZ);

            Vector4[] publishedAreas = Shader.GetGlobalVectorArray(AREAS_PROPERTY);
            Assert.That(Shader.GetGlobalFloat(AREA_COUNT_PROPERTY), Is.EqualTo(2f));
            Assert.That(publishedAreas, Has.Length.EqualTo(CameraDitherFadeGlobals.MAX_CUTAWAY_AREA_COUNT));
            Assert.That(publishedAreas[0], Is.EqualTo(new Vector4(-20f, -20f, 21f, 21f)));
            Assert.That(publishedAreas[1], Is.EqualTo(new Vector4(-6f, 21f, 7f, 29.5f)));
        }

        [Test]
        public void PublishCutawayAreas_PastCapacity_KeepsTheFirstAreasAndReportsTheRest()
        {
            var areasMetersXZ = new List<Rect>();
            for (int areaIndex = 0; areaIndex <= CameraDitherFadeGlobals.MAX_CUTAWAY_AREA_COUNT; areaIndex++)
            {
                areasMetersXZ.Add(new Rect(areaIndex, 0f, 1f, 1f));
            }
            LogAssert.Expect(LogType.Error, new Regex("cutaway areas"));

            CameraDitherFadeGlobals.PublishCutawayAreas(areasMetersXZ);

            Assert.That(Shader.GetGlobalFloat(AREA_COUNT_PROPERTY), Is.EqualTo(CameraDitherFadeGlobals.MAX_CUTAWAY_AREA_COUNT));
        }

        [Test]
        public void ClearCutawayAreas_LeavesNoAreaToKeepVisible()
        {
            CameraDitherFadeGlobals.PublishCutawayAreas(new List<Rect> { new(0f, 0f, 1f, 1f) });

            CameraDitherFadeGlobals.ClearCutawayAreas();

            Assert.That(Shader.GetGlobalFloat(AREA_COUNT_PROPERTY), Is.EqualTo(0f));
        }

        #endregion
    }
}
