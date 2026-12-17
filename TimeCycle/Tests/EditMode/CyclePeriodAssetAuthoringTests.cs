using System;
using FakeMG.TimeCycle.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FakeMG.TimeCycle.Tests.EditMode
{
    public sealed class CyclePeriodAssetAuthoringTests
    {
        private string _testRootPath;
        private string _assetFolderPath;

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            string folderName = "_TimeCycleAuthoringTests_" + Guid.NewGuid().ToString("N");
            _testRootPath = "Assets/" + folderName;
            AssetDatabase.CreateFolder("Assets", folderName);
            AssetDatabase.CreateFolder(_testRootPath, "Editor");
            _assetFolderPath = _testRootPath + "/Editor";
        }

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(_testRootPath);

        [Test]
        public void FileRenamePreservesPeriodAssetAndGuid()
        {
            CyclePeriodSO originalSO = CyclePeriodAssetAuthoring.CreateOrUpdatePeriodSO(_assetFolderPath, "dawn");
            string originalPath = AssetDatabase.GetAssetPath(originalSO);
            string originalGuid = AssetDatabase.AssetPathToGUID(originalPath);
            Assert.That(AssetDatabase.RenameAsset(originalPath, "Renamed Dawn"), Is.Empty);

            CyclePeriodSO renamedSO = CyclePeriodAssetAuthoring.CreateOrUpdatePeriodSO(_assetFolderPath, "dawn");

            Assert.That(renamedSO, Is.SameAs(originalSO));
            Assert.That(renamedSO.PeriodId, Is.EqualTo(new CyclePeriodId("dawn")));
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(renamedSO)), Is.EqualTo(originalGuid));
            Assert.That(AssetDatabase.FindAssets("t:CyclePeriodSO", new[] { _assetFolderPath }).Length, Is.EqualTo(1));
        }

        [Test]
        public void ExistingDuplicateIdentitiesAreRejected()
        {
            CyclePeriodAssetAuthoring.CreateOrUpdatePeriodSO(_assetFolderPath, "dawn");
            var duplicateSO = ScriptableObject.CreateInstance<CyclePeriodSO>();
            duplicateSO.ConfigureForEditor("dawn");
            AssetDatabase.CreateAsset(duplicateSO, _assetFolderPath + "/Duplicate.asset");

            Assert.Throws<InvalidOperationException>(
                () => CyclePeriodAssetAuthoring.CreateOrUpdatePeriodSO(_assetFolderPath, "dawn"));
        }

        #endregion
    }
}
