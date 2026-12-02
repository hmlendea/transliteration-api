using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace TransliterationAPI.ArchitectureTests
{
    [TestFixture]
    public sealed class MemberLayoutConventionTests
    {
        [Test]
        public void GivenProductionTypes_WhenInspectingMemberOrder_ThenFieldsPrecedePropertiesEventsConstructorsAndMethods()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (TypeDeclarationSyntax typeDeclaration in GetTypeDeclarations(file))
                {
                    List<MemberDeclarationSyntax> members = GetOrderableMembers(typeDeclaration);
                    int previousRank = -1;
                    string previousKind = string.Empty;

                    foreach (MemberDeclarationSyntax member in members)
                    {
                        int rank = GetMemberRank(member);
                        if (rank < previousRank)
                        {
                            violations.Add(
                                $"{relativePath}: member order violation in {typeDeclaration.Identifier.ValueText}; " +
                                $"{Describe(member)} must not follow {previousKind}.");
                        }

                        previousRank = rank;
                        previousKind = Describe(member);
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionMembers_WhenInspectingFields_ThenConstantsAndStaticReadonlyPrecedeMutableFields()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (TypeDeclarationSyntax typeDeclaration in GetTypeDeclarations(file))
                {
                    List<FieldDeclarationSyntax> fields = typeDeclaration.Members
                        .OfType<FieldDeclarationSyntax>()
                        .ToList();

                    int previousRank = -1;
                    foreach (FieldDeclarationSyntax field in fields)
                    {
                        int rank = GetFieldRank(field);
                        if (rank < previousRank)
                        {
                            violations.Add($"{relativePath}: field order violation in {typeDeclaration.Identifier.ValueText}; {DescribeField(field)} is out of order.");
                        }

                        previousRank = rank;
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionMembers_WhenInspectingAccessibility_ThenFieldsHaveExplicitModifiers()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (TypeDeclarationSyntax typeDeclaration in GetTypeDeclarations(file))
                {
                    foreach (FieldDeclarationSyntax field in typeDeclaration.Members.OfType<FieldDeclarationSyntax>())
                    {
                        if (!HasAccessibilityModifier(field.Modifiers))
                        {
                            violations.Add($"{relativePath}: field '{DescribeField(field)}' must declare explicit accessibility.");
                        }
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingConvention_ThenNoPartialOrGeneratedRegexDeclarationsExist()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetProductionSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                foreach (TypeDeclarationSyntax typeDeclaration in GetTypeDeclarations(file))
                {
                    if (typeDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword))
                    {
                        violations.Add($"{relativePath}: partial declarations are prohibited except for documented host or generator contracts.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static bool HasAccessibilityModifier(SyntaxTokenList modifiers)
            => modifiers.Any(SyntaxKind.PublicKeyword) ||
                modifiers.Any(SyntaxKind.PrivateKeyword) ||
                modifiers.Any(SyntaxKind.ProtectedKeyword) ||
                modifiers.Any(SyntaxKind.InternalKeyword);

        private static int GetMemberRank(MemberDeclarationSyntax member) => member switch
        {
            FieldDeclarationSyntax => 0,
            PropertyDeclarationSyntax => 1,
            EventFieldDeclarationSyntax => 2,
            EventDeclarationSyntax => 2,
            ConstructorDeclarationSyntax => 3,
            DestructorDeclarationSyntax => 3,
            MethodDeclarationSyntax => 4,
            _ => 4
        };

        private static int GetFieldRank(FieldDeclarationSyntax field)
        {
            bool isConst = field.Modifiers.Any(SyntaxKind.ConstKeyword);
            bool isStaticReadonly = field.Modifiers.Any(SyntaxKind.StaticKeyword) && field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
            bool isStatic = field.Modifiers.Any(SyntaxKind.StaticKeyword);
            bool isReadonly = field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);

            if (isConst)
            {
                return 0;
            }

            if (isStaticReadonly)
            {
                return 1;
            }

            if (isStatic)
            {
                return 2;
            }

            if (isReadonly)
            {
                return 3;
            }

            return 4;
        }

        private static List<MemberDeclarationSyntax> GetOrderableMembers(TypeDeclarationSyntax typeDeclaration)
            => typeDeclaration.Members
                .Where(member => member is FieldDeclarationSyntax or PropertyDeclarationSyntax or
                    EventFieldDeclarationSyntax or EventDeclarationSyntax or
                    ConstructorDeclarationSyntax or DestructorDeclarationSyntax or MethodDeclarationSyntax)
                .ToList();

        private static string Describe(MemberDeclarationSyntax member) => member switch
        {
            FieldDeclarationSyntax field => $"field '{DescribeField(field)}'",
            PropertyDeclarationSyntax property => $"property '{property.Identifier.ValueText}'",
            EventFieldDeclarationSyntax eventField => $"event '{eventField.Declaration.Variables.FirstOrDefault()?.Identifier.ValueText}'",
            EventDeclarationSyntax eventDeclaration => $"event '{eventDeclaration.Identifier.ValueText}'",
            ConstructorDeclarationSyntax => "a constructor",
            DestructorDeclarationSyntax => "a destructor",
            MethodDeclarationSyntax method => $"method '{method.Identifier.ValueText}'",
            _ => "a member"
        };

        private static string DescribeField(FieldDeclarationSyntax field)
            => field.Declaration.Variables.FirstOrDefault()?.Identifier.ValueText ?? "unknown";

        private static IEnumerable<TypeDeclarationSyntax> GetTypeDeclarations(FileInfo file)
            => CSharpSyntaxTree
                .ParseText(File.ReadAllText(file.FullName), path: file.FullName)
                .GetCompilationUnitRoot()
                .DescendantNodes()
                .OfType<TypeDeclarationSyntax>();

        private static IEnumerable<FileInfo> GetProductionSourceFiles()
            => new DirectoryInfo(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"))
                .GetFiles("*.cs", SearchOption.AllDirectories)
                .Where(file => !IsExcludedPath(file))
                .OrderBy(file => file.FullName, StringComparer.Ordinal);

        private static string GetRelativePath(FileInfo file)
            => Path.GetRelativePath(Path.Combine(GetRepositoryRoot(), "TransliterationAPI"), file.FullName);

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));

        private static bool IsExcludedPath(FileInfo file)
            => file.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}