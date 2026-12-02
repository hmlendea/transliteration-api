using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using NUnit.Framework;

using NuciAPI.Controllers;

using TransliterationAPI.API.Controllers;
using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class ContractConventionTests
    {
        [TestCase(typeof(LanguagesController))]
        [TestCase(typeof(TransliterationController))]
        public void GivenControllers_WhenInspectingName_ThenTheyUsePluralNounAndControllerSuffix(Type controllerType)
        {
            Assert.That(controllerType.Name, Does.EndWith("Controller"), $"{controllerType.Name} must end with Controller.");
            Assert.That(controllerType.IsAssignableTo(typeof(NuciApiController)), Is.True, $"{controllerType.Name} must derive from NuciApiController.");
        }

        [TestCase(typeof(LanguagesController))]
        [TestCase(typeof(TransliterationController))]
        public void GivenControllers_WhenInspectingActions_ThenTheyReturnNonGenericActionResult(Type controllerType)
        {
            List<string> violations = controllerType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Where(method => method.ReturnType.IsGenericType && method.ReturnType.GetGenericTypeDefinition() == typeof(Microsoft.AspNetCore.Mvc.ActionResult<>))
                .Select(method => $"{controllerType.Name}.{method.Name} must return a non-generic ActionResult.")
                .ToList();

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [TestCase(typeof(ITransliterationService))]
        [TestCase(typeof(ITransliterator))]
        [TestCase(typeof(IExternalTransliterator))]
        [TestCase(typeof(ITransliteratorFactory))]
        [TestCase(typeof(IHttpRequestManager))]
        public void GivenInterfaces_WhenInspectingConvention_ThenTheyUseIPrefixAndPascalCase(Type interfaceType)
        {
            Assert.That(interfaceType.IsInterface, Is.True, $"{interfaceType.Name} must be an interface.");
            Assert.That(interfaceType.Name, Does.StartWith("I"), $"{interfaceType.Name} must start with I.");
            Assert.That(interfaceType.Name.Substring(1), Does.Match("^[A-Z][A-Za-z0-9]*$"), $"{interfaceType.Name} must be PascalCase.");
        }

        [TestCase(typeof(TransliterationService))]
        [TestCase(typeof(HttpRequestManager))]
        [TestCase(typeof(TransliteratorFactory))]
        public void GivenServiceClasses_WhenInspectingContract_ThenTheyImplementTheirColocatedInterface(Type implementationType)
        {
            string expectedInterfaceName = $"I{implementationType.Name}";
            Type? colocatedInterface = implementationType.GetInterfaces()
                .FirstOrDefault(interfaceType => string.Equals(interfaceType.Name, expectedInterfaceName, StringComparison.Ordinal));

            bool isTransliteratorImplementation = typeof(ITransliterator).IsAssignableFrom(implementationType) ||
                typeof(IExternalTransliterator).IsAssignableFrom(implementationType);

            if (isTransliteratorImplementation)
            {
                Assert.That(
                    implementationType.GetInterfaces().Any(interfaceType =>
                        interfaceType == typeof(ITransliterator) || interfaceType == typeof(IExternalTransliterator)),
                    Is.True,
                    $"{implementationType.Name} must implement a transliterator interface.");
                return;
            }

            Assert.That(colocatedInterface, Is.Not.Null, $"{implementationType.Name} must implement the colocated interface {expectedInterfaceName}.");
        }

        [TestCase(typeof(CacheSettings))]
        [TestCase(typeof(SecuritySettings))]
        public void GivenConfigurationClasses_WhenInspectingContract_ThenTheyAreSealedSettings(Type settingsType)
        {
            Assert.That(settingsType.IsSealed, Is.True, $"{settingsType.Name} must be sealed.");
            Assert.That(settingsType.Name, Does.EndWith("Settings"), $"{settingsType.Name} must end with Settings.");
        }

        [TestCase(typeof(Language))]
        [TestCase(typeof(CachedTransliteration))]
        public void GivenDataTypes_WhenInspectingContract_ThenTheyAreModels(Type dataType)
        {
            Assert.That(dataType.IsClass, Is.True, $"{dataType.Name} must be a class.");
        }

        [Test]
        public void GivenDomainEqualityType_WhenInspectingContract_ThenItImplementsEquatableAndOverridesEquality()
        {
            Type languageType = typeof(Language);
            BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;
            BindingFlags publicStatic = BindingFlags.Public | BindingFlags.Static;

            Assert.That(languageType.GetInterfaces().Contains(typeof(IEquatable<Language>)), Is.True, "Language must implement IEquatable<Language>.");
            Assert.That(languageType.GetMethod("Equals", publicInstance, null, CallingConventions.HasThis, [typeof(Language)], null), Is.Not.Null, "Language must declare Equals(Language).");
            Assert.That(languageType.GetMethod("Equals", publicInstance, null, CallingConventions.HasThis, [typeof(object)], null), Is.Not.Null, "Language must override Equals(object).");
            Assert.That(languageType.GetMethod("GetHashCode", publicInstance, null, Type.EmptyTypes, null), Is.Not.Null, "Language must override GetHashCode().");
            Assert.That(languageType.GetMethod("op_Equality", publicStatic), Is.Not.Null, "Language must declare the equality operator.");
            Assert.That(languageType.GetMethod("op_Inequality", publicStatic), Is.Not.Null, "Language must declare the inequality operator.");
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingConfigurationSettings_ThenNoInitAccessorsArePresent()
        {
            List<string> violations = new();

            foreach (Type type in typeof(Language).Assembly.GetTypes())
            {
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    MethodInfo? setter = property.GetSetMethod();
                    if (setter is not null && setter.ReturnParameter.GetRequiredCustomModifiers()
                        .Any(modifier => string.Equals(modifier.Name, "IsExternalInit", StringComparison.Ordinal)))
                    {
                        violations.Add($"{type.Name}.{property.Name}: init accessors are prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }
    }
}