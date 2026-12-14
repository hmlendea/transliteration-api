using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;

namespace TransliterationAPI.UnitTests.Service
{
    [TestFixture]
    public class TransliterationServiceTests
    {
        FakeTransliteratorFactory factory;
        FakeTransliterator localTransliterator;
        FakeExternalTransliterator externalTransliterator;
        FakeCachedTransliterationRepository cache;
        RecordingLogger logger;
        CacheSettings cacheSettings;
        TransliterationService service;

        [SetUp]
        public void SetUp()
        {
            factory = new();
            localTransliterator = new();
            externalTransliterator = new();
            factory.LocalTransliterator = localTransliterator;
            factory.ExternalTransliterator = externalTransliterator;
            cache = new();
            logger = new();
            cacheSettings = new() { Enabled = true, StoreLocation = "cache.json" };
            service = new(factory, cache, logger, cacheSettings);
        }

        [Test]
        public async Task GivenAnUnknownLanguageCode_WhenTransliterating_ThenTheOriginalTextIsReturnedWithoutInvokingAnyTransliterator()
        {
            string result = await service.Transliterate("Привет", "xx-unknown");

            Assert.That(result, Is.EqualTo("Привет"));
            Assert.That(factory.RequestedLanguages, Is.Empty);
            Assert.That(cache.TryGetCallCount, Is.Zero);
        }

        [Test]
        public async Task GivenACaseMismatchedLanguageCode_WhenTransliterating_ThenTheOriginalTextIsReturned()
        {
            string result = await service.Transliterate("Привет", "RU");

            Assert.That(result, Is.EqualTo("Привет"));
            Assert.That(factory.RequestedLanguages, Is.Empty);
        }

        [Test]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\r\n\t")]
        public async Task GivenAnEmptyLanguageCode_WhenTransliterating_ThenTheOriginalTextIsReturned(string languageCode)
        {
            Assert.That(await service.Transliterate("Привет", languageCode), Is.EqualTo("Привет"));
            Assert.That(factory.RequestedLanguages, Is.Empty);
        }

        [Test]
        public async Task GivenALocalLanguage_WhenTransliterating_ThenTheLocalTransliteratorIsInvokedWithTrimmedText()
        {
            localTransliterator.ResultToReturn = "Privet";

            string result = await service.Transliterate("  \r\nПривет\r\n  ", "ru");

            Assert.That(result, Is.EqualTo("Privet"));
            Assert.That(localTransliterator.Calls, Has.Count.EqualTo(1));
            Assert.That(localTransliterator.Calls[0].Text, Is.EqualTo("Привет"));
            Assert.That(localTransliterator.Calls[0].Language, Is.EqualTo(Language.Russian));
            Assert.That(externalTransliterator.Calls, Is.Empty);
        }

        [Test]
        public async Task GivenAnExternalLanguage_WhenTransliterating_ThenTheExternalTransliteratorIsInvoked()
        {
            externalTransliterator.ResultToReturn = "nalshchik";

            string result = await service.Transliterate("Налщик", "ady");

            Assert.That(result, Is.EqualTo("nalshchik"));
            Assert.That(externalTransliterator.Calls, Has.Count.EqualTo(1));
            Assert.That(externalTransliterator.Calls[0].Language, Is.EqualTo(Language.Adyghe));
            Assert.That(localTransliterator.Calls, Is.Empty);
        }

        [Test]
        public async Task GivenInternalWhitespace_WhenTransliterating_ThenItIsPreserved()
        {
            localTransliterator.ResultToReturn = "Privet Mir";

            await service.Transliterate("\tПривет  Мир\n", "ru");

            Assert.That(localTransliterator.Calls[0].Text, Is.EqualTo("Привет  Мир"));
        }

        [Test]
        public async Task GivenDisabledCache_WhenTransliterating_ThenTheCacheIsNeitherReadNorWritten()
        {
            cacheSettings.Enabled = false;
            localTransliterator.ResultToReturn = "Privet";

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.EqualTo("Privet"));
            Assert.That(cache.TryGetCallCount, Is.Zero);
            Assert.That(cache.AddedEntries, Is.Empty);
            Assert.That(cache.SaveChangesCallCount, Is.Zero);
        }

        [Test]
        public async Task GivenDisabledCacheAndAThrowingTransliterator_WhenTransliterating_ThenNullIsReturned()
        {
            cacheSettings.Enabled = false;
            localTransliterator.ExceptionToThrow = new InvalidOperationException("boom");

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GivenEnabledCacheAndACacheHit_WhenTransliterating_ThenTheCachedTextIsReturnedWithoutInvokingTheTransliterator()
        {
            localTransliterator.ResultToReturn = "Privet";
            string first = await service.Transliterate("Привет", "ru");
            localTransliterator.Calls.Clear();

            string second = await service.Transliterate("Привет", "ru");

            Assert.That(first, Is.EqualTo("Privet"));
            Assert.That(second, Is.EqualTo("Privet"));
            Assert.That(localTransliterator.Calls, Is.Empty);
            Assert.That(cache.RequestedIds, Has.Count.EqualTo(2));
            Assert.That(cache.RequestedIds[0], Is.EqualTo(cache.RequestedIds[1]));
        }

        [Test]
        public async Task GivenEnabledCacheAndACacheMiss_WhenTransliterating_ThenTheResultIsCachedAndSaved()
        {
            localTransliterator.ResultToReturn = "Privet";

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.EqualTo("Privet"));
            Assert.That(cache.AddedEntries, Has.Count.EqualTo(1));
            Assert.That(cache.AddedEntries[0].TransliteratedText, Is.EqualTo("Privet"));
            Assert.That(cache.AddedEntries[0].Id, Is.EqualTo(cache.RequestedIds[0]));
            Assert.That(cache.SaveChangesCallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenEnabledCache_WhenTransliteratingDifferentTexts_ThenDifferentCacheIdsAreUsed()
        {
            localTransliterator.ResultToReturn = "X";

            await service.Transliterate("Привет", "ru");
            await service.Transliterate("Мир", "ru");

            Assert.That(cache.RequestedIds[0], Is.Not.EqualTo(cache.RequestedIds[1]));
            Assert.That(cache.AddedEntries, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task GivenEnabledCache_WhenTransliteratingIntoDifferentLanguages_ThenDifferentCacheIdsAreUsed()
        {
            localTransliterator.ResultToReturn = "X";
            externalTransliterator.ResultToReturn = "Y";

            await service.Transliterate("Привет", "ru");
            await service.Transliterate("Привет", "ady");

            Assert.That(cache.RequestedIds, Has.Count.EqualTo(2));
            Assert.That(cache.RequestedIds[0], Is.Not.EqualTo(cache.RequestedIds[1]));
            Assert.That(cache.RequestedIds.All(id => id.Length == 64), Is.True);
            Assert.That(cache.RequestedIds.All(id => id.All(c => "0123456789abcdef".Contains(c))), Is.True);
        }

        [Test]
        public async Task GivenEnabledCache_WhenTransliteratingTextWithSurroundingWhitespace_ThenTheTrimmedTextCacheEntryIsReused()
        {
            localTransliterator.ResultToReturn = "Privet";

            await service.Transliterate("Привет", "ru");
            string second = await service.Transliterate("  Привет  ", "ru");

            Assert.That(second, Is.EqualTo("Privet"));
            Assert.That(localTransliterator.Calls, Has.Count.EqualTo(1));
            Assert.That(cache.AddedEntries, Has.Count.EqualTo(1));
        }

        [Test]
        [TestCase("")]
        [TestCase("   ")]
        public async Task GivenEnabledCacheAndAnEmptyTransliterationResult_WhenTransliterating_ThenNothingIsCached(string emptyResult)
        {
            localTransliterator.ResultToReturn = emptyResult;

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.EqualTo(emptyResult));
            Assert.That(cache.AddedEntries, Is.Empty);
            Assert.That(cache.SaveChangesCallCount, Is.Zero);
        }

        [Test]
        public async Task GivenEnabledCacheAndAThrowingTransliterator_WhenTransliterating_ThenNullIsReturnedAndNothingIsCached()
        {
            localTransliterator.ExceptionToThrow = new InvalidOperationException("boom");

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.Null);
            Assert.That(cache.AddedEntries, Is.Empty);
            Assert.That(cache.SaveChangesCallCount, Is.Zero);
        }

        [Test]
        public async Task GivenATHrowingFactory_WhenTransliterating_ThenNullIsReturned()
        {
            cacheSettings.Enabled = false;
            factory.ExceptionToThrow = new InvalidOperationException("boom");

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GivenATHrowingExternalTransliterator_WhenTransliterating_ThenNullIsReturned()
        {
            cacheSettings.Enabled = false;
            externalTransliterator.ExceptionToThrow = new InvalidOperationException("boom");

            string result = await service.Transliterate("Налщик", "ady");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GivenATextWithUnicodeBeyondAscii_WhenCaching_ThenTheCacheIdIsStableAcrossCalls()
        {
            localTransliterator.ResultToReturn = "X";

            await service.Transliterate("北京", "zh");
            await service.Transliterate("北京", "zh");

            Assert.That(localTransliterator.Calls, Has.Count.EqualTo(1));
            Assert.That(cache.RequestedIds[0], Is.EqualTo(cache.RequestedIds[1]));
        }

        [Test]
        public async Task GivenASuccessfulTransliteration_WhenTransliterating_ThenStartedAndSuccessAreLogged()
        {
            localTransliterator.ResultToReturn = "Privet";

            await service.Transliterate("Привет", "ru");

            Assert.That(logger.Entries.Select(entry => entry.Level), Is.EqualTo([LogLevel.Info, LogLevel.Info]));
            Assert.That(logger.Entries[0].Message, Does.Contain("Transliteration"));
            Assert.That(logger.Entries[0].Message, Does.Contain("STARTED"));
            Assert.That(logger.Entries[1].Message, Does.Contain("SUCCESS"));
            Assert.That(logger.Entries[1].Message, Does.Contain("Privet"));
        }

        [Test]
        public async Task GivenAnUnknownLanguage_WhenTransliterating_ThenStartedAndSuccessAreStillLogged()
        {
            string result = await service.Transliterate("Hello", "xx-unknown");

            Assert.That(result, Is.EqualTo("Hello"));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[1].Message, Does.Contain("SUCCESS"));
        }
    }
}
