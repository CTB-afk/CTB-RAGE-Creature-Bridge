# Lab Architecture

## Pipeline

```text
Authorized sample
      |
      v
Container / manifest inventory
      |
      v
FXAP framing probe
      |
      +--> entropy / block tests
      +--> nonce uniqueness
      +--> signature-shape analysis
      +--> metadata leakage
      +--> known-plaintext correlation
      |
      v
Mutation engine
      |
      v
Local protected-resource runtime
      |
      v
Candidate plaintext capture/fixture
      |
      v
RSC7 Oracle
      |
      +--> structural checks
      +--> CodeX validation
      +--> CodeWalker validation
      |
      v
PASS / FAIL / INVALID classification
      |
      v
Hardening actions
```

## Planned tool modules

The future `tools/CTB-FXAP-Lab/` implementation should remain modular:

```text
FxapParser
CryptoProbe
KnownPlaintextLab
MutationEngine
NonceAudit
SignatureAudit
MetadataLeakAudit
Rsc7Oracle
CodeXValidator
CodeWalkerValidator
YdrSemanticDiff
ReportWriter
```

## Classification

### BREAK_CONFIRMED

Only when recovered bytes are accepted by the RSC7 oracle and independently parse as the expected resource.

### INTEGRITY_BROKEN

Modified protected bytes are accepted or usable while they should be authenticated/rejected.

### METADATA_LEAK

Protected content remains confidential, but names, sizes, manifests, tool metadata, or other nonessential information is exposed.

### STATIC_RESISTANT

No practical static recovery is found from the supplied package and known plaintext.

### INVALID

The test apparatus is insufficient, ambiguous, crashed, or did not prove the expected preconditions.

## Design rule

Do not call a result a decryption break because a candidate merely starts with `RSC7`.

A real break requires semantic resource validation.
