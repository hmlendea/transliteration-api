using System;
using System.Collections.Generic;

using NuciLog.Core;

namespace TransliterationAPI.UnitTests.Service
{
    public sealed class RecordingLogger : Logger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public Exception ExceptionToThrowOnWrite { get; set; }

        protected override void WriteLog(LogLevel level, Func<string> logMessage)
        {
            if (ExceptionToThrowOnWrite is not null)
            {
                throw ExceptionToThrowOnWrite;
            }

            Entries.Add((level, logMessage()));
        }
    }
}
