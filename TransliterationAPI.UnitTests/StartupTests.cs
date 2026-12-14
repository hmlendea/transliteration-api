using System;
using System.IO;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.UnitTests
{
    [TestFixture]
    public class StartupTests
    {
        [Test]
        public void GivenANestedStoreLocation_WhenCreatingCacheStore_ThenTheDirectoryAndFileAreCreated()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string storeLocation = Path.Combine(root, "cache", "cache.json");

            Startup.CreateCacheStore(storeLocation);

            Assert.That(File.Exists(storeLocation), Is.True);
            Assert.That(File.ReadAllText(storeLocation), Is.EqualTo("[]"));
        }

        [Test]
        public void GivenAnExistingCacheStore_WhenCreatingCacheStore_ThenItIsOverwrittenWithAnEmptyArray()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string storeLocation = Path.Combine(root, "cache.json");
            File.WriteAllText(storeLocation, "[{\"id\":\"previous\"}]");

            Startup.CreateCacheStore(storeLocation);

            Assert.That(File.ReadAllText(storeLocation), Is.EqualTo("[]"));
        }

        [Test]
        public void GivenABareFileName_WhenCreatingCacheStore_ThenTheFileIsCreated()
        {
            string fileName = Guid.NewGuid().ToString("N") + ".json";
            string path = Path.Combine(Path.GetTempPath(), fileName);

            try
            {
                Startup.CreateCacheStore(path);

                Assert.That(File.Exists(path), Is.True);
                Assert.That(File.ReadAllText(path), Is.EqualTo("[]"));
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        [Test]
        public void GivenAStartup_WhenConfiguringServices_ThenControllersAndCustomServicesAreRegistered()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new System.Collections.Generic.Dictionary<string, string>
                {
                    ["CacheSettings:StoreLocation"] = Path.Combine(Path.GetTempPath(), "cache.json"),
                    ["SecuritySettings:HmacSigningKey"] = "test-key"
                })
                .Build();
            Startup startup = new(configuration);
            ServiceCollection services = new();

            startup.ConfigureServices(services);

            using ServiceProvider provider = services.BuildServiceProvider();
            Assert.That(provider.GetService<CacheSettings>(), Is.Not.Null);
            Assert.That(provider.GetService<SecuritySettings>(), Is.Not.Null);
            Assert.That(provider.GetService<TransliterationAPI.Service.ITransliterationService>(), Is.Not.Null);
            Assert.That(provider.GetService<ITransliteratorFactory>(), Is.Not.Null);
        }
    }
}
