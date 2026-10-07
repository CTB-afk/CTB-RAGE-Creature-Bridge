# FXAP Security Lab Log

## 2026-10-07 — Lab created

Classification: `SIDE RESEARCH`

Established a dedicated section for authorized CTB asset-protection research.

Initial recorded findings:

- outer 7z layer can be inspected independently of protected YDR confidentiality;
- FXAP framing was isolated from the archive layer;
- protected samples show unique 12-byte nonce/IV candidates in the tested set;
- no static fixed/repeating XOR or simple repeated-block break was found;
- exact open/protected YDR pair acquired;
- open YDR validated as RSC7 version 165;
- decompressed open resource size equals the RSC7 virtual+physical page contract;
- CodeX identified as the primary structural RSC7/YDR oracle;
- CodeWalker retained as the independent second oracle;
- mutation testing remains the next runtime evidence step.

No Creature Bridge scientific checkpoint or production gate was changed.
