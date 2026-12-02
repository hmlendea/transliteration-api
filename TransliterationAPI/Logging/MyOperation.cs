using NuciLog.Core;

namespace TransliterationAPI.Logging
{
    public sealed class MyOperation : Operation
    {
        public static Operation Transliteration => new MyOperation(nameof(Transliteration));

        public static Operation TransliteratorExecution => new MyOperation(nameof(TransliteratorExecution));

        private MyOperation(string name) : base(name) { }
    }
}
