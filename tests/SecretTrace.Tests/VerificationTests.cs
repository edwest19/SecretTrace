// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Reflection;
using System.Text.RegularExpressions;

namespace SecretTrace.Tests;

/// <summary>ST-010 / V-010: reproducible offline fixtures and a requirements-to-tests matrix that stays current.</summary>
[TestClass]
public sealed partial class VerificationTests
{
    [TestMethod]
    public void GoldenRun_IsByteForByteReproducible()
    {
        string first = JsonlTests.WriteGolden(out _);
        string second = JsonlTests.WriteGolden(out _);

        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void CoverageMatrix_ListsEveryTestAndOnlyRealTests()
    {
        string matrixPath = Path.Combine(FindRepositoryRoot(), "docs", "verification", "coverage-matrix.md");
        string matrix = File.ReadAllText(matrixPath);

        var listed = new HashSet<string>(TestReference().Matches(matrix).Select(m => m.Value));
        var actual = new HashSet<string>(
            typeof(VerificationTests).Assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() is not null)
                .SelectMany(t => t.GetMethods()
                    .Where(m => m.GetCustomAttribute<TestMethodAttribute>() is not null)
                    .Select(m => $"{t.Name}.{m.Name}")));

        var missing = actual.Except(listed).Order().ToList();
        var stale = listed.Except(actual).Order().ToList();

        Assert.IsEmpty(missing, "Tests missing from the matrix: " + string.Join(", ", missing));
        Assert.IsEmpty(stale, "Matrix entries with no such test: " + string.Join(", ", stale));
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SecretTrace.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("SecretTrace.slnx was not found above the test output folder.");
    }

    [GeneratedRegex(@"\b[A-Za-z]+Tests\.[A-Za-z0-9_]+\b")]
    private static partial Regex TestReference();
}
