// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13 (M5, owner-approved plan); train --iterations added 2026-12-15. AI-generated.
using System.Globalization;
using SecretTrace.Capture;
using SecretTrace.Model.Hmm;
using SecretTrace.Model.Symbols;
using SecretTrace.Model.Training;

namespace SecretTrace.Cli;

/// <summary>
/// <c>secrettrace train --out DIR --model FILE [--until ID] [--iterations N]</c> (ST-014) and
/// <c>secrettrace score --out DIR --model FILE --capture ID</c> (ST-015, ST-016). Both are offline, need no privileges and
/// run as the owner. Their messages name no path and echo no value read from a file; <c>score</c> prints only counts and
/// average log-likelihoods, never symbols.
/// </summary>
internal static class ModelCommands
{
    /// <summary>The largest model file read, in bytes. A 5-state, 240-symbol model is about 30 KB.</summary>
    internal const long MaxModelBytes = 10_000_000;

    private const string SymbolsSuffix = ".symbols.jsonl";

    private const UnixFileMode GroupOrOther =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    public static int Train(string traceDirectory, string modelPath, string? until, int maxIterations, TextWriter console)
    {
        DateTimeOffset? last = null;
        if (until is not null)
        {
            if (!Retention.IsCaptureId(until) || !Retention.TryReadCaptureTime(until + SymbolsSuffix, out DateTimeOffset untilTime))
            {
                console.WriteLine("--until takes a capture id such as c-20261213T180756Z-7e82996e.");
                return 2;
            }

            last = untilTime;
        }

        if (!IsOwnerOnlyDirectory(traceDirectory))
        {
            console.WriteLine(DirectoryMessage);
            return 1;
        }

        try
        {
            // Names start with the capture time, so ordinal order is time order; the same files always train the same model.
            var files = new DirectoryInfo(traceDirectory).EnumerateFiles("*" + SymbolsSuffix, new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0 })
                .Where(f => f.LinkTarget is null && Retention.TryReadCaptureTime(f.Name, out DateTimeOffset t)
                    && f.Name.EndsWith(SymbolsSuffix, StringComparison.Ordinal) && (last is null || t <= last))
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .ToList();

            var sequences = new List<int[]>();
            for (int i = 0; i < files.Count; i++)
            {
                if (!TryReadSequences(files[i].FullName, $"Symbol file {i + 1} of {files.Count}", console, out List<SymbolSequence> read))
                {
                    console.WriteLine("No model was written.");
                    return 1;
                }

                sequences.AddRange(read.Select(s => s.Symbols.ToArray()));
            }

            if (sequences.Count == 0)
            {
                console.WriteLine("There are no symbol files to train on; run symbols on a capture first. No model was written.");
                return 1;
            }

            BaselineTraining trained = BaselineModel.Train(sequences, maxIterations);
            byte[] bytes = HmmModelFile.Write(trained.Model);
            using (FileStream stream = OwnerFiles.CreateOwnerOnlyFile(modelPath))
            {
                stream.Write(bytes);
            }

            console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"Trained on {files.Count} captures, {sequences.Count} sequences, {trained.SymbolCount} symbols: "
                + $"{trained.Iterations} iterations, {(trained.Converged ? "converged" : "not converged")}, "
                + $"average log-likelihood per symbol {trained.FinalLogLikelihood / trained.SymbolCount:F4} before the floor."));
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The exception's own text can name a path, so it is never shown.
            console.WriteLine("A symbol file could not be read, or the model file already exists or could not be written (file-failed).");
            return 1;
        }
    }

    public static int Score(string traceDirectory, string modelPath, string captureId, TextWriter console)
    {
        if (!Retention.IsCaptureId(captureId))
        {
            console.WriteLine("--capture takes a capture id such as c-20261213T180756Z-7e82996e.");
            return 2;
        }

        if (!IsOwnerOnlyDirectory(traceDirectory))
        {
            console.WriteLine(DirectoryMessage);
            return 1;
        }

        try
        {
            var modelFile = new FileInfo(modelPath);
            if (!modelFile.Exists || modelFile.Length > MaxModelBytes)
            {
                console.WriteLine("The model file is missing or larger than 10,000,000 bytes (model-invalid).");
                return 1;
            }

            HiddenMarkovModel model;
            try
            {
                model = HmmModelFile.Read(File.ReadAllBytes(modelPath));
            }
            catch (InvalidDataException)
            {
                console.WriteLine("The model file does not follow the model format (model-invalid).");
                return 1;
            }

            if (model.SymbolCount != SymbolContract.SymbolCount)
            {
                console.WriteLine("The model is not for symbol contract version 1 (model-invalid).");
                return 1;
            }

            if (!TryReadSequences(Path.Combine(traceDirectory, captureId + SymbolsSuffix), "The symbol file", console, out List<SymbolSequence> sequences))
            {
                return 1;
            }

            var scores = new List<double>();
            for (int i = 0; i < sequences.Count; i++)
            {
                double score = BaselineModel.AverageLogLikelihood(model, sequences[i].Symbols.ToArray());
                scores.Add(score);
                console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"Sequence {i + 1}: {sequences[i].Symbols.Count} symbols, average log-likelihood per symbol {score:F4}"));
            }

            foreach (Probe probe in BaselineModel.Probes())
            {
                console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"Probe {probe.Name}: {probe.Symbols.Length} symbols, average log-likelihood per symbol {BaselineModel.AverageLogLikelihood(model, probe.Symbols):F4}"));
            }

            if (scores.Count == 0)
            {
                console.WriteLine("Summary: 0 sequences.");
                return 0;
            }

            scores.Sort();
            console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"Summary: {scores.Count} sequences; lowest {scores[0]:F4}, median {Median(scores):F4}, highest {scores[^1]:F4}."));
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            console.WriteLine("The model file or the symbol file could not be read (file-failed).");
            return 1;
        }
    }

    /// <summary>The middle value of a sorted list, or the mean of the two middle values.</summary>
    internal static double Median(IReadOnlyList<double> sorted) =>
        sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;

    private const string DirectoryMessage = "The trace directory must exist, not be a link, and be usable only by its owner (chmod 700).";

    private static bool IsOwnerOnlyDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        return directory.Exists && directory.LinkTarget is null && (directory.UnixFileMode & GroupOrOther) == 0;
    }

    private static bool TryReadSequences(string path, string what, TextWriter console, out List<SymbolSequence> sequences)
    {
        sequences = [];
        int lineNumber = 0;
        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;
            try
            {
                sequences.Add(SymbolSequences.Deserialize(line));
            }
            catch (SymbolFormatException e)
            {
                console.WriteLine($"{what}, line {lineNumber}, does not follow the symbol format ({e.Field}).");
                return false;
            }
        }

        return true;
    }
}
