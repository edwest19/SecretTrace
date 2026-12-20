// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;
using SecretTrace.Capture.Native;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-007 / V-007 for the capture path: the synthetic secret marker, raw addresses, MACs and libpcap's error text
/// never reach the observations, the session record or the console; the key and trace files are owner-only.
/// </summary>
[TestClass]
public sealed class CapturePrivacyTests
{
    private const UnixFileMode GroupOrOther =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    [TestMethod]
    public void CaptureOutputs_NeverContainPayloadsAddressesOrMacs()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn(), snapLength: 1500);
        kit.Pcap.QueueFrame(Ethernet(EtherTypeIpv6, Ipv6(RemoteV6, LocalV6, 17, Udp(53, 40000, SecretPayload))), snapLength: 1500);
        kit.Pcap.QueueFrame(Ethernet(EtherTypeArp, Arp()), snapLength: 1500);
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run(limits: new CaptureLimits { SnapLength = 1500 }));

        string everything = kit.Observations() + kit.Session() + kit.Console;
        StringAssert.Contains(kit.Session(), "\"observationsWritten\":3");
        StringAssert.Contains(kit.Observations(), "\"transport\":\"arp\"");
        foreach (string forbidden in PrivacyTests.Forbidden)
        {
            Assert.DoesNotContain(forbidden, everything, StringComparison.OrdinalIgnoreCase);
        }
    }

    [TestMethod]
    public void LibpcapErrorText_IsNeverShownOrWritten()
    {
        foreach (Action<FakeLibpcap> fail in new Action<FakeLibpcap>[]
        {
            p => p.CreateFails = true,
            p => p.ActivateResult = Pcap.ErrorPermissionDenied,
            p => p.ActivateResult = Pcap.Error,
            p => p.FindAllDevicesResult = Pcap.Error,
        })
        {
            using var kit = new CaptureTestKit();
            kit.WriteSyntheticKey();
            fail(kit.Pcap);

            Assert.AreEqual(1, kit.Run());

            string everything = kit.Console + string.Concat(kit.OutputFiles().Select(File.ReadAllText));
            Assert.DoesNotContain(SecretMarker, everything);
            Assert.DoesNotContain("192.0.2.10", everything);
            Assert.DoesNotContain("Operation not permitted", everything);
        }
    }

    [TestMethod]
    public void TraceFiles_AreOwnerOnlyAndNeverOverwritten()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        Assert.AreEqual(UnixFileMode.None, File.GetUnixFileMode(kit.OutputDirectory) & GroupOrOther);
        Assert.HasCount(2, kit.OutputFiles());
        foreach (string file in kit.OutputFiles())
        {
            Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
            Assert.ThrowsExactly<IOException>(() => OwnerFiles.CreateOwnerOnlyFile(file).Dispose());
        }
    }

    [TestMethod]
    public void TraceDirectory_ThatOthersCanUse_IsRefused()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        Directory.CreateDirectory(kit.OutputDirectory);
        File.SetUnixFileMode(kit.OutputDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(1, kit.Run());

        Assert.IsEmpty(kit.OutputFiles());
        StringAssert.Contains(kit.Console, "chmod 700");
    }

    [TestMethod]
    public void KeyGen_WritesThirtyTwoRandomOwnerOnlyBytes_AndNeverReplacesAKey()
    {
        string root = Directory.CreateTempSubdirectory("secrettrace-test-").FullName;
        try
        {
            string first = Path.Combine(root, "keys", "a.key");
            string second = Path.Combine(root, "keys", "b.key");

            Assert.IsNull(OwnerFiles.CreateKey(first));
            Assert.IsNull(OwnerFiles.CreateKey(second));
            byte[] original = File.ReadAllBytes(first);

            Assert.HasCount(32, original);
            CollectionAssert.AreNotEqual(original, File.ReadAllBytes(second));
            Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(first));
            Assert.AreEqual(UnixFileMode.None, File.GetUnixFileMode(Path.Combine(root, "keys")) & GroupOrOther);
            Assert.IsNotNull(OwnerFiles.CreateKey(first));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(first));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void KeyLoad_RefusesSharedShortMissingOrOversizedKeys()
    {
        using var kit = new CaptureTestKit();
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(1, kit.Run(), "missing key");
        StringAssert.Contains(kit.Console, "keygen");

        kit.WriteSyntheticKey();
        File.SetUnixFileMode(kit.KeyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
        Assert.AreEqual(1, kit.Run(), "group-readable key");
        StringAssert.Contains(kit.Console, "chmod 600");

        File.SetUnixFileMode(kit.KeyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.WriteAllBytes(kit.KeyPath, new byte[31]);
        Assert.AreEqual(1, kit.Run(), "short key");
        StringAssert.Contains(kit.Console, "at least 32 bytes");

        File.WriteAllBytes(kit.KeyPath, new byte[4097]);
        Assert.AreEqual(1, kit.Run(), "oversized key");
        Assert.IsEmpty(kit.OutputFiles());
    }

    [TestMethod]
    public void FileErrors_StopWithAFixedMessageThatNamesNoPath()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        string blocked = Path.Combine(kit.Root, SecretMarker);
        File.WriteAllText(blocked, ""); // a file where the trace directory should be: creating the directory fails
        var command = new CaptureCommand(new LibpcapAdapter(kit.Pcap), new Privileges(kit.Libc, kit.Environment), kit.Clock);
        var console = new StringWriter();
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        int exit = command.Execute(new CaptureRequest("eth0", kit.KeyPath, Path.Combine(blocked, "trace"), new CaptureLimits()), console, default);

        Assert.AreEqual(1, exit);
        StringAssert.Contains(console.ToString(), "file-failed");
        Assert.DoesNotContain(SecretMarker, console.ToString());
        Assert.AreEqual(1, kit.Pcap.CloseCount);
    }
}
