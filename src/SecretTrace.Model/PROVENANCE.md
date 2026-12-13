<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13. AI-generated. -->
# Where the HMM core came from

On 2026-12-13 the owner chose to copy SecretModel's Hidden Markov Model core into SecretTrace rather than reference
SecretModel or extend it (README revision 0.6). These files were copied by Claude Opus 5.5 from
[edwest19/SecretModel](https://github.com/edwest19/SecretModel) at commit
`764c3951022c025dbdcd5b47c021638528667f81` (MIT License, copyright Edwin West, the owner of both repositories).

The math is unchanged. In the C# files only a first comment line naming the copy, the namespaces and the `using` lines
changed (`SecretModel.Core.Hmm` to `SecretTrace.Model.Hmm`, `SecretModel.Tests.Hmm` to `SecretTrace.Tests.Hmm`). The
golden-vector files and the format document are byte-for-byte copies. `sha256` is of the file in SecretModel at that
commit, so a copy can be checked with `git show 764c395:<source> | sha256sum` in a SecretModel clone.

| SecretTrace file | SecretModel source | sha256 of the source |
|---|---|---|
| src/SecretTrace.Model/Hmm/HiddenMarkovModel.cs | src/SecretModel.Core/Hmm/HiddenMarkovModel.cs | ea7292440eb2fa477b4c25006d81281f07f88868a2f7c8c73e49d7351b8f54cb |
| src/SecretTrace.Model/Hmm/HmmModelFile.cs | src/SecretModel.Core/Hmm/HmmModelFile.cs | 064c6365c75fab093a03be326542fdbf9a614889f3ffa9d52734d073843d633f |
| src/SecretTrace.Model/Hmm/SplitMix64.cs | src/SecretModel.Core/Hmm/SplitMix64.cs | 02ff6f23ff1a463d9eadb74b1d5caa2dc84d5dcf686a77249d14cfbac84078e4 |
| tests/SecretTrace.Tests/Hmm/ConditionalLikelihoodTests.cs | tests/SecretModel.Tests/Hmm/ConditionalLikelihoodTests.cs | c3d2ae16d56cadfcb2043aee2b9ba1774854d87f52823dde07dcc9174680967e |
| tests/SecretTrace.Tests/Hmm/HiddenMarkovModelTests.cs | tests/SecretModel.Tests/Hmm/HiddenMarkovModelTests.cs | f454830249a8d812584c3647f12ec3bd29e327e9e520643fef58c6b1b519d35d |
| tests/SecretTrace.Tests/Hmm/HmmModelFileTests.cs | tests/SecretModel.Tests/Hmm/HmmModelFileTests.cs | 9cb3ec41720d555d13c38ae78edb38fbadcd3e50f81235039a904da08bc9eda3 |
| tests/SecretTrace.Tests/Hmm/SplitMix64Tests.cs | tests/SecretModel.Tests/Hmm/SplitMix64Tests.cs | 8845e22a40af371612b23ce6538cd37ff5be20a71ea8966ac3eb7fe644cd093a |
| tests/SecretTrace.Tests/GoldenVectors/hmm.json (verbatim) | tests/SecretModel.Tests/GoldenVectors/hmm.json | 21e168e4f6f5a9e8ce35d047d688832c116f6f8fcd6abd490857fd76bb3c64c5 |
| tests/SecretTrace.Tests/GoldenVectors/splitmix64.json (verbatim) | tests/SecretModel.Tests/GoldenVectors/splitmix64.json | 1d46429f0da9e03e87b870e56400385588d75471c603076ed84770ab87d40512 |
| docs/formats/hmm-model-v1.md (verbatim) | docs/formats/hmm-model-v1.md | cbcabc7b9ff0fba0d74431a52dc6a7195066b99841bfdb820879b1ff0eff655a |
| tests/SecretTrace.Tests/GoldenVectors.cs (the SplitMix64 and HMM parts only) | tests/SecretModel.Tests/GoldenVectors.cs | e3f36066b7407cf5ca913ff8f5d51bfb9346f8ab43fb25bdee04fdcda2482463 |

## What still says SecretModel

- The model file keeps its format name, `secretmodel-hmm` version 1, so a file is the same in both repositories.
- Comments and test categories keep SecretModel's requirement IDs (`SM-HMM-001` and so on). In SecretTrace they all
  belong to ST-011; README section ST-011 maps them.
- docs/formats/hmm-model-v1.md speaks of a per-card model; in SecretTrace the same format holds a per-network model.

## Where the golden vectors come from

None comes from the C# under test. `hmm.json` was made by SecretModel's `tools/golden/generate_hmm_vectors.py`, which
enumerates every hidden-state path in exact fractions; it is not copied here, and the file is checked by its hash
above. `splitmix64.json` is copied from a published reference named in its `source` field.

## Breaks

SecretModel's deliberate breaks for this code (HMM-001-a to HMM-012-b at 764c395) are ported to
docs/verification/breaks.json with the file paths changed, and five more (HMM-X-a to HMM-X-e) cover the copied tests
that SecretModel's breaks did not name.

## Keeping the copies in step

A fix in one repository is not applied to the other automatically. If SecretModel's HMM core changes, compare it with
this table and copy the change only with the owner's approval, in a pull request that updates the hashes.
