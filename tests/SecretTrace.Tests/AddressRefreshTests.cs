// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-19. AI-generated.
using System.Net;
using System.Text.Json;
using SecretTrace.Capture;
using SecretTrace.Capture.Native;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-005 / ST-006: direction stays right when the machine's own addresses change during a capture, as IPv6 temporary
/// addresses do about once a day (docs/findings/2026-12-19-M5-03-five-minute-windows-and-threshold.md). All synthetic.
/// </summary>
[TestClass]
public sealed class AddressRefreshTests
{
    private const uint Up = Pcap.InterfaceUp | Pcap.InterfaceRunning;
    private static readonly IPAddress GainedV6 = IPAddress.Parse("2001:db8::77");

    [TestMethod]
    public void Capture_RecognisesAnAddressGainedDuringTheCapture_AfterTenSeconds()
    {
        using CaptureTestKit kit = Kit(Out(GainedV6), Out(GainedV6), Out(GainedV6), In(GainedV6));
        kit.Pcap.BeforeRead = read =>
        {
            switch (read)
            {
                case 1:
                    SetAddresses(kit, "eth0", LocalV4, LocalV6, GainedV6);
                    kit.Clock.Advance(TimeSpan.FromSeconds(9));
                    break;
                case 2:
                    kit.Clock.Advance(TimeSpan.FromSeconds(1)); // exactly 10 s since the start
                    break;
            }
        };

        Assert.AreEqual(0, kit.Run());

        CollectionAssert.AreEqual(new[] { "unknown", "unknown", "out", "in" }, DirectionsOf(kit));
        Assert.AreEqual(2, kit.Pcap.Calls.Count(c => c == "findalldevs"), "listed once at the start and once after 10 s, not for every frame");
        Assert.AreEqual(2, kit.Pcap.FreeCount, "every list is freed");
        foreach (string text in new[] { kit.Observations(), kit.Session(), kit.Console })
        {
            Assert.DoesNotContain(GainedV6.ToString(), text);
        }
    }

    [TestMethod]
    public void Capture_KeepsAnAddressTheInterfaceNoLongerHas()
    {
        using CaptureTestKit kit = Kit(Out(LocalV6), Out(LocalV6), Out(GainedV6));
        kit.Pcap.BeforeRead = read =>
        {
            if (read == 1)
            {
                SetAddresses(kit, "eth0", LocalV4, GainedV6);
                kit.Clock.Advance(TimeSpan.FromSeconds(10));
            }
        };

        Assert.AreEqual(0, kit.Run());

        CollectionAssert.AreEqual(new[] { "out", "out", "out" }, DirectionsOf(kit));
    }

    [TestMethod]
    public void Capture_GoesOnWithTheAddressesItHas_WhenTheyCannotBeReadAgain()
    {
        using CaptureTestKit kit = Kit(Out(LocalV6), Out(LocalV6), Out(GainedV6));
        kit.Pcap.BeforeRead = read =>
        {
            if (read == 1)
            {
                kit.Pcap.FindAllDevicesResult = -1;
                kit.Clock.Advance(TimeSpan.FromSeconds(10));
            }
            else if (read == 2)
            {
                // It is tried again 10 s later.
                kit.Pcap.FindAllDevicesResult = 0;
                SetAddresses(kit, "eth0", LocalV4, LocalV6, GainedV6);
                kit.Clock.Advance(TimeSpan.FromSeconds(10));
            }
        };

        Assert.AreEqual(0, kit.Run());

        CollectionAssert.AreEqual(new[] { "out", "out", "out" }, DirectionsOf(kit));
        Assert.DoesNotContain(SecretMarker, kit.Console + kit.Session() + kit.Observations());
    }

    [TestMethod]
    public void Capture_DoesNotTakeAnotherInterfacesAddressAsItsOwn()
    {
        using CaptureTestKit kit = Kit(Out(LocalV6), Out(GainedV6));
        kit.Pcap.BeforeRead = read =>
        {
            if (read == 1)
            {
                kit.Pcap.Interfaces.Add(("wlan0", Up, [GainedV6]));
                kit.Clock.Advance(TimeSpan.FromSeconds(10));
            }
        };

        Assert.AreEqual(0, kit.Run());

        CollectionAssert.AreEqual(new[] { "out", "unknown" }, DirectionsOf(kit));
        Assert.AreEqual(2, kit.Pcap.Calls.Count(c => c == "findalldevs"));
    }

    private static CaptureTestKit Kit(params byte[][] frames)
    {
        var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        foreach (byte[] frame in frames)
        {
            kit.Pcap.QueueFrame(frame);
        }

        kit.Pcap.Reads.Enqueue(FakeRead.End());
        return kit;
    }

    private static byte[] Out(IPAddress own) => Ethernet(0x86DD, Ipv6(own, RemoteV6, 6, Tcp(50000, 443, 0x02, [])));

    private static byte[] In(IPAddress own) => Ethernet(0x86DD, Ipv6(RemoteV6, own, 6, Tcp(443, 50000, 0x12, [])));

    private static void SetAddresses(CaptureTestKit kit, string name, params IPAddress[] addresses)
    {
        int index = kit.Pcap.Interfaces.FindIndex(i => i.Name == name);
        kit.Pcap.Interfaces[index] = (name, Up, addresses);
    }

    private static string[] DirectionsOf(CaptureTestKit kit) =>
        kit.Observations().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonDocument.Parse(line).RootElement.GetProperty("direction").GetString()!).ToArray();
}
