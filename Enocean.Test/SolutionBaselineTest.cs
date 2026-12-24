using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Enocean.Test
{
    [TestClass]
    public class SolutionBaselineTest
    {
        private const string SolutionFile = "enocean.api.sln";

        [TestMethod, TestCategory("AC11"), TestCategory("UC7-nominal")]
        [DataRow("Enocean.Core/Enocean.Core.csproj")]
        [DataRow("Enocean.Console/Enocean.Console.csproj")]
        [DataRow("Enocean.Test/Enocean.Test.csproj")]
        [DataRow("tests/Enocean.Benchmarks/Enocean.Benchmarks.csproj")]
        public void AC11_Project_TargetsNet10(string project)
        {
            var path = Path.Combine(SolutionDirectory(), project);

            var frameworks = XDocument.Load(path).Descendants()
                .Where(e => e.Name.LocalName is "TargetFramework" or "TargetFrameworks")
                .Select(e => e.Value)
                .ToList();

            CollectionAssert.AreEqual(new[] { "net10.0" }, frameworks);
        }

        [TestMethod, TestCategory("AC12"), TestCategory("UC7-nominal")]
        public void AC12_RestoredSolution_HasNoVulnerablePackage()
        {
            var (exitCode, output, error) = RunDotnet(
                "list", SolutionFile, "package", "--vulnerable", "--include-transitive", "--format", "json");

            if (exitCode != 0 && (output + error).Contains("Unable to load the service index", StringComparison.Ordinal))
            {
                Assert.Inconclusive("NuGet source unreachable: " + error);
            }
            Assert.AreEqual(0, exitCode, output + error);

            using var report = JsonDocument.Parse(output);
            // A source that cannot give its vulnerability data is reported here, with exit code 0.
            Assert.IsFalse(report.RootElement.TryGetProperty("problems", out _), output);

            var projects = report.RootElement.GetProperty("projects").EnumerateArray().ToList();
            Assert.AreEqual(4, projects.Count, output);
            // Only projects with a vulnerable package carry a "frameworks" property.
            Assert.IsFalse(projects.Any(p => p.TryGetProperty("frameworks", out _)), output);
        }

        [TestMethod, TestCategory("AC24"), TestCategory("UC11-nominal")]
        public void UC11_ProjectPaths_MatchTheCaseOnDisk()
        {
            var root = SolutionDirectory();
            var solutionPaths = Regex.Matches(File.ReadAllText(Path.Combine(root, SolutionFile)), @"""([^""]+\.csproj)""")
                .Select(match => (From: root, To: match.Groups[1].Value))
                .ToList();
            string[] projects =
            [
                "Enocean.Core/Enocean.Core.csproj",
                "Enocean.Console/Enocean.Console.csproj",
                "Enocean.Test/Enocean.Test.csproj",
                "tests/Enocean.Benchmarks/Enocean.Benchmarks.csproj"
            ];
            var references = projects
                .Select(project => Path.Combine(root, project))
                .SelectMany(project => XDocument.Load(project).Descendants()
                    .Where(e => e.Name.LocalName == "ProjectReference")
                    .Select(e => (From: Path.GetDirectoryName(project)!, To: e.Attribute("Include")!.Value)))
                .ToList();

            Assert.IsNotEmpty(solutionPaths);
            Assert.IsNotEmpty(references);
            var wrong = solutionPaths.Concat(references)
                .Where(path => !ExistsWithThisCase(path.From, path.To))
                .Select(path => path.To)
                .ToList();
            Assert.IsEmpty(wrong, "Paths not matching the case on disk: " + string.Join(", ", wrong));
        }

        // Windows ignores case: each segment is compared with the names listed by the file system.
        private static bool ExistsWithThisCase(string directory, string relativePath)
        {
            var current = directory;
            foreach (var segment in relativePath.Split('\\', '/'))
            {
                var next = segment == ".."
                    ? Path.GetDirectoryName(current)
                    : Directory.EnumerateFileSystemEntries(current)
                        .FirstOrDefault(entry => string.Equals(Path.GetFileName(entry), segment, StringComparison.Ordinal));
                if (next is null)
                {
                    return false;
                }
                current = next;
            }

            return true;
        }

        private static (int ExitCode, string Output, string Error) RunDotnet(params string[] arguments)
        {
            var startInfo = new ProcessStartInfo("dotnet", arguments)
            {
                WorkingDirectory = SolutionDirectory(),
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            // The unreachable source is recognised by its English message.
            startInfo.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
            // Under dotnet test, MSBuild nodes started by this command inherit its output: kept for reuse, they would hold it open.
            startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";

            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!Task.WhenAll(process.WaitForExitAsync(), output, error).Wait(TimeSpan.FromMinutes(2)))
            {
                process.Kill(entireProcessTree: true);
                Assert.Fail("dotnet " + string.Join(' ', arguments) + " did not end and close its output within 2 minutes.");
            }

            return (process.ExitCode, output.Result, error.Result);
        }

        private static string SolutionDirectory()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                {
                    return directory.FullName;
                }
            }

            throw new FileNotFoundException(SolutionFile + " not found above " + AppContext.BaseDirectory);
        }
    }
}
