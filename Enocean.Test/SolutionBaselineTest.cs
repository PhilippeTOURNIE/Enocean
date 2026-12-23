using System.Diagnostics;
using System.Text.Json;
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
