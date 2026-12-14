using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Logging;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

using FactoryType = TransliterationAPI.Service.Transliterators.TransliteratorFactory;

namespace TransliterationAPI.UnitTests.Service
{
    [TestFixture]
    public class LanguageTests
    {
        [TestCase("ru", "Russian")]
        [TestCase("el", "Greek")]
        [TestCase("grc", "Ancient Greek")]
        [TestCase("grc-dor", "Ancient Doric Greek")]
        [TestCase("arz", "Egyptian Arabic")]
        [TestCase("ary", "Maghrebi Arabic")]
        [TestCase("sh", "Serbo-Croatian")]
        [TestCase("zh-hans", "Simplified Chinese")]
        [TestCase("hyw", "Western Armenian")]
        [TestCase("cu", "Old Church Slavonic")]
        [TestCase("mk", "Macedonian Slavic")]
        [TestCase("sr-ec", "Serbian")]
        [TestCase("tg-cyrl", "Tajik")]
        [TestCase("tt-cyrl", "Tatar")]
        public void GivenAKnownCode_WhenResolvingLanguage_ThenNameMatches(string code, string expectedName)
        {
            Language language = Language.FromCode(code);

            Assert.That(language.Code, Is.EqualTo(code));
            Assert.That(language.Name, Is.EqualTo(expectedName));
        }

        [Test]
        public void GivenAnUnknownCode_WhenResolvingLanguage_ThenAnArgumentExceptionIsThrown()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => Language.FromCode("xx-unknown"));

            Assert.That(exception.Message, Does.Contain("xx-unknown"));
            Assert.That(exception.Message, Does.Contain(nameof(Language)));
        }

        [Test]
        [TestCase("")]
        [TestCase("RU")]
        [TestCase(" ru")]
        [TestCase("ru ")]
        [TestCase("rus")]
        public void GivenAMalformedCode_WhenResolvingLanguage_ThenAnArgumentExceptionIsThrown(string code)
        {
            Assert.Throws<ArgumentException>(() => Language.FromCode(code));
        }

        [Test]
        public void GivenANullCode_WhenResolvingLanguage_ThenAnArgumentNullExceptionIsThrown()
        {
            Assert.Throws<ArgumentNullException>(() => Language.FromCode(null));
        }

        [Test]
        public void GivenTheRegistry_WhenEnumeratingLanguages_ThenCodesAreUniqueAndNonEmpty()
        {
            IEnumerable<Language> languages = Language.GetAll().ToList();

            Assert.That(languages.Select(language => language.Code).Distinct().Count(), Is.EqualTo(languages.Count()));
            Assert.That(languages.All(language => !string.IsNullOrWhiteSpace(language.Code)), Is.True);
            Assert.That(languages.All(language => !string.IsNullOrWhiteSpace(language.Name)), Is.True);
            Assert.That(languages.All(language => language.Code == language.Code.Trim()), Is.True);
            Assert.That(languages.All(language => language.Code == language.Code.ToLowerInvariant()), Is.True);
        }

        [Test]
        public void GivenTheRegistry_WhenEnumeratingLanguages_ThenEveryStaticLanguagePropertyIsRegistered()
        {
            PropertyInfo[] properties = typeof(Language)
                .GetProperties(BindingFlags.Static | BindingFlags.Public)
                .Where(property => property.PropertyType == typeof(Language))
                .ToArray();

            Assert.That(Language.GetAll(), Has.Count.EqualTo(properties.Length));
            foreach (PropertyInfo property in properties)
            {
                Language language = (Language)property.GetValue(null);
                Assert.That(Language.FromCode(language.Code), Is.EqualTo(language), property.Name);
            }
        }

        [Test]
        public void GivenTheRegistry_WhenEnumeratingLanguages_ThenEachLanguageReportsItsTransliteratorTypeName()
        {
            foreach (Language language in Language.GetAll())
            {
                Assert.That(language.Transliterator, Is.EqualTo(language.TransliteratorType.Name), language.Code);
                Assert.That(language.ToString(), Is.EqualTo(language.Code), language.Code);
                Assert.That((string)language, Is.EqualTo(language.Code), language.Code);
            }
        }

        [TestCase("ab", false)]
        [TestCase("ady", true)]
        [TestCase("hy", true)]
        [TestCase("bn", true)]
        [TestCase("hi", true)]
        [TestCase("cu", true)]
        [TestCase("ru", false)]
        [TestCase("el", false)]
        [TestCase("ar", false)]
        [TestCase("zh", false)]
        [TestCase("ja", false)]
        [TestCase("ko", false)]
        [TestCase("he", false)]
        [TestCase("ber", false)]
        [TestCase("cop", false)]
        [TestCase("mr", false)]
        [TestCase("gy", false)]
        public void GivenALanguage_WhenCheckingExternalUsage_ThenTheFlagMatchesTheTransliteratorType(string code, bool expected)
            => Assert.That(Language.FromCode(code).UsesExternalTransliterator, Is.EqualTo(expected), code);

        [Test]
        public void GivenTwoLanguagesWithTheSameCode_WhenComparing_ThenTheyAreEqual()
        {
            Language first = Language.FromCode("ru");
            Language second = Language.FromCode("ru");

            Assert.That(first.Equals(second), Is.True);
            Assert.That(first == second, Is.True);
            Assert.That(first != second, Is.False);
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        }

        [TestCase("ru", "el")]
        [TestCase("ru", "uk")]
        [TestCase("zh", "zh-hans")]
        [TestCase("sr", "sr-ec")]
        [TestCase("tg", "tg-cyrl")]
        [TestCase("tt", "tt-cyrl")]
        [TestCase("grc", "grc-dor")]
        public void GivenTwoLanguagesWithDifferentCodes_WhenComparing_ThenTheyAreNotEqual(string firstCode, string secondCode)
        {
            Language first = Language.FromCode(firstCode);
            Language second = Language.FromCode(secondCode);

            Assert.That(first.Equals(second), Is.False);
            Assert.That(first == second, Is.False);
            Assert.That(first != second, Is.True);
        }

        [Test]
        public void GivenANullLanguage_WhenComparing_ThenEqualityHandlesNull()
        {
            Language language = Language.FromCode("ru");
            Language nullLanguage = null;

            Assert.That(language.Equals(null), Is.False);
            Assert.That(language.Equals((object)null), Is.False);
            Assert.That(((Language)null == nullLanguage), Is.True);
            Assert.That((language == nullLanguage), Is.False);
            Assert.That((nullLanguage == language), Is.False);
            Assert.That((language != nullLanguage), Is.True);
            Assert.That((nullLanguage != language), Is.True);
        }

        [Test]
        public void GivenALanguageAndAnotherObject_WhenComparing_ThenItIsNotEqual()
        {
            Language language = Language.FromCode("ru");

            Assert.That(language.Equals(42), Is.False);
            Assert.That(language.Equals(new object()), Is.False);
        }

        [Test]
        public void GivenACodeString_WhenImplicitlyConverting_ThenTheRegisteredLanguageIsReturned()
        {
            Language language = "el";

            Assert.That(language, Is.EqualTo(Language.Greek));
            Assert.That(language.Code, Is.EqualTo("el"));
            Assert.Throws<ArgumentException>(() => { Language _ = "xx-unknown"; });
        }

        [Test]
        public void GivenTheRegistry_WhenEnumeratingTwice_ThenSeparateListsWithTheSameLanguagesAreReturned()
        {
            IEnumerable<Language> first = Language.GetAll();
            IEnumerable<Language> second = Language.GetAll();

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.Select(language => language.Code),
                Is.EquivalentTo(second.Select(language => language.Code)));
        }
    }

    [TestFixture]
    public class CachedTransliterationTests
    {
        [Test]
        public void GivenACachedTransliteration_WhenReadingProperties_ThenValuesRoundTrip()
        {
            CachedTransliteration entity = new() { Id = "abc123", TransliteratedText = "Privet" };

            Assert.That(entity.Id, Is.EqualTo("abc123"));
            Assert.That(entity.TransliteratedText, Is.EqualTo("Privet"));

            entity.TransliteratedText = "Mir";
            Assert.That(entity.TransliteratedText, Is.EqualTo("Mir"));
        }
    }

    [TestFixture]
    public class TransliteratorFactoryTests
    {
        [Test]
        public void GivenARegisteredLocalTransliterator_WhenGettingTransliterator_ThenTheRegisteredInstanceIsReturned()
        {
            GreekTransliterator expected = new(new NullLogger());
            using ServiceProvider provider = BuildProvider(expected);

            FactoryType factory = new(provider);

            Assert.That(factory.GetTransliterator(Language.Greek), Is.SameAs(expected));
        }

        [Test]
        public void GivenARegisteredExternalTransliterator_WhenGettingExternalTransliterator_ThenTheRegisteredInstanceIsReturned()
        {
            TranslitterationDotComTransliterator expected = new(new FakeHttpRequestManager(), new NullLogger());
            using ServiceProvider provider = BuildProvider(expected);

            FactoryType factory = new(provider);

            Assert.That(factory.GetExternalTransliterator(Language.Adyghe), Is.SameAs(expected));
        }

        [Test]
        public void GivenAnUnregisteredTransliterator_WhenGettingTransliterator_ThenAnExceptionIsThrown()
        {
            using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();

            FactoryType factory = new(provider);

            Assert.Throws<InvalidOperationException>(() => factory.GetTransliterator(Language.Greek));
        }

        [Test]
        public void GivenAnUnregisteredExternalTransliterator_WhenGettingExternalTransliterator_ThenAnExceptionIsThrown()
        {
            using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();

            FactoryType factory = new(provider);

            Assert.Throws<InvalidOperationException>(() => factory.GetExternalTransliterator(Language.Adyghe));
        }

        private static ServiceProvider BuildProvider(params object[] instances)
        {
            ServiceCollection services = new();
            foreach (object instance in instances)
            {
                services.AddSingleton(instance.GetType(), instance);
            }

            return services.BuildServiceProvider();
        }
    }

    [TestFixture]
    public class LoggingContractTests
    {
        [Test]
        public void GivenTheLoggingContracts_WhenReadingKeysAndOperations_ThenEachHasTheExpectedName()
        {
            Assert.That(MyLogInfoKey.Text.Name, Is.EqualTo("Text"));
            Assert.That(MyLogInfoKey.TransliteratedText.Name, Is.EqualTo("TransliteratedText"));
            Assert.That(MyLogInfoKey.LanguageCode.Name, Is.EqualTo("LanguageCode"));
            Assert.That(MyLogInfoKey.LanguageName.Name, Is.EqualTo("LanguageName"));
            Assert.That(MyLogInfoKey.Transliterator.Name, Is.EqualTo("Transliterator"));
            Assert.That(MyOperation.Transliteration.Name, Is.EqualTo("Transliteration"));
            Assert.That(MyOperation.TransliteratorExecution.Name, Is.EqualTo("TransliteratorExecution"));
        }

        [Test]
        public void GivenTheLoggingContracts_WhenReadingThemTwice_ThenInstancesAreDistinctButEqual()
        {
            Assert.That(MyLogInfoKey.Text, Is.Not.SameAs(MyLogInfoKey.Text));
            Assert.That(MyLogInfoKey.Text.Equals(MyLogInfoKey.Text), Is.True);
            Assert.That(MyOperation.Transliteration, Is.Not.SameAs(MyOperation.Transliteration));
            Assert.That(MyOperation.Transliteration.Name, Is.EqualTo(MyOperation.Transliteration.Name));
        }

        [Test]
        public void GivenDifferentLogInfoKeys_WhenComparing_ThenTheyAreNotEqual()
        {
            Assert.That(MyLogInfoKey.Text.Equals(MyLogInfoKey.LanguageCode), Is.False);
            Assert.That(MyLogInfoKey.Text.Equals(MyOperation.Transliteration), Is.False);
        }
    }

    [TestFixture]
    public class ConfigurationSettingsTests
    {
        [Test]
        public void GivenDefaultCacheSettings_WhenReadingThem_ThenEnabledIsTrueAndStoreLocationIsNull()
        {
            CacheSettings settings = new();

            Assert.That(settings.Enabled, Is.True);
            Assert.That(settings.StoreLocation, Is.Null);
        }

        [Test]
        public void GivenCacheSettings_WhenSettingValues_ThenTheyRoundTrip()
        {
            CacheSettings settings = new() { StoreLocation = "cache.json", Enabled = false };

            Assert.That(settings.StoreLocation, Is.EqualTo("cache.json"));
            Assert.That(settings.Enabled, Is.False);
        }

        [Test]
        public void GivenSecuritySettings_WhenSettingValues_ThenTheyRoundTrip()
        {
            SecuritySettings settings = new() { HmacSigningKey = "test-key" };

            Assert.That(settings.HmacSigningKey, Is.EqualTo("test-key"));
            settings.HmacSigningKey = null;
            Assert.That(settings.HmacSigningKey, Is.Null);
        }
    }
}
