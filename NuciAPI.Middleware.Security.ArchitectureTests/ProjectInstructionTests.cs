using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;

namespace NuciAPI.Middleware.Security.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectInstructionTests
    {
        private static readonly string RepositoryRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", ".."));

        private static readonly string[] ProjectPaths =
        {
            Path.Combine(RepositoryRoot, "NuciAPI.Middleware.Security", "NuciAPI.Middleware.Security.csproj"),
            Path.Combine(RepositoryRoot, "NuciAPI.Middleware.Security.ArchitectureTests", "NuciAPI.Middleware.Security.ArchitectureTests.csproj"),
            Path.Combine(RepositoryRoot, "NuciAPI.Middleware.Security.IntegrationTests", "NuciAPI.Middleware.Security.IntegrationTests.csproj"),
            Path.Combine(RepositoryRoot, "NuciAPI.Middleware.Security.UnitTests", "NuciAPI.Middleware.Security.UnitTests.csproj")
        };

        [Test]
        public void AllProjects_ShouldTargetNet10()
        {
            foreach (string projectPath in ProjectPaths)
            {
                XElement project = LoadProject(projectPath);

                Assert.That(GetProperty(project, "TargetFramework"), Is.EqualTo("net10.0"), projectPath);
            }
        }

        [Test]
        public void AllProjects_ShouldDeclareRequiredCompilerProperties()
        {
            foreach (string projectPath in ProjectPaths)
            {
                XElement project = LoadProject(projectPath);
                bool isTestProject = Path.GetFileName(projectPath).Contains("Tests", StringComparison.Ordinal);
                string expectedIsPackable = isTestProject ? "false" : "true";

                Assert.That(GetProperty(project, "ImplicitUsings"), Is.EqualTo("disable"), projectPath);
                Assert.That(GetProperty(project, "LangVersion"), Is.EqualTo("latest"), projectPath);
                Assert.That(GetProperty(project, "Nullable"), Is.EqualTo("enable"), projectPath);
                Assert.That(GetProperty(project, "IsPackable"), Is.EqualTo(expectedIsPackable), projectPath);
            }
        }

        [Test]
        public void AllTestProjects_ShouldDeclareTestMetadata()
        {
            foreach (string projectPath in ProjectPaths.Where(path => path.Contains("Tests", StringComparison.Ordinal)))
            {
                XElement project = LoadProject(projectPath);

                Assert.That(GetProperty(project, "IsTestProject"), Is.EqualTo("true"), projectPath);
                Assert.That(GetProperty(project, "ExcludeFromCodeCoverage"), Is.EqualTo("true"), projectPath);
            }
        }

        [Test]
        public void PackageReferences_ShouldBeAlphabeticallyOrdered()
        {
            foreach (string projectPath in ProjectPaths)
            {
                XElement project = LoadProject(projectPath);
                string[] packageNames = project.Descendants("PackageReference")
                    .Select(package => (string)package.Attribute("Include"))
                    .Where(name => name is not null)
                    .ToArray()!;

                Assert.That(packageNames, Is.EqualTo(packageNames.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)), projectPath);
            }
        }

        [Test]
        public void ProductionProject_ShouldBePackableOnlyWhenPublishedAsNuget()
        {
            XElement project = LoadProject(Path.Combine(
                RepositoryRoot, "NuciAPI.Middleware.Security", "NuciAPI.Middleware.Security.csproj"));

            Assert.That(GetProperty(project, "IsPackable"), Is.EqualTo("true"));
        }

        [Test]
        public void ProductionProject_ShouldDeclareNuciWebHttp()
        {
            XElement project = LoadProject(Path.Combine(
                RepositoryRoot, "NuciAPI.Middleware.Security", "NuciAPI.Middleware.Security.csproj"));
            string[] packages = project.Descendants("PackageReference")
                .Select(package => (string)package.Attribute("Include"))
                .Where(name => name is not null)
                .ToArray()!;

            Assert.That(packages, Does.Contain("NuciWeb.HTTP"));
        }

        [Test]
        public void TestProjects_ShouldReferenceProductionProject()
        {
            foreach (string projectPath in ProjectPaths.Where(path => path.Contains("Tests", StringComparison.Ordinal)))
            {
                XElement project = LoadProject(projectPath);
                string[] references = project.Descendants("ProjectReference")
                    .Select(reference => (string)reference.Attribute("Include"))
                    .Where(path => path is not null)
                    .ToArray()!;

                Assert.That(references, Has.Some.EqualTo("..\\NuciAPI.Middleware.Security\\NuciAPI.Middleware.Security.csproj"), projectPath);
            }
        }

        [Test]
        public void Solution_ShouldPreferSdkStyleSlnx()
        {
            string[] solutionFiles = Directory.GetFiles(RepositoryRoot, "*.slnx", SearchOption.TopDirectoryOnly);

            Assert.That(solutionFiles, Is.Not.Empty, "The solution should use an SDK-style .slnx file");
        }

        private static XElement LoadProject(string path)
        {
            Assert.That(File.Exists(path), Is.True, $"Required project file was not found: {path}");

            return XDocument.Load(path).Root!;
        }

        private static string GetProperty(XElement project, string propertyName)
        {
            XElement? property = project.Descendants(propertyName).FirstOrDefault();

            Assert.That(property, Is.Not.Null, $"Required project property was not found: {propertyName}");

            return property!.Value;
        }
    }
}
