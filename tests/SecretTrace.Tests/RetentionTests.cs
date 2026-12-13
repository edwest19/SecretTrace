// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;

namespace SecretTrace.Tests;

/// <summary>
/// ST-013 / V-013: captures are kept for 7 days and then deleted, and nothing outside SecretTrace's own files directly
/// inside the owner-only trace directory is ever deleted. Every file here is an empty synthetic placeholder in a
/// temporary folder.
/// </summary>
[TestClass]
public sealed class RetentionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 19, 30, 0, TimeSpan.Zero);
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    [TestMethod]
    public void Prune_DeletesOwnCapturesOlderThanSevenDaysAndKeepsTheRest()
    {
        using var folder = new TempFolder();
        string old = folder.Trace("c-20261205T192959Z-0a0b0c0d.jsonl");          // 7 days and 1 second
        string oldSession = folder.Trace("c-20261205T192959Z-0a0b0c0d.session.json");
        string exactlySeven = folder.Trace("c-20261205T193000Z-11111111.jsonl"); // exactly 7 days: kept
        string recent = folder.Trace("c-20261212T190000Z-22222222.session.json");
        string future = folder.Trace("c-20271212T190000Z-33333333.jsonl");       // clock moved back: kept

        PruneResult result = Retention.Prune(folder.TraceDirectory, Now);

        Assert.AreEqual(new PruneResult(2, 3, null), result);
        Assert.IsFalse(File.Exists(old));
        Assert.IsFalse(File.Exists(oldSession));
        Assert.IsTrue(File.Exists(exactlySeven) && File.Exists(recent) && File.Exists(future));
    }

    [TestMethod]
    public void Prune_NeverTouchesOtherNamesSubfoldersOrLinks()
    {
        using var folder = new TempFolder();
        string[] survivors =
        [
            folder.Trace("notes.txt"),
            folder.Trace("c-20200101T000000Z-0a0b0c0d.jsonl.bak"),
            folder.Trace("c-20200101T000000Z-0A0B0C0D.jsonl"),        // upper-case hex: not a name SecretTrace writes
            folder.Trace("c-20200101T000000Z-0a0b0c0.jsonl"),         // 7 hex digits
            folder.Trace("x-c-20200101T000000Z-0a0b0c0d.jsonl"),
            folder.Trace("c-20201301T000000Z-0a0b0c0d.jsonl"),        // month 13
            folder.Outside("c-20200101T000000Z-44444444.jsonl"),      // a capture-like file outside the directory
        ];
        Directory.CreateDirectory(Path.Combine(folder.TraceDirectory, "c-20200101T000000Z-55555555.jsonl"));
        string nested = Path.Combine(folder.TraceDirectory, "sub");
        Directory.CreateDirectory(nested);
        string inNested = Path.Combine(nested, "c-20200101T000000Z-66666666.jsonl");
        File.WriteAllText(inNested, "");
        string link = Path.Combine(folder.TraceDirectory, "c-20200101T000000Z-77777777.jsonl");
        File.CreateSymbolicLink(link, survivors[^1]);

        PruneResult result = Retention.Prune(folder.TraceDirectory, Now);

        Assert.AreEqual(0, result.Deleted);
        foreach (string path in survivors.Append(inNested))
        {
            Assert.IsTrue(File.Exists(path), path);
        }

        Assert.IsTrue(Directory.Exists(Path.Combine(folder.TraceDirectory, "c-20200101T000000Z-55555555.jsonl")));
        Assert.IsNotNull(new FileInfo(link).LinkTarget, "the link itself is left alone");
    }

    [TestMethod]
    public void Prune_RefusesALinkedSharedOrMissingTraceDirectory()
    {
        using var folder = new TempFolder();
        string old = folder.Trace("c-20200101T000000Z-0a0b0c0d.jsonl");

        string linked = Path.Combine(folder.Root, "linked");
        Directory.CreateSymbolicLink(linked, folder.TraceDirectory);
        Assert.IsNotNull(Retention.Prune(linked, Now).Error);
        Assert.IsTrue(File.Exists(old));

        File.SetUnixFileMode(folder.TraceDirectory, OwnerOnly | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
        Assert.IsNotNull(Retention.Prune(folder.TraceDirectory, Now).Error);
        Assert.IsTrue(File.Exists(old));

        Assert.IsNotNull(Retention.Prune(Path.Combine(folder.Root, "missing"), Now).Error);
    }

    [TestMethod]
    public void Capture_DeletesExpiredCapturesFirstAndRecordsHowMany()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        Directory.CreateDirectory(kit.OutputDirectory, OwnerOnly);
        string expired = Path.Combine(kit.OutputDirectory, "c-20261201T000000Z-0a0b0c0d.jsonl");
        string expiredSession = Path.Combine(kit.OutputDirectory, "c-20261201T000000Z-0a0b0c0d.session.json");
        string other = Path.Combine(kit.OutputDirectory, "keep-me.txt");
        File.WriteAllText(expired, "");
        File.WriteAllText(expiredSession, "");
        File.WriteAllText(other, "");
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        Assert.IsFalse(File.Exists(expired) || File.Exists(expiredSession));
        Assert.IsTrue(File.Exists(other));
        StringAssert.Contains(kit.Session(), "\"retentionDeleted\":2,");
    }

    [TestMethod]
    public void CliPrune_ReportsWhatItDeleted()
    {
        using var folder = new TempFolder();
        folder.Trace("c-20200101T000000Z-0a0b0c0d.jsonl");
        var console = new StringWriter();

        int exit = Cli.Program.Run(["prune", "--out", folder.TraceDirectory], console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default);

        Assert.AreEqual(0, exit);
        StringAssert.StartsWith(console.ToString(), "Deleted 1 capture files older than 7 days; kept 0.");
        Assert.IsEmpty(Directory.GetFileSystemEntries(folder.TraceDirectory));
    }

    /// <summary>
    /// A delete that fails (a file the owner cannot remove, a full or read-only file system) stops the prune with a fixed
    /// message: no exception escapes, the exception's text (which can name a path) is never shown, and the files already
    /// deleted are counted. The failing delete is injected, because a permission failure cannot be made under root.
    /// </summary>
    [TestMethod]
    public void Prune_WhenADeleteFails_StopsWithAFixedMessageThatNamesNoPath()
    {
        foreach (Func<string, Exception> failure in new Func<string, Exception>[]
        {
            text => new IOException(text),
            text => new UnauthorizedAccessException(text),
        })
        {
            using var folder = new TempFolder();
            folder.Trace("c-20200101T000000Z-0a0b0c0d.jsonl");
            folder.Trace("c-20200101T000000Z-0a0b0c0d.session.json");
            int calls = 0;

            PruneResult result = Retention.Prune(folder.TraceDirectory, Now, file =>
            {
                if (++calls == 2)
                {
                    throw failure($"{SyntheticFrames.SecretMarker} {file.FullName}");
                }

                file.Delete();
            });

            Assert.AreEqual(1, result.Deleted);
            Assert.IsNotNull(result.Error);
            Assert.AreEqual(
                "A file in the trace directory could not be read or deleted (file-failed); 1 capture files were deleted before that.",
                result.Error);
            Assert.DoesNotContain(SyntheticFrames.SecretMarker, result.Error);
            Assert.DoesNotContain(folder.Root, result.Error);
            Assert.HasCount(1, Directory.GetFileSystemEntries(folder.TraceDirectory));
        }
    }

    private sealed class TempFolder : IDisposable
    {
        public TempFolder()
        {
            Root = Directory.CreateTempSubdirectory("secrettrace-retention-").FullName;
            TraceDirectory = Path.Combine(Root, "trace");
            Directory.CreateDirectory(TraceDirectory, OwnerOnly);
            Directory.CreateDirectory(Path.Combine(Root, "outside"));
        }

        public string Root { get; }
        public string TraceDirectory { get; }

        public string Trace(string name) => Touch(Path.Combine(TraceDirectory, name));

        public string Outside(string name) => Touch(Path.Combine(Root, "outside", name));

        public void Dispose()
        {
            File.SetUnixFileMode(TraceDirectory, OwnerOnly);
            Directory.Delete(Root, recursive: true);
        }

        private static string Touch(string path)
        {
            File.WriteAllText(path, "");
            return path;
        }
    }
}
