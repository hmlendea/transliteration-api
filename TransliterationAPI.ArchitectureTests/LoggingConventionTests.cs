using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class LoggingConventionTests
    {
        [Test]
        public void GivenLogCallSites_WhenInspectingOperations_ThenEveryNuciLogCallSuppliesAnOperation()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (InvocationExpressionSyntax invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
                    {
                        continue;
                    }

                    string methodName = memberAccess.Name.Identifier.ValueText;
                    if (!IsLoggingMethod(methodName))
                    {
                        continue;
                    }

                    if (invocation.ArgumentList.Arguments.Count == 0)
                    {
                        violations.Add($"{relativePath}: {methodName} call must supply an Operation.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenLoggingTypes_WhenInspectingPlacement_ThenTheyResideInTheLoggingNamespace()
        {
            List<string> violations = new();

            Type[] loggingTypes = typeof(Program).Assembly.GetTypes()
                .Where(type => type.Namespace is not null &&
                    (type.Name.EndsWith("Operation", StringComparison.Ordinal) ||
                     type.Name.EndsWith("LogInfoKey", StringComparison.Ordinal)))
                .ToArray();

            Assert.That(loggingTypes, Is.Not.Empty, "The logging selector must find production logging types.");

            foreach (Type loggingType in loggingTypes)
            {
                if (!string.Equals(loggingType.Namespace, "TransliterationAPI.Logging", StringComparison.Ordinal))
                {
                    violations.Add($"{loggingType.FullName}: logging types must reside in TransliterationAPI.Logging.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenSensitiveLogInfoKeys_WhenInspectingConstructors_ThenSecretsAreMarkedSensitive()
        {
            Type[] sensitiveKeys = typeof(Program).Assembly.GetTypes()
                .Where(type => typeof(NuciLog.Core.LogInfoKey).IsAssignableFrom(type))
                .Where(type => type.Name.Contains("Secret", StringComparison.Ordinal) ||
                    type.Name.Contains("Password", StringComparison.Ordinal) ||
                    type.Name.Contains("Token", StringComparison.Ordinal) ||
                    type.Name.Contains("ApiKey", StringComparison.Ordinal))
                .ToArray();

            List<string> violations = new();
            foreach (Type sensitiveKey in sensitiveKeys)
            {
                if (!MarksValuesSensitive(sensitiveKey))
                {
                    violations.Add($"{sensitiveKey.Name}: sensitive log keys must call the protected LogInfoKey(string, bool) constructor with true.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static bool MarksValuesSensitive(Type sensitiveKey)
        {
            Type? logInfoKeyBase = sensitiveKey.BaseType;
            while (logInfoKeyBase is not null && logInfoKeyBase != typeof(object))
            {
                System.Reflection.ConstructorInfo[] constructors = logInfoKeyBase.GetConstructors(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                foreach (System.Reflection.ConstructorInfo constructor in constructors)
                {
                    System.Reflection.ParameterInfo[] parameters = constructor.GetParameters();
                    bool hasSensitivityParameter = parameters.Any(parameter =>
                        parameter.ParameterType == typeof(bool) &&
                        parameter.Name is not null &&
                        parameter.Name.Contains("sensitive", StringComparison.OrdinalIgnoreCase));

                    if (hasSensitivityParameter)
                    {
                        return true;
                    }
                }

                logInfoKeyBase = logInfoKeyBase.BaseType;
            }

            return false;
        }

        private static bool IsLoggingMethod(string methodName)
            => string.Equals(methodName, "Info", StringComparison.Ordinal) ||
                string.Equals(methodName, "Error", StringComparison.Ordinal) ||
                string.Equals(methodName, "Warning", StringComparison.Ordinal) ||
                string.Equals(methodName, "Debug", StringComparison.Ordinal);

        private static CompilationUnitSyntax GetCompilationRoot(FileInfo file)
            => CSharpSyntaxTree.ParseText(File.ReadAllText(file.FullName), path: file.FullName).GetCompilationUnitRoot();

        private static string GetRelativePath(FileInfo file)
            => Path.GetRelativePath(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"), file.FullName);

        private static IEnumerable<FileInfo> GetProductionSourceFiles()
            => new DirectoryInfo(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"))
                .GetFiles("*.cs", SearchOption.AllDirectories)
                .Where(file => !IsExcludedPath(file));

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));

        private static bool IsExcludedPath(FileInfo file)
            => file.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}