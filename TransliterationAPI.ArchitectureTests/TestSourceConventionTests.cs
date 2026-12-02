using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        [Test]
        public void GivenTestSourceFiles_WhenInspectingConvention_ThenTestClassesFollowSubjectTestsNaming()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetTestSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (ClassDeclarationSyntax classDeclaration in SourceConventions.GetTypeDeclarations(file).OfType<ClassDeclarationSyntax>())
                {
                    string className = classDeclaration.Identifier.ValueText;
                    if (!HasTestFixtureAttribute(classDeclaration))
                    {
                        continue;
                    }

                    if (!className.EndsWith("Tests", StringComparison.Ordinal))
                    {
                        violations.Add($"{relativePath}: test fixture '{className}' must use a Subject + Tests name.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTestMethods_WhenInspectingConvention_ThenTheyUseGivenWhenThenNaming()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetTestSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (MethodDeclarationSyntax method in SourceConventions.GetTypeDeclarations(file).OfType<ClassDeclarationSyntax>()
                    .SelectMany(classDeclaration => classDeclaration.Members.OfType<MethodDeclarationSyntax>()))
                {
                    if (!IsTestCaseMethod(method))
                    {
                        continue;
                    }

                    string methodName = method.Identifier.ValueText;
                    if (!methodName.StartsWith("Given", StringComparison.Ordinal) ||
                        !methodName.Contains("_When", StringComparison.Ordinal) ||
                        !methodName.Contains("_Then", StringComparison.Ordinal))
                    {
                        violations.Add($"{relativePath}: test '{methodName}' must use Given[x]_When[y]_Then[z] naming.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTestClasses_WhenInspectingConvention_ThenTheyUseClassicFrameworkAssertions()
        {
            List<string> violations = new();
            string[] legacyAssertions =
            [
                "Assert.AreEqual",
                "Assert.IsTrue",
                "Assert.IsFalse",
                "Assert.IsNotNull",
                "Assert.IsNull"
            ];

            foreach (FileInfo file in GetTestSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                string content = File.ReadAllText(file.FullName);

                foreach (string legacyAssertion in legacyAssertions)
                {
                    if (content.Contains(legacyAssertion, StringComparison.Ordinal))
                    {
                        violations.Add($"{relativePath}: {legacyAssertion} is prohibited; use the constraint model with Assert.That.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTestSourceFiles_WhenInspectingConvention_ThenMethodParameterCountIsWithinLimit()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetTestSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (MethodDeclarationSyntax method in SourceConventions.GetTypeDeclarations(file).OfType<ClassDeclarationSyntax>()
                    .SelectMany(classDeclaration => classDeclaration.Members.OfType<MethodDeclarationSyntax>()))
                {
                    int parameterCount = method.ParameterList.Parameters.Count;
                    if (parameterCount > 7)
                    {
                        violations.Add($"{relativePath}: test '{method.Identifier.ValueText}' declares {parameterCount} parameters; the maximum is 7.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionProjects_WhenInspectingConventions_ThenInternalsAreNotExposedForTests()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionProjectFiles())
            {
                string content = File.ReadAllText(file.FullName);
                if (content.Contains("InternalsVisibleTo", StringComparison.Ordinal))
                {
                    violations.Add($"{file.Name}: InternalsVisibleTo must not be declared for tests.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static bool HasTestFixtureAttribute(ClassDeclarationSyntax classDeclaration)
            => classDeclaration.AttributeLists
                .SelectMany(attributeList => attributeList.Attributes)
                .Any(attribute => attribute.Name.ToString() is "TestFixture" or "TestFixtureAttribute");

        private static bool IsTestCaseMethod(MethodDeclarationSyntax method)
            => method.AttributeLists
                .SelectMany(attributeList => attributeList.Attributes)
                .Any(attribute => attribute.Name.ToString() is "Test" or "TestCase" or "TestAttribute" or "TestCaseAttribute");

        private static IEnumerable<FileInfo> GetTestSourceFiles()
        {
            string repositoryRoot = GetRepositoryRoot();
            DirectoryInfo unitTests = new(Path.Combine(repositoryRoot, "TransliterationAPI.UnitTests"));
            DirectoryInfo integrationTests = new(Path.Combine(repositoryRoot, "TransliterationAPI.IntegrationTests"));

            return unitTests.GetFiles("*.cs", SearchOption.AllDirectories)
                .Concat(integrationTests.GetFiles("*.cs", SearchOption.AllDirectories))
                .Where(file => !IsExcludedPath(file))
                .OrderBy(file => file.FullName, StringComparer.Ordinal);
        }

        private static IEnumerable<FileInfo> GetProductionProjectFiles()
        {
            string repositoryRoot = GetRepositoryRoot();
            DirectoryInfo projectDirectory = new(Path.Combine(repositoryRoot, "TransliterationAPI"));
            return projectDirectory.GetFiles("*.csproj", SearchOption.TopDirectoryOnly);
        }

        private static string GetRelativePath(FileInfo file)
            => Path.GetRelativePath(GetRepositoryRoot(), file.FullName);

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));

        private static bool IsExcludedPath(FileInfo file)
            => file.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}