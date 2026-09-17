# v0.6.6-alpha source checkpoint

This folder tracks the current working source checkpoint that follows the verified v0.6.5-alpha runtime build.

Status: **pending local CodeX compile + deer preflight validation**.

The canonical build kit is `CTB-CreatureBridge-EngineBuild-v0.6.6-alpha.zip`.

Because the connected GitHub write path only accepts text directly, the ZIP is stored here as numbered Base64 parts. Reconstruct on Windows PowerShell with:

```powershell
Get-Content .\CTB-CreatureBridge-EngineBuild-v0.6.6-alpha.zip.b64.part* |
  Set-Content -NoNewline .\snapshot.b64
[IO.File]::WriteAllBytes(
  '.\CTB-CreatureBridge-EngineBuild-v0.6.6-alpha.zip',
  [Convert]::FromBase64String((Get-Content '.\snapshot.b64' -Raw))
)
```

Expected SHA-256:

`a9d22d891a3e67c9fdaf9989ab16c63b67939aa0f642b53b77c5f7d32dbd6def`

The build kit contains the full CreatureBridge overlay source, EngineHost source, build helper and milestone/hotfix notes for the current checkpoint.

Do not mark v0.6.6 as verified until it builds against the owner's local CodeX tree and the deer weight-preflight is rerun successfully.
