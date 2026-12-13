using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.ArchitectureTests
{
    [TestFixture]
    public sealed class CSharpInstructionTests
    {
        private static readonly string ProductionDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "NuciAPI.Middleware.Security"));

        [Test]
        public void ProductionSource_ShouldUseExplicitTypes()
            => AssertSourceDoesNotContain("\\bvar\\s+[A-Za-z_]", "implicit local types");

        [Test]
        public void ProductionSource_ShouldNotUseForbiddenSyntax()
        {
            AssertSourceDoesNotContain("\\bref\\s+[A-Za-z_]", "authored ref parameters");
            AssertSourceDoesNotContain("(?:==|!=)\\s*null|null\\s*(?:==|!=)", "null equality comparisons");
            AssertSourceDoesNotContain("#(?:region|endregion|nullable\\s+enable)", "forbidden preprocessor directives");
        }

        [Test]
        public void ProductionSource_ShouldDeclareExplicitAccessibility()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<MemberDeclarationSyntax> members = root.DescendantNodes()
                    .OfType<MemberDeclarationSyntax>()
                    .Where(IsAccessibilityRelevant);

                foreach (MemberDeclarationSyntax member in members)
                {
                    Assert.That(member.Modifiers.Any(IsAccessibilityModifier), Is.True,
                        $"{file}:{member.GetLocation().GetLineSpan().StartLinePosition.Line + 1} lacks explicit accessibility");
                }
            }
        }

        [Test]
        public void ProductionSource_ShouldLimitParameterCounts()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<ParameterListSyntax> parameterLists = root.DescendantNodes().OfType<ParameterListSyntax>();

                foreach (ParameterListSyntax parameterList in parameterLists)
                {
                    Assert.That(parameterList.Parameters, Has.Count.LessThanOrEqualTo(7),
                        $"{file}:{parameterList.GetLocation().GetLineSpan().StartLinePosition.Line + 1} has more than seven parameters");
                }
            }
        }

        [Test]
        public void ProductionSource_ShouldUseApprovedPrivateFieldNames()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<FieldDeclarationSyntax> fields = root.DescendantNodes().OfType<FieldDeclarationSyntax>();

                foreach (FieldDeclarationSyntax field in fields.Where(IsPrivateField))
                {
                    foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                    {
                        Assert.That(variable.Identifier.Text, Does.Not.StartWith("_"), file);
                    }
                }
            }
        }

        [Test]
        public void ProductionSource_ShouldNotDeclarePublicConstants()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<FieldDeclarationSyntax> fields = root.DescendantNodes().OfType<FieldDeclarationSyntax>();

                Assert.That(fields.Any(field => field.Modifiers.Any(SyntaxKind.PublicKeyword) &&
                    field.Modifiers.Any(SyntaxKind.ConstKeyword)), Is.False, file);
            }
        }

        [Test]
        public void ProductionSource_ShouldUseSealedConcreteClasses()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<ClassDeclarationSyntax> classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
                    .Where(type => !type.Modifiers.Any(SyntaxKind.AbstractKeyword) &&
                        !type.Modifiers.Any(SyntaxKind.StaticKeyword) &&
                        !type.Identifier.Text.EndsWith("Exception", StringComparison.Ordinal));

                foreach (ClassDeclarationSyntax type in classes)
                {
                    Assert.That(type.Modifiers.Any(SyntaxKind.SealedKeyword), Is.True,
                        $"{file}:{type.Identifier.Text} must be sealed");
                }
            }
        }

        [Test]
        public void PublicSettingsTypes_ShouldUseSettingsSuffixAndBeSealed()
        {
            Assembly assembly = typeof(NuciApiMiddlewareSecurityExtensions).Assembly;
            Type[] settingsTypes = assembly.GetTypes().Where(type => type.Name.EndsWith("Settings", StringComparison.Ordinal)).ToArray();

            Assert.That(settingsTypes, Is.Not.Empty);
            foreach (Type settingsType in settingsTypes)
            {
                Assert.That(settingsType.IsPublic, Is.True, settingsType.FullName);
                Assert.That(settingsType.IsSealed, Is.True, settingsType.FullName);
            }
        }

        [Test]
        public void PublicMembers_ShouldHaveXmlDocumentation()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<BaseTypeDeclarationSyntax> publicTypes = root.DescendantNodes()
                    .OfType<BaseTypeDeclarationSyntax>()
                    .Where(type => type.Modifiers.Any(SyntaxKind.PublicKeyword) &&
                        !type.Identifier.Text.Equals("NuciApiMiddlewareSecurityExtensions", StringComparison.Ordinal));

                foreach (BaseTypeDeclarationSyntax member in publicTypes)
                {
                    bool hasSummary = member.GetLeadingTrivia().ToFullString().Contains("<summary>", StringComparison.Ordinal);
                    Assert.That(hasSummary, Is.True,
                        $"{file}:{member.GetLocation().GetLineSpan().StartLinePosition.Line + 1} lacks XML summary");
                }
            }
        }

        [Test]
        public void PublicCollectionContracts_ShouldUseIEnumerable()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<MethodDeclarationSyntax> methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(SyntaxKind.PublicKeyword));

                foreach (MethodDeclarationSyntax method in methods)
                {
                    Assert.That(method.ReturnType.ToString(), Does.Not.StartWith("List<"), method.Identifier.Text);
                    Assert.That(method.ParameterList.Parameters.Any(parameter =>
                        parameter.Type is not null && parameter.Type.ToString().StartsWith("List<", StringComparison.Ordinal)),
                        Is.False, method.Identifier.Text);
                }
            }
        }

        [Test]
        public void ProductionSource_ShouldUseExplicitRegexSafetyOptions()
        {
            foreach (string file in GetProductionFiles())
            {
                CompilationUnitSyntax root = Parse(file);
                IEnumerable<ObjectCreationExpressionSyntax> regexCreations = root.DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString().Equals("Regex", StringComparison.Ordinal));

                foreach (ObjectCreationExpressionSyntax creation in regexCreations)
                {
                    Assert.That(creation.ArgumentList!.Arguments.Any(argument =>
                        argument.Expression.ToString().Contains("TimeSpan", StringComparison.Ordinal) ||
                        argument.Expression.ToString().Contains("NonBacktracking", StringComparison.Ordinal)),
                        Is.True, $"{file} creates Regex without a timeout or NonBacktracking option");
                }
            }
        }

        private static bool IsAccessibilityRelevant(MemberDeclarationSyntax member)
            => member is BaseTypeDeclarationSyntax || member is BaseMethodDeclarationSyntax ||
               member is FieldDeclarationSyntax || member is PropertyDeclarationSyntax ||
               member is EventDeclarationSyntax || member is EventFieldDeclarationSyntax;

        private static bool IsAccessibilityModifier(SyntaxToken token)
            => token.IsKind(SyntaxKind.PublicKeyword) || token.IsKind(SyntaxKind.ProtectedKeyword) ||
               token.IsKind(SyntaxKind.InternalKeyword) || token.IsKind(SyntaxKind.PrivateKeyword);

        private static bool IsPrivateField(FieldDeclarationSyntax field)
            => field.Modifiers.Any(SyntaxKind.PrivateKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword);

        private static CompilationUnitSyntax Parse(string file)
            => CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetCompilationUnitRoot();

        private static string[] GetProductionFiles()
        {
            string[] files = Directory.GetFiles(ProductionDirectory, "*.cs", SearchOption.TopDirectoryOnly)
                .Where(file => !Path.GetFileName(file).Equals("AssemblyInfo.cs", StringComparison.Ordinal))
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToArray();

            Assert.That(files, Is.Not.Empty, "No handwritten production C# files were found");
            return files;
        }

        private static void AssertSourceDoesNotContain(string pattern, string rule)
        {
            Regex regex = new(pattern, RegexOptions.Multiline, TimeSpan.FromSeconds(1));
            foreach (string file in GetProductionFiles())
            {
                Assert.That(regex.IsMatch(File.ReadAllText(file)), Is.False, $"{file} contains {rule}");
            }
        }
    }
}
