using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class ConfigurationConventionTests
    {
        [Test]
        public void GivenConfigurationClasses_WhenInspectingConvention_ThenTheyAreSealedSettingsTypes()
        {
            Type[] settingsTypes = typeof(Program).Assembly.GetTypes()
                .Where(type => type.IsClass && type.Name.EndsWith("Settings", StringComparison.Ordinal))
                .ToArray();

            Assert.That(settingsTypes, Is.Not.Empty, "The configuration selector must find settings types.");

            List<string> violations = new();
            foreach (Type settingsType in settingsTypes)
            {
                if (!settingsType.IsSealed)
                {
                    violations.Add($"{settingsType.Name}: settings classes must be sealed.");
                }

                if (settingsType.Namespace != "TransliterationAPI.Configuration")
                {
                    violations.Add($"{settingsType.Name}: settings classes must reside in TransliterationAPI.Configuration.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTrackedConfiguration_WhenInspectingSecretValues_ThenOnlyPlaceholdersArePresent()
        {
            string repositoryRoot = GetRepositoryRoot();
            DirectoryInfo productionDirectory = new(Path.Combine(repositoryRoot, "TransliterationAPI"));
            FileInfo[] configurationFiles = productionDirectory
                .GetFiles("appsettings*.json", SearchOption.TopDirectoryOnly)
                .OrderBy(file => file.FullName, StringComparer.Ordinal)
                .ToArray();

            Assert.That(configurationFiles, Is.Not.Empty, "The configuration selector must find appsettings files.");

            List<string> violations = new();
            Regex placeholderPattern = new("^\\[\\[[A-Z0-9_]+\\]\\]$", RegexOptions.CultureInvariant);
            Regex sensitiveKeyPattern = new("(signing|secret|password|token|apikey|hmac)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            foreach (FileInfo configurationFile in configurationFiles)
            {
                foreach (string line in File.ReadAllLines(configurationFile.FullName))
                {
                    Match match = Regex.Match(line, "\"([^\"]+)\"\\s*:\\s*\"([^\"]*)\"");
                    if (!match.Success)
                    {
                        continue;
                    }

                    string key = match.Groups[1].Value;
                    string value = match.Groups[2].Value;

                    if (sensitiveKeyPattern.IsMatch(key) && !placeholderPattern.IsMatch(value) && value.Length > 0)
                    {
                        violations.Add($"{configurationFile.Name}: '{key}' must use a placeholder, not a literal secret value.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSource_WhenInspectingSerialisation_ThenJsonSerializerOptionsAreNotAllocatedInLoops()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                CompilationUnitSyntax root = CSharpSyntaxTree
                    .ParseText(File.ReadAllText(file.FullName), path: file.FullName)
                    .GetCompilationUnitRoot();

                foreach (ObjectCreationExpressionSyntax creation in root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
                {
                    if (!string.Equals(creation.Type.ToString(), "JsonSerializerOptions", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool withinLoop = creation.Ancestors().Any(ancestor =>
                        ancestor is ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax);

                    if (withinLoop)
                    {
                        violations.Add($"{GetRelativePath(file)}: JsonSerializerOptions must not be allocated inside a loop.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenApiDtos_WhenInspectingPropertyNames_ThenIdentifierSegmentsMapToIdJsonNames()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = CSharpSyntaxTree
                    .ParseText(File.ReadAllText(file.FullName), path: file.FullName)
                    .GetCompilationUnitRoot();

                foreach (PropertyDeclarationSyntax property in root.DescendantNodes().OfType<PropertyDeclarationSyntax>())
                {
                    string propertyName = property.Identifier.ValueText;
                    if (!propertyName.EndsWith("Identifier", StringComparison.Ordinal) &&
                        !string.Equals(propertyName, "Identifier", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool mapsToId = property.AttributeLists
                        .SelectMany(attributeList => attributeList.Attributes)
                        .Any(attribute => attribute.ToString().Contains("JsonPropertyName", StringComparison.Ordinal) &&
                            attribute.ToString().Contains("id", StringComparison.Ordinal));

                    if (!mapsToId)
                    {
                        violations.Add($"{relativePath}: '{propertyName}' must map to an id-suffixed JSON name via JsonPropertyName.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static IEnumerable<FileInfo> GetProductionSourceFiles()
            => new DirectoryInfo(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"))
                .GetFiles("*.cs", SearchOption.AllDirectories)
                .Where(file => !IsExcludedPath(file))
                .OrderBy(file => file.FullName, StringComparer.Ordinal);

        private static string GetRelativePath(FileInfo file)
            => Path.GetRelativePath(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"), file.FullName);

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));

        private static bool IsExcludedPath(FileInfo file)
            => file.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}