<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated. -->
# Requirements-to-tests matrix (ST-010)

Every test method appears here exactly once; `VerificationTests.CoverageMatrix_ListsEveryTestAndOnlyRealTests`
fails if a test is missing or a listed test does not exist. "Breaks" names the deliberate breaks in
[breaks.json](breaks.json) that must make the test fail. Status follows docs/VERIFICATION.md: NOT RUN, PASS,
FAIL or BLOCKED. A test moves to PASS only after it has passed on a clean build *and* its breaks have been
seen making it fail, with the run recorded in break-run.json.

All tests are unit tests on synthetic frames built in code. None of them says anything about what a real
WSL2 interface can see (docs/NETWORK_VISIBILITY.md). The capture tests (ST-002, ST-003, ST-004, ST-008, part of ST-007
and ST-013) run the adapter against a fake libpcap and a fake C library (tests/SecretTrace.Tests/CaptureFakes.cs), never a
real interface; live checks on win10dev are manual and recorded in docs/findings/.

| Requirement | Verification | Test | Kind | Breaks | Status |
|---|---|---|---|---|---|
| ST-005 | V-005 | HeaderParserTests.EthernetIpv4Tcp_ReadsAddressesPortsAndFlags | unit | PARSE-g | PASS |
| ST-005 | V-005 | HeaderParserTests.EthernetIpv6Udp_ReadsAddressesAndPorts | unit | PARSE-h | PASS |
| ST-005 | V-005 | HeaderParserTests.VlanTags_OneAndTwoAreSkipped_ThreeIsMalformed | unit | PARSE-a | PASS |
| ST-005 | V-005 | HeaderParserTests.OtherLinkTypes_LinuxCookedAndRawIp_AreParsed | unit | PARSE-g, PARSE-i | PASS |
| ST-005 | V-005 | HeaderParserTests.LinkTypes_AreTheValuesPcapDatalinkReturnsOnLinux | unit | LT-b | PASS |
| ST-005 | V-005 | HeaderParserTests.Ipv6ExtensionHeaders_AreWalkedToTheTransportHeader | unit | PARSE-g, PARSE-j | PASS |
| ST-005 | V-005 | HeaderParserTests.TooManyIpv6ExtensionHeaders_IsMalformed | unit | PARSE-d | PASS |
| ST-005 | V-005 | HeaderParserTests.LaterFragments_HaveNoPortsOrFlags | unit | PARSE-e | PASS |
| ST-005 | V-005 | HeaderParserTests.IcmpAndOtherProtocols_AreNamed | unit | PARSE-k | PASS |
| ST-005 | V-005 | HeaderParserTests.NonIpAndUnsupportedLinkTypes_AreReportedNotGuessed | unit | PARSE-f | PASS |
| ST-005 | V-005 | HeaderParserTests.EveryTruncationOfAValidFrame_IsReportedWithoutThrowing | unit | PARSE-c, PARSE-m | PASS |
| ST-005 | V-005 | HeaderParserTests.MalformedHeaders_AreReported | unit | PARSE-l | PASS |
| ST-005 | V-005 | HeaderParserTests.Ipv4TotalLength_KeepsEthernetPaddingOutOfTheTransportHeader | unit | PARSE-b | PASS |
| ST-005 | V-005 | HeaderParserTests.RandomBytes_NeverThrow | unit | PARSE-m | PASS |
| ST-006 | V-006 | JsonlTests.GoldenFrames_ProduceTheGoldenFileByteForByte | unit | JSONL-a, ARP-a, ARP-b, ARP-f | PASS |
| ST-006 | V-006 | JsonlTests.Serialize_WritesFieldsInTheFixedOrder | unit | JSONL-a, ARP-f | PASS |
| ST-006 | V-006 | JsonlTests.Serialize_WritesUnknownsAsExplicitNulls | unit | JSONL-b | PASS |
| ST-006 | V-006 | JsonlTests.Timestamps_AlwaysHaveSixFractionalDigits | unit | JSONL-c | PASS |
| ST-006 | V-006 | JsonlTests.Builder_DropsTimeFinerThanAMicrosecondAndConvertsToUtc | unit | JSONL-f | PASS |
| ST-006 | V-006 | JsonlTests.RoundTrip_ReturnsEqualObservations | unit | JSONL-g | PASS |
| ST-006 | V-006 | JsonlTests.Deserialize_RejectsLinesThatBreakTheSchema | unit | JSONL-d, ARP-e | PASS |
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
| ST-010 | V-010 | VerificationTests.CoverageMatrix_ListsEveryTestAndOnlyRealTests | unit | VER-a, VER-d | PASS |
| ST-010 | V-010 | VerificationTests.CoverageMatrix_HasOneStatusRowForEveryReadmeRequirement | unit | VER-c | PASS |
| ST-002 | V-002 | InterfaceTests.ListInterfaces_ReturnsLibpcapNamesFlagsAndAddresses_AndFreesTheList | unit | CAP-d, CAP-g | PASS |
| ST-002 | V-002 | InterfaceTests.ListInterfaces_ReturnsNullWhenLibpcapFails | unit | CAP-e | PASS |
| ST-002 | V-002 | InterfaceTests.Select_NeedsAnExactName | unit | CAP-b | PASS |
| ST-002 | V-002 | InterfaceTests.Select_RejectsTheAnyPseudoInterfaceEvenWhenListed | unit | CAP-a | PASS |
| ST-002 | V-002 | InterfaceTests.Open_RefusesTheAnyPseudoInterfaceWithoutCallingLibpcap | unit | CAP-c | PASS |
| ST-002 | V-002 | InterfaceTests.Capture_RefusesAMissingUnknownOrAnyInterfaceBeforeOpeningAnything | unit | CAP-a | PASS |
| ST-002 | V-002 | InterfaceTests.InterfacesCommand_PrintsNamesAndStateButNoAddresses | unit | CAP-f, CAP-g | PASS |
| ST-003 | V-003 | CaptureTests.Limits_DefaultToSixtySecondsAThousandPacketsAnd128Bytes | unit | LIM-a | PASS |
| ST-003 | V-003 | CaptureTests.Limits_EnforceTheHardCapsAtTheirBoundaries | unit | LIM-b, LIM-c, LIM-d | PASS |
| ST-003 | V-003 | CaptureTests.Cli_RefusesBadLimitsBeforeOpeningAnything | unit | LIM-b, LIM-c, LIM-d, LIM-e | PASS |
| ST-003 | V-003 | CaptureTests.Open_SetsPromiscuousOffAndTheSnapLengthBeforeActivating | unit | CAP-h, CAP-i | PASS |
| ST-003 | V-003 | CaptureTests.NativeStructs_MatchTheLibpcapHeaderLayoutOn64BitLinux | unit | CAP-j | PASS |
| ST-007 | V-007 | CaptureTests.Sockaddr_ReadsOnlyIpv4AndIpv6_NeverALinkLayerAddress | unit | CAP-k | PASS |
| ST-003 | V-003 | CaptureTests.Handle_ReadsTimeLengthsAndBytesFromThePacketHeader | unit | CAP-l, CAP-m, CAP-n | PASS |
| ST-003 | V-003 | CaptureTests.Capture_StopsAtThePacketCount | unit | RUN-a | PASS |
| ST-003 | V-003 | CaptureTests.Capture_StopsWhenTheDurationIsReached | unit | RUN-b, SES-e | PASS |
| ST-003 | V-003 | CaptureTests.Capture_OnAQuietInterface_EndsAtTheDurationEvenIfAReadBlocks | unit | WAKE-a, WAKE-b | PASS |
| ST-003 | V-003 | CaptureTests.Capture_WritesObservationsInCaptureOrderWithTheHandlesLinkType | unit | SEQ-a, LT-a, DIR-a | PASS |
| ST-005 | V-005 | CaptureTests.Capture_OnARawIpInterface_ParsesTheFramesLibpcapReportsAsDltRaw | unit | LT-b | PASS |
| ST-006 | V-006 | SessionTests.SessionRecord_MatchesVersionTwoByteForByte | unit | SES-a, SES-b, SES-e, OUT-c, SES2-a | PASS |
| ST-004 | V-004 | SessionTests.Statistics_AreReportedAsLibpcapGivesThem_OrNullWhenUnavailable | unit | SES-c | PASS |
| ST-004 | V-004 | SessionTests.Capture_NeverClaimsMoreThanTheSelectedInterface | unit | SES-a, SES-b | PASS |
| ST-004 | V-004 | SessionTests.UnsupportedLinkType_IsRecordedAndEveryFrameStillCounted | unit | SES-d | PASS |
| ST-008 | V-008 | SessionTests.Cancellation_StopsTheCaptureAndStillWritesTheSessionRecord | unit | RUN-c, SES-h | PASS |
| ST-008 | V-008 | SessionTests.Cancellation_WakesABlockedReadAtOnce | unit | WAKE-a, WAKE-c | PASS |
| ST-008 | V-008 | SessionTests.PermissionDenied_IsRecordedAsAFixedCode | unit | SES-f, SES-g | PASS |
| ST-008 | V-008 | SessionTests.ReadError_StopsTheCaptureWithReadFailed | unit | RUN-d | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.RootWithoutSudo_IsRefusedBeforeOpeningAnything | unit | PRIVS-c, PRIVS-d | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.Drop_SetsGroupsThenGidThenUid_AndChecksRootCannotBeRegained | unit | PRIVS-a, PRIVS-b | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.Capture_GivesUpRootAfterOpeningAndBeforeReadingOrWritingAnything | unit | PRIVS-f | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.FailedDrop_StopsWithNothingWritten | unit | SES-h, PRIVS-e | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.NotRoot_CapturesWithoutTryingToChangeAccount | unit | PRIVS-g | PASS |
| ST-008 | V-008 | CapturePrivilegeTests.KeygenAndPrune_RefuseToRunAsRoot | unit | ROOT-a | PASS |
| ST-007 | V-007 | CapturePrivacyTests.CaptureOutputs_NeverContainPayloadsAddressesOrMacs | unit | LEAK-a, ARP-a | PASS |
| ST-007 | V-007 | CapturePrivacyTests.LibpcapErrorText_IsNeverShownOrWritten | unit | CAP-e, ERR-a | PASS |
| ST-007 | V-007 | CapturePrivacyTests.TraceFiles_AreOwnerOnlyAndNeverOverwritten | unit | FILE-a, FILE-b | PASS |
| ST-013 | V-013 | CapturePrivacyTests.TraceDirectory_ThatOthersCanUse_IsRefused | unit | FILE-c | PASS |
| ST-007 | V-007 | CapturePrivacyTests.KeyGen_WritesThirtyTwoRandomOwnerOnlyBytes_AndNeverReplacesAKey | unit | KEY-c, KEY-d | PASS |
| ST-007 | V-007 | CapturePrivacyTests.KeyLoad_RefusesSharedShortMissingOrOversizedKeys | unit | KEY-a, KEY-b | PASS |
| ST-007 | V-007 | CapturePrivacyTests.FileErrors_StopWithAFixedMessageThatNamesNoPath | unit | FILEERR-a | PASS |
| ST-008 | V-008 | LimitsTests.OutputCap_DefaultsToTenMillionBytes_WithAOneBillionByteCap | unit | OUT-c, OUT-d | PASS |
| ST-008 | V-008 | LimitsTests.Cli_ReadsAndChecksTheOutputCap | unit | OUT-d, OUT-e | PASS |
| ST-008 | V-008 | LimitsTests.Capture_StopsBeforeALineWouldCrossTheOutputCap | unit | OUT-a, OUT-b, OUT-f | PASS |
| ST-008 | V-008 | LimitsTests.MillionFrameCapture_KeepsMemoryFlatAndIsByteForByteReproducible | unit | SOAK-a, SOAK-b | PASS |
| ST-013 | V-013 | RetentionTests.Prune_DeletesOwnCapturesOlderThanSevenDaysAndKeepsTheRest | unit | RET-a, RET-b | PASS |
| ST-013 | V-013 | RetentionTests.Prune_NeverTouchesOtherNamesSubfoldersOrLinks | unit | RET-c, RET-d, RET-e | PASS |
| ST-013 | V-013 | RetentionTests.Prune_RefusesALinkedSharedOrMissingTraceDirectory | unit | RET-f, RET-g | PASS |
| ST-013 | V-013 | RetentionTests.Capture_DeletesExpiredCapturesFirstAndRecordsHowMany | unit | RET-h | PASS |
| ST-013 | V-013 | RetentionTests.CliPrune_ReportsWhatItDeleted | unit | RET-i | PASS |
| ST-008 | V-008 | RetentionTests.Prune_WhenADeleteFails_StopsWithAFixedMessageThatNamesNoPath | unit | PRUNEERR-a, PRUNEERR-b | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.Forward_MatchesExhaustiveExactEnumeration | unit | HMM-001-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.Viterbi_MatchesTheWikipediaWorkedExample | unit | HMM-003-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.Viterbi_MatchesExhaustiveSearchOn729Paths | unit | HMM-003-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.OneBaumWelchUpdate_MatchesExhaustiveExactEnumeration | unit | HMM-001-a, HMM-002-a, HMM-006-a, HMM-007-a, HMM-009-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.BaumWelch_LogLikelihoodNeverDecreases | unit | HMM-002-a, HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.SameSeed_GivesBitIdenticalModels_AndTraining | unit | HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.DifferentSeeds_GiveDifferentModels | unit | HMM-X-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.RowsSumToOne_AfterEveryIteration | unit | HMM-002-a, HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.StateWithNoExpectedVisits_KeepsItsRows_InsteadOfDividingByZero | unit | HMM-001-a, HMM-002-a, HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.TenThousandSymbols_ScoreWithoutUnderflowOrNaN | unit | HMM-002-a, HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.Defaults_Are5StatesAnd512Symbols_AndBothAreConfigurable | unit | HMM-008-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.ImpossibleSequence_HasLogLikelihoodNegativeInfinity_NotNaN | unit | HMM-001-a | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.InvalidObservations_AreRejected | unit | HMM-X-b | PASS |
| ST-011 | V-011 | HiddenMarkovModelTests.InvalidParameters_AreRejected | unit | HMM-010-a, HMM-010-b | PASS |
| ST-011 | V-011 | ConditionalLikelihoodTests.Steps_SumToTheLogLikelihood_AndMatchTheExactFixture | unit | HMM-001-a, HMM-007-a, HMM-012-b | PASS |
| ST-011 | V-011 | ConditionalLikelihoodTests.FirstStep_IsTheMarginalProbabilityOfTheFirstSymbol | unit | HMM-001-a | PASS |
| ST-011 | V-011 | ConditionalLikelihoodTests.ContinuingFromTheFilteredState_GivesTheSameStepsAsTheWholeSequence | unit | HMM-001-a, HMM-006-a, HMM-007-a, HMM-012-a, HMM-012-b | PASS |
| ST-011 | V-011 | ConditionalLikelihoodTests.FilteredState_IsADistribution_AndRejectsImpossibleSequences | unit | HMM-001-a, HMM-007-a, HMM-008-a, HMM-012-b | PASS |
| ST-011 | V-011 | ConditionalLikelihoodTests.ViterbiFromAFilteredState_StartsFromOneTransitionOnward | unit | HMM-003-a, HMM-012-a | PASS |
| ST-011 | V-011 | HmmModelFileTests.Write_MatchesTheDocumentedBytes | unit | HMM-X-c | PASS |
| ST-011 | V-011 | HmmModelFileTests.Read_TheDocumentedBytes_GivesTheDocumentedModel | unit | HMM-X-d | PASS |
| ST-011 | V-011 | HmmModelFileTests.RoundTrip_IsBitExact_ForAwkwardDoubles | unit | HMM-005-a | PASS |
| ST-011 | V-011 | HmmModelFileTests.Read_RejectsFilesThatDontFollowTheFormat | unit | HMM-010-b, HMM-011-a | PASS |
| ST-011 | V-011 | HmmModelFileTests.RoundTrip_IsBitExact_ForATrained5x512Model | unit | HMM-005-a, HMM-006-a, HMM-007-a | PASS |
| ST-011 | V-011 | SplitMix64Tests.Outputs_MatchThePublishedReference | unit | HMM-004-a | PASS |
| ST-011 | V-011 | SplitMix64Tests.UnitInterval_IsTopBitsPlusOneTimes2ToTheMinus53 | unit | HMM-X-e | PASS |
| ST-011 | V-011 | SymbolTests.SymbolContract_MapsAll288CombinationsToDistinctSymbols0To287 | unit | SYM-a, SYM-b, ARP-g | PASS |
| ST-011 | V-011 | SymbolTests.SymbolContract_KnownAnswers | unit | SYM-a, SYM-b, ARP-g | PASS |
| ST-011 | V-011 | SymbolTests.LengthBins_HaveTheDocumentedBoundaries | unit | SYM-c, SYM-d | PASS |
| ST-011 | V-011 | SymbolTests.Encode_WithoutWireLength_IsNull_AndUnknownValuesAreRejectedWithoutEcho | unit | SYM-e, SYM-j | PASS |
| ST-011 | V-011 | SymbolTests.Split_StartsANewSequenceAtANewCaptureAndAfterMoreThan60Seconds | unit | SYM-e, SYM-f, SYM-g | PASS |
| ST-011 | V-011 | SymbolTests.Split_StartsANewSequence300SecondsAfterItsFirstSymbol | unit | WIN-a, WIN-b, WIN-c | PASS |
| ST-011 | V-011 | SymbolTests.Serialize_GivesTheDocumentedLine | unit | SYM-h | PASS |
| ST-011 | V-011 | SymbolTests.Hmm_TrainsOnContractSequences | unit | SYM-i | PASS |
| ST-013 | V-013 | SymbolTests.CliSymbols_WritesAnOwnerOnlyFileOnce_AndRetentionDeletesIt | unit | SYM-e, SYM-h, SYM-m, RET-j | PASS |
| ST-007 | V-007 | SymbolTests.CliSymbols_RejectsABadCaptureIdOrLine_WithoutEchoAndWithoutWriting | unit | SYM-k, SYM-l | PASS |
| ST-008 | V-008 | SymbolTests.CliSymbols_RefusesToRunAsRootOrInASharedDirectory | unit | SYM-n, ROOT-b | PASS |
| ST-014 | V-014 | ModelTests.Floor_HasTheDocumentedValues_AndKeepsEveryRowADistribution | unit | MOD-a, MOD-b | PASS |
| ST-014 | V-014 | ModelTests.Train_MakesUnseenSymbolsPossible_AndIsDeterministic | unit | MOD-a, MOD-b | PASS |
| ST-014 | V-014 | ModelTests.SymbolLines_RoundTrip_AndBadLinesAreRejectedWithoutEcho | unit | SYMR-a, SYMR-b, SYMR-c, SYMR-d, WIN-d | PASS |
| ST-014 | V-014 | ModelTests.CliTrain_WritesAnOwnerOnlyModelOnce_HonoursUntil_AndRetentionKeepsTheModel | unit | TRAIN-a, TRAIN-b | PASS |
| ST-014 | V-014 | ModelTests.CliTrain_IterationsOption_SetsTheLimit_AndRejectsBadValues | unit | ITER-a, ITER-b, ITER-c, ITER-d | PASS |
| ST-015 | V-015 | ModelTests.AverageLogLikelihood_IsTheLogLikelihoodPerSymbol | unit | MOD-c, MOD-f | PASS |
| ST-015 | V-015 | ModelTests.CliScore_PrintsOnlyCountsAndScores | unit | SCORE-c | PASS |
| ST-015 | V-015 | ModelTests.CliScore_RejectsABadModelCaptureOrLine_WithoutEcho | unit | SYMR-d, SCORE-a, SCORE-b | PASS |
| ST-016 | V-016 | ModelTests.Probes_AreTheDocumentedFixedSequences | unit | MOD-d, MOD-e | PASS |
| ST-016 | V-016 | ModelTests.HeldOutTypicalSequences_ScoreAboveEveryProbe | unit | MOD-f | PASS |
| ST-008 | V-008 | ModelTests.CliTrainAndScore_RefuseToRunAsRoot | unit | ROOT-c | PASS |
| ST-005 | V-005 | AddressRefreshTests.Capture_RecognisesAnAddressGainedDuringTheCapture_AfterTenSeconds | unit | ADDR-a, ADDR-b, ADDR-c | PASS |
| ST-005 | V-005 | AddressRefreshTests.Capture_KeepsAnAddressTheInterfaceNoLongerHas | unit | ADDR-a, ADDR-d | PASS |
| ST-005 | V-005 | AddressRefreshTests.Capture_GoesOnWithTheAddressesItHas_WhenTheyCannotBeReadAgain | unit | ADDR-a, ADDR-e | PASS |
| ST-005 | V-005 | AddressRefreshTests.Capture_DoesNotTakeAnotherInterfacesAddressAsItsOwn | unit | ADDR-a, ADDR-f | PASS |
| ST-005 | V-005 | HeaderParserTests.Arp_ReadsSenderAndTarget_OnEveryLinkTypeThatCarriesIt | unit | ARP-a, ARP-b | PASS |
| ST-005 | V-005 | HeaderParserTests.DamagedArp_IsCountedAndGivesNoAddresses | unit | ARP-a, ARP-c, ARP-d | PASS |

## Requirement status

| Requirement | Status | Why |
|---|---|---|
| ST-001 | PASS | Environment probe on win10dev, accepted by the owner 2026-12-12 (docs/findings/2026-12-12-ST-001-environment-probe.md, PR #2). BANK-MONITOR (added in README revision 0.10): environment probe run by Claude on the machine, 2026-12-16 (docs/findings/2026-12-16-ST-001-bank-monitor-environment-probe.md); Kubuntu 26.04.1, kernel 7.0.0-48, .NET SDK 10.0.405, libpcap 1.10.6. |
| ST-005 | PASS | Unit tests on synthetic frames, 2026-12-12: clean Release build, 34 of 34 tests passed, and each ST-005 test seen failing under its breaks (break-run.json). Says nothing about what a real WSL2 interface can see. Raw IP was matched as 101, the savefile number, while a live handle reports DLT_RAW 12 (ST-009 review D1, 2026-12-13); fixed in README revision 0.5 and re-tested with break LT-b. No raw-IP interface has been captured live on win10dev. ARP (README 0.13, proposed): sender and target read, damaged ARP counted without addresses; breaks ARP-a to ARP-g, all seen failing in the clean run from 1a81543 on BANK-MONITOR, 2026-12-20 (break-run.json). ARP in a live capture on BANK-MONITOR: PASS for 30 s, 2026-12-20 (9 ARP frames; finding 2026-12-20-M1-04). |
| ST-006 | PASS | As above, for the JSONL schema, ordering, unknowns and round trip. Own addresses gained during a capture (defect of finding 2026-12-19-M5-03) are recognised after at most about 10 s: four tests, seen failing before the fix, and breaks ADDR-a to ADDR-f, all seen failing in the clean run from ece3ab3 on BANK-MONITOR, 2026-12-19 (break-run.json). Live, with a real address change during a capture: PASS, 2026-12-21 (router reset; recognised after about 7 s; finding 2026-12-24-M5-04). Schema version 2 (README 0.13, proposed): ARP in the golden fixture; all 182 breaks seen failing in the clean run from 1a81543, 2026-12-20. |
| ST-002 | PASS | Unit tests and breaks (clean commit, Claude's cloud workspace) and live V-002 on win10dev, 2026-12-12: real interface list, `any` refused (docs/findings/2026-12-12-M1-01-live-capture-checks.md). Milestone acceptance is the owner's call. |
| ST-003 | PASS | Unit tests and breaks (clean commit 3ec0a91) and live V-003 on win10dev: limits honored, promiscuous off; the duration overrun found at a169039 is fixed and a quiet 10 s capture ended at 10.05 s on d27c291 (finding 2026-12-12-M1-01). Milestone acceptance is the owner's call. |
| ST-004 | PASS | Unit part PASS (tests and breaks). Live on win10dev: WSL's own HTTPS traffic seen (22 TCP, finding 2026-12-12-M1-01); five Windows-host HTTPS requests during a 30 s capture gave no TCP (docs/findings/2026-12-13-ST-004-windows-host-check.md); session records report libpcap counters as given and say `selected-interface-only`. Holds for WSL NAT on Windows 10. BANK-MONITOR, native wired Ethernet, 2026-12-16 (owner-run 30 s capture, finding 2026-12-16-M1-02): own TCP plus 15 frames of unknown direction (non-IP, ICMPv6, one UDP), consistent with others' broadcast and multicast; no unicast between other machines. On the new network (README 0.12, BANK-VAULT behind BANK-GATE), an owner-run 30 s capture on 2026-12-19 agreed: own traffic, 6 non-IP and 2 ICMPv6 frames of others or unknown, no TCP between other devices (finding 2026-12-19-M1-03). |
| ST-007 | NOT RUN | Parser, JSONL and now the capture path (key file, owner-only files, no libpcap error text, no addresses in the interface list or session record) pass their unit tests and breaks. Not yet run live on win10dev. |
| ST-008 | PASS | Live on win10dev (M1): permission failure, giving up root and Ctrl+C PASS. M3 unit tests and breaks: output cap, 1,000,000-frame soak with flat memory, keygen/prune refuse root, fixed message on file errors. Live (M3): output cap stopped a capture at 1,925 of 2,000 bytes; `sudo prune` refused (docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md). |
| ST-013 | PASS | M3 unit tests and breaks: 7-day boundary, own names only, no links, no subfolders, no shared or linked directory. Live (M3): `prune` ran as the owner (0 deleted, 11 kept) and refused root; no file was old enough, so live deletion has not been seen yet (docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md). Live deletion, BANK-MONITOR, 2026-12-27 to 2027-01-01 (finding 2027-01-01-M5-05): 81 files of 27 expired captures deleted by 19 captures, each exactly the captures more than 7 days old; the model file kept. |
| ST-012 | PASS | Independent code review by a separate Claude agent, 2026-12-12 (docs/findings/2026-12-12-ST-012-runtime-review.md): no packages, network, telemetry, injection or system changes at runtime. Its one concern (keygen/prune under sudo) is fixed and tested. |
| ST-010 | PASS | Clean build and full test run, `dotnet test SecretTrace.slnx -c Release`, 2026-12-12; golden fixture reproduced byte for byte; matrix checked by VerificationTests. Milestone acceptance is still the owner's call. |
| ST-009 | PASS | Owner-run probes and checks on win10dev (findings 2026-12-12-ST-001, 2026-12-12-M1-01, 2026-12-13-M3-01) and an independent review by a fresh Claude session the owner started, which chose its own questions (docs/findings/2026-12-13-ST-009-independent-review.md, merged as PR #9). The owner accepted ST-009 as PASS on 2026-12-13 (recorded in that finding's approval line). |
| ST-011 | PASS | M4 (2026-12-13): symbol contract version 1, the 60 s sequence split, the `symbols` command and the HMM core copied from SecretModel, with SecretModel's golden tests. Unit tests pass and every break was seen failing in the clean run from commit d4bfd64 (break-run.json). V-011 is a unit check on synthetic data; on win10dev (main 6bd47cd) 136 of 136 tests passed and `symbols` turned baseline capture 1 into 1 sequence of 615 symbols (docs/findings/2026-12-13-M4-01-symbols-on-baseline-1.md). README 0.11 (proposed 2026-12-18): symbol contract version 2, sequences of less than 300 s; its test failed before the change and passes after, and breaks WIN-a to WIN-d were each seen failing; all 169 breaks seen failing in the clean run from 5825f38 on kubuntu-laptop, 2026-12-18 (break-run.json). Version 2 run on BANK-MONITOR 2026-12-19 (main dd4bc3e): 148 of 148 tests; 12 sequences from each of 12 one-hour captures (finding 2026-12-19-M5-03). README 0.13 (proposed): symbol contract version 3, 288 symbols with ARP; unit tests pass and all 182 breaks were seen failing in the clean run from 1a81543, 2026-12-20. Version 3 `symbols` on a real capture: 215 symbols from 215 observations, 2026-12-20 (finding 2026-12-20-M1-04); `train` and `score` on real version 3 symbols: 25 hours, 2026-12-24 (finding 2026-12-24-M5-04). |
| ST-014 | PASS | M5 (2026-12-13): `secrettrace train`, emission floor and the strict symbol reader. Unit tests on synthetic data, every break seen failing in the clean run from e781b7c (break-run.json). Run on win10dev 2026-12-15 on 8 baseline hours (finding 2026-12-15-M5-01). README 0.9 (proposed 2026-12-15): `train --iterations N` (default 50, 1 to 10,000); its test failed before the change and passes after, and breaks ITER-a to ITER-d were each seen failing; all 165 breaks seen failing in the clean run from ffded74 on kubuntu-laptop, 2026-12-16 (break-run.json). `--iterations` not run on win10dev. Run on BANK-MONITOR 2026-12-18 on 8 baseline hours plus the 30 s test capture: 50 iterations did not converge, `--iterations 10000` converged at 241, and held-out scores moved by less than 0.004 (docs/findings/2026-12-18-M5-02-bank-monitor-baseline-and-convergence.md). Run on BANK-MONITOR 2026-12-19 on contract version 2 sequences (97 sequences, 77,491 symbols; finding 2026-12-19-M5-03). |
| ST-015 | PASS | M5: `secrettrace score`. Unit tests on synthetic data, every break seen failing in the clean run from e781b7c. Run on win10dev 2026-12-15 on 8 baseline hours (finding 2026-12-15-M5-01), and on BANK-MONITOR 2026-12-18 (finding 2026-12-18-M5-02). Run again on 5-minute windows 2026-12-19 (finding 2026-12-19-M5-03). |
| ST-016 | PASS | M5 unit tests and breaks on synthetic data; live on win10dev 2026-12-15: trained on 8 baseline hours, 4 held-out hours scored far above the three probes except one sequence, the only TCP in the data (docs/findings/2026-12-15-M5-01-baseline-and-first-evaluation.md). Provisional threshold only; nothing alerts. Live on BANK-MONITOR 2026-12-18 (finding 2026-12-18-M5-02): 4 held-out hours, one sequence each, scored -2.34 to -2.91 against both models; probes -9.69 to -12.39. No threshold set there (one sequence per hour). 5-minute windows on BANK-MONITOR 2026-12-19 (finding 2026-12-19-M5-03): 48 held-out windows, median -2.4329, all above the probes; the fixed rule gave a threshold of -3.6709, not recommended for use because it rests on frames given the wrong direction. New network with ARP, BANK-MONITOR 2026-12-24 (finding 2026-12-24-M5-04): trained on 15 hours, 120 windows of 10 test hours, median -3.4003; fixed rule gave -3.7659, stable within 0.07 when one hour is left out; probes -10.5 to -12.6. |
