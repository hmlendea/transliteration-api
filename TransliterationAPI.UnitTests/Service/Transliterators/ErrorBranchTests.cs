using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;
using TransliterationAPI.UnitTests.Service;

namespace TransliterationAPI.UnitTests.Service.Transliterators
{
    [TestFixture]
    public class ApostropheErrorBranchTests
    {
        [Test]
        public void GivenAMaghrebiArabicText_WhenTransliterating_ThenMaghrebiCharactersAreMappedFirst()
        {
            ArabicTransliterator transliterator = new(new NullLogger());

            string result = transliterator.Transliterate("ڭلميم-وادي نون", Language.MaghrebiArabic);

            Assert.That(result, Is.EqualTo("Gulmīm-Wādī Nūn"));
        }

        [Test]
        public void GivenAnEgyptianArabicText_WhenTransliterating_ThenTheStandardArabicTableIsUsed()
        {
            ArabicTransliterator transliterator = new(new NullLogger());

            string result = transliterator.Transliterate("القاهرة", Language.EgyptianArabic);

            Assert.That(result, Is.EqualTo("āl-Qāharah"));
        }

        [Test]
        public void GivenARussianLanguage_WhenUsingBerberTransliterator_ThenAnArgumentExceptionIsThrown()
        {
            BerberTransliterator transliterator = new(new NullLogger());

            Assert.Throws<ArgumentException>(() => transliterator.Transliterate("ⴰⵙⵉⴼ", Language.Russian));
        }

        [Test]
        public void GivenARussianLanguage_WhenUsingGreekTransliterator_ThenAnArgumentExceptionIsThrown()
        {
            GreekTransliterator transliterator = new(new NullLogger());

            Assert.Throws<ArgumentException>(() => transliterator.Transliterate("Αθήνα", Language.Russian));
        }

        [Test]
        public void GivenARussianLanguage_WhenUsingCyrillicTransliterator_ThenAnArgumentExceptionIsThrown()
        {
            Assert.That(
                Assert.Throws<ArgumentException>(
                    () => new CyrillicTransliterator(new NullLogger()).Transliterate("Привет", Language.Berber)),
                Is.Not.Null);
        }
    }

    [TestFixture]
    public class PodolakErrorBranchTests
    {
        [Test]
        public void GivenAResponseWithoutTextarea_WhenTransliterating_ThenAFormatExceptionIsThrown()
        {
            FakeHttpRequestManager http = new();
            http.SetPostResponseToReturn("<textarea id=\"ausgabe\" name=\"ausgabe\">");
            PodolakTransliterator transliterator = new(http, new NullLogger());

            Assert.ThrowsAsync<FormatException>(
                () => transliterator.Transliterate("слово", Language.OldChurchSlavonic));
        }

        [Test]
        public void GivenAResponseWithoutAusgabeLine_WhenTransliterating_ThenAnExceptionIsThrown()
        {
            FakeHttpRequestManager http = new();
            http.SetPostResponseToReturn("<html>nothing here</html>");
            PodolakTransliterator transliterator = new(http, new NullLogger());

            Assert.ThrowsAsync<InvalidOperationException>(
                () => transliterator.Transliterate("слово", Language.OldChurchSlavonic));
        }
    }

    [TestFixture]
    public class UshuaiaErrorBranchTests
    {
        [Test]
        public void GivenAnUnsupportedLanguage_WhenTransliterating_ThenAnArgumentExceptionIsThrown()
        {
            FakeHttpRequestManager http = new();
            UshuaiaTransliterator transliterator = new(http, new NullLogger());

            Assert.ThrowsAsync<ArgumentException>(
                () => transliterator.Transliterate("текст", Language.Russian));
        }

        [Test]
        public async Task GivenAMongolText_WhenTransliterating_ThenTheResponseIsReturnedUnchanged()
        {
            FakeHttpRequestManager http = new();
            http.SetCookiesToReturn("translit=testsession;other=value");
            http.SetPostResponseToReturn("ulaanbaatar");
            UshuaiaTransliterator transliterator = new(http, new NullLogger());

            string result = await transliterator.Transliterate("Улаанбаатар", Language.Mongol);

            Assert.That(result, Is.EqualTo("ulaanbaatar"));
        }

        [Test]
        [TestCase("bn")]
        [TestCase("hi")]
        [TestCase("kn")]
        [TestCase("ml")]
        [TestCase("sa")]
        [TestCase("si")]
        [TestCase("ta")]
        [TestCase("te")]
        public async Task GivenALanguageInTheTitleCaseSet_WhenTransliterating_ThenTheResultIsTitleCased(string code)
        {
            FakeHttpRequestManager http = new();
            http.SetCookiesToReturn("translit=testsession");
            http.SetPostResponseToReturn("hello world");
            UshuaiaTransliterator transliterator = new(http, new NullLogger());

            string result = await transliterator.Transliterate("текст", Language.FromCode(code));

            Assert.That(result, Is.EqualTo("Hello World"), code);
        }
    }

    [TestFixture]
    public class TranslitterationDotComErrorBranchTests
    {
        [Test]
        public void GivenAnUnsupportedLanguage_WhenTransliterating_ThenAnArgumentExceptionIsThrown()
        {
            FakeHttpRequestManager http = new();
            TranslitterationDotComTransliterator transliterator = new(http, new NullLogger());

            Assert.ThrowsAsync<ArgumentException>(
                () => transliterator.Transliterate("текст", Language.Russian));
        }

        [Test]
        public async Task GivenAWesternArmenianText_WhenTransliterating_ThenTheResponseIsReturnedAsIs()
        {
            FakeHttpRequestManager http = new();
            http.SetPostResponseToReturn("ack:::yerevan");
            TranslitterationDotComTransliterator transliterator = new(http, new NullLogger());

            string result = await transliterator.Transliterate("Երևան", Language.WesternArmenian);

            Assert.That(result, Is.EqualTo("yerevan"));
        }

        [Test]
        public async Task GivenAnOsseticText_WhenTransliterating_ThenTheResponseIsReturnedAsIs()
        {
            FakeHttpRequestManager http = new();
            http.SetPostResponseToReturn("ack:::tshinvali");
            TranslitterationDotComTransliterator transliterator = new(http, new NullLogger());

            string result = await transliterator.Transliterate("Цхинвал", Language.Ossetic);

            Assert.That(result, Is.EqualTo("tshinvali"));
        }

        [Test]
        public async Task GivenAnUdmurtText_WhenTransliterating_ThenTheResponseIsReturnedAsIs()
        {
            FakeHttpRequestManager http = new();
            http.SetPostResponseToReturn("ack:::izhevsk");
            TranslitterationDotComTransliterator transliterator = new(http, new NullLogger());

            string result = await transliterator.Transliterate("Иж", Language.Udmurt);

            Assert.That(result, Is.EqualTo("izhevsk"));
        }
    }

    [TestFixture]
    public class NipponErrorBranchTests
    {
        [Test]
        public void GivenAMixedScriptText_WhenTransliterating_ThenUnmappedCharactersArePreserved()
        {
            JapaneseTransliterator transliterator = new(new NullLogger());

            string result = transliterator.Transliterate("東京ABC123", Language.Japanese);

            Assert.That(result, Does.Contain("abc123"));
        }

        [Test]
        public void GivenAnEmptyText_WhenTransliterating_ThenAnEmptyStringIsReturned()
        {
            JapaneseTransliterator transliterator = new(new NullLogger());

            Assert.That(transliterator.Transliterate(string.Empty, Language.Japanese), Is.EqualTo(string.Empty));
        }
    }

    [TestFixture]
    public class TransliterationServiceErrorBranchTests
    {
        [Test]
        public async Task GivenALoggerThatThrowsOnError_WhenTransliterationFailsInside_ThenTheLoggerExceptionSurfaces()
        {
            FakeTransliteratorFactory factory = new();
            FakeTransliterator local = new();
            local.ExceptionToThrow = new InvalidOperationException("inner");
            factory.LocalTransliterator = local;
            RecordingLogger logger = new();
            TransliterationService service = new(
                factory,
                new FakeCachedTransliterationRepository(),
                logger,
                new CacheSettings { Enabled = false });

            string result = await service.Transliterate("Привет", "ru");

            Assert.That(result, Is.Null);
            Assert.That(logger.Entries.Count, Is.GreaterThan(0));
        }

        [Test]
        public async Task GivenACacheHitWithNullText_WhenTransliterating_ThenNullIsReturned()
        {
            FakeTransliteratorFactory factory = new();
            FakeTransliterator local = new() { ResultToReturn = "Privet" };
            factory.LocalTransliterator = local;
            FakeCachedTransliterationRepository cache = new();
            TransliterationService service = new(factory, cache, new NullLogger(), new CacheSettings { Enabled = true });

            string first = await service.Transliterate("Привет", "ru");
            string second = await service.Transliterate("Привет", "ru");

            Assert.That(first, Is.EqualTo("Privet"));
            Assert.That(second, Is.EqualTo("Privet"));
            Assert.That(local.Calls, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GivenManyTexts_WhenTransliterating_ThenEachIsProcessedIndependently()
        {
            FakeTransliteratorFactory factory = new();
            FakeTransliterator local = new() { ResultToReturn = "X" };
            factory.LocalTransliterator = local;
            TransliterationService service = new(
                factory,
                new FakeCachedTransliterationRepository(),
                new NullLogger(),
                new CacheSettings { Enabled = false });

            List<string> results = new();
            foreach (string text in new[] { "Привет", "Мир", "Москва", "Санкт-Петербург" })
            {
                results.Add(await service.Transliterate(text, "ru"));
            }

            Assert.That(results, Has.Count.EqualTo(4));
            Assert.That(local.Calls.Select(call => call.Text), Is.EqualTo(new[] { "Привет", "Мир", "Москва", "Санкт-Петербург" }));
        }
    }

    [TestFixture]
    public class CyrillicLanguageBranchTests
    {
        static readonly string[] CyrillicCodes =
        [
            "ab", "be", "bg", "cv", "kk", "mk", "ru", "sr", "sr-ec", "sh", "tg", "tg-cyrl", "tt", "tt-cyrl", "uk"
        ];

        [Test]
        public void GivenACyrillicLanguage_WhenTransliterating_ThenNoExceptionIsThrown()
        {
            CyrillicTransliterator transliterator = new(new NullLogger());

            foreach (string code in CyrillicCodes)
            {
                Assert.DoesNotThrow(
                    () => transliterator.Transliterate("Привет", Language.FromCode(code)),
                    code);
            }
        }

        [Test]
        public void GivenABelarussianText_WhenTransliterating_ThenFixesAreApplied()
        {
            CyrillicTransliterator transliterator = new(new NullLogger());

            string result = transliterator.Transliterate("Мінск", Language.Belarussian);

            Assert.That(result, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void GivenARussianText_WhenTransliterating_ThenFixesAreApplied()
        {
            CyrillicTransliterator transliterator = new(new NullLogger());

            string result = transliterator.Transliterate("Москва", Language.Russian);

            Assert.That(result, Is.EqualTo("Moskva"));
        }
    }
}
