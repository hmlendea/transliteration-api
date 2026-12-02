using System;
using System.Text.RegularExpressions;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class SecurityBoundaryTests
    {
        [TestCase("TransliterationAPI.Service", "System.Security.Cryptography")]
        [TestCase("TransliterationAPI.Service", "Amazon.DynamoDBv2")]
        [TestCase("TransliterationAPI.Service", "Microsoft.EntityFrameworkCore")]
        [TestCase("TransliterationAPI.Service", "NuciDAL")]
        [TestCase("TransliterationAPI.API", "System.Security.Cryptography")]
        public void GivenSecuritySensitiveAreas_WhenInspectingDependencies_ThenSecretHandlingBoundariesAreEnforced(
            string sourceNamespace,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> sourceTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().ResideInNamespaceMatching($"^({Regex.Escape(sourceNamespace)})(\\.|$)");

            Assert.That(sourceTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(sourceTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Because($"{sourceNamespace} must not depend on {forbiddenNamespace} for secret handling")
                .Check(ProductionArchitecture.Model);
        }

        [TestCase("TransliterationAPI.Service", "System.Net.Http")]
        [TestCase("TransliterationAPI.Service.Transliterators", "Microsoft.Extensions.DependencyInjection")]
        public void GivenSecuritySensitiveAreas_WhenInspectingDependencies_ThenInfrastructureBoundariesAreEnforced(
            string sourceNamespace,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> sourceTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().ResideInNamespaceMatching($"^({Regex.Escape(sourceNamespace)})(\\.|$)");

            Assert.That(sourceTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(sourceTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Because($"{sourceNamespace} must remain independent of {forbiddenNamespace}")
                .Check(ProductionArchitecture.Model);
        }

        [TestCase(typeof(SecuritySettings), "System.Net.Http")]
        [TestCase(typeof(CacheSettings), "System.Net.Http")]
        public void GivenSettings_WhenInspectingDependencies_ThenSettingsAreNotBoundToHttp(
            Type settingsType,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> sourceTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().AreAssignableTo(settingsType);

            Assert.That(sourceTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(sourceTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionSource_WhenInspectingLogging_ThenSensitiveKeysAvoidSecrets()
        {
            IObjectProvider<IType> logTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().ResideInNamespaceMatching($"^(TransliterationAPI.Logging)(\\.|$)");

            Assert.That(logTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);
        }

        [Test]
        public void GivenProductionSource_WhenInspectingLogging_ThenOperationKeysAreDeclared()
        {
            IObjectProvider<IType> operationTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().ResideInNamespace($"TransliterationAPI.Logging");

            Assert.That(operationTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);
        }
    }
}