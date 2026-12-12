// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;
using SecretTrace.Capture.Native;

namespace SecretTrace.Tests;

/// <summary>
/// ST-002 / V-002 (unit part): interfaces come from libpcap, selection is by exact name, and "any" is rejected.
/// The live part (the real interface list on win10dev) is a manual run recorded in docs/findings/.
/// </summary>
[TestClass]
public sealed class InterfaceTests
{
    [TestMethod]
    public void ListInterfaces_ReturnsLibpcapNamesFlagsAndAddresses_AndFreesTheList()
    {
        using FakeLibpcap pcap = FakeLibpcap.WithEth0();

        IReadOnlyList<CaptureInterface>? list = new LibpcapAdapter(pcap).ListInterfaces();

        Assert.IsNotNull(list);
        CollectionAssert.AreEqual(new[] { "eth0", "any", "lo" }, list.Select(i => i.Name).ToArray());
        Assert.IsTrue(list[0].IsUp && list[0].IsRunning && !list[0].IsLoopback);
        Assert.IsTrue(list[2].IsLoopback);
        CollectionAssert.AreEqual(new[] { SyntheticFrames.LocalV4, SyntheticFrames.LocalV6 }, list[0].LocalAddresses.ToArray());
        Assert.AreEqual(1, pcap.FreeCount);
    }

    [TestMethod]
    public void ListInterfaces_ReturnsNullWhenLibpcapFails()
    {
        using var pcap = new FakeLibpcap { FindAllDevicesResult = Pcap.Error };

        Assert.IsNull(new LibpcapAdapter(pcap).ListInterfaces());
    }

    [TestMethod]
    public void Select_NeedsAnExactName()
    {
        using FakeLibpcap pcap = FakeLibpcap.WithEth0();
        IReadOnlyList<CaptureInterface> list = new LibpcapAdapter(pcap).ListInterfaces()!;

        Assert.AreEqual(InterfaceChoice.NoNameGiven, InterfaceSelection.Select(list, null, out _));
        Assert.AreEqual(InterfaceChoice.NoNameGiven, InterfaceSelection.Select(list, "", out _));
        Assert.AreEqual(InterfaceChoice.NotFound, InterfaceSelection.Select(list, "ETH0", out _));
        Assert.AreEqual(InterfaceChoice.NotFound, InterfaceSelection.Select(list, "eth1", out _));
        Assert.AreEqual(InterfaceChoice.NotFound, InterfaceSelection.Select(list, "eth", out _));
        Assert.AreEqual(InterfaceChoice.Selected, InterfaceSelection.Select(list, "eth0", out CaptureInterface? selected));
        Assert.AreEqual("eth0", selected!.Name);
    }

    [TestMethod]
    public void Select_RejectsTheAnyPseudoInterfaceEvenWhenListed()
    {
        using FakeLibpcap pcap = FakeLibpcap.WithEth0();
        IReadOnlyList<CaptureInterface> list = new LibpcapAdapter(pcap).ListInterfaces()!;
        Assert.IsTrue(list.Any(i => i.Name == "any"));

        Assert.AreEqual(InterfaceChoice.AnyRejected, InterfaceSelection.Select(list, "any", out CaptureInterface? selected));
        Assert.IsNull(selected);
    }

    [TestMethod]
    public void Open_RefusesTheAnyPseudoInterfaceWithoutCallingLibpcap()
    {
        using var pcap = new FakeLibpcap();

        Assert.ThrowsExactly<ArgumentException>(() => new LibpcapAdapter(pcap).Open("any", 128, out _, out _));
        Assert.IsEmpty(pcap.Calls);
    }

    [TestMethod]
    public void Capture_RefusesAMissingUnknownOrAnyInterfaceBeforeOpeningAnything()
    {
        foreach (string? name in new[] { null, "any", "eth9-" + SyntheticFrames.SecretMarker })
        {
            using var kit = new CaptureTestKit();
            kit.WriteSyntheticKey();

            Assert.AreEqual(2, kit.Run(name));
            Assert.IsFalse(kit.Pcap.Calls.Any(c => c.StartsWith("create", StringComparison.Ordinal)));
            Assert.IsEmpty(kit.OutputFiles());
            Assert.DoesNotContain(SyntheticFrames.SecretMarker, kit.Console, "the typed name is never echoed");
        }
    }

    [TestMethod]
    public void InterfacesCommand_PrintsNamesAndStateButNoAddresses()
    {
        using FakeLibpcap pcap = FakeLibpcap.WithEth0();
        var console = new StringWriter();

        int exit = Cli.Program.Run(["interfaces"], console, new LibpcapAdapter(pcap), () => throw new InvalidOperationException(), default);

        string output = console.ToString();
        Assert.AreEqual(0, exit);
        StringAssert.Contains(output, "eth0  up,running");
        StringAssert.Contains(output, "any  up,running  (not allowed)");
        StringAssert.Contains(output, "lo  up,running,loopback");
        foreach (string forbidden in PrivacyTests.Forbidden.Append("127.0.0.1"))
        {
            Assert.DoesNotContain(forbidden, output, StringComparison.OrdinalIgnoreCase);
        }
    }
}
