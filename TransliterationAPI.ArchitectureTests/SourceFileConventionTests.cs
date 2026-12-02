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
    public sealed class SourceFileConventionTests
    {
        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenOneTypePerFileAndNameStemMatch()
        {
            List<FileInfo> sourceFiles = GetOrderedSourceFiles();
            Assert.That(sourceFiles, Is.Not.Empty, "The production source selector must find handwritten source files.");

            List<string> violations = new();
            foreach (FileInfo file in sourceFiles)
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                List<TypeDeclarationSyntax> types = root.DescendantNodes()
                    .OfType<TypeDeclarationSyntax>()
                    .ToList();

                if (types.Count != 1)
                {
                    violations.Add($"{relativePath}: expected exactly one declared type, found {types.Count}.");
                    continue;
                }

                string typeName = types.First().Identifier.ValueText;
                string stem = Path.GetFileNameWithoutExtension(file.Name);

                if (!string.Equals(typeName, stem, StringComparison.Ordinal))
                {
                    violations.Add($"{relativePath}: type name '{typeName}' must match file stem '{stem}'.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenBlockNamespacesAreUsed()
        {
            AssertNoSourceViolation(
                "file-scoped namespaces are prohibited; use block namespaces",
                root => string.Join(", ", root.DescendantNodes()
                    .OfType<FileScopedNamespaceDeclarationSyntax>()
                    .Select(declaration => declaration.Name.ToString())));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenRegionsNullableAndGlobalUsingsAreNotUsed()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                string content = File.ReadAllText(file.FullName);

                if (content.Contains("#region", StringComparison.Ordinal) || content.Contains("#endregion", StringComparison.Ordinal))
                {
                    violations.Add($"{relativePath}: #region/#endregion directives are prohibited.");
                }

                if (content.Contains("#nullable", StringComparison.Ordinal))
                {
                    violations.Add($"{relativePath}: #nullable directives are prohibited.");
                }

                if (content.Contains("global using", StringComparison.Ordinal))
                {
                    violations.Add($"{relativePath}: global using directives are prohibited.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenUsingDirectivesAreAboveTheNamespace()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (NamespaceDeclarationSyntax namespaceDeclaration in root.DescendantNodes().OfType<NamespaceDeclarationSyntax>())
                {
                    foreach (UsingDirectiveSyntax usingDirective in namespaceDeclaration.Usings)
                    {
                        violations.Add($"{relativePath}: using directive '{usingDirective.Name}' must be declared above and outside the namespace.");
                    }

                    foreach (UsingDirectiveSyntax usingDirective in namespaceDeclaration.DescendantNodes().OfType<UsingDirectiveSyntax>())
                    {
                        violations.Add($"{relativePath}: using directive '{usingDirective.Name}' must be declared above and outside the namespace.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNoVarKeywordIsUsed()
        {
            AssertNoSourceViolation(
                "the var keyword is prohibited; declare the explicit type",
                root => string.Join(", ", root.DescendantNodes()
                    .OfType<IdentifierNameSyntax>()
                    .Where(identifier => identifier.IsVar)
                    .Select(identifier => $"{identifier.Identifier.ValueText}@{identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1}")));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNoNullCoalescingOperatorIsUsed()
        {
            AssertNoSourceViolation(
                "the null-coalescing operator ?? is prohibited",
                root => string.Join(", ", root.DescendantNodes()
                    .OfType<BinaryExpressionSyntax>()
                    .Where(binary => binary.IsKind(SyntaxKind.CoalesceExpression))
                    .Select(binary => binary.OperatorToken.ValueText)));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNoTernariesOrTuplesAreUsed()
        {
            List<string> violations = new();
            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                if (root.DescendantNodes().OfType<ConditionalExpressionSyntax>().Any())
                {
                    violations.Add($"{relativePath}: the ternary conditional operator ?: is prohibited.");
                }

                if (root.DescendantNodes().OfType<TupleTypeSyntax>().Any() ||
                    root.DescendantNodes().OfType<TupleExpressionSyntax>().Any())
                {
                    violations.Add($"{relativePath}: tuples are prohibited; use a dedicated result type.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenControlFlowBodiesUseBraces()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (StatementSyntax statement in root.DescendantNodes().OfType<StatementSyntax>())
                {
                    if (statement is IfStatementSyntax ifStatement)
                    {
                        if (ifStatement.Statement is not BlockSyntax)
                        {
                            violations.Add($"{relativePath}: if statements require braced bodies.");
                        }
                    }
                    else if (statement is ForStatementSyntax forStatement && forStatement.Statement is not BlockSyntax)
                    {
                        violations.Add($"{relativePath}: for statements require braced bodies.");
                    }
                    else if (statement is ForEachStatementSyntax forEachStatement && forEachStatement.Statement is not BlockSyntax)
                    {
                        violations.Add($"{relativePath}: foreach statements require braced bodies.");
                    }
                    else if (statement is WhileStatementSyntax whileStatement && whileStatement.Statement is not BlockSyntax)
                    {
                        violations.Add($"{relativePath}: while statements require braced bodies.");
                    }
                }

                foreach (ElseClauseSyntax elseClause in root.DescendantNodes().OfType<ElseClauseSyntax>())
                {
                    if (elseClause.Statement is not BlockSyntax && elseClause.Statement is not IfStatementSyntax)
                    {
                        violations.Add($"{relativePath}: else clauses require braced bodies.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNoOptionalOrRefParametersAreDeclared()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);
                string text = root.GetText().ToString();

                foreach (ParameterSyntax parameter in root.DescendantNodes().OfType<ParameterSyntax>())
                {
                    if (parameter.Default is not null)
                    {
                        violations.Add($"{relativePath}: optional parameters are prohibited; use adjacent overloads.");
                    }
                }

                foreach (SyntaxToken token in root.DescendantTokens())
                {
                    if (token.IsKind(SyntaxKind.RefKeyword))
                    {
                        violations.Add($"{relativePath}: authored ref parameters are prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenMethodsHaveAtMostSevenParameters()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (BaseMethodDeclarationSyntax method in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
                {
                    int parameterCount = method.ParameterList.Parameters.Count;
                    if (parameterCount > 7)
                    {
                        violations.Add($"{relativePath}: a method declares {parameterCount} parameters; the maximum is 7.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNoInitAccessorsOrPublicConstsAreDeclared()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (AccessorListSyntax accessorList in root.DescendantNodes().OfType<AccessorListSyntax>())
                {
                    if (accessorList.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration)))
                    {
                        violations.Add($"{relativePath}: init accessors are prohibited; use get/set.");
                    }
                }

                foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
                {
                    bool isPublicConst = field.Modifiers.Any(SyntaxKind.PublicKeyword) && field.Modifiers.Any(SyntaxKind.ConstKeyword);
                    if (isPublicConst)
                    {
                        violations.Add($"{relativePath}: public const is prohibited; use a public static constant property.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenXmlDocumentationAttributesHaveNoSpaces()
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                string relativePath = GetRelativePath(file);
                CompilationUnitSyntax root = GetCompilationRoot(file);

                foreach (XmlElementSyntax element in root.DescendantNodes().OfType<XmlElementSyntax>())
                {
                    foreach (XmlAttributeSyntax attribute in element.StartTag.Attributes.OfType<XmlAttributeSyntax>())
                    {
                        if (attribute is XmlCrefAttributeSyntax or XmlNameAttributeSyntax)
                        {
                            string attributeText = attribute.ToString();
                            string name = attribute.Name.ToString();
                            if (attributeText.Contains($"{name} = ", StringComparison.Ordinal))
                            {
                                violations.Add($"{relativePath}: XML documentation attributes must not contain spaces around '='.");
                            }
                        }
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingConvention_ThenNamespacesMatchFolders()
        {
            string repositoryRoot = GetRepositoryRoot();
            DirectoryInfo sourceRoot = new(Path.Combine(repositoryRoot, "TransliterationAPI"));
            string rootNamespace = "TransliterationAPI";
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                CompilationUnitSyntax root = GetCompilationRoot(file);
                NamespaceDeclarationSyntax namespaceDeclaration = root.DescendantNodes()
                    .OfType<NamespaceDeclarationSyntax>()
                    .FirstOrDefault()!;

                if (namespaceDeclaration is null)
                {
                    continue;
                }

                string namespaceName = namespaceDeclaration.Name.ToString();
                string relativeDirectory = Path.GetRelativePath(sourceRoot.FullName, file.DirectoryName!);
                string expectedSuffix = relativeDirectory == "." ? string.Empty : relativeDirectory.Replace(Path.DirectorySeparatorChar, '.');
                string expectedNamespace = string.IsNullOrEmpty(expectedSuffix) ? rootNamespace : $"{rootNamespace}.{expectedSuffix}";

                if (!string.Equals(namespaceName, expectedNamespace, StringComparison.Ordinal))
                {
                    violations.Add($"{GetRelativePath(file)}: namespace '{namespaceName}' must match folder-derived namespace '{expectedNamespace}'.");
                }

                if (namespaceName.Contains(".Interfaces", StringComparison.Ordinal))
                {
                    violations.Add($"{GetRelativePath(file)}: an .Interfaces namespace is prohibited; colocate interfaces with implementations.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static void AssertNoSourceViolation(string reason, Func<CompilationUnitSyntax, string> selector)
        {
            List<string> violations = new();

            foreach (FileInfo file in GetOrderedSourceFiles())
            {
                CompilationUnitSyntax root = GetCompilationRoot(file);
                string violation = selector(root);

                if (!string.IsNullOrEmpty(violation))
                {
                    violations.Add($"{GetRelativePath(file)}: {reason} ({violation}).");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static CompilationUnitSyntax GetCompilationRoot(FileInfo file)
            => CSharpSyntaxTree.ParseText(File.ReadAllText(file.FullName), path: file.FullName).GetCompilationUnitRoot();

        private static string GetRelativePath(FileInfo file)
        {
            string repositoryRoot = GetRepositoryRoot();
            DirectoryInfo sourceRoot = new(Path.Combine(repositoryRoot, "TransliterationAPI"));
            return Path.GetRelativePath(sourceRoot.FullName, file.FullName);
        }

        private static List<FileInfo> GetOrderedSourceFiles()
            => GetHandwrittenSourceFiles(new DirectoryInfo(Path.Combine(GetRepositoryRoot(), "TransliterationAPI")))
                .OrderBy(file => file.FullName, StringComparer.Ordinal)
                .ToList();

        private static string GetRepositoryRoot()
            => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));

        private static IEnumerable<FileInfo> GetHandwrittenSourceFiles(DirectoryInfo projectDirectory)
        {
            return projectDirectory
                .GetFiles("*.cs", SearchOption.AllDirectories)
                .Where(file => !IsGeneratedFile(file) && !IsExcludedPath(file));
        }

        private static bool IsGeneratedFile(FileInfo file)
            => file.Name.EndsWith(".Designer.cs") || file.Name.EndsWith(".generated.cs") || file.Name.EndsWith(".g.cs");

        private static bool IsExcludedPath(FileInfo file)
            => file.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}
