# CTB-FXAP-Lab

Status: **DESIGN SCAFFOLD / NO PRODUCTION TOOLING COMMITTED YET**

This directory is reserved for CTB-owned tooling that supports the side research documented in:

`docs/research/fxap-security-lab/`

Planned components:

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

Implementation rules:

- deterministic inputs and outputs;
- fail closed on malformed data;
- never embed production secrets;
- keep private sample paths configurable and local;
- emit machine-readable reports;
- separate format inference from cryptographic claims;
- require the RSC7 oracle before calling any candidate a confirmed plaintext recovery;
- preserve the main Creature Bridge checkpoint state unchanged.
