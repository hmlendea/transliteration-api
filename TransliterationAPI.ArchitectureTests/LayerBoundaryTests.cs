using System;
using System.Text.RegularExpressions;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using NuciAPI.Controllers;

using TransliterationAPI.Service;
using TransliterationAPI.Service.Transliterators;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class LayerBoundaryTests
    {
        [TestCase("TransliterationAPI.Service", "TransliterationAPI.IntegrationTests")]
        [TestCase("TransliterationAPI.Service", "NuciDAL")]
        public void GivenLayerBoundaries_WhenInspectingDependencies_ThenViolationsAreReported(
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

        [TestCase("TransliterationAPI.API.Controllers", "NuciDAL")]
        public void GivenTransportArea_WhenInspectingDependencies_ThenControllerBoundariesAreEnforced(
            string sourceNamespace,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> sourceTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().ResideInNamespaceMatching($"^({Regex.Escape(sourceNamespace)})(\\.|$)");

            Assert.That(sourceTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(sourceTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Because($"{sourceNamespace} must not depend on {forbiddenNamespace}")
                .Check(ProductionArchitecture.Model);
        }

        [TestCase(typeof(NuciApiController), "TransliterationAPI.Service.Transliterators")]
        [TestCase(typeof(NuciApiController), "NuciDAL")]
        public void GivenControllers_WhenInspectingDependencies_ThenControllerBoundariesAreEnforced(
            Type controllerType,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> controllers = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().AreAssignableTo(controllerType);

            Assert.That(controllers.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(controllers).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Because($"{controllerType.Name} must not depend on {forbiddenNamespace}")
                .Check(ProductionArchitecture.Model);
        }

        [TestCase(typeof(ITransliterationService), "NuciDAL")]
        [TestCase(typeof(ITransliteratorFactory), "NuciDAL")]
        public void GivenApplicationPorts_WhenInspectingDependencies_ThenApplicationBoundariesAreEnforced(
            Type applicationPort,
            string forbiddenNamespace)
        {
            IObjectProvider<IType> applicationTypes = Types().That()
                .ResideInAssembly(ProductionArchitecture.Assembly)
                .And().AreAssignableTo(applicationPort);

            Assert.That(applicationTypes.GetObjects(ProductionArchitecture.Model), Is.Not.Empty);

            Types().That().Are(applicationTypes).Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"^({Regex.Escape(forbiddenNamespace)})(\\.|$)"))
                .Because($"{applicationPort.Name} must not depend on {forbiddenNamespace}")
                .Check(ProductionArchitecture.Model);
        }
    }
}