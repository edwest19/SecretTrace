<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated. -->
# Requirements-to-tests matrix (ST-010)

Every test method appears here exactly once; `VerificationTests.CoverageMatrix_ListsEveryTestAndOnlyRealTests`
fails if a test is missing or a listed test does not exist. "Breaks" names the deliberate breaks in
[breaks.json](breaks.json) that must make the test fail. Status follows docs/VERIFICATION.md: NOT RUN, PASS,
FAIL or BLOCKED. A test moves to PASS only after it has passed on a clean build *and* its breaks have been
seen making it fail, with the run recorded in break-run.json.

All tests are unit tests on synthetic frames built in code. None of them says anything about what a real
WSL2 interface can see (docs/NETWORK_VISIBILITY.md).

| Requirement | Verification | Test | Kind | Breaks | Status |
|---|---|---|---|---|---|
| ST-005 | V-005 | HeaderParserTests.EthernetIpv4Tcp_ReadsAddressesPortsAndFlags | unit | PARSE-g | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.EthernetIpv6Udp_ReadsAddressesAndPorts | unit | PARSE-h | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.VlanTags_OneAndTwoAreSkipped_ThreeIsMalformed | unit | PARSE-a | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.OtherLinkTypes_LinuxCookedAndRawIp_AreParsed | unit | PARSE-g, PARSE-i | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.Ipv6ExtensionHeaders_AreWalkedToTheTransportHeader | unit | PARSE-g, PARSE-j | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.TooManyIpv6ExtensionHeaders_IsMalformed | unit | PARSE-d | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.LaterFragments_HaveNoPortsOrFlags | unit | PARSE-e | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.IcmpAndOtherProtocols_AreNamed | unit | PARSE-k | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.NonIpAndUnsupportedLinkTypes_AreReportedNotGuessed | unit | PARSE-f | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.EveryTruncationOfAValidFrame_IsReportedWithoutThrowing | unit | PARSE-c, PARSE-m | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.MalformedHeaders_AreReported | unit | PARSE-l | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.Ipv4TotalLength_KeepsEthernetPaddingOutOfTheTransportHeader | unit | PARSE-b | NOT RUN |
| ST-005 | V-005 | HeaderParserTests.RandomBytes_NeverThrow | unit | PARSE-m | NOT RUN |
| ST-006 | V-006 | JsonlTests.GoldenFrames_ProduceTheGoldenFileByteForByte | unit | JSONL-a | NOT RUN |
| ST-006 | V-006 | JsonlTests.Serialize_WritesFieldsInTheFixedOrder | unit | JSONL-a | NOT RUN |
| ST-006 | V-006 | JsonlTests.Serialize_WritesUnknownsAsExplicitNulls | unit | JSONL-b | NOT RUN |
| ST-006 | V-006 | JsonlTests.Timestamps_AlwaysHaveSixFractionalDigits | unit | JSONL-c | NOT RUN |
| ST-006 | V-006 | JsonlTests.Builder_DropsTimeFinerThanAMicrosecondAndConvertsToUtc | unit | JSONL-f | NOT RUN |
| ST-006 | V-006 | JsonlTests.RoundTrip_ReturnsEqualObservations | unit | JSONL-g | NOT RUN |
| ST-006 | V-006 | JsonlTests.Deserialize_RejectsLinesThatBreakTheSchema | unit | JSONL-d | NOT RUN |
| ST-006 | V-006 | JsonlTests.Serialize_RefusesInvalidObservations | unit | JSONL-h | NOT RUN |
| ST-006 | V-006 | JsonlTests.Writer_EndsLinesWithLfAndKeepsSequenceOrder | unit | JSONL-e | NOT RUN |
| ST-007 | V-007 | PrivacyTests.SecretMarker_NeverAppearsInTheJsonl | unit | PRIV-a, PRIV-i | NOT RUN |
| ST-007 | V-007 | PrivacyTests.SecretMarker_NeverAppearsForAnyLinkTypeOrTruncation | unit | PRIV-i | NOT RUN |
| ST-007 | V-007 | PrivacyTests.FormatErrors_NeverEchoTheRejectedValue | unit | PRIV-b | NOT RUN |
| ST-007 | V-007 | PrivacyTests.ParsedHeaders_IsNotPublic | unit | PRIV-f | NOT RUN |
| ST-007 | V-007 | PrivacyTests.Pseudonyms_MatchTheIndependentKnownAnswers | unit | PRIV-a | NOT RUN |
| ST-007 | V-007 | PrivacyTests.Pseudonyms_DependOnTheKeyAndRejectShortKeys | unit | PRIV-e | NOT RUN |
| ST-007 | V-007 | PrivacyTests.Pseudonymizer_CannotBeUsedAfterDispose | unit | PRIV-g | NOT RUN |
| ST-007 | V-007 | PrivacyTests.PortClasses_FollowTheIanaRangeBoundaries | unit | PRIV-d | NOT RUN |
| ST-007 | V-007 | PrivacyTests.Direction_IsKnownOnlyWhenExactlyOneEndIsLocal | unit | PRIV-c | NOT RUN |
| ST-007 | V-007 | PrivacyTests.Builder_RejectsIdsThatCouldCarryFreeText | unit | PRIV-h | NOT RUN |
| ST-010 | V-010 | VerificationTests.GoldenRun_IsByteForByteReproducible | unit | VER-b | NOT RUN |
| ST-010 | V-010 | VerificationTests.CoverageMatrix_ListsEveryTestAndOnlyRealTests | unit | VER-a | NOT RUN |

## Requirement status

| Requirement | Status | Why |
|---|---|---|
| ST-005 | NOT RUN | Code and tests written 2026-12-12; not yet built or run (no .NET SDK in Claude's workspace). |
| ST-006 | NOT RUN | As above. |
| ST-007 | NOT RUN | As above. Covers the parser and JSONL only; logs and the capture adapter come later. |
| ST-010 | NOT RUN | As above. Clean build and full test run still to do. |
