using System;
using System.IO;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A start from the graphics states Unity has saved can crash as the game closes (2026-12-26). A folder in the file's place lets
    /// Unity neither read nor write them.
    /// </summary>
    public sealed class SavedGraphicsStatesTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "GravelightTest_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_folder, true);

        [Test]
        public void WhatIsSaved_IsGone_AndNothingCanBeSavedInItsPlace()
        {
            string games = Path.Combine(_folder, SavedGraphicsStates.GamesFile), editors = Path.Combine(_folder, SavedGraphicsStates.EditorsFile);
            File.WriteAllText(games, "states of the last start");
            File.WriteAllText(editors, "the editor's own");

            Assert.IsTrue(SavedGraphicsStates.Refuse(_folder, SavedGraphicsStates.GamesFile));

            Assert.IsFalse(File.Exists(games), "the saved states are gone");
            Assert.That(() => File.WriteAllText(games, "states of this start"), Throws.InstanceOf<UnauthorizedAccessException>().Or.InstanceOf<IOException>(), "nothing can be saved there");
            Assert.AreEqual("the editor's own", File.ReadAllText(editors), "the other file stays as it is");
        }

        [Test]
        public void EveryFurtherStart_FindsItRefusedAlready_AndTheFirstMakesTheFolder()
        {
            string never = Path.Combine(_folder, "never made");
            Assert.IsTrue(SavedGraphicsStates.Refuse(never, SavedGraphicsStates.GamesFile), "the first start of all, before Unity has made its folder");
            Assert.IsTrue(SavedGraphicsStates.Refuse(never, SavedGraphicsStates.GamesFile), "the next one");
            Assert.IsTrue(Directory.Exists(Path.Combine(never, SavedGraphicsStates.GamesFile)));
        }

        [Test]
        public void AFileInUse_IsLeftAlone()
        {
            string games = Path.Combine(_folder, SavedGraphicsStates.GamesFile);
            File.WriteAllText(games, "states another copy of the game is reading");
            using (new FileStream(games, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.IsFalse(SavedGraphicsStates.Refuse(_folder, SavedGraphicsStates.GamesFile));
            Assert.IsTrue(File.Exists(games));
        }

        [Test]
        public void TheEditor_RefusesItsOwn()
        {
            Assert.IsTrue(Directory.Exists(Path.Combine(Application.temporaryCachePath, SavedGraphicsStates.EditorsFile)), "else a test run can end with a crash after every test has passed");
        }
    }
}
