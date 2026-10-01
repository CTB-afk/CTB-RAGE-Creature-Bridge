[CmdletBinding()]
param(
    [string]$RepoRoot,
    [string]$OfflineJson,
    [string]$SeedBoneMapJson,
    [string]$YcdDirectory,
    [string]$ServerDataRoot = 'F:\CTB-RedM-Lab\server-data',
    [switch]$NoDeploy
)

$ErrorActionPreference = 'Stop'

$scriptPath = $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($scriptPath)) { throw 'Cannot resolve this preparation script path.' }
$scriptDir = Split-Path -Parent $scriptPath
if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
    $RepoRoot = (Resolve-Path (Join-Path $scriptDir '..')).Path
}
else {
    $RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path
}

$ExpectedKitSha = 'ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79'
$PartNames = @(
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part00',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part01',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part02',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part03',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part04',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part05'
)

function Reconstruct-RuntimeKit {
    param([string]$PartsRoot,[string]$KitZip)

    $base64 = New-Object System.Text.StringBuilder
    foreach ($name in $PartNames) {
        $part = Join-Path $PartsRoot $name
        if (-not (Test-Path -LiteralPath $part -PathType Leaf)) { throw "Runtime kit part missing: $part" }
        [void]$base64.Append((Get-Content -LiteralPath $part -Raw).Trim())
    }

    try {
        $bytes = [Convert]::FromBase64String($base64.ToString())
    }
    catch {
        throw "Runtime kit base64 decode failed: $($_.Exception.Message)"
    }

    [System.IO.File]::WriteAllBytes($KitZip, $bytes)
}

$ExpectedCompatFxManifestSha = '1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c'
$ExpectedCompatRuntimeFingerprint = '8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31'

function Apply-RedMManifestCompatibility {
    param([string]$ResourceRoot)

    $fxPath = Join-Path $ResourceRoot 'fxmanifest.lua'
    if (-not (Test-Path -LiteralPath $fxPath -PathType Leaf)) { throw "fxmanifest.lua missing: $fxPath" }

    $warning = "rdr3_warning 'I acknowledge that this is a prerelease build of RedM, and I am aware my resources *will* become incompatible once RedM ships.'"
    $fx = [System.IO.File]::ReadAllText($fxPath)

    if (-not $fx.Contains($warning)) {
        $gameLine = "game 'rdr3'`n"
        if (-not $fx.Contains($gameLine)) { throw "Cannot apply RedM manifest compatibility: game 'rdr3' LF line not found." }
        $fx = $fx.Replace($gameLine, $gameLine + "`n" + $warning + "`n")
    }

    $fx = $fx.Replace("version '0.7.56A-runtime-r1'", "version '0.7.56A-runtime-r3-resolve-only'")
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($fxPath, $fx, $utf8NoBom)

    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $fxPath).Hash.ToLowerInvariant()
    if ($actual -ne $ExpectedCompatFxManifestSha) {
        throw "RedM compatibility fxmanifest SHA mismatch: $actual"
    }

    Write-Host "[PASS] RedM manifest compatibility applied: rdr3_warning present."
    Write-Host "[CTB] Compatibility fxmanifest SHA256: $actual"
}


$ExpectedOriginalClientSha = 'd2a153377ddf3ba5948d5b5aa9a584bcb14c8ba614a2d298b063d6fd979f15dd'
$ExpectedRuntimeR3ClientSha = '152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada'

function Apply-RuntimeCrashSafeR3 {
    param([string]$ResourceRoot)

    $clientPath = Join-Path $ResourceRoot 'client\main.lua'
    if (-not (Test-Path -LiteralPath $clientPath -PathType Leaf)) { throw "client/main.lua missing: $clientPath" }

    $beforeSha = (Get-FileHash -Algorithm SHA256 -LiteralPath $clientPath).Hash.ToLowerInvariant()
    if ($beforeSha -eq $ExpectedRuntimeR3ClientSha) {
        Write-Host "[PASS] runtime-r3 crash-safe client already applied: $beforeSha"
        return
    }
    if ($beforeSha -ne $ExpectedOriginalClientSha) {
        throw "Unexpected canonical client SHA before runtime-r3 transform: $beforeSha"
    }

    $client = [System.IO.File]::ReadAllText($clientPath)

    $commandAnchor = "local COMMAND = 'ctb56a_gate34'`n"
    if (-not $client.Contains($commandAnchor)) { throw 'runtime-r3 command anchor missing.' }
    $client = $client.Replace(
        $commandAnchor,
        $commandAnchor + "local PROBE_COMMAND = 'ctb56a_gate34_probe'`n")

    $finiteAnchor = @'
local function finite(v)
    return type(v) == 'number' and v == v and v ~= math.huge and v ~= -math.huge
end
'@.Replace("`r`n","`n")
    $durationHelper = @'
local function finite(v)
    return type(v) == 'number' and v == v and v ~= math.huge and v ~= -math.huge
end

local GET_ANIM_DURATION_HASH = 0x9FFAF4940A54CC09

local function queryAnimDuration(identity)
    local ok, value = pcall(
        Citizen.InvokeNative,
        GET_ANIM_DURATION_HASH,
        identity,
        CLIP_LEAF,
        Citizen.ResultAsFloat()
    )
    if not ok then return nil, 'GET_ANIM_DURATION invocation failed: ' .. tostring(value) end
    if not finite(value) then return nil, 'GET_ANIM_DURATION returned non-finite value' end
    return value + 0.0
end
'@.Replace("`r`n","`n")
    if (-not $client.Contains($finiteAnchor)) { throw 'runtime-r3 finite helper anchor missing.' }
    $client = $client.Replace($finiteAnchor, $durationHelper)

    $captureAnchor = @'
    if not waitAnimDict(identity) then return nil, proof, identity .. ': RequestAnimDict timeout' end
    proof.Loaded = true

    ClearPedTasksImmediately(ped)
'@.Replace("`r`n","`n")
    $captureReplacement = @'
    if not waitAnimDict(identity) then return nil, proof, identity .. ': RequestAnimDict timeout' end
    proof.Loaded = true

    local duration, durationErr = queryAnimDuration(identity)
    proof.ClipDuration = duration
    proof.ClipResolved = duration ~= nil and duration > 0.0
    if not proof.ClipResolved then
        RemoveAnimDict(identity)
        return nil, proof, identity .. ': clip lookup failed before TaskPlayAnim: ' .. tostring(durationErr or duration)
    end

    ClearPedTasksImmediately(ped)
'@.Replace("`r`n","`n")
    if (-not $client.Contains($captureAnchor)) { throw 'runtime-r3 capture preflight anchor missing.' }
    $client = $client.Replace($captureAnchor, $captureReplacement)

    $startToken = 'RegisterCommand(COMMAND, function()'
    $endToken = "log(('resource ready; run F8 command: %s'):format(COMMAND))"
    $start = $client.IndexOf($startToken)
    if ($start -lt 0) { throw 'runtime-r3 command block start missing.' }
    $endStart = $client.IndexOf($endToken, $start)
    if ($endStart -lt 0) { throw 'runtime-r3 command block end missing.' }
    $end = $endStart + $endToken.Length

    $safeBottom = @'
local function runResolveOnlyProbe()
    local manifest, manifestErr = loadJson('data/runtime_manifest.json')
    if not manifest then error(manifestErr) end
    if manifest.Ready ~= true then error('runtime manifest is not staged/ready') end
    if manifest.Safety == nil or manifest.Safety.ProductionRsc7Bake ~= 'BLOCKED' or manifest.Safety.V0756B ~= 'LOCKED' then
        error('runtime manifest safety lock is invalid')
    end
    if #(manifest.Trials or {}) ~= 30 then error('expected exactly 30 runtime trials') end

    local first = manifest.Trials[1]
    local identity = first.Baseline.Identity
    local proof = {
        Format = 'CTB-V0756A-RUNTIME-RESOLVE-PROBE-v1',
        Classification = 'INVALID',
        ProbeMode = 'RESOLVE_ONLY_NO_TASK_PLAY_ANIM',
        TaskPlayAnimAttempted = false,
        RequestedIdentity = identity,
        PairedIdentity = first.Pulse.Identity,
        ClipLeaf = CLIP_LEAF,
        Loaded = false,
        ClipResolved = false,
        SourceManifestSha256 = manifest.SourceManifestSha256,
        OfflineArtifactSha256 = manifest.OfflineArtifactSha256,
        Safety = {
            ProductionRsc7Bake = 'BLOCKED',
            ReadyForRsc7Bake = false,
            V0756B = 'LOCKED',
        },
        Errors = {},
    }

    if not waitAnimDict(identity) then
        proof.Errors[#proof.Errors + 1] = identity .. ': RequestAnimDict timeout'
        submitResult(proof)
        return
    end
    proof.Loaded = true

    local duration, durationErr = queryAnimDuration(identity)
    proof.ClipDuration = duration
    proof.ClipResolved = duration ~= nil and duration > 0.0
    if proof.ClipResolved then
        proof.Classification = 'RESOLVED_NO_PLAYBACK'
        log(('SAFE PROBE: %s loaded; clip=%s duration=%.9g; TaskPlayAnim NOT attempted.'):format(identity, CLIP_LEAF, duration))
    else
        proof.Errors[#proof.Errors + 1] = identity .. ': clip lookup unresolved: ' .. tostring(durationErr or duration)
        log(('SAFE PROBE INVALID: %s loaded but clip=%s did not resolve; TaskPlayAnim NOT attempted.'):format(identity, CLIP_LEAF))
    end

    RemoveAnimDict(identity)
    submitResult(proof)
end

RegisterCommand(COMMAND, function()
    log('BLOCKED: full GATE-3/GATE-4 playback disabled after owner RedM crash evidence. Run ctb56a_gate34_probe only.')
end, false)

RegisterCommand(PROBE_COMMAND, function()
    if running then
        log('already running')
        return
    end
    running = true
    CreateThread(function()
        local ok, err = xpcall(runResolveOnlyProbe, debug.traceback)
        if not ok then
            log('RESOLVE PROBE ERROR: ' .. tostring(err))
            submitResult({
                Format = 'CTB-V0756A-RUNTIME-RESOLVE-PROBE-v1',
                Classification = 'INVALID',
                ProbeMode = 'RESOLVE_ONLY_NO_TASK_PLAY_ANIM',
                TaskPlayAnimAttempted = false,
                Errors = { tostring(err) },
                Safety = { ProductionRsc7Bake = 'BLOCKED', ReadyForRsc7Bake = false, V0756B = 'LOCKED' },
            })
        end
        running = false
    end)
end, false)

log(('runtime-r3 crash-safe mode ready; full playback BLOCKED; run F8 command: %s'):format(PROBE_COMMAND))
'@.Replace("`r`n","`n")

    $client = $client.Substring(0, $start) + $safeBottom + $client.Substring($end)

    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($clientPath, $client, $utf8NoBom)

    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $clientPath).Hash.ToLowerInvariant()
    if ($actual -ne $ExpectedRuntimeR3ClientSha) {
        throw "runtime-r3 crash-safe client SHA mismatch: $actual"
    }

    Write-Host '[PASS] runtime-r3 crash-safe client applied: full playback blocked; resolve-only probe enabled.'
    Write-Host "[CTB] runtime-r3 client SHA256: $actual"
}


$partsRoot = Join-Path $RepoRoot 'snapshots\redm-lab-v0.7.56A'
$workRoot = Join-Path $RepoRoot '.repro\v0.7.56A\redm-runtime-kit'
if (Test-Path -LiteralPath $workRoot) { Remove-Item -LiteralPath $workRoot -Recurse -Force }
New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
$kitZip = Join-Path $workRoot 'CTB-RedM-v0.7.56A-GATE34-kit.zip'

Reconstruct-RuntimeKit -PartsRoot $partsRoot -KitZip $kitZip

$actualKitSha = (Get-FileHash -Algorithm SHA256 -LiteralPath $kitZip).Hash.ToLowerInvariant()
if ($actualKitSha -ne $ExpectedKitSha) { throw "Runtime kit SHA mismatch: $actualKitSha" }

$expanded = Join-Path $workRoot 'expanded'
New-Item -ItemType Directory -Path $expanded -Force | Out-Null
Expand-Archive -LiteralPath $kitZip -DestinationPath $expanded -Force

$verify = Join-Path $expanded 'tooling\verify-runtime-source.ps1'
$inner = Join-Path $expanded 'tooling\prepare-runtime.ps1'
$resourceRoot = Join-Path $expanded 'resource'
if (-not (Test-Path -LiteralPath $verify -PathType Leaf)) { throw "Runtime verifier missing from kit: $verify" }
if (-not (Test-Path -LiteralPath $inner -PathType Leaf)) { throw "Runtime prepare tool missing from kit: $inner" }

Apply-RedMManifestCompatibility -ResourceRoot $resourceRoot
Apply-RuntimeCrashSafeR3 -ResourceRoot $resourceRoot

$innerText = [System.IO.File]::ReadAllText($inner)
$innerText = $innerText.Replace(
    "Write-Host '[CTB] RedM F8 after joining: ctb56a_gate34'",
    "Write-Host '[CTB] RedM F8 crash-safe probe: ctb56a_gate34_probe'")
[System.IO.File]::WriteAllText($inner, $innerText, (New-Object System.Text.UTF8Encoding($false)))

$verifyOutput = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $verify -RepoRoot $RepoRoot -ResourceRoot $resourceRoot 2>&1)
$verifyExit = $LASTEXITCODE
$verifyOutput | ForEach-Object { Write-Host $_ }
if ($verifyExit -ne 0) { throw "v0.7.56A runtime source gate failed with exit code $verifyExit" }
$verifyText = ($verifyOutput | Out-String)
if (-not $verifyText.Contains($ExpectedCompatRuntimeFingerprint)) {
    throw "Runtime source fingerprint did not match crash-safe runtime-r3 expectation."
}

if (-not $NoDeploy) {
    $serverCfg = Join-Path $ServerDataRoot 'server.cfg'
    if (-not (Test-Path -LiteralPath $serverCfg -PathType Leaf)) {
        throw "Refusing deploy because server.cfg was not found: $serverCfg"
    }
}

$args = @('-NoProfile','-ExecutionPolicy','Bypass','-File',$inner,'-RepoRoot',$RepoRoot,'-ServerDataRoot',$ServerDataRoot)
if (-not [string]::IsNullOrWhiteSpace($OfflineJson)) { $args += @('-OfflineJson',$OfflineJson) }
if (-not [string]::IsNullOrWhiteSpace($SeedBoneMapJson)) { $args += @('-SeedBoneMapJson',$SeedBoneMapJson) }
if (-not [string]::IsNullOrWhiteSpace($YcdDirectory)) { $args += @('-YcdDirectory',$YcdDirectory) }
if ($NoDeploy) { $args += '-NoDeploy' }

& powershell.exe @args
if ($LASTEXITCODE -ne 0) { throw "v0.7.56A runtime preparation failed with exit code $LASTEXITCODE" }
