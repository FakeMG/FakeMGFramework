using FakeMG.Localization.Editor;
using NUnit.Framework;

namespace FakeMG.Localization.Tests
{
    public sealed class LocAccessorCodeGeneratorTests
    {
        #region Public Methods

        [Test]
        public void Generate_RowWithoutParameters_WritesAParameterlessMethod()
        {
            string code = LocAccessorCodeGenerator.Generate(ParseTable("MainMenu", "Key,en\nWorlds,WORLDS"), "Game.Menu", "MainMenu.loc.csv");

            Assert.That(code, Does.Contain("namespace Game.Menu"));
            Assert.That(code, Does.Contain("public static class MainMenuText"));
            Assert.That(code, Does.Contain("public const string TABLE_NAME = \"MainMenu\";"));
            Assert.That(code, Does.Contain("public static string Worlds() => StringTableReader.Get(TABLE_NAME, \"Worlds\");"));
        }

        [Test]
        public void Generate_RowWithParameters_WritesTypedParametersAndPassesThemByName()
        {
            string code = LocAccessorCodeGenerator.Generate(
                ParseTable("MainMenu", "Key,Params,en\nRename,\"name:string, count:int\",Rename {name} {count}"),
                "Game.Menu",
                "MainMenu.loc.csv");

            Assert.That(code, Does.Contain("public static string Rename(string name, int count) =>"));
            Assert.That(code, Does.Contain("[\"name\"] = name,"));
            Assert.That(code, Does.Contain("[\"count\"] = count,"));
        }

        [Test]
        public void Generate_OnlyBuiltInParameterTypes_LeavesOutTheSystemUsing()
        {
            string code = LocAccessorCodeGenerator.Generate(ParseTable("Ui", "Key,Params,en\nCount,count:int,{count}"), "Game", "Ui.loc.csv");

            Assert.That(code, Does.Not.Contain("using System;"));
            Assert.That(code, Does.Contain("using System.Collections.Generic;"));
        }

        [Test]
        public void Generate_SystemParameterType_AddsTheSystemUsing()
        {
            string code = LocAccessorCodeGenerator.Generate(ParseTable("Ui", "Key,Params,en\nSaved,at:DateTime,{at}"), "Game", "Ui.loc.csv");

            Assert.That(code, Does.Contain("using System;"));
        }

        [Test]
        public void Generate_LookupKeys_GetNoMethod()
        {
            LocTable table = ParseTable("Mixed", "Key,en\nTitle,Title\nbrick.name,Brick");

            string code = LocAccessorCodeGenerator.Generate(table, "Game", "Mixed.loc.csv");

            Assert.That(code, Does.Contain("Title()"));
            Assert.That(code, Does.Not.Contain("brick"));
        }

        [Test]
        public void Generate_SourceText_IsNotCopiedIntoTheCode()
        {
            string code = LocAccessorCodeGenerator.Generate(ParseTable("Ui", "Key,en\nTip,Hot and sharp"), "Game", "Ui.loc.csv");

            Assert.That(code, Does.Not.Contain("Hot and sharp"));
        }

        [Test]
        public void HasAccessors_TableOfOnlyLookupKeys_IsFalse()
        {
            Assert.That(LocAccessorCodeGenerator.HasAccessors(ParseTable("Identity", "Key,en\nbrick.name,Brick")), Is.False);
        }

        [Test]
        public void GetClassName_AppendsTextToTheTableName()
        {
            Assert.That(LocAccessorCodeGenerator.GetClassName("MainMenu"), Is.EqualTo("MainMenuText"));
        }

        #endregion

        #region Private Methods

        private static LocTable ParseTable(string tableName, string csv) => LocTableParser.Parse(tableName, csv).Table;

        #endregion
    }
}
