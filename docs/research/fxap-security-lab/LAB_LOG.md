# FXAP Security Lab Log

## 2026-10-07 - Lab created

Classification: SIDE RESEARCH

Initial findings recorded: container/metadata exposure, unique tested nonce candidates, no simple static known-plaintext break, valid RSC7 version-165 open baseline, exact decompressed page-size match, and CodeX/CodeWalker oracle plan.

## 2026-10-07 - V1 source implemented

Implemented tools/CTB-FXAP-Lab/ with:

- FXAP parser and entropy/block diagnostics;
- known-plaintext bounded XOR/pattern probe;
- RSC7 header/DEFLATE/page-size structural oracle;
- optional CodeX semantic oracle adapter;
- FXAP nonce directory scanner;
- complete deterministic 18-file mutation generator;
- JSON/Markdown reports;
- synthetic self-test;
- repository verification gate script.

Status remains SOURCE IMPLEMENTED / OWNER BUILD GATE PENDING because the current assistant execution environment has no pinned .NET/Windows CodeX build environment.

No Creature Bridge scientific checkpoint or production gate changed.
