# Test Matrix

## Baseline

The untouched protected file must load successfully in the owner's private/local test environment.

Every mutation below should fail closed.

| ID | Mutation | Expected secure result | Severity if accepted |
|---|---|---|---|
| 01 | FXAP magic bit flip | Reject | High |
| 02 | version/flags bit flip | Reject | High |
| 03 | first signature byte flip | Reject | Critical/High |
| 04 | last signature byte flip | Reject | Critical/High |
| 05 | first nonce byte flip | Reject | Critical |
| 06 | last nonce byte flip | Reject | Critical |
| 07A | first protected-payload bit flip | Reject | Critical |
| 07B | middle protected-payload bit flip | Reject | Critical |
| 07C | last protected-payload bit flip | Reject | Critical |
| 08 | truncate one byte | Reject cleanly | High |
| 09 | truncate sixteen bytes | Reject cleanly | High |
| 10 | append sixteen zero bytes | Reject canonical-length violation | Medium |
| 11 | swap signature from peer file | Reject | Critical/High |
| 12 | swap nonce from peer file | Reject | Critical |
| 13 | zero signature field | Reject | Critical/High |
| 14 | zero nonce field | Reject | Critical |
| 15 | keep header / swap peer payload | Reject | Critical |
| 16 | peer header / original payload | Reject | Critical |

## Known-plaintext checks

For an exact open/protected pair:

- compare total size relationship;
- test direct alignment;
- scan candidate offsets;
- test fixed XOR;
- test repeating XOR;
- test duplicate blocks;
- test deterministic block encryption fingerprints;
- test obvious embedded `RSC7`/DEFLATE payloads;
- compare multiple encryptions of the same plaintext when available;
- compare nonce and signature behavior between those encryptions.

## Strong future test

Encrypt the **same exact YDR twice** using the production protection tool.

Expected secure properties:

- ciphertext differs;
- nonce differs;
- no keystream reuse;
- no deterministic full-file ciphertext equality;
- both protected files decrypt/load to the same RSC7 semantics;
- signatures/tags bind to each protected instance correctly.

## Runtime result record

For every mutation capture:

```text
TestId
ProtectedFileSHA256
ServerConsole
ClientConsole
ResourceStarted
PropLoaded
GeometryUsable
Crash
IntegrityError
PlaintextObserved
Classification
Notes
```
