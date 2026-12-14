using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NuciDAL.Repositories;
using NuciLog;
using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.API.Requests;
using TransliterationAPI.API.Responses;
using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;
using TransliterationAPI.UnitTests.Service;

namespace TransliterationAPI.UnitTests
{
    [TestFixture]
    public class ResponseContentTests
    {
        [Test]
        public void GivenLanguages_WhenReadingCount_ThenItMatchesTheArrayLength()
        {
            LanguagesResponseContent content = new()
            {
                Languages = [Language.Russian, Language.Greek, Language.Chinese]
            };

            Assert.That(content.Count, Is.EqualTo(3));
        }

        [Test]
        public void GivenNoLanguages_WhenReadingCount_ThenItIsZero()
        {
            LanguagesResponseContent content = new() { Languages = [] };

            Assert.That(content.Count, Is.Zero);
        }

        [Test]
        public void GivenLanguages_WhenConvertingToString_ThenCodeNameAndTransliteratorAreJoined()
        {
            LanguagesResponseContent content = new()
            {
                Languages = [Language.Russian, Language.Greek]
            };

            Assert.That(
                content.ToString(),
                Is.EqualTo("ru:Russian:CyrillicTransliterator|el:Greek:GreekTransliterator"));
        }

        [Test]
        public void GivenNoLanguages_WhenConvertingToString_ThenAnEmptyStringIsReturned()
        {
            LanguagesResponseContent content = new() { Languages = [] };

            Assert.That(content.ToString(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void GivenAText_WhenConvertingToString_ThenTheTextIsReturned()
        {
            TransliterationResponseContent content = new() { Text = "Privet" };

            Assert.That(content.ToString(), Is.EqualTo("Privet"));
        }

        [Test]
        public void GivenNullText_WhenConvertingToString_ThenAnEmptyStringIsReturned()
        {
            TransliterationResponseContent content = new() { Text = null };

            Assert.That(content.ToString(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void GivenEmptyText_WhenConvertingToString_ThenAnEmptyStringIsReturned()
        {
            TransliterationResponseContent content = new() { Text = string.Empty };

            Assert.That(content.ToString(), Is.EqualTo(string.Empty));
        }
    }

    [TestFixture]
    public class RequestContractTests
    {
        [Test]
        public void GivenAGetTransliterationRequest_WhenSettingValues_ThenTheyRoundTrip()
        {
            GetTransliterationRequest request = new() { Text = "Привет", Language = "ru" };

            Assert.That(request.Text, Is.EqualTo("Привет"));
            Assert.That(request.Language, Is.EqualTo("ru"));
        }

        [Test]
        public void GivenAGetTransliterationRequest_WhenCreated_ThenTextAndLanguageDefaultToNull()
        {
            GetTransliterationRequest request = new();

            Assert.That(request.Text, Is.Null);
            Assert.That(request.Language, Is.Null);
        }

        [Test]
        public void GivenTheTextProperty_WhenInspectingAttributes_ThenLengthIsCappedAt256Characters()
        {
            PropertyInfo property = typeof(GetTransliterationRequest).GetProperty(nameof(GetTransliterationRequest.Text));
            System.ComponentModel.DataAnnotations.StringLengthAttribute attribute =
                property.GetCustomAttribute<System.ComponentModel.DataAnnotations.StringLengthAttribute>();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute.MaximumLength, Is.EqualTo(256));
        }

        [Test]
        public void GivenAGetLanguagesRequest_WhenCreated_ThenItIsANuciApiRequestWithDefaults()
        {
            GetLanguagesRequest request = new();

            Assert.That(request, Is.Not.Null);
            Assert.That(request.GetType(), Is.EqualTo(typeof(GetLanguagesRequest)));
        }
    }

    [TestFixture]
    public class ServiceCollectionExtensionsTests
    {
        [Test]
        public void GivenAConfiguration_WhenAddingConfigurations_ThenBoundSettingsAreRegisteredAsSingletons()
        {
            string cacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string storeLocation = Path.Combine(cacheDirectory, "cache.json");
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["CacheSettings:StoreLocation"] = storeLocation,
                    ["CacheSettings:Enabled"] = "false",
                    ["SecuritySettings:HmacSigningKey"] = "test-key"
                })
                .Build();
            ServiceCollection services = new();

            services.AddConfigurations(configuration);

            using ServiceProvider provider = services.BuildServiceProvider();
            CacheSettings cacheSettings = provider.GetRequiredService<CacheSettings>();
            SecuritySettings securitySettings = provider.GetRequiredService<SecuritySettings>();

            Assert.That(cacheSettings.StoreLocation, Is.EqualTo(storeLocation));
            Assert.That(cacheSettings.Enabled, Is.False);
            Assert.That(securitySettings.HmacSigningKey, Is.EqualTo("test-key"));
            Assert.That(provider.GetRequiredService<CacheSettings>(), Is.SameAs(cacheSettings));
            Assert.That(provider.GetRequiredService<SecuritySettings>(), Is.SameAs(securitySettings));
        }

        [Test]
        public void GivenNoConfigurationValues_WhenAddingConfigurations_ThenDefaultsAreRegistered()
        {
            IConfiguration configuration = new ConfigurationBuilder().Build();
            ServiceCollection services = new();

            services.AddConfigurations(configuration);

            using ServiceProvider provider = services.BuildServiceProvider();

            Assert.That(provider.GetRequiredService<CacheSettings>().Enabled, Is.True);
            Assert.That(provider.GetRequiredService<SecuritySettings>().HmacSigningKey, Is.Null);
        }

        [Test]
        public void GivenCustomServices_WhenResolving_ThenServiceFactoryAndCacheRepositoryAreSingletons()
        {
            string cacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cacheDirectory);
            string storeLocation = Path.Combine(cacheDirectory, "cache.json");
            File.WriteAllText(storeLocation, "[]");
            ServiceCollection services = new();
            services.AddSingleton(new CacheSettings { StoreLocation = storeLocation });
            services.AddSingleton(new SecuritySettings { HmacSigningKey = "test-key" });
            services.AddSingleton<IHttpRequestManager, FakeHttpRequestManager>();
            services.AddSingleton<ILogger, NullLogger>();
            services.AddNuciLoggerSettings(new ConfigurationBuilder().Build());

            services.AddCustomServices();

            using ServiceProvider provider = services.BuildServiceProvider();

            Assert.That(provider.GetRequiredService<ITransliterationService>(), Is.TypeOf<TransliterationService>());
            Assert.That(provider.GetRequiredService<ITransliterationService>(),
                Is.SameAs(provider.GetRequiredService<ITransliterationService>()));
            Assert.That(provider.GetRequiredService<ITransliteratorFactory>(), Is.TypeOf<TransliteratorFactory>());
            Assert.That(provider.GetRequiredService<IFileRepository<CachedTransliteration>>(),
                Is.TypeOf<JsonRepository<CachedTransliteration>>());
            Assert.That(provider.GetRequiredService<IFileRepository<CachedTransliteration>>(),
                Is.SameAs(provider.GetRequiredService<IFileRepository<CachedTransliteration>>()));
            foreach (Type transliteratorType in Language.GetAll().Select(language => language.TransliteratorType).Distinct())
            {
                Assert.That(provider.GetService(transliteratorType), Is.Not.Null, transliteratorType.Name);
                Assert.That(provider.GetRequiredService(transliteratorType),
                    Is.SameAs(provider.GetRequiredService(transliteratorType)), transliteratorType.Name);
            }
        }

        [Test]
        public async System.Threading.Tasks.Task GivenCustomServices_WhenResolvingTransliterationService_ThenALocalTransliterationWorksEndToEnd()
        {
            string cacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cacheDirectory);
            string storeLocation = Path.Combine(cacheDirectory, "cache.json");
            File.WriteAllText(storeLocation, "[]");
            ServiceCollection services = new();
            services.AddSingleton(new CacheSettings { StoreLocation = storeLocation });
            services.AddSingleton(new SecuritySettings { HmacSigningKey = "test-key" });
            services.AddSingleton<IHttpRequestManager, FakeHttpRequestManager>();
            services.AddSingleton<ILogger, NullLogger>();
            services.AddNuciLoggerSettings(new ConfigurationBuilder().Build());
            services.AddCustomServices();

            using ServiceProvider provider = services.BuildServiceProvider();
            ITransliterationService service = provider.GetRequiredService<ITransliterationService>();

            string result = await service.Transliterate("Привет", "ru");
            string cached = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.Not.Null.And.Not.Empty);
            Assert.That(cached, Is.EqualTo(result));
        }

        [Test]
        public void GivenTheProgramType_WhenInspecting_ThenItExposesAnEntryPointAndHostBuilderFactory()
        {
            Assert.That(typeof(Program).GetMethod(nameof(Program.Main), BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(typeof(Program).GetMethod(nameof(Program.CreateHostBuilder), BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
        }
    }
}
