using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;
using TransliterationAPI.UnitTests.Service;

namespace TransliterationAPI.UnitTests.Service.Transliterators
{
    [TestFixture]
    public class TransliteratorBaseTests
    {
        RecordingLogger logger;
        TestTransliterator transliterator;

        [SetUp]
        public void SetUp()
        {
            logger = new();
            transliterator = new(logger);
        }

        [Test]
        public void GivenSuccessfulTransliteration_WhenTransliterating_ThenStartedAndSuccessAreLogged()
        {
            transliterator.ResultToReturn = "privet";

            string result = transliterator.Transliterate("Привет", Language.Russian);

            Assert.That(result, Is.EqualTo("privet"));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[0].Level, Is.EqualTo(LogLevel.Info));
            Assert.That(logger.Entries[0].Message, Does.Contain("STARTED"));
            Assert.That(logger.Entries[0].Message, Does.Contain("Привет"));
            Assert.That(logger.Entries[0].Message, Does.Contain("ru"));
            Assert.That(logger.Entries[0].Message, Does.Contain("Russian"));
            Assert.That(logger.Entries[0].Message, Does.Contain("TestTransliterator"));
            Assert.That(logger.Entries[1].Message, Does.Contain("SUCCESS"));
            Assert.That(logger.Entries[1].Message, Does.Contain("privet"));
        }

        [Test]
        public void GivenAThrowingTransliteration_WhenTransliterating_ThenTheExceptionIsLoggedAndRethrown()
        {
            transliterator.ExceptionToThrow = new InvalidOperationException("boom");

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => transliterator.Transliterate("Привет", Language.Russian));

            Assert.That(exception, Is.SameAs(transliterator.ExceptionToThrow));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[1].Level, Is.EqualTo(LogLevel.Error));
            Assert.That(logger.Entries[1].Message, Does.Contain("FAILURE"));
            Assert.That(logger.Entries[1].Message, Does.Contain("boom"));
        }

        [Test]
        public async Task GivenSuccessfulExternalTransliteration_WhenTransliterating_ThenStartedAndSuccessAreLogged()
        {
            TestExternalTransliterator external = new(logger);
            external.ResultToReturn = "sukhumi";

            string result = await external.Transliterate("Аҟәа", Language.Abkhaz);

            Assert.That(result, Is.EqualTo("sukhumi"));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries[0].Message, Does.Contain("Аҟәа"));
            Assert.That(logger.Entries[1].Message, Does.Contain("sukhumi"));
        }

        [Test]
        public async Task GivenAThrowingExternalTransliteration_WhenTransliterating_ThenTheExceptionIsLoggedAndRethrown()
        {
            TestExternalTransliterator external = new(logger);
            external.ExceptionToThrow = new InvalidOperationException("boom");

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => external.Transliterate("Аҟәа", Language.Abkhaz));

            Assert.That(exception, Is.SameAs(external.ExceptionToThrow));
            Assert.That(logger.Entries[1].Level, Is.EqualTo(LogLevel.Error));
        }

        private sealed class TestTransliterator(RecordingLogger recordingLogger)
            : Transliterator(recordingLogger), ITransliterator
        {
            public string ResultToReturn { get; set; } = string.Empty;

            public Exception ExceptionToThrow { get; set; }

            protected override string PerformTransliteration(string text, Language language)
            {
                if (ExceptionToThrow is not null)
                {
                    throw ExceptionToThrow;
                }

                return ResultToReturn;
            }
        }

        private sealed class TestExternalTransliterator(RecordingLogger recordingLogger)
            : ExternalTransliterator(recordingLogger), IExternalTransliterator
        {
            public string ResultToReturn { get; set; } = string.Empty;

            public Exception ExceptionToThrow { get; set; }

            protected override Task<string> PerformTransliteration(string text, Language language)
            {
                if (ExceptionToThrow is not null)
                {
                    throw ExceptionToThrow;
                }

                return Task.FromResult(ResultToReturn);
            }
        }
    }

    [TestFixture]
    public class HttpRequestManagerTests
    {
        const string Url = "https://test.url.com/endpoint";

        private static HttpRequestManager CreateManager(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            StubHttpMessageHandler handler = new(responder);
            return new HttpRequestManager(new HttpClient(handler, disposeHandler: false), new CookieContainer());
        }

        private static HttpRequestManager CreateManager(Func<HttpRequestMessage, HttpResponseMessage> responder, CookieContainer cookies)
        {
            StubHttpMessageHandler handler = new(responder);
            return new HttpRequestManager(new HttpClient(handler, disposeHandler: false), cookies);
        }

        [Test]
        public async Task GivenASuccessfulResponse_WhenPosting_ThenTheResponseBodyIsReturned()
        {
            HttpRequestManager manager = CreateManager(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("response-body")
            });

            string result = await manager.Post(Url, new Dictionary<string, string> { ["key"] = "value" });

            Assert.That(result, Is.EqualTo("response-body"));
        }

        [Test]
        public async Task GivenCustomHeaders_WhenPostingWithHeaders_ThenTheHeadersAndBodyAreSent()
        {
            StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("ok")
            });
            HttpRequestManager manager = new(new HttpClient(handler, disposeHandler: false), new CookieContainer());

            string result = await manager.Post(
                Url,
                new Dictionary<string, string> { ["text"] = "hello" },
                new Dictionary<string, string> { ["X-Custom"] = "custom-value", ["Cookie"] = "a=b" });

            Assert.That(result, Is.EqualTo("ok"));
            Assert.That(handler.LastRequest.Headers.GetValues("X-Custom"), Is.EqualTo(new[] { "custom-value" }));
            Assert.That(handler.LastRequest.Headers.GetValues("Cookie"), Is.EqualTo(new[] { "a=b" }));
            Assert.That(await handler.LastRequest.Content.ReadAsStringAsync(), Does.Contain("text=hello"));
        }

        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.Unauthorized)]
        public void GivenAnErrorResponse_WhenPosting_ThenAnHttpRequestExceptionIsThrown(HttpStatusCode statusCode)
        {
            HttpRequestManager manager = CreateManager(_ => new HttpResponseMessage(statusCode));

            Assert.ThrowsAsync<HttpRequestException>(
                () => manager.Post(Url, new Dictionary<string, string>()));
        }

        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public void GivenAnErrorResponse_WhenPostingWithHeaders_ThenAnHttpRequestExceptionIsThrown(HttpStatusCode statusCode)
        {
            HttpRequestManager manager = CreateManager(_ => new HttpResponseMessage(statusCode));

            Assert.ThrowsAsync<HttpRequestException>(
                () => manager.Post(Url, new Dictionary<string, string>(), new Dictionary<string, string>()));
        }

        [Test]
        public async Task GivenServerCookies_WhenRetrievingCookies_ThenTheyAreReturnedSemicolonSeparated()
        {
            CookieContainer cookies = new();
            HttpRequestManager manager = CreateManager(_ =>
            {
                HttpResponseMessage response = new(HttpStatusCode.OK);
                response.Headers.Add("Set-Cookie", "translit=testsession; other=value");
                return response;
            }, cookies);
            StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
            HttpRequestManager cookieManager = new(new HttpClient(handler, disposeHandler: false), cookies);
            cookies.Add(new Uri(Url), new Cookie("translit", "testsession"));
            cookies.Add(new Uri(Url), new Cookie("other", "value"));

            string result = await cookieManager.RetrieveCookies(Url);

            Assert.That(result, Does.Contain("translit=testsession"));
            Assert.That(result, Does.EndWith(";"));
            Assert.That(manager, Is.Not.Null);
        }

        [Test]
        public async Task GivenNoServerCookies_WhenRetrievingCookies_ThenAnEmptyStringIsReturned()
        {
            HttpRequestManager manager = CreateManager(_ => new HttpResponseMessage(HttpStatusCode.OK));

            string result = await manager.RetrieveCookies(Url);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        public void GivenAnInvalidUrl_WhenPosting_ThenAnExceptionIsThrown()
        {
            HttpRequestManager manager = CreateManager(_ => new HttpResponseMessage(HttpStatusCode.OK));

            Assert.ThrowsAsync<InvalidOperationException>(() => manager.Post("not-a-valid-url", new Dictionary<string, string>()));
        }

        private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            : HttpMessageHandler
        {
            public HttpRequestMessage LastRequest { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                LastRequest = request;
                return Task.FromResult(responder(request));
            }
        }
    }
}
