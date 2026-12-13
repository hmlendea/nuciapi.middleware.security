using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.ArchitectureTests
{
    [TestFixture]
    public sealed class TestSourceInstructionTests
    {
        private static readonly string RepositoryRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", ".."));

        private static readonly string UnitTestsDirectory = Path.Combine(
            RepositoryRoot, "NuciAPI.Middleware.Security.UnitTests");

        private static readonly string IntegrationTestsDirectory = Path.Combine(
            RepositoryRoot, "NuciAPI.Middleware.Security.IntegrationTests");

        [Test]
        public void TestClasses_ShouldUseSubjectTestsNaming()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory))
            {
                ClassDeclarationSyntax[] classes = Parse(file).DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.AttributeLists.ToString().Contains("TestFixture", StringComparison.Ordinal))
                    .ToArray();

                foreach (ClassDeclarationSyntax testClass in classes)
                {
                    Assert.That(testClass.Identifier.Text, Does.EndWith("Tests"), file);
                }
            }
        }

        [Test]
        public void TestClasses_ShouldBeSealed()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                ClassDeclarationSyntax[] classes = Parse(file).DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.Identifier.Text.EndsWith("Tests", StringComparison.Ordinal))
                    .ToArray();

                foreach (ClassDeclarationSyntax testClass in classes)
                {
                    Assert.That(testClass.Modifiers.Any(SyntaxKind.SealedKeyword), Is.True,
                        $"{file}:{testClass.Identifier.Text} must be sealed");
                }
            }
        }

        [Test]
        public void TestMethods_ShouldFollowGivenWhenThenNaming()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                CompilationUnitSyntax root = Parse(file);
                MethodDeclarationSyntax[] tests = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(IsTestMethod)
                    .ToArray();

                foreach (MethodDeclarationSyntax test in tests)
                {
                    string name = test.Identifier.Text;

                    Assert.That(name, Does.StartWith("Given"), $"{file}:{name}");
                    Assert.That(name, Does.Contain("_When"), $"{file}:{name}");
                    Assert.That(name, Does.Contain("_Then"), $"{file}:{name}");
                }
            }
        }

        [Test]
        public void TestMethods_ShouldUseConstraintModelAssertions()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                string source = File.ReadAllText(file);

                Assert.That(source, Does.Not.Match("Assert\\.(AreEqual|AreNotEqual|IsTrue|IsFalse|IsNotNull|IsNull|Fail|Throws)\\b"), file);
            }
        }

        [Test]
        public void TestMethods_ShouldContainAnAssertionOrVerification()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory))
            {
                CompilationUnitSyntax root = Parse(file);
                MethodDeclarationSyntax[] tests = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(IsTestMethod)
                    .Where(test => !HasExpectedResult(test))
                    .ToArray();

                foreach (MethodDeclarationSyntax test in tests)
                {
                    string body = test.Body?.ToString() ?? test.ExpressionBody?.ToString() ?? string.Empty;
                    bool asserts = body.Contains("Assert.", StringComparison.Ordinal) ||
                        body.Contains(".Verify(", StringComparison.Ordinal);

                    Assert.That(asserts, Is.True, $"{file}:{test.Identifier.Text} contains no assertion");
                }
            }
        }

        [Test]
        public void ParameterisedTests_ShouldDeclareAtLeastTwoCases()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                CompilationUnitSyntax root = Parse(file);
                MethodDeclarationSyntax[] tests = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(IsTestMethod)
                    .ToArray();

                foreach (MethodDeclarationSyntax test in tests)
                {
                    int testCases = test.AttributeLists
                        .SelectMany(list => list.Attributes)
                        .Count(attribute => attribute.Name.ToString().EndsWith("TestCase", StringComparison.Ordinal));

                    Assert.That(testCases, Is.Not.EqualTo(1), $"{file}:{test.Identifier.Text} declares a single test case");
                }
            }
        }

        [Test]
        public void TestMethodsAndConstructors_ShouldRespectParameterLimit()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                CompilationUnitSyntax root = Parse(file);
                ParameterListSyntax[] parameterLists = root.DescendantNodes().OfType<ParameterListSyntax>().ToArray();

                foreach (ParameterListSyntax parameterList in parameterLists)
                {
                    Assert.That(parameterList.Parameters.Count, Is.LessThanOrEqualTo(7), file);
                }
            }
        }

        [Test]
        public void Tests_ShouldNotReferenceMachineSpecificPaths()
        {
            Regex machinePath = new("(?i)(?:[A-Z]:[\\\\/]Users[\\\\/]|/home/[a-z0-9._-]+/|/Users/[A-Za-z0-9._-]+/)",
                RegexOptions.None, TimeSpan.FromSeconds(1));

            foreach (string file in GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)))
            {
                Assert.That(machinePath.IsMatch(File.ReadAllText(file)), Is.False,
                    $"{file} references a machine-specific path");
            }
        }

        [Test]
        public void Tests_ShouldNotUseXunit()
        {
            string[] files = GetTestFiles(UnitTestsDirectory).Concat(GetTestFiles(IntegrationTestsDirectory)).ToArray();

            foreach (string file in files)
            {
                string source = File.ReadAllText(file);

                Assert.That(source, Does.Not.Contain("using Xunit"), file);
                Assert.That(source, Does.Not.Match("\\[Fact\\]|\\[Theory\\]"), file);
            }
        }

        [Test]
        public void TestFiles_ShouldBePlacedInTheirDesignatedProjects()
        {
            foreach (string file in GetTestFiles(UnitTestsDirectory))
            {
                string source = File.ReadAllText(file);
                bool isTestSource = source.Contains("[Test]", StringComparison.Ordinal) ||
                    source.Contains("[TestCase", StringComparison.Ordinal);

                if (isTestSource)
                {
                    Assert.That(source.Contains("[TestFixture]", StringComparison.Ordinal), Is.True,
                        $"{file} declares no test fixture");
                }
            }

            string[] integrationTestClasses = GetTestFiles(UnitTestsDirectory)
                .Where(file => Path.GetFileName(file).Contains("Integration", StringComparison.Ordinal))
                .ToArray();

            Assert.That(integrationTestClasses, Is.Empty, "Integration tests must live in the integration-test project");
        }

        [Test]
        public void IntegrationTests_ShouldAssertStatusAndBody()
        {
            foreach (string file in GetTestFiles(IntegrationTestsDirectory))
            {
                string source = File.ReadAllText(file);
                bool assertsStatus = source.Contains("StatusCode", StringComparison.Ordinal);
                bool assertsBody = source.Contains("ReadAsStringAsync", StringComparison.Ordinal) ||
                    source.Contains("Content", StringComparison.Ordinal);

                Assert.That(assertsStatus, Is.True, $"{file} never asserts a response status");
                Assert.That(assertsBody, Is.True, $"{file} never asserts a response body");
            }
        }

        [Test]
        public void UnitTestProjects_ShouldReferenceMoqAndNunit()
        {
            string[] packages = LoadProjectPackages(Path.Combine(
                UnitTestsDirectory, "NuciAPI.Middleware.Security.UnitTests.csproj"));

            Assert.That(packages, Does.Contain("Moq"));
            Assert.That(packages, Does.Contain("NUnit"));
            Assert.That(packages.Any(package => package.StartsWith("xunit", StringComparison.OrdinalIgnoreCase)), Is.False);
        }

        [Test]
        public void IntegrationTestProjects_ShouldReferenceNunit()
        {
            string[] packages = LoadProjectPackages(Path.Combine(
                IntegrationTestsDirectory, "NuciAPI.Middleware.Security.IntegrationTests.csproj"));

            Assert.That(packages, Does.Contain("NUnit"));
            Assert.That(packages.Any(package => package.StartsWith("xunit", StringComparison.OrdinalIgnoreCase)), Is.False);
        }

        [Test]
        public void TestProjects_ShouldNotBePackable()
        {
            foreach (string projectPath in Directory.GetFiles(RepositoryRoot, "*Tests.csproj", SearchOption.AllDirectories)
                .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) &&
                    !path.Contains("/obj/", StringComparison.Ordinal)))
            {
                XElement project = XDocument.Load(projectPath).Root!;
                XElement? isPackable = project.Descendants("IsPackable").FirstOrDefault();

                Assert.That(isPackable?.Value, Is.EqualTo("false"), projectPath);
            }
        }

        private static bool IsTestMethod(MethodDeclarationSyntax method)
            => method.AttributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().EndsWith("Test", StringComparison.Ordinal) ||
                    attribute.Name.ToString().EndsWith("TestCase", StringComparison.Ordinal) ||
                    attribute.Name.ToString().EndsWith("TestCaseSource", StringComparison.Ordinal));

        private static bool HasExpectedResult(MethodDeclarationSyntax method)
            => method.AttributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => attribute.ArgumentList?.Arguments
                    .Any(argument => argument.NameEquals?.Name.Identifier.Text == "ExpectedResult") == true);

        private static string[] LoadProjectPackages(string projectPath)
        {
            Assert.That(File.Exists(projectPath), Is.True, $"Required project file was not found: {projectPath}");

            return XDocument.Load(projectPath).Root!
                .Descendants("PackageReference")
                .Select(package => (string?)package.Attribute("Include"))
                .Where(name => name is not null)
                .Select(name => name!)
                .ToArray();
        }

        private static CompilationUnitSyntax Parse(string file)
            => CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetCompilationUnitRoot();

        private static string[] GetTestFiles(string directory)
        {
            string[] files = Directory.GetFiles(directory, "*.cs", SearchOption.TopDirectoryOnly)
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToArray();

            Assert.That(files, Is.Not.Empty, $"No test source files were found in {directory}");
            return files;
        }
    }
}