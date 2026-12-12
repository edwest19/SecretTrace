// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Net;
using SecretTrace.Core;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-007 / V-007: no payload, credential, raw address or MAC in any output, plus the pseudonym, port class
/// and direction rules that make that possible.
/// </summary>
[TestClass]
public sealed class PrivacyTests
{
    /// <summary>Text that must never appear in output: the payload secrets, raw addresses and MACs, in several spellings.</summary>
    internal static readonly string[] Forbidden =
    [
        SecretMarker, "hunter2", "password",
        "192.0.2.10", "198.51.100.20", "2001:db8::10", "2001:db8::20",
        "c000020a", "c6336414",                 // the IPv4 addresses as hex
        "02:00:00:aa:bb", "020000aabb", "AgAAqrs", // the MACs as text, hex and base64
        "U1QtU1lOVEhFVElD",                     // the marker as base64
    ];

    [TestMethod]
    public void SecretMarker_NeverAppearsInTheJsonl()
    {
        string jsonl = JsonlTests.WriteGolden(out _);

        // The marker really is in the input frames, so this test can fail.
        Assert.IsTrue(JsonlTests.GoldenFrames().Any(f => ContainsAscii(f.Data.Span, SecretMarker)));
        AssertNoneForbidden(jsonl);
    }

    [TestMethod]
    public void SecretMarker_NeverAppearsForAnyLinkTypeOrTruncation()
    {
        ObservationBuilder builder = TestKeys.NewBuilder();
        byte[] ipv4 = Ipv4(LocalV4, RemoteV4, 6, Tcp(51000, 443, 0x18, SecretPayload));
        byte[] ipv6 = Ipv6(LocalV6, RemoteV6, 17, Udp(40000, 53, SecretPayload));
        var frames = new (int LinkType, byte[] Data)[]
        {
            (LinkTypes.Ethernet, EthernetIpv4TcpSyn()),
            (LinkTypes.Ethernet, Ethernet(EtherTypeIpv6, ipv6, EtherTypeVlan)),
            (LinkTypes.LinuxSll, LinuxSll(EtherTypeIpv4, ipv4)),
            (LinkTypes.LinuxSll2, LinuxSll2(EtherTypeIpv6, ipv6)),
            (LinkTypes.Raw, ipv4),
            (LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 47, SecretPayload))),
            (LinkTypes.Ethernet, Ethernet(0x9999, SecretPayload)),
            (105, EthernetIpv4TcpSyn()),
        };

        var text = new StringWriter();
        var writer = new JsonlObservationWriter(text);
        long sequence = 0;
        foreach (var (linkType, data) in frames)
        {
            for (int length = 0; length <= data.Length; length++)
            {
                writer.Write(builder.Build(new CapturedFrame(++sequence, TestKeys.At("2026-12-11T00:00:00Z"), linkType, data.Length, data.AsMemory(0, length))));
            }
        }

        AssertNoneForbidden(text.ToString());
    }

    [TestMethod]
    public void FormatErrors_NeverEchoTheRejectedValue()
    {
        string line = "{\"schemaVersion\":1,\"sequence\":1,\"timestampUtc\":\"2026-12-11T00:00:00.000000Z\",\"captureId\":\"" +
            SecretMarker + " 192.0.2.10\",\"interfaceId\":\"if-1\"}";
        string broken = "{\"captureId\":\"" + SecretMarker + "\"";

        var first = Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Deserialize(line));
        var second = Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Deserialize(broken));

        foreach (Exception e in new Exception[] { first, second })
        {
            AssertNoneForbidden(e.ToString());
        }
    }

    [TestMethod]
    public void ParsedHeaders_IsNotPublic()
    {
        // Raw addresses live only in ParsedHeaders; keeping it internal keeps them inside SecretTrace.Core.
        Assert.IsFalse(typeof(ObservationBuilder).Assembly.GetType("SecretTrace.Core.ParsedHeaders")!.IsPublic);
        Assert.IsFalse(typeof(ObservationBuilder).Assembly.GetType("SecretTrace.Core.HeaderParser")!.IsPublic);
        foreach (Type type in typeof(ObservationBuilder).Assembly.GetExportedTypes())
        {
            foreach (var property in type.GetProperties())
            {
                Assert.AreNotEqual(typeof(IPAddress), property.PropertyType, $"{type.Name}.{property.Name}");
            }
        }
    }

    [TestMethod]
    public void Pseudonyms_MatchTheIndependentKnownAnswers()
    {
        // Expected values from tools/golden/pseudonyms.py (Python hmac/hashlib), not from the C# under test.
        using var pseudonymizer = new Pseudonymizer(TestKeys.SyntheticKey());

        Assert.AreEqual("p-b6a72c4699145fe2", pseudonymizer.Pseudonym(LocalV4));
        Assert.AreEqual("p-2c48683a3917db2e", pseudonymizer.Pseudonym(RemoteV4));
        Assert.AreEqual("p-4d90528a0456dd8e", pseudonymizer.Pseudonym(LocalV6));
        Assert.AreEqual("p-0933e353ca8f3b4d", pseudonymizer.Pseudonym(RemoteV6));
    }

    [TestMethod]
    public void Pseudonyms_DependOnTheKeyAndRejectShortKeys()
    {
        byte[] otherKey = TestKeys.SyntheticKey();
        otherKey[0] ^= 0xFF;
        using var a = new Pseudonymizer(TestKeys.SyntheticKey());
        using var b = new Pseudonymizer(otherKey);

        Assert.AreNotEqual(a.Pseudonym(LocalV4), b.Pseudonym(LocalV4));
        Assert.ThrowsExactly<ArgumentException>(() => new Pseudonymizer(new byte[Pseudonymizer.MinimumKeyLength - 1]));
    }

    [TestMethod]
    public void Pseudonymizer_CannotBeUsedAfterDispose()
    {
        var pseudonymizer = new Pseudonymizer(TestKeys.SyntheticKey());
        pseudonymizer.Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(() => pseudonymizer.Pseudonym(LocalV4));
    }

    [TestMethod]
    public void PortClasses_FollowTheIanaRangeBoundaries()
    {
        Assert.AreEqual(PortClasses.Unknown, PortClasses.Classify(null));
        Assert.AreEqual(PortClasses.WellKnown, PortClasses.Classify(0));
        Assert.AreEqual(PortClasses.WellKnown, PortClasses.Classify(1023));
        Assert.AreEqual(PortClasses.Registered, PortClasses.Classify(1024));
        Assert.AreEqual(PortClasses.Registered, PortClasses.Classify(49151));
        Assert.AreEqual(PortClasses.Dynamic, PortClasses.Classify(49152));
        Assert.AreEqual(PortClasses.Dynamic, PortClasses.Classify(65535));
        Assert.AreEqual(PortClasses.Unknown, PortClasses.Classify(65536));
        Assert.AreEqual(PortClasses.Unknown, PortClasses.Classify(-1));
    }

    [TestMethod]
    public void Direction_IsKnownOnlyWhenExactlyOneEndIsLocal()
    {
        var resolver = new DirectionResolver([LocalV4, LocalV6]);
        IPAddress otherLocal = IPAddress.Parse("192.0.2.11");

        Assert.AreEqual(Directions.Out, resolver.Resolve(LocalV4, RemoteV4));
        Assert.AreEqual(Directions.In, resolver.Resolve(RemoteV6, LocalV6));
        Assert.AreEqual(Directions.Unknown, resolver.Resolve(LocalV4, LocalV4));
        Assert.AreEqual(Directions.Unknown, resolver.Resolve(RemoteV4, otherLocal));
        Assert.AreEqual(Directions.Unknown, resolver.Resolve(null, RemoteV4));
        Assert.AreEqual(Directions.Unknown, new DirectionResolver([]).Resolve(LocalV4, RemoteV4));
    }

    [TestMethod]
    public void Builder_RejectsIdsThatCouldCarryFreeText()
    {
        using var pseudonymizer = new Pseudonymizer(TestKeys.SyntheticKey());
        var direction = new DirectionResolver([]);

        Assert.ThrowsExactly<ArgumentException>(() => new ObservationBuilder("", "if-1", pseudonymizer, direction));
        Assert.ThrowsExactly<ArgumentException>(() => new ObservationBuilder("synthetic-1", "eth0 192.0.2.10", pseudonymizer, direction));
        Assert.ThrowsExactly<ArgumentException>(() => new ObservationBuilder(new string('a', ObservationRules.MaxIdLength + 1), "if-1", pseudonymizer, direction));
    }

    private static void AssertNoneForbidden(string output)
    {
        foreach (string forbidden in Forbidden)
        {
            Assert.IsFalse(output.Contains(forbidden, StringComparison.OrdinalIgnoreCase), $"Output contains a forbidden value ({Array.IndexOf(Forbidden, forbidden)}).");
        }
    }

    private static bool ContainsAscii(ReadOnlySpan<byte> data, string text) =>
        data.IndexOf(System.Text.Encoding.ASCII.GetBytes(text)) >= 0;
}
