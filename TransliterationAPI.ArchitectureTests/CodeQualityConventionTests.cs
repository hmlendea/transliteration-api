using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class NamingConventionTests
    {
        [TestCase(typeof(ITransliterator))]
        [TestCase(typeof(ITransliterationService))]
        [TestCase(typeof(ITransliteratorFactory))]
        [TestCase(typeof(IHttpRequestManager))]
        [TestCase(typeof(IExternalTransliterator))]
        public void GivenInterfaces_WhenInspectingConvention_ThenIffixedAndPascalCase(Type interfaceType)
        {
            Assert.That(interfaceType.Name, Does.StartWith("I"), $"{interfaceType.Name} must start with 'I'.");
            Assert.That(interfaceType.Name, Does.Match("^[A-Z][A-Za-z0-9]+$"), $"{interfaceType.Name} must be PascalCase.");
        }

        [TestCase(typeof(TransliterationService))]
        [TestCase(typeof(HttpRequestManager))]
        [TestCase(typeof(TransliteratorFactory))]
        [TestCase(typeof(Transliterator))]
        [TestCase(typeof(ExternalTransliterator))]
        public void GivenClasses_WhenInspectingConvention_ThenPascalCaseWithoutUnderscore(Type classType)
        {
            Assert.That(classType.Name, Does.Match("^[A-Z][A-Za-z0-9]+$"), $"{classType.Name} must be PascalCase.");
            Assert.That(classType.Name, Does.Not.StartWith("_"), $"{classType.Name} must not start with an underscore.");
        }

        [Test]
        public void GivenPrivateFields_WhenInspectingConvention_ThenCamelCaseWithoutUnderscorePrefix()
        {
            Type[] types =
            [
                typeof(HttpRequestManager),
                typeof(TransliterationService),
                typeof(Language)
            ];

            List<string> violations = new();

            foreach (Type type in types)
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (field.Name.StartsWith('_'))
                    {
                        violations.Add($"{type.Name}.{field.Name}: private fields must not use an underscore prefix.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [TestCase(typeof(Language))]
        [TestCase(typeof(CachedTransliteration))]
        [TestCase(typeof(CacheSettings))]
        [TestCase(typeof(SecuritySettings))]
        public void GivenPublicProperties_WhenInspectingConvention_ThenPascalCase(Type declaringType)
        {
            List<string> violations = declaringType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => !IsPascalCase(property.Name))
                .Select(property => $"{declaringType.Name}.{property.Name}: public properties must be PascalCase.")
                .ToList();

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [TestCase(typeof(TransliterationService))]
        [TestCase(typeof(HttpRequestManager))]
        [TestCase(typeof(TransliteratorFactory))]
        [TestCase(typeof(Transliterator))]
        [TestCase(typeof(ExternalTransliterator))]
        public void GivenPublicMethods_WhenInspectingConvention_ThenPascalCase(Type declaringType)
        {
            List<string> violations = declaringType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName && !IsPascalCase(method.Name))
                .Select(method => $"{declaringType.Name}.{method.Name}: public methods must be PascalCase.")
                .ToList();

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static bool IsPascalCase(string identifier)
            => identifier.Length > 0 && char.IsUpper(identifier[0]);
    }
}