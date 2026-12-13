// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; requirement status check added 2026-12-13; class names with digits matched 2026-12-13 (M4). AI-generated.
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

    /// <summary>
    /// Every requirement in README.md's normative table has exactly one row in the matrix's "Requirement status" table,
    /// and that table names no requirement the README does not have (ST-009 review, P2).
    /// </summary>
    [TestMethod]
    public void CoverageMatrix_HasOneStatusRowForEveryReadmeRequirement()
    {
        string root = FindRepositoryRoot();
        string readme = File.ReadAllText(Path.Combine(root, "README.md"));
        string matrix = File.ReadAllText(Path.Combine(root, "docs", "verification", "coverage-matrix.md"));
        int statusStart = matrix.IndexOf("\n## Requirement status\n", StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, statusStart, "The matrix has no \"## Requirement status\" section.");

        var required = RequirementRow().Matches(readme).Select(m => m.Groups[1].Value).ToList();
        var rows = RequirementRow().Matches(matrix[statusStart..]).Select(m => m.Groups[1].Value).ToList();

        Assert.IsNotEmpty(required, "No requirement rows found in README.md.");
        var missing = required.Except(rows).Order().ToList();
        var extra = rows.Except(required).Order().ToList();
        var repeated = rows.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).Order().ToList();
        Assert.IsEmpty(missing, "Requirements with no status row: " + string.Join(", ", missing));
        Assert.IsEmpty(extra, "Status rows for requirements the README does not have: " + string.Join(", ", extra));
        Assert.IsEmpty(repeated, "Requirements with more than one status row: " + string.Join(", ", repeated));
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

    // A class name may hold digits (SplitMix64Tests, M4).
    [GeneratedRegex(@"\b[A-Za-z][A-Za-z0-9]*Tests\.[A-Za-z0-9_]+\b")]
    private static partial Regex TestReference();

    [GeneratedRegex(@"^\| (ST-\d{3}) \| ", RegexOptions.Multiline)]
    private static partial Regex RequirementRow();
}
