// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Text;
using SecretTrace.Core;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>ST-006 / V-006: versioned JSONL with deterministic ordering and explicit unknowns; schema and round trip.</summary>
[TestClass]
public sealed class JsonlTests
{
    /// <summary>The six synthetic frames behind Fixtures/golden-v2.jsonl (see Fixtures/README.md).</summary>
    internal static CapturedFrame[] GoldenFrames()
    {
        byte[] syn = EthernetIpv4TcpSyn();
        byte[] udp6 = Ethernet(EtherTypeIpv6, Ipv6(RemoteV6, LocalV6, 17, Udp(53, 40000, SecretPayload)));
        byte[] arp = Ethernet(EtherTypeArp, Arp());
        byte[] lldp = Ethernet(EtherTypeLldp, Arp());
        return
        [
            new CapturedFrame(1, TestKeys.At("2026-12-11T00:00:00.000001Z"), LinkTypes.Ethernet, syn.Length, syn),
            new CapturedFrame(2, TestKeys.At("2026-12-11T00:00:00.250000Z"), LinkTypes.Ethernet, udp6.Length, udp6),
            new CapturedFrame(3, TestKeys.At("2026-12-11T00:00:01Z"), LinkTypes.Ethernet, 60, arp),
            new CapturedFrame(5, TestKeys.At("2026-12-11T00:00:01.5Z"), LinkTypes.Ethernet, syn.Length, syn.AsMemory(0, 44)),
            new CapturedFrame(6, TestKeys.At("2026-12-11T00:00:02Z"), 105, null, syn),
            new CapturedFrame(7, TestKeys.At("2026-12-11T00:00:02.5Z"), LinkTypes.Ethernet, 60, lldp),
        ];
    }

    internal static string WriteGolden(out ParseCounters counters)
    {
        ObservationBuilder builder = TestKeys.NewBuilder();
        var text = new StringWriter();
        var writer = new JsonlObservationWriter(text);
        foreach (CapturedFrame frame in GoldenFrames())
        {
            writer.Write(builder.Build(frame));
        }

        counters = builder.Counters;
        return text.ToString();
    }

    private static Observation Sample() => new()
    {
        Sequence = 7,
        TimestampUtc = TestKeys.At("2026-12-11T12:34:56.123456Z"),
        CaptureId = "synthetic-1",
        InterfaceId = "if-1",
        Direction = Directions.Out,
        IpVersion = 4,
        Transport = Transports.Tcp,
        SourceId = "p-b6a72c4699145fe2",
        DestinationId = "p-2c48683a3917db2e",
        SourcePortClass = PortClasses.Dynamic,
        DestinationPortClass = PortClasses.WellKnown,
        WireLength = 95,
        CapturedLength = 95,
        TcpFlags = 2,
    };

    private const string SampleLine =
        "{\"schemaVersion\":2,\"sequence\":7,\"timestampUtc\":\"2026-12-11T12:34:56.123456Z\",\"captureId\":\"synthetic-1\"," +
        "\"interfaceId\":\"if-1\",\"direction\":\"out\",\"ipVersion\":4,\"transport\":\"tcp\",\"sourceId\":\"p-b6a72c4699145fe2\"," +
        "\"destinationId\":\"p-2c48683a3917db2e\",\"sourcePortClass\":\"dynamic\",\"destinationPortClass\":\"well-known\"," +
        "\"wireLength\":95,\"capturedLength\":95,\"tcpFlags\":2}";

    [TestMethod]
    public void GoldenFrames_ProduceTheGoldenFileByteForByte()
    {
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "golden-v2.jsonl"), Encoding.UTF8);

        string actual = WriteGolden(out ParseCounters counters);

        Assert.AreEqual(expected, actual);
        Assert.AreEqual(6L, counters.Frames);
        Assert.AreEqual(3L, counters.Parsed);
        Assert.AreEqual(1L, counters.NotIp);
        Assert.AreEqual(1L, counters.Truncated);
        Assert.AreEqual(1L, counters.UnsupportedLinkType);
    }

    [TestMethod]
    public void Serialize_WritesFieldsInTheFixedOrder()
    {
        Assert.AreEqual(SampleLine, ObservationJsonl.Serialize(Sample()));
    }

    [TestMethod]
    public void Serialize_WritesUnknownsAsExplicitNulls()
    {
        Observation unknown = Sample() with
        {
            Direction = Directions.Unknown, IpVersion = null, Transport = Transports.Unknown, SourceId = null,
            DestinationId = null, SourcePortClass = PortClasses.Unknown, DestinationPortClass = PortClasses.Unknown,
            WireLength = null, CapturedLength = null, TcpFlags = null,
        };

        string line = ObservationJsonl.Serialize(unknown);

        foreach (string field in new[] { "ipVersion", "sourceId", "destinationId", "wireLength", "capturedLength", "tcpFlags" })
        {
            StringAssert.Contains(line, $"\"{field}\":null");
        }

        Assert.AreEqual(ObservationJsonl.FieldOrder.Count, CountTopLevelFields(line));
    }

    [TestMethod]
    public void Timestamps_AlwaysHaveSixFractionalDigits()
    {
        Observation whole = Sample() with { TimestampUtc = TestKeys.At("2026-12-11T00:00:00Z") };

        StringAssert.Contains(ObservationJsonl.Serialize(whole), "\"timestampUtc\":\"2026-12-11T00:00:00.000000Z\"");
    }

    [TestMethod]
    public void Builder_DropsTimeFinerThanAMicrosecondAndConvertsToUtc()
    {
        ObservationBuilder builder = TestKeys.NewBuilder();
        // 12:00:00.1234567 at +02:00 is 10:00:00.123456 UTC once the seventh digit is dropped.
        var local = new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.FromHours(2)).AddTicks(1234567);

        Observation observation = builder.Build(new CapturedFrame(1, local, LinkTypes.Ethernet, null, EthernetIpv4TcpSyn()));

        StringAssert.Contains(ObservationJsonl.Serialize(observation), "\"timestampUtc\":\"2026-12-11T10:00:00.123456Z\"");
    }

    [TestMethod]
    public void RoundTrip_ReturnsEqualObservations()
    {
        foreach (string line in WriteGolden(out _).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            Observation read = ObservationJsonl.Deserialize(line);
            Assert.AreEqual(line, ObservationJsonl.Serialize(read));
        }

        Assert.AreEqual(Sample(), ObservationJsonl.Deserialize(SampleLine));
    }

    [TestMethod]
    public void Deserialize_RejectsLinesThatBreakTheSchema()
    {
        var cases = new (string Name, string Line)[]
        {
            ("not JSON", "{\"schemaVersion\":1,"),
            ("not an object", "[1,2,3]"),
            ("missing field", SampleLine.Replace(",\"tcpFlags\":2", "")),
            ("extra field", SampleLine.Replace("}", ",\"payload\":null}")),
            ("reordered fields", SampleLine.Replace("\"schemaVersion\":2,\"sequence\":7", "\"sequence\":7,\"schemaVersion\":2")),
            ("duplicate field", SampleLine.Replace("\"sequence\":7,", "\"sequence\":7,\"sequence\":7,")),
            ("schema version 1", SampleLine.Replace("\"schemaVersion\":2", "\"schemaVersion\":1")),
            ("schema version 3", SampleLine.Replace("\"schemaVersion\":2", "\"schemaVersion\":3")),
            ("arp with an ip version", SampleLine.Replace("\"transport\":\"tcp\"", "\"transport\":\"arp\"").Replace("\"tcpFlags\":2", "\"tcpFlags\":null")),
            ("negative sequence", SampleLine.Replace("\"sequence\":7", "\"sequence\":-7")),
            ("fractional number", SampleLine.Replace("\"wireLength\":95", "\"wireLength\":95.5")),
            ("number as string", SampleLine.Replace("\"wireLength\":95", "\"wireLength\":\"95\"")),
            ("bad direction", SampleLine.Replace("\"direction\":\"out\"", "\"direction\":\"sideways\"")),
            ("bad transport", SampleLine.Replace("\"transport\":\"tcp\"", "\"transport\":\"sctp\"")),
            ("bad ip version", SampleLine.Replace("\"ipVersion\":4", "\"ipVersion\":5")),
            ("bad port class", SampleLine.Replace("\"sourcePortClass\":\"dynamic\"", "\"sourcePortClass\":\"high\"")),
            ("tcp flags above 255", SampleLine.Replace("\"tcpFlags\":2", "\"tcpFlags\":256")),
            ("tcp flags on udp", SampleLine.Replace("\"transport\":\"tcp\"", "\"transport\":\"udp\"")),
            ("captured longer than wire", SampleLine.Replace("\"capturedLength\":95", "\"capturedLength\":96")),
            ("timestamp without fraction", SampleLine.Replace("56.123456Z", "56Z")),
            ("timestamp with offset", SampleLine.Replace("56.123456Z", "56.123456+00:00")),
            ("raw address as id", SampleLine.Replace("p-b6a72c4699145fe2", "192.0.2.10:51000")),
            ("not canonical: spaces", SampleLine.Replace(",", ", ")),
            ("not canonical: exponent", SampleLine.Replace("\"wireLength\":95", "\"wireLength\":9.5E1")),
            ("too long", SampleLine + new string(' ', ObservationJsonl.MaxLineLength)),
        };

        foreach (var c in cases)
        {
            Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Deserialize(c.Line), c.Name);
        }
    }

    [TestMethod]
    public void Serialize_RefusesInvalidObservations()
    {
        Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Serialize(Sample() with { Direction = "sideways" }));
        Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Serialize(Sample() with { SchemaVersion = 1 }));
        Assert.ThrowsExactly<ObservationFormatException>(() => ObservationJsonl.Serialize(Sample() with { TcpFlags = 300 }));
    }

    [TestMethod]
    public void Writer_EndsLinesWithLfAndKeepsSequenceOrder()
    {
        var text = new StringWriter();
        var writer = new JsonlObservationWriter(text);

        writer.Write(Sample());
        writer.Write(Sample() with { Sequence = 8 });

        Assert.AreEqual(SampleLine + "\n" + SampleLine.Replace("\"sequence\":7", "\"sequence\":8") + "\n", text.ToString());
        Assert.AreEqual(2L, writer.LinesWritten);
        Assert.ThrowsExactly<InvalidOperationException>(() => writer.Write(Sample() with { Sequence = 8 }));
        Assert.ThrowsExactly<InvalidOperationException>(() => writer.Write(Sample() with { Sequence = 3 }));
        Assert.AreEqual(2L, writer.LinesWritten);
    }

    private static int CountTopLevelFields(string line)
    {
        using var document = System.Text.Json.JsonDocument.Parse(line);
        return document.RootElement.EnumerateObject().Count();
    }
}
