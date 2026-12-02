using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

using NUnit.Framework;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectConventionTests
    {
        private const string SolutionPath = "TransliterationAPI.slnx";

        [Test]
        public void GivenSolution_WhenInspectingConvention_ThenSolutionUsesSlnxAndStructureIsValid()
        {
            string solutionDirectory = GetRepositoryRoot();
            string solutionPath = Path.Combine(solutionDirectory, SolutionPath);

            Assert.That(File.Exists(solutionPath), $"The solution file {SolutionPath} must exist.");

            XDocument solution = XDocument.Load(solutionPath);
            XElement solutionElement = solution.Root!;

            Assert.That(solutionElement.Name.LocalName, Is.EqualTo("Solution"), "The solution root element must be Solution.");

            XElement[] projectElements = solutionElement.Elements("Project").ToArray();
            Assert.That(projectElements, Is.Not.Empty, "The solution must declare at least one project.");

            foreach (XElement projectElement in projectElements)
            {
                string pathValue = projectElement.Attribute("Path")?.Value ?? string.Empty;
                Assert.That(pathValue, Is.Not.Null.Or.Empty, "Every solution Project element must declare a Path.");

                string projectPath = Path.Combine(solutionDirectory, pathValue);
                Assert.That(File.Exists(projectPath), $"The solution project path {pathValue} must resolve to an existing file.");
            }
        }

        [Test]
        public void GivenProductionProject_WhenInspectingConventions_ThenRequiredPropertiesAreDeclared()
        {
            string projectPath = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "ProductionProjects",
                "TransliterationAPI.csproj");

            Assert.That(File.Exists(projectPath), "The production project file must exist.");

            XDocument project = XDocument.Load(projectPath);
            XElement projectElement = project.Root!;

            Assert.That(projectElement.Name.LocalName, Is.EqualTo("Project"), "The project root element must be Project.");

            XElement[] propertyGroups = projectElement.Elements("PropertyGroup").ToArray();
            Assert.That(propertyGroups, Is.Not.Empty, "The production project must declare properties.");

            Assert.That(propertyGroups.SelectMany(group => group.Elements("TargetFramework")).FirstOrDefault()?.Value, Is.EqualTo("net10.0"), "The production project must target net10.0.");

            Assert.That(propertyGroups.SelectMany(group => group.Elements("ImplicitUsings")).FirstOrDefault()?.Value, Is.EqualTo("disable"), "The production project must disable implicit usings.");

            Assert.That(propertyGroups.SelectMany(group => group.Elements("LangVersion")).FirstOrDefault()?.Value, Is.EqualTo("latest"), "The production project must use latest language version.");

            Assert.That(propertyGroups.SelectMany(group => group.Elements("Nullable")).FirstOrDefault()?.Value, Is.EqualTo("enable"), "The production project must enable nullable references.");
        }

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));
    }
}
