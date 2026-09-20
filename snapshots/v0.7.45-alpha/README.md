# v0.7.45-alpha — compact research output

Status: SOURCE READY / OWNER BUILD RETEST PENDING

Purpose: stop Golden Deer research output from growing into many loose files.

Default result after a successful preflight:
- main CTB-deer-weight-preflight.json;
- actual candidate YDR assets;
- one *.research-bundle.zip containing research diagnostics.

The research bundle is overwritten each run and loose diagnostics are deleted after successful packaging.

Set CTB_KEEP_LOOSE_DIAGNOSTICS=1 to preserve loose diagnostics too.

Solver behavior is unchanged from v0.7.44.
ReadyForRsc7Bake remains NO.

ZIP SHA-256:
`45db0d3d83726058fcd656c193ff447dcd085eb6a046872d5f98bf646e602d79`

Patch SHA-256:
`76a557d84b6e2d9d4e228bd9f956160c311fdee1f713898e02f10804ee710640`
