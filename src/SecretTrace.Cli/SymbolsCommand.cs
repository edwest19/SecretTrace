// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13. AI-generated.
using SecretTrace.Capture;
using SecretTrace.Core;
using SecretTrace.Model.Symbols;

namespace SecretTrace.Cli;

/// <summary>
/// <c>secrettrace symbols --out DIR --capture ID</c> (M4, ST-011): reads one capture's observations,
/// <c>DIR/ID.jsonl</c>, and writes its symbol sequences (symbol contract version 1) to a new owner-only file,
/// <c>DIR/ID.symbols.jsonl</c>, which retention deletes with the capture (ST-013). Offline: it needs no privileges and
/// runs as the owner. Nothing is written unless every line follows the observation schema. Messages name no path and
/// echo no value from the file.
/// </summary>
internal static class SymbolsCommand
{
    private const UnixFileMode GroupOrOther =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    public static int Run(string traceDirectory, string captureId, TextWriter console)
    {
        if (!Retention.IsCaptureId(captureId))
        {
            console.WriteLine("--capture takes a capture id such as c-20261213T180756Z-7e82996e.");
            return 2;
        }

        var directory = new DirectoryInfo(traceDirectory);
        if (!directory.Exists || directory.LinkTarget is not null || (directory.UnixFileMode & GroupOrOther) != 0)
        {
            console.WriteLine("The trace directory must exist, not be a link, and be usable only by its owner (chmod 700).");
            return 1;
        }

        string input = Path.Combine(traceDirectory, captureId + ".jsonl");
        string output = Path.Combine(traceDirectory, captureId + ".symbols.jsonl");
        var observations = new List<Observation>();
        try
        {
            int lineNumber = 0;
            foreach (string line in File.ReadLines(input))
            {
                lineNumber++;
                try
                {
                    observations.Add(ObservationJsonl.Deserialize(line));
                }
                catch (ObservationFormatException e)
                {
                    console.WriteLine($"Line {lineNumber} does not follow the observation schema ({e.Field}); nothing was written.");
                    return 1;
                }
            }

            SymbolSequenceResult result = SymbolSequences.Split(observations);
            using (FileStream stream = OwnerFiles.CreateOwnerOnlyFile(output))
            using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false)) { NewLine = "\n" })
            {
                foreach (SymbolSequence sequence in result.Sequences)
                {
                    writer.WriteLine(SymbolSequences.Serialize(sequence));
                }
            }

            int symbols = result.Sequences.Sum(s => s.Symbols.Count);
            console.WriteLine(
                $"Wrote {result.Sequences.Count} sequences, {symbols} symbols, from {observations.Count} observations; "
                + $"{result.WithoutWireLength} without a wire length were left out.");
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The exception's own text can name a path, so it is never shown.
            console.WriteLine("The capture file could not be read, or the symbol file already exists or could not be written (file-failed).");
            return 1;
        }
    }
}
