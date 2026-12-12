using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StarHaul.Tests.EditMode.Architecture
{
    /// <summary>
    /// Story 087 (ADR-0004 D4): the nine game assemblies exist at
    /// <c>StarHaul/Assets/Scripts/&lt;Name&gt;/StarHaul.&lt;Name&gt;.asmdef</c> with exactly the
    /// references and flags of D4's table. The table is held as a constant fixture copied
    /// from the ADR (not computed); every <c>StarHaul.*.asmdef</c> is parsed with
    /// <see cref="JsonUtility"/> and compared to it. Reading the project's own asmdef files
    /// from disk is the point of the real-file test (a deliberate exception to "no file I/O");
    /// the negative controls feed fixture texts and never touch disk.
    /// </summary>
    public class AssemblyGraphTests
    {
        private const string ScriptsFolder = "Scripts";
        private const string GuidPrefix = "GUID:";
        private const string EditorPlatform = "Editor";
        private const string DevToolsConstraint = "UNITY_EDITOR || DEVELOPMENT_BUILD";

        /// <summary>One row of ADR-0004 D4's assembly table.</summary>
        private sealed class ExpectedAssembly
        {
            public string ShortName;
            public string[] References;
            public bool NoEngineReferences;
            public string[] IncludePlatforms;
            public string[] DefineConstraints;

            public string Name => "StarHaul." + ShortName;
            public string ExpectedPath => ScriptsFolder + "/" + ShortName + "/" + Name + ".asmdef";
        }

        /// <summary>
        /// ADR-0004 D4 (version 2026-11-30), copied by hand. DevTools' references are the
        /// story 087 pin of "all of the above, one way": everything except the Editor-only
        /// StarHaul.Data.Editor and the NGO package.
        /// </summary>
        private static readonly ExpectedAssembly[] D4Table =
        {
            new ExpectedAssembly
            {
                ShortName = "Core", References = new string[0], NoEngineReferences = true,
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Simulation", References = new[] { "StarHaul.Core" }, NoEngineReferences = true,
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Data", References = new[] { "StarHaul.Core", "StarHaul.Simulation" },
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Data.Editor",
                References = new[] { "StarHaul.Data", "StarHaul.Core", "StarHaul.Simulation" },
                IncludePlatforms = new[] { EditorPlatform }, DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Persistence", References = new[] { "StarHaul.Simulation", "StarHaul.Core" },
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Authority",
                References = new[]
                {
                    "StarHaul.Core", "StarHaul.Simulation", "StarHaul.Data", "StarHaul.Persistence",
                    "Unity.Netcode.Runtime",
                },
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "Presentation",
                References = new[] { "StarHaul.Core", "StarHaul.Simulation", "StarHaul.Data", "StarHaul.Authority" },
                IncludePlatforms = new string[0], DefineConstraints = new string[0],
            },
            new ExpectedAssembly
            {
                ShortName = "DevTools",
                References = new[]
                {
                    "StarHaul.Core", "StarHaul.Simulation", "StarHaul.Data", "StarHaul.Persistence",
                    "StarHaul.Authority", "StarHaul.Presentation",
                },
                IncludePlatforms = new string[0], DefineConstraints = new[] { DevToolsConstraint },
            },
            new ExpectedAssembly
            {
                ShortName = "DevTools.Editor", References = new[] { "StarHaul.DevTools", "StarHaul.Data.Editor" },
                IncludePlatforms = new[] { EditorPlatform }, DefineConstraints = new string[0],
            },
        };

        /// <summary>The asmdef fields this test reads; absent arrays parse as null, absent bools as false.</summary>
        /// <remarks>Field names are lower-case because they must match the asmdef JSON keys.</remarks>
        [Serializable]
        internal sealed class AsmdefFields
        {
            public string name;
            public string[] references;
            public bool noEngineReferences;
            public string[] includePlatforms;
            public string[] defineConstraints;
        }

        // ---------------------------------------------------------------- real files

        [Test]
        public void RealAsmdefFiles_MatchAdr0004D4Table()
        {
            // Arrange
            string assetsRoot = Application.dataPath.Replace('\\', '/');
            string scriptsRoot = Path.Combine(assetsRoot, ScriptsFolder);
            var files = new Dictionary<string, string>();
            if (Directory.Exists(scriptsRoot))
            {
                foreach (string file in Directory.GetFiles(scriptsRoot, "StarHaul.*.asmdef", SearchOption.AllDirectories))
                {
                    string fullPath = file.Replace('\\', '/');
                    files[fullPath.Substring(assetsRoot.Length + 1)] = File.ReadAllText(file);
                }
            }

            // Act
            List<string> failures = CheckAssemblies(files);

            // Assert
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // ---------------------------------------------------------------- fixture controls

        [Test]
        public void ValidFixtureSet_ProducesNoFailures()
        {
            List<string> failures = CheckAssemblies(BuildValidSet());

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void MissingAssembly_Persistence_ReportsMissingAssembly()
        {
            Dictionary<string, string> files = BuildValidSet();
            files.Remove(Row("Persistence").ExpectedPath);

            AssertSingleFailure(files, "missing assembly StarHaul.Persistence");
        }

        [Test]
        public void ExtraReference_DataReferencesAuthority_ReportsUnexpectedReference()
        {
            Dictionary<string, string> files = BuildValidSet();
            files[Row("Data").ExpectedPath] = AsmdefText(
                "StarHaul.Data", new[] { "StarHaul.Core", "StarHaul.Simulation", "StarHaul.Authority" }, new string[0], new string[0], false);

            AssertSingleFailure(files, "StarHaul.Data references: unexpected StarHaul.Authority");
        }

        [Test]
        public void MissingReference_DataWithoutSimulation_ReportsMissingReference()
        {
            Dictionary<string, string> files = BuildValidSet();
            files[Row("Data").ExpectedPath] = AsmdefText(
                "StarHaul.Data", new[] { "StarHaul.Core" }, new string[0], new string[0], false);

            AssertSingleFailure(files, "StarHaul.Data references: missing StarHaul.Simulation");
        }

        [Test]
        public void GuidReference_Core_ReportsGuidNotAllowed()
        {
            Dictionary<string, string> files = BuildValidSet();
            files[Row("Core").ExpectedPath] = AsmdefText(
                "StarHaul.Core", new[] { "GUID:0123abcd0123abcd0123abcd0123abcd" }, new string[0], new string[0], true);

            AssertSingleFailure(files, "StarHaul.Core references: GUID reference not allowed");
        }

        [TestCase("Core", false)]
        [TestCase("Core", null)]
        [TestCase("Simulation", false)]
        [TestCase("Simulation", null)]
        public void NoEngineReferences_FalseOrAbsent_OnEngineFreeAssembly_ReportsNoEngineReferences(
            string shortName, bool? noEngineReferences)
        {
            ExpectedAssembly row = Row(shortName);
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = AsmdefText(
                row.Name, row.References, row.IncludePlatforms, row.DefineConstraints, noEngineReferences);

            AssertSingleFailure(files, row.Name + " noEngineReferences: expected true, found false");
        }

        [TestCase("Data.Editor", true)]
        [TestCase("Data.Editor", false)]
        [TestCase("DevTools.Editor", true)]
        [TestCase("DevTools.Editor", false)]
        public void IncludePlatforms_EmptyOrAbsent_OnEditorAssembly_ReportsIncludePlatforms(
            string shortName, bool writeEmptyArray)
        {
            ExpectedAssembly row = Row(shortName);
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = AsmdefText(
                row.Name, row.References, writeEmptyArray ? new string[0] : null, row.DefineConstraints, false);

            AssertSingleFailure(files, row.Name + " includePlatforms: expected [Editor], found []");
        }

        [TestCase(new string[0], "[]")]
        [TestCase(null, "[]")]
        [TestCase(new[] { "UNITY_EDITOR" }, "[UNITY_EDITOR]")]
        public void DefineConstraints_MissingDevToolsConstraint_ReportsDefineConstraints(
            string[] constraints, string foundText)
        {
            ExpectedAssembly row = Row("DevTools");
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = AsmdefText(row.Name, row.References, row.IncludePlatforms, constraints, false);

            AssertSingleFailure(
                files, "StarHaul.DevTools defineConstraints: expected [" + DevToolsConstraint + "], found " + foundText);
        }

        [Test]
        public void DevToolsReferencesDataEditor_ReportsUnexpectedReference()
        {
            ExpectedAssembly row = Row("DevTools");
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = AsmdefText(
                row.Name, row.References.Concat(new[] { "StarHaul.Data.Editor" }).ToArray(),
                row.IncludePlatforms, row.DefineConstraints, false);

            AssertSingleFailure(files, "StarHaul.DevTools references: unexpected StarHaul.Data.Editor");
        }

        [Test]
        public void ReferencesInDifferentOrder_ProducesNoFailures()
        {
            ExpectedAssembly row = Row("Authority");
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = AsmdefText(
                row.Name, row.References.Reverse().ToArray(), row.IncludePlatforms, row.DefineConstraints, false);

            List<string> failures = CheckAssemblies(files);

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void AsmdefInWrongFolder_ReportsPath()
        {
            ExpectedAssembly row = Row("Core");
            Dictionary<string, string> files = BuildValidSet();
            string text = files[row.ExpectedPath];
            files.Remove(row.ExpectedPath);
            files["Scripts/Core/Sub/StarHaul.Core.asmdef"] = text;

            AssertSingleFailure(
                files, "StarHaul.Core path: expected Scripts/Core/StarHaul.Core.asmdef, found Scripts/Core/Sub/StarHaul.Core.asmdef");
        }

        [Test]
        public void ExtraStarHaulAssembly_ReportsUnexpectedAssembly()
        {
            Dictionary<string, string> files = BuildValidSet();
            files["Scripts/Extra/StarHaul.Extra.asmdef"] =
                AsmdefText("StarHaul.Extra", new string[0], new string[0], new string[0], false);

            AssertSingleFailure(files, "unexpected assembly StarHaul.Extra at Scripts/Extra/StarHaul.Extra.asmdef");
        }

        [Test]
        public void InvalidJson_ReportsPath()
        {
            ExpectedAssembly row = Row("Core");
            Dictionary<string, string> files = BuildValidSet();
            files[row.ExpectedPath] = "{ \"name\": ";

            List<string> failures = CheckAssemblies(files);

            CollectionAssert.AreEquivalent(
                new[] { row.ExpectedPath + ": not valid asmdef JSON", "missing assembly StarHaul.Core" }, failures);
        }

        // ---------------------------------------------------------------- comparison

        /// <summary>
        /// Compares a set of asmdef files with <see cref="D4Table"/>. Keys are paths relative to
        /// <c>Assets/</c> with forward slashes; values are the file texts. Returns one message per
        /// deviation, each naming the assembly (or the path) and the field; empty when all match.
        /// </summary>
        private static List<string> CheckAssemblies(IReadOnlyDictionary<string, string> files)
        {
            var failures = new List<string>();
            var found = new HashSet<string>();

            foreach (KeyValuePair<string, string> file in files.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                AsmdefFields parsed;
                try
                {
                    parsed = JsonUtility.FromJson<AsmdefFields>(file.Value);
                }
                catch (ArgumentException)
                {
                    parsed = null;
                }

                if (parsed == null || string.IsNullOrEmpty(parsed.name))
                {
                    failures.Add(file.Key + ": not valid asmdef JSON");
                    continue;
                }

                ExpectedAssembly row = D4Table.FirstOrDefault(r => r.Name == parsed.name);
                if (row == null)
                {
                    failures.Add("unexpected assembly " + parsed.name + " at " + file.Key);
                    continue;
                }

                if (!found.Add(row.Name))
                {
                    failures.Add("duplicate assembly " + row.Name + " at " + file.Key);
                    continue;
                }

                if (file.Key != row.ExpectedPath)
                {
                    failures.Add(row.Name + " path: expected " + row.ExpectedPath + ", found " + file.Key);
                }

                string[] references = parsed.references ?? new string[0];
                if (references.Any(r => r.StartsWith(GuidPrefix, StringComparison.OrdinalIgnoreCase)))
                {
                    failures.Add(row.Name + " references: GUID reference not allowed");
                }

                var namedReferences = new HashSet<string>(
                    references.Where(r => !r.StartsWith(GuidPrefix, StringComparison.OrdinalIgnoreCase)));
                foreach (string missing in row.References.Where(r => !namedReferences.Contains(r)))
                {
                    failures.Add(row.Name + " references: missing " + missing);
                }

                foreach (string unexpected in namedReferences.Where(r => !row.References.Contains(r)).OrderBy(r => r, StringComparer.Ordinal))
                {
                    failures.Add(row.Name + " references: unexpected " + unexpected);
                }

                if (parsed.noEngineReferences != row.NoEngineReferences)
                {
                    failures.Add(row.Name + " noEngineReferences: expected " + Lower(row.NoEngineReferences)
                        + ", found " + Lower(parsed.noEngineReferences));
                }

                CompareSet(failures, row.Name, "includePlatforms", row.IncludePlatforms, parsed.includePlatforms);
                CompareSet(failures, row.Name, "defineConstraints", row.DefineConstraints, parsed.defineConstraints);
            }

            foreach (ExpectedAssembly row in D4Table.Where(r => !found.Contains(r.Name)))
            {
                failures.Add("missing assembly " + row.Name);
            }

            return failures;
        }

        private static void CompareSet(List<string> failures, string assembly, string field, string[] expected, string[] actual)
        {
            string[] actualValues = actual ?? new string[0];
            if (!new HashSet<string>(expected).SetEquals(actualValues))
            {
                failures.Add(assembly + " " + field + ": expected [" + string.Join(", ", expected)
                    + "], found [" + string.Join(", ", actualValues) + "]");
            }
        }

        private static string Lower(bool value) => value ? "true" : "false";

        // ---------------------------------------------------------------- fixture texts

        private static ExpectedAssembly Row(string shortName) => D4Table.Single(r => r.ShortName == shortName);

        /// <summary>One correct asmdef text per D4 row, keyed by its expected path.</summary>
        private static Dictionary<string, string> BuildValidSet()
        {
            return D4Table.ToDictionary(
                r => r.ExpectedPath,
                r => AsmdefText(r.Name, r.References, r.IncludePlatforms, r.DefineConstraints, r.NoEngineReferences));
        }

        /// <summary>Writes asmdef JSON; a null array or null bool omits that field.</summary>
        private static string AsmdefText(
            string name, string[] references, string[] includePlatforms, string[] defineConstraints, bool? noEngineReferences)
        {
            var fields = new List<string> { "\"name\": \"" + name + "\"" };
            if (references != null) fields.Add("\"references\": " + JsonArray(references));
            if (includePlatforms != null) fields.Add("\"includePlatforms\": " + JsonArray(includePlatforms));
            if (defineConstraints != null) fields.Add("\"defineConstraints\": " + JsonArray(defineConstraints));
            if (noEngineReferences.HasValue) fields.Add("\"noEngineReferences\": " + Lower(noEngineReferences.Value));
            fields.Add("\"autoReferenced\": false");
            return "{\n    " + string.Join(",\n    ", fields) + "\n}";
        }

        private static string JsonArray(string[] values) =>
            "[" + string.Join(", ", values.Select(v => "\"" + v + "\"")) + "]";

        private static void AssertSingleFailure(IReadOnlyDictionary<string, string> files, string expected)
        {
            List<string> failures = CheckAssemblies(files);

            Assert.AreEqual(new[] { expected }, failures, string.Join("\n", failures));
        }
    }
}
