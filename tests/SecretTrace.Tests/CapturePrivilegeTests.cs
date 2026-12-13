// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;

namespace SecretTrace.Tests;

/// <summary>
/// ST-008 and README "Privileges": root is used only to open the device, then given up for the sudo account
/// before the key or any file is touched; a failure to give it up stops everything.
/// </summary>
[TestClass]
public sealed class CapturePrivilegeTests
{
    [TestMethod]
    public void RootWithoutSudo_IsRefusedBeforeOpeningAnything()
    {
        foreach (Func<string, string?> environment in new[]
        {
            (Func<string, string?>)(_ => null),
            FakeLibc.SudoEnvironment(uid: "0", gid: "0"),
            FakeLibc.SudoEnvironment(uid: "abc"),
        })
        {
            using var kit = new CaptureTestKit(environment: environment);
            kit.WriteSyntheticKey();

            Assert.AreEqual(2, kit.Run());
            Assert.IsFalse(kit.Pcap.Calls.Any(c => c.StartsWith("create", StringComparison.Ordinal)));
            Assert.IsEmpty(kit.OutputFiles());
        }
    }

    [TestMethod]
    public void Drop_SetsGroupsThenGidThenUid_AndChecksRootCannotBeRegained()
    {
        var libc = new FakeLibc(uid: 0);
        var privileges = new Privileges(libc, FakeLibc.SudoEnvironment("1000", "1001"));

        Assert.AreEqual(PrivilegeState.RootFromSudo, privileges.Check());
        Assert.IsTrue(privileges.DropToSudoAccount());
        CollectionAssert.AreEqual(new[] { "setgroups", "setgid:1001", "setuid:1000", "setuid:0" }, libc.Calls);
        Assert.AreEqual(1000u, libc.Uid);

        var regains = new FakeLibc(uid: 0) { RootCanBeRegained = true };
        Assert.IsFalse(new Privileges(regains, FakeLibc.SudoEnvironment()).DropToSudoAccount());
    }

    [TestMethod]
    public void Capture_GivesUpRootAfterOpeningAndBeforeReadingOrWritingAnything()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(SyntheticFrames.EthernetIpv4TcpSyn());
        kit.Pcap.Reads.Enqueue(FakeRead.End());
        string? stateAtDrop = null;
        kit.Libc.BeforeSetUid = uid =>
        {
            if (uid == 1000)
            {
                stateAtDrop = $"activated={kit.Pcap.Calls.Contains("activate")} read={kit.Pcap.Calls.Contains("next_ex")} "
                    + $"output={Directory.Exists(kit.OutputDirectory)}";
            }
        };

        Assert.AreEqual(0, kit.Run());

        Assert.AreEqual("activated=True read=False output=False", stateAtDrop);
        Assert.AreEqual(1000u, kit.Libc.Uid);
        StringAssert.Contains(kit.Session(), "\"privilegesDropped\":true");
    }

    [TestMethod]
    public void FailedDrop_StopsWithNothingWritten()
    {
        using var kit = new CaptureTestKit(libc: new FakeLibc(uid: 0) { FailSetUid = true });
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(SyntheticFrames.EthernetIpv4TcpSyn());

        Assert.AreEqual(1, kit.Run());

        Assert.IsEmpty(kit.OutputFiles());
        Assert.DoesNotContain("next_ex", kit.Pcap.Calls);
        Assert.AreEqual(1, kit.Pcap.CloseCount);
    }

    [TestMethod]
    public void NotRoot_CapturesWithoutTryingToChangeAccount()
    {
        using var kit = new CaptureTestKit(libc: new FakeLibc(uid: 1000), environment: _ => null);
        kit.WriteSyntheticKey();
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        Assert.IsEmpty(kit.Libc.Calls);
        StringAssert.Contains(kit.Session(), "\"privilegesDropped\":false");
    }

    [TestMethod]
    public void KeygenAndPrune_RefuseToRunAsRoot()
    {
        string root = Directory.CreateTempSubdirectory("secrettrace-test-").FullName;
        try
        {
            string key = Path.Combine(root, "pseudonym.key");
            foreach (string[] args in new[] { new[] { "keygen", "--key", key }, new[] { "prune", "--out", root } })
            {
                var console = new StringWriter();

                int exit = Cli.Program.Run(args, console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => true);

                Assert.AreEqual(2, exit, args[0]);
                StringAssert.Contains(console.ToString(), "without sudo");
            }

            Assert.IsFalse(File.Exists(key));
            Assert.AreEqual(0, Cli.Program.Run(["keygen", "--key", key], new StringWriter(), new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => false));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
