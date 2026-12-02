using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace TransliterationAPI.ArchitectureTests
{
    internal static class SourceConventions
    {
        internal static IReadOnlyList<TypeDeclarationSyntax> GetTypeDeclarations(FileInfo file)
        {
            CompilationUnitSyntax root = CSharpSyntaxTree
                .ParseText(File.ReadAllText(file.FullName), path: file.FullName)
                .GetCompilationUnitRoot();

            return root.DescendantNodes()
                .OfType<TypeDeclarationSyntax>()
                .ToList();
        }
    }
}