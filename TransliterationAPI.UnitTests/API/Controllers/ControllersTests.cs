using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using TransliterationAPI.API.Controllers;
using TransliterationAPI.API.Requests;
using TransliterationAPI.API.Responses;
using TransliterationAPI.Configuration;
using TransliterationAPI.Service;
using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.UnitTests.API.Controllers
{
    [TestFixture]
    public class TransliterationControllerTests
    {
        FakeTransliterationService transliterationService;
        TransliterationController controller;

        [SetUp]
        public void SetUp()
        {
            transliterationService = new();
            controller = new(transliterationService, new SecuritySettings { HmacSigningKey = "test-key" });
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() }
            };
            controller.HttpContext.Request.Method = "GET";
        }

        [Test]
        public async Task GivenARequest_WhenGettingTransliteration_ThenTheSignedContentResponseIsReturned()
        {
            transliterationService.ResultToReturn = "Privet";

            ActionResult result = await controller.Get(new GetTransliterationRequest { Text = "Привет", Language = "ru" });

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            NuciAPI.Responses.NuciApiContentResponse<TransliterationResponseContent> response =
                (NuciAPI.Responses.NuciApiContentResponse<TransliterationResponseContent>)((OkObjectResult)result).Value;
            Assert.That(response.Content.Text, Is.EqualTo("Privet"));
            Assert.That(response.HmacToken, Is.Not.Null.And.Not.Empty);
            Assert.That(response.HasValidHMAC("test-key"), Is.True);
            Assert.That(transliterationService.Calls, Is.EqualTo(new List<(string, string)> { ("Привет", "ru") }));
        }

        [Test]
        public async Task GivenANullTransliterationResult_WhenGettingTransliteration_ThenNullTextIsReturned()
        {
            transliterationService.ResultToReturn = null;

            ActionResult result = await controller.Get(new GetTransliterationRequest { Text = "Привет", Language = "ru" });

            NuciAPI.Responses.NuciApiContentResponse<TransliterationResponseContent> response =
                (NuciAPI.Responses.NuciApiContentResponse<TransliterationResponseContent>)((OkObjectResult)result).Value;
            Assert.That(response.Content.Text, Is.Null);
            Assert.That(response.Content.ToString(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void GivenAThrowingService_WhenGettingTransliteration_ThenTheExceptionPropagates()
        {
            transliterationService.ExceptionToThrow = new InvalidOperationException("boom");

            Assert.ThrowsAsync<InvalidOperationException>(
                () => controller.Get(new GetTransliterationRequest { Text = "Привет", Language = "ru" }));
        }

        private sealed class FakeTransliterationService : ITransliterationService
        {
            public string ResultToReturn { get; set; }

            public Exception ExceptionToThrow { get; set; }

            public List<(string Text, string LanguageCode)> Calls { get; } = [];

            public Task<string> Transliterate(string text, string languageCode)
            {
                Calls.Add((text, languageCode));
                if (ExceptionToThrow is not null)
                {
                    throw ExceptionToThrow;
                }

                return Task.FromResult(ResultToReturn);
            }
        }
    }

    [TestFixture]
    public class LanguagesControllerTests
    {
        LanguagesController controller;

        [SetUp]
        public void SetUp()
        {
            controller = new(new SecuritySettings { HmacSigningKey = "test-key" });
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() }
            };
            controller.HttpContext.Request.Method = "GET";
        }

        [Test]
        public void GivenNoRequest_WhenGettingLanguages_ThenAllLanguagesOrderedByCodeAreReturnedSigned()
        {
            ActionResult result = controller.Get();

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent> response =
                (NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent>)((OkObjectResult)result).Value;
            Assert.That(response.Content.Languages.Select(language => language.Code),
                Is.EqualTo(Language.GetAll().Select(language => language.Code).OrderBy(code => code)));
            Assert.That(response.Content.Count, Is.EqualTo(Language.GetAll().Count()));
            Assert.That(response.HmacToken, Is.Not.Null.And.Not.Empty);
            Assert.That(response.HasValidHMAC("test-key"), Is.True);
        }

        [Test]
        public void GivenTheLanguagesController_WhenGettingLanguagesTwice_ThenNewInstancesWithEqualContentAreReturned()
        {
            NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent> first =
                (NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent>)((OkObjectResult)controller.Get()).Value;
            NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent> second =
                (NuciAPI.Responses.NuciApiContentResponse<LanguagesResponseContent>)((OkObjectResult)controller.Get()).Value;

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(second.Content.ToString(), Is.EqualTo(first.Content.ToString()));
        }
    }
}
