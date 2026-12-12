// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;

namespace SecretTrace.Tests;

/// <summary>
/// Runs <see cref="CaptureCommand"/> against the fakes in a fresh temporary folder (outside the repository) with a
/// synthetic key, and collects what it printed and wrote.
/// </summary>
internal sealed class CaptureTestKit : IDisposable
{
    public CaptureTestKit(FakeLibpcap? pcap = null, FakeLibc? libc = null, Func<string, string?>? environment = null)
    {
        Pcap = pcap ?? FakeLibpcap.WithEth0();
        Libc = libc ?? new FakeLibc(uid: 0);
        Environment = environment ?? FakeLibc.SudoEnvironment();
        Root = Directory.CreateTempSubdirectory("secrettrace-test-").FullName;
        KeyPath = Path.Combine(Root, "keys", "pseudonym.key");
        OutputDirectory = Path.Combine(Root, "trace");

        // Each empty read moves the clock one second, so every run ends by its duration even when a break makes
        // the code ignore every other stop condition. Tests that need other behavior replace this.
        Pcap.OnTimeout = () => Clock.Advance(TimeSpan.FromSeconds(1));
    }

    public FakeLibpcap Pcap { get; }
    public FakeLibc Libc { get; }
    public Func<string, string?> Environment { get; }
    public ManualClock Clock { get; } = new();
    public string Root { get; }
    public string KeyPath { get; }
    public string OutputDirectory { get; }
    public string Console { get; private set; } = "";

    public void WriteSyntheticKey()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        using FileStream file = OwnerFiles.CreateOwnerOnlyFile(KeyPath);
        file.Write(TestKeys.SyntheticKey());
    }

    public int Run(string? interfaceName = "eth0", CaptureLimits? limits = null, CancellationToken cancellation = default)
    {
        var command = new CaptureCommand(new LibpcapAdapter(Pcap), new Privileges(Libc, Environment), Clock);
        var console = new StringWriter();
        int exit = command.Execute(new CaptureRequest(interfaceName, KeyPath, OutputDirectory, limits ?? new CaptureLimits()), console, cancellation);
        Console = console.ToString();
        return exit;
    }

    public string[] OutputFiles() => Directory.Exists(OutputDirectory) ? Directory.GetFiles(OutputDirectory).Order().ToArray() : [];

    public string Observations() => File.ReadAllText(OutputFiles().Single(f => f.EndsWith(".jsonl", StringComparison.Ordinal)));

    public string Session() => File.ReadAllText(OutputFiles().Single(f => f.EndsWith(".session.json", StringComparison.Ordinal)));

    public void Dispose()
    {
        Pcap.Dispose();
        Directory.Delete(Root, recursive: true);
    }
}
