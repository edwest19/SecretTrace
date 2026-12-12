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
| ST-005 | V-005 | HeaderParserTests.EthernetIpv4Tcp_ReadsAddressesPortsAndFlags | unit | PARSE-g | PASS |
| ST-005 | V-005 | HeaderParserTests.EthernetIpv6Udp_ReadsAddressesAndPorts | unit | PARSE-h | PASS |
| ST-005 | V-005 | HeaderParserTests.VlanTags_OneAndTwoAreSkipped_ThreeIsMalformed | unit | PARSE-a | PASS |
| ST-005 | V-005 | HeaderParserTests.OtherLinkTypes_LinuxCookedAndRawIp_AreParsed | unit | PARSE-g, PARSE-i | PASS |
| ST-005 | V-005 | HeaderParserTests.Ipv6ExtensionHeaders_AreWalkedToTheTransportHeader | unit | PARSE-g, PARSE-j | PASS |
| ST-005 | V-005 | HeaderParserTests.TooManyIpv6ExtensionHeaders_IsMalformed | unit | PARSE-d | PASS |
| ST-005 | V-005 | HeaderParserTests.LaterFragments_HaveNoPortsOrFlags | unit | PARSE-e | PASS |
| ST-005 | V-005 | HeaderParserTests.IcmpAndOtherProtocols_AreNamed | unit | PARSE-k | PASS |
| ST-005 | V-005 | HeaderParserTests.NonIpAndUnsupportedLinkTypes_AreReportedNotGuessed | unit | PARSE-f | PASS |
| ST-005 | V-005 | HeaderParserTests.EveryTruncationOfAValidFrame_IsReportedWithoutThrowing | unit | PARSE-c, PARSE-m | PASS |
| ST-005 | V-005 | HeaderParserTests.MalformedHeaders_AreReported | unit | PARSE-l | PASS |
| ST-005 | V-005 | HeaderParserTests.Ipv4TotalLength_KeepsEthernetPaddingOutOfTheTransportHeader | unit | PARSE-b | PASS |
| ST-005 | V-005 | HeaderParserTests.RandomBytes_NeverThrow | unit | PARSE-m | PASS |
| ST-006 | V-006 | JsonlTests.GoldenFrames_ProduceTheGoldenFileByteForByte | unit | JSONL-a | PASS |
| ST-006 | V-006 | JsonlTests.Serialize_WritesFieldsInTheFixedOrder | unit | JSONL-a | PASS |
| ST-006 | V-006 | JsonlTests.Serialize_WritesUnknownsAsExplicitNulls | unit | JSONL-b | PASS |
| ST-006 | V-006 | JsonlTests.Timestamps_AlwaysHaveSixFractionalDigits | unit | JSONL-c | PASS |
| ST-006 | V-006 | JsonlTests.Builder_DropsTimeFinerThanAMicrosecondAndConvertsToUtc | unit | JSONL-f | PASS |
| ST-006 | V-006 | JsonlTests.RoundTrip_ReturnsEqualObservations | unit | JSONL-g | PASS |
| ST-006 | V-006 | JsonlTests.Deserialize_RejectsLinesThatBreakTheSchema | unit | JSONL-d | PASS |
| ST-006 | V-006 | JsonlTests.Serialize_RefusesInvalidObservations | unit | JSONL-h | PASS |
| ST-006 | V-006 | JsonlTests.Writer_EndsLinesWithLfAndKeepsSequenceOrder | unit | JSONL-e | PASS |
| ST-007 | V-007 | PrivacyTests.SecretMarker_NeverAppearsInTheJsonl | unit | PRIV-a, PRIV-i | PASS |
| ST-007 | V-007 | PrivacyTests.SecretMarker_NeverAppearsForAnyLinkTypeOrTruncation | unit | PRIV-i | PASS |
| ST-007 | V-007 | PrivacyTests.FormatErrors_NeverEchoTheRejectedValue | unit | PRIV-b | PASS |
| ST-007 | V-007 | PrivacyTests.ParsedHeaders_IsNotPublic | unit | PRIV-f | PASS |
| ST-007 | V-007 | PrivacyTests.Pseudonyms_MatchTheIndependentKnownAnswers | unit | PRIV-a | PASS |
| ST-007 | V-007 | PrivacyTests.Pseudonyms_DependOnTheKeyAndRejectShortKeys | unit | PRIV-e | PASS |
| ST-007 | V-007 | PrivacyTests.Pseudonymizer_CannotBeUsedAfterDispose | unit | PRIV-g | PASS |
| ST-007 | V-007 | PrivacyTests.PortClasses_FollowTheIanaRangeBoundaries | unit | PRIV-d | PASS |
| ST-007 | V-007 | PrivacyTests.Direction_IsKnownOnlyWhenExactlyOneEndIsLocal | unit | PRIV-c | PASS |
| ST-007 | V-007 | PrivacyTests.Builder_RejectsIdsThatCouldCarryFreeText | unit | PRIV-h | PASS |
| ST-010 | V-010 | VerificationTests.GoldenRun_IsByteForByteReproducible | unit | VER-b | PASS |
| ST-010 | V-010 | VerificationTests.CoverageMatrix_ListsEveryTestAndOnlyRealTests | unit | VER-a | PASS |

## Requirement status

| Requirement | Status | Why |
|---|---|---|
| ST-005 | PASS | Unit tests on synthetic frames, 2026-12-12: clean Release build, 34 of 34 tests passed, and each ST-005 test seen failing under its breaks (break-run.json). Says nothing about what a real WSL2 interface can see. |
| ST-006 | PASS | As above, for the JSONL schema, ordering, unknowns and round trip. |
| ST-007 | NOT RUN | The parser and JSONL part passed (tests and breaks above). Logs and "raw capture disabled by default" belong to the capture adapter, which does not exist yet, so the requirement as a whole is not yet run. |
| ST-010 | PASS | Clean build and full test run, `dotnet test SecretTrace.slnx -c Release`, 2026-12-12; golden fixture reproduced byte for byte; matrix checked by VerificationTests. Milestone acceptance is still the owner's call. |
