using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.UnitTests.Service
{
    public sealed class FakeTransliteratorFactory : ITransliteratorFactory
    {
        public ITransliterator LocalTransliterator { get; set; }

        public IExternalTransliterator ExternalTransliterator { get; set; }

        public Exception ExceptionToThrow { get; set; }

        public List<Language> RequestedLanguages { get; } = [];

        public IExternalTransliterator GetExternalTransliterator(Language language)
        {
            RequestedLanguages.Add(language);
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return ExternalTransliterator;
        }

        public ITransliterator GetTransliterator(Language language)
        {
            RequestedLanguages.Add(language);
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return LocalTransliterator;
        }
    }

    public sealed class FakeTransliterator : ITransliterator
    {
        public string ResultToReturn { get; set; } = string.Empty;

        public Exception ExceptionToThrow { get; set; }

        public List<(string Text, Language Language)> Calls { get; } = [];

        public string Transliterate(string text, Language language)
        {
            Calls.Add((text, language));
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return ResultToReturn;
        }
    }

    public sealed class FakeExternalTransliterator : IExternalTransliterator
    {
        public string ResultToReturn { get; set; } = string.Empty;

        public Exception ExceptionToThrow { get; set; }

        public List<(string Text, Language Language)> Calls { get; } = [];

        public Task<string> Transliterate(string text, Language language)
        {
            Calls.Add((text, language));
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.FromResult(ResultToReturn);
        }
    }
}
