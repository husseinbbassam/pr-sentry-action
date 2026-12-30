using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using PrSentryAction.Models;
using PrSentryAction.Parsers;
using PrSentryAction.Rules;
using PrSentryAction.Services;

namespace PrSentryAction.Tests.Parsers;

/// <summary>
/// Runs the analyzer on real solution files. The .sln case only fails on Linux when
/// backslashes are not handled, so CI has to run these on Linux.
/// </summary>
public sealed class SolutionFileTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pr-sentry-").FullName;

    public SolutionFileTests()
    {
        WriteProject("MyApp.Infrastructure");
        WriteProject("MyApp.Domain", "MyApp.Infrastructure");
        WriteProject("MyApp.Domain.Tests", "MyApp.Domain");
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Sln_WithBackslashPaths_FindsProjectsAndTheOnlyRealViolation()
    {
        var path = Path.Combine(_dir, "MyApp.sln");
        File.WriteAllText(path, """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "MyApp.Domain", "src\MyApp.Domain\MyApp.Domain.csproj", "{00000000-0000-0000-0000-000000000001}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "MyApp.Infrastructure", "src\MyApp.Infrastructure\MyApp.Infrastructure.csproj", "{00000000-0000-0000-0000-000000000002}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "MyApp.Domain.Tests", "src\MyApp.Domain.Tests\MyApp.Domain.Tests.csproj", "{00000000-0000-0000-0000-000000000003}"
            EndProject
            """);

        AssertOnlyDomainViolation(path);
    }

    [Fact]
    public void Slnx_FindsProjectsAndTheOnlyRealViolation()
    {
        var path = Path.Combine(_dir, "MyApp.slnx");
        File.WriteAllText(path, """
            <Solution>
              <Project Path="src/MyApp.Domain/MyApp.Domain.csproj" />
              <Project Path="src\MyApp.Infrastructure\MyApp.Infrastructure.csproj" />
              <Project Path="src/MyApp.Domain.Tests/MyApp.Domain.Tests.csproj" />
            </Solution>
            """);

        AssertOnlyDomainViolation(path);
    }

    private static void AssertOnlyDomainViolation(string solutionPath)
    {
        IArchitectureRule[] rules = [new DomainRule(), new ApplicationRule(), new WebApiRule()];
        var analyzer = new ArchitectureAnalyzer(
            new SolutionParser(NullLogger<SolutionParser>.Instance), rules, NullLogger<ArchitectureAnalyzer>.Instance);

        var result = analyzer.Analyze(solutionPath);

        result.Projects.Should().HaveCount(3);
        result.Violations.Should().ContainSingle().Which.ProjectName.Should().Be("MyApp.Domain");
    }

    private void WriteProject(string name, params string[] references)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_dir, "src", name)).FullName;
        var items = references.Select(r => $"""<ProjectReference Include="..\{r}\{r}.csproj" />""");
        File.WriteAllText(
            Path.Combine(directory, $"{name}.csproj"),
            $"""<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>{string.Concat(items)}</ItemGroup></Project>""");
    }
}
