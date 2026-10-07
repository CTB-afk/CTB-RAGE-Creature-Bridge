# Owner-Only FXAP Samples

This directory is the fixed local input location for the CTB FXAP Security Lab.

The raw YDR samples are intentionally ignored by Git so private/open/protected map bytes do not become permanent repository history.

Expected local files:

```text
prop_cto_bonna_OPEN.ydr
prop_cto_bonna_FXAP.ydr
prop_cto_edgymint_FXAP.ydr
.local-manifest.json
```

Import automatically:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\import-fxap-owner-samples.ps1
```

The importer:

- reuses valid files already present here;
- searches common local locations for exact YDR names;
- distinguishes OPEN vs FXAP by file magic;
- can extract `urban_prop_cto.7z` when 7-Zip is available;
- can import `CTB_FXAP_OWNER_SAMPLES.zip` with built-in PowerShell ZIP support;
- writes a local hash/size manifest.

After import, the normal command:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX
```

automatically uses these three repo-local samples.
