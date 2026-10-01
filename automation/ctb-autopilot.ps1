[CmdletBinding()]
param(
    [string]$ConfigPath,
    [switch]$NoPull,
    [switch]$ForceRun,
    [switch]$PreparedCandidate
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$RuntimeRoot = Join-Path $RepoRoot ".autopilot"
$RunRoot = Join-Path $RuntimeRoot "runs"
$StatePath = Join-Path $RuntimeRoot "state.json"
$LockPath = Join-Path $RuntimeRoot "autopilot.lock"
$CurrentRunDir = $null

$Defaults = [ordered]@{
    branch = "feature/milestone-02-geometry"
    remote = "origin"
    codeXRoot = "F:\Project_and_myfile\app\CodeX-main"
    rdr2Root = "F:\SteamLibrary\steamapps\common\Red Dead Redemption 2"
    gta5Root = "F:\games\Grand Theft Auto V"
    creature = "deer"
    autoPull = $true
    runOnlyWhenScientificFingerprintChanges = $true
    keepLooseDiagnostics = $true
}

function Write-Stage([string]$Message) {
    $stamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Write-Host "[$stamp] [CTB-AUTOPILOT] $Message"
}

function Read-JsonFile([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    return Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
}

function Merge-Config($DefaultsObject, $OverrideObject) {
    $merged = [ordered]@{}
    foreach ($key in $DefaultsObject.Keys) { $merged[$key] = $DefaultsObject[$key] }
    if ($null -ne $OverrideObject) {
        foreach ($property in $OverrideObject.PSObject.Properties) {
            $merged[$property.Name] = $property.Value
        }
    }
    return [pscustomobject]$merged
}

function Invoke-LoggedCommand {
    param(
        [Parameter(Mandatory=$true)][string]$FilePath,
        [Parameter(Mandatory=$true)][string[]]$Arguments,
        [Parameter(Mandatory=$true)][string]$LogPath,
        [int[]]$AllowedExitCodes = @(0)
    )

    $dir = Split-Path -Parent $LogPath
    if ($dir) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }

    $lines = @()
    $lines += "COMMAND: $FilePath $($Arguments -join ' ')"
    $lines += "START: $((Get-Date).ToString('o'))"
    $lines += ""

    # Windows PowerShell 5.1 can surface normal native stderr (for example
    # Git's "From https://..." progress line) as ErrorRecord objects. With the
    # repository-wide ErrorActionPreference=Stop that can incorrectly abort an
    # otherwise successful native command. Native command success is determined
    # by its process exit code, so temporarily use Continue while capturing
    # merged stdout/stderr and restore the caller preference immediately after.
    $previousErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        $output = @(& $FilePath @Arguments 2>&1)
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }

    foreach ($line in $output) {
        if ($line -is [System.Management.Automation.ErrorRecord]) {
            $text = [string]$line.Exception.Message
        }
        else {
            $text = [string]$line
        }
        $lines += $text
        Write-Host $text
    }

    $lines += ""
    $lines += "EXIT: $exitCode"
    $lines += "END: $((Get-Date).ToString('o'))"

    [System.IO.File]::WriteAllLines($LogPath, $lines, [System.Text.UTF8Encoding]::new($false))

    if ($AllowedExitCodes -notcontains $exitCode) {
        throw "Command failed with exit code $exitCode. Log: $LogPath"
    }

    return [pscustomobject]@{
        ExitCode = $exitCode
        Output = ($output | ForEach-Object { [string]$_ }) -join [Environment]::NewLine
        LogPath = $LogPath
    }
}

function Invoke-Git([string[]]$Arguments, [string]$LogName) {
    return Invoke-LoggedCommand -FilePath "git" -Arguments (@("-C", $RepoRoot) + $Arguments) -LogPath (Join-Path $CurrentRunDir $LogName)
}

function Assert-Path([string]$Path, [string]$Label) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "$Label not found: $Path"
    }
}

function Write-State($Object) {
    $json = $Object | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($StatePath, $json + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
}

New-Item -ItemType Directory -Path $RuntimeRoot,$RunRoot -Force | Out-Null

$LockStream = $null
$TranscriptStarted = $false

try {
    try {
        $LockStream = [System.IO.File]::Open(
            $LockPath,
            [System.IO.FileMode]::OpenOrCreate,
            [System.IO.FileAccess]::ReadWrite,
            [System.IO.FileShare]::None
        )
    }
    catch {
        Write-Stage "Another Autopilot process is already running. Exiting."
        exit 0
    }

    $override = $null
    if ([string]::IsNullOrWhiteSpace($ConfigPath)) {
        $defaultConfig = Join-Path $PSScriptRoot "autopilot.local.json"
        if (Test-Path -LiteralPath $defaultConfig) { $ConfigPath = $defaultConfig }
    }
    if (-not [string]::IsNullOrWhiteSpace($ConfigPath)) {
        $ConfigPath = [System.IO.Path]::GetFullPath($ConfigPath)
        $override = Read-JsonFile $ConfigPath
        if ($null -eq $override) { throw "Could not read config: $ConfigPath" }
    }
    $Config = Merge-Config $Defaults $override

    $timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $CurrentRunDir = Join-Path $RunRoot $timestamp
    New-Item -ItemType Directory -Path $CurrentRunDir -Force | Out-Null

    Start-Transcript -LiteralPath (Join-Path $CurrentRunDir "autopilot.log") -Force | Out-Null
    $TranscriptStarted = $true

    Write-Stage "Run directory: $CurrentRunDir"

    foreach ($tool in @("git","dotnet","powershell")) {
        if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
            throw "Required tool not found: $tool"
        }
    }

    Assert-Path $Config.codeXRoot "CodeX root"
    Assert-Path $Config.rdr2Root "RDR2 root"
    Assert-Path $Config.gta5Root "GTA5 root"

    Write-Stage "Checking repository cleanliness..."
    $statusOutput = @(& git -C $RepoRoot status --porcelain --untracked-files=normal 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "git status failed: $($statusOutput -join [Environment]::NewLine)"
    }
    $dirty = @($statusOutput | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) })
    if ($dirty.Count -gt 0) {
        throw "Working tree is not clean. Autopilot never stashes or resets owner work. Dirty entries: $($dirty -join '; ')"
    }

    $branchName = [string](& git -C $RepoRoot branch --show-current)
    if ($LASTEXITCODE -ne 0) { throw "Could not determine current branch." }
    $branchName = $branchName.Trim()

    if ($branchName -ne $Config.branch) {
        Write-Stage "Switching branch: $branchName -> $($Config.branch)"
        Invoke-Git @("checkout", [string]$Config.branch) "00-git-checkout.log" | Out-Null
    }

    if (-not $NoPull -and [bool]$Config.autoPull) {
        Write-Stage "Fetching $($Config.remote)..."
        Invoke-Git @("fetch","--prune",[string]$Config.remote) "00-git-fetch.log" | Out-Null

        Write-Stage "Fast-forward pulling $($Config.remote)/$($Config.branch)..."
        Invoke-Git @("pull","--ff-only",[string]$Config.remote,[string]$Config.branch) "00-git-pull.log" | Out-Null
    }

    $head = [string](& git -C $RepoRoot rev-parse HEAD)
    if ($LASTEXITCODE -ne 0) { throw "Could not resolve HEAD." }
    $head = $head.Trim()
    Write-Stage "HEAD: $head"

    $manifestPath = Join-Path $RepoRoot "repro\BUILD_MANIFEST.json"
    Assert-Path $manifestPath "BUILD_MANIFEST"
    $buildManifest = Read-JsonFile $manifestPath
    if ($null -eq $buildManifest.scientificState) {
        throw "BUILD_MANIFEST scientificState is missing."
    }

    if ($buildManifest.scientificState.autopilotPause -eq $true -and -not $PreparedCandidate) {
        $pauseReason = [string]$buildManifest.scientificState.autopilotPauseReason
        if ([string]::IsNullOrWhiteSpace($pauseReason)) {
            $pauseReason = "Repository scientific state requested an explicit pause."
        }
        Write-Stage "AUTOPILOT PAUSED: $pauseReason"
        Write-State ([ordered]@{
            status = "PAUSED"
            checkedAt = (Get-Date).ToString("o")
            repositoryHead = $head
            reason = $pauseReason
            lastRunDirectory = $CurrentRunDir
        })
        exit 0
    }

    if ($PreparedCandidate) {
        if ($null -eq $buildManifest.scientificState.preparedCandidate) {
            throw "-PreparedCandidate was requested but BUILD_MANIFEST has no preparedCandidate."
        }

        $candidate = $buildManifest.scientificState.preparedCandidate
        if ([string]$candidate.activation -ne "MANUAL_ONLY_AFTER_SOURCE_REVIEW") {
            throw "Prepared candidate is not authorized for manual activation."
        }
        if ([string]$candidate.preBuildGate -ne "PASS") {
            throw "Prepared candidate pre-build gate is not recorded as PASS."
        }

        $checkpointAlpha = [string]$candidate.checkpoint
        $gateRel = [string]$candidate.gate
        $overlayManifestRel = [string]$candidate.manifest
        Write-Stage "MANUAL PREPARED CANDIDATE ACTIVATION: $checkpointAlpha"
    }
    else {
        $checkpointAlpha = [string]$buildManifest.scientificState.currentSourceCheckpoint
        $gateRel = [string]$buildManifest.scientificState.currentGate
        $overlayManifestRel = [string]$buildManifest.scientificState.currentSourceManifest
    }

    $checkpoint = $checkpointAlpha -replace "-alpha$",""
    $gatePath = Join-Path $RepoRoot ($gateRel -replace "/","\")
    $overlayManifestPath = Join-Path $RepoRoot ($overlayManifestRel -replace "/","\")

    Assert-Path $gatePath "Current checkpoint gate"
    Assert-Path $overlayManifestPath "Current checkpoint manifest"
    $overlayManifest = Read-JsonFile $overlayManifestPath

    $reconstructScript = Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1"
    Assert-Path $reconstructScript "EngineBuild reconstruction script"

    $gateSha = (Get-FileHash -LiteralPath $gatePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $reconstructSha = (Get-FileHash -LiteralPath $reconstructScript -Algorithm SHA256).Hash.ToLowerInvariant()
    $patchSha = [string]$overlayManifest.patchSha256
    $codeXPin = [string]$buildManifest.codeX.sha256
    $fingerprintText = "$checkpointAlpha|$patchSha|$gateSha|$reconstructSha|$codeXPin"
    $fingerprintBytes = [System.Text.Encoding]::UTF8.GetBytes($fingerprintText)
    $fingerprintHasher = [System.Security.Cryptography.SHA256]::Create()
    try {
        $scientificFingerprint = ([System.BitConverter]::ToString($fingerprintHasher.ComputeHash($fingerprintBytes))).Replace("-","").ToLowerInvariant()
    }
    finally {
        $fingerprintHasher.Dispose()
    }

    Write-Stage "Checkpoint: $checkpointAlpha"
    Write-Stage "Gate: $gateRel"
    Write-Stage "Scientific fingerprint: $scientificFingerprint"

    $priorState = Read-JsonFile $StatePath
    $priorFingerprintMatches = $false
    if ($null -ne $priorState -and $priorState.status -eq "SUCCESS") {
        if ($null -ne $priorState.PSObject.Properties["lastSuccessfulScientificFingerprint"]) {
            $priorFingerprintMatches = $priorState.lastSuccessfulScientificFingerprint -eq $scientificFingerprint
        }
        elseif (
            $priorState.lastSuccessfulCheckpoint -eq $checkpointAlpha -and
            [string]$buildManifest.scientificState.latestOwnerVerifiedCheckpoint -eq $checkpointAlpha
        ) {
            $priorFingerprintMatches = $true
        }
    }

    if (
        -not $ForceRun -and
        [bool]$Config.runOnlyWhenScientificFingerprintChanges -and
        $priorFingerprintMatches
    ) {
        Write-Stage "Scientific checkpoint inputs already passed. Documentation-only HEAD changes do not require a rerun."
        Write-State ([ordered]@{
            status = "SUCCESS"
            checkedAt = (Get-Date).ToString("o")
            lastSuccessfulHead = $head
            lastSuccessfulCheckpoint = $checkpointAlpha
            lastSuccessfulScientificFingerprint = $scientificFingerprint
            lastRunDirectory = $priorState.lastRunDirectory
            lastArtifact = $priorState.lastArtifact
            lastSummary = $priorState.lastSummary
        })
        exit 0
    }

    Write-Stage "Running checkpoint pre-build gate..."
    $gateResult = Invoke-LoggedCommand `
        -FilePath "powershell" `
        -Arguments @("-NoProfile","-ExecutionPolicy","Bypass","-File",$gatePath) `
        -LogPath (Join-Path $CurrentRunDir "01-gate.log")

    if ($gateResult.Output -notmatch "\[PASS\]") {
        throw "Checkpoint gate exited 0 but did not emit an explicit [PASS] marker."
    }

    $workRoot = Join-Path $RuntimeRoot ("work\" + $checkpoint)
    Write-Stage "Reconstructing canonical EngineBuild: $checkpoint"
    Invoke-LoggedCommand `
        -FilePath "powershell" `
        -Arguments @("-NoProfile","-ExecutionPolicy","Bypass","-File",$reconstructScript,"-Checkpoint",$checkpoint,"-OutputRoot",$workRoot) `
        -LogPath (Join-Path $CurrentRunDir "02-reconstruct.log") | Out-Null

    $sourceBridge = Join-Path $workRoot "CodeX.Games.CreatureBridge"
    $sourceHost = Join-Path $workRoot "CTB-CreatureBridge.EngineHost"
    Assert-Path $sourceBridge "Reconstructed CreatureBridge source"
    Assert-Path $sourceHost "Reconstructed EngineHost source"

    Write-Stage "Preparing non-interactive CodeX build..."
    Assert-Path (Join-Path $Config.codeXRoot "CodeX.Core\CodeX.Core.csproj") "CodeX.Core"
    Assert-Path (Join-Path $Config.codeXRoot "CodeX.Games.RDR2\CodeX.Games.RDR2.csproj") "CodeX.Games.RDR2"
    Assert-Path (Join-Path $Config.codeXRoot "CodeX.Games.GTA5\CodeX.Games.GTA5.csproj") "CodeX.Games.GTA5"

    $targetBridge = Join-Path $Config.codeXRoot "CodeX.Games.CreatureBridge"
    $targetHost = Join-Path $Config.codeXRoot "CTB-CreatureBridge.EngineHost"
    $broken = Join-Path $Config.codeXRoot "CodeX.Core\BuildSystem\AssetBrowser.cs"
    $disabled = "$broken.ctb-autopilot-disabled"
    $restoreBroken = $false

    try {
        if ((Test-Path -LiteralPath $disabled) -and -not (Test-Path -LiteralPath $broken)) {
            Move-Item -LiteralPath $disabled -Destination $broken -Force
        }

        if (Test-Path -LiteralPath $broken) {
            $brokenText = Get-Content -LiteralPath $broken -Raw
            if ($brokenText -match "namespace\s+CodeX\.Forms\.Explorer") {
                Write-Stage "Temporarily disabling misplaced AssetBrowser.cs customization."
                Move-Item -LiteralPath $broken -Destination $disabled -Force
                $restoreBroken = $true
            }
        }

        if (Test-Path -LiteralPath $targetBridge) {
            Remove-Item -LiteralPath $targetBridge -Recurse -Force
        }
        if (Test-Path -LiteralPath $targetHost) {
            Remove-Item -LiteralPath $targetHost -Recurse -Force
        }

        Copy-Item -LiteralPath $sourceBridge -Destination $targetBridge -Recurse -Force
        Copy-Item -LiteralPath $sourceHost -Destination $targetHost -Recurse -Force

        $engineDir = Join-Path $workRoot "Engine"
        if (Test-Path -LiteralPath $engineDir) {
            Remove-Item -LiteralPath $engineDir -Recurse -Force
        }
        New-Item -ItemType Directory -Path $engineDir -Force | Out-Null

        $hostProject = Join-Path $targetHost "CTB-CreatureBridge.EngineHost.csproj"
        Assert-Path $hostProject "EngineHost csproj"

        Write-Stage "Publishing EngineHost..."
        Invoke-LoggedCommand `
            -FilePath "dotnet" `
            -Arguments @("publish",$hostProject,"-c","Release","-r","win-x64","--self-contained","true","-o",$engineDir) `
            -LogPath (Join-Path $CurrentRunDir "03-build.log") | Out-Null
    }
    finally {
        if ($restoreBroken -and (Test-Path -LiteralPath $disabled)) {
            Move-Item -LiteralPath $disabled -Destination $broken -Force
            Write-Stage "Restored CodeX.Core\BuildSystem\AssetBrowser.cs."
        }
    }

    $engineExe = Join-Path $workRoot "Engine\CTB-CreatureBridge.EngineHost.exe"
    Assert-Path $engineExe "Built EngineHost"

    Write-Stage "Verifying EngineHost command surface..."
    $helpResult = Invoke-LoggedCommand `
        -FilePath $engineExe `
        -Arguments @("help") `
        -LogPath (Join-Path $CurrentRunDir "04-engine-help.log") `
        -AllowedExitCodes @(0,2)

    if ($helpResult.Output -notmatch "weight-preflight") {
        throw "Built EngineHost does not expose weight-preflight."
    }

    $goldenDir = Join-Path $CurrentRunDir "golden-deer"
    New-Item -ItemType Directory -Path $goldenDir -Force | Out-Null
    $mainOutput = Join-Path $goldenDir ("golden-deer-" + $checkpoint + ".json")

    $oldKeepLoose = $env:CTB_KEEP_LOOSE_DIAGNOSTICS
    if ([bool]$Config.keepLooseDiagnostics) {
        $env:CTB_KEEP_LOOSE_DIAGNOSTICS = "1"
    }

    try {
        Write-Stage "Running Golden Deer weight-preflight..."
        Invoke-LoggedCommand `
            -FilePath $engineExe `
            -Arguments @(
                "weight-preflight",
                "--rdr2-folder",[string]$Config.rdr2Root,
                "--gta5-folder",[string]$Config.gta5Root,
                "--creature",[string]$Config.creature,
                "--output",$mainOutput
            ) `
            -LogPath (Join-Path $CurrentRunDir "05-golden-deer.log") | Out-Null
    }
    finally {
        if ($null -eq $oldKeepLoose) {
            Remove-Item Env:\CTB_KEEP_LOOSE_DIAGNOSTICS -ErrorAction SilentlyContinue
        }
        else {
            $env:CTB_KEEP_LOOSE_DIAGNOSTICS = $oldKeepLoose
        }
    }

    Assert-Path $mainOutput "Golden Deer main preflight JSON"

    $expectedPattern = [string]$overlayManifest.expectedOutput
    $expectedPattern = $expectedPattern -replace "<[^>]+>","*"
    if ([string]::IsNullOrWhiteSpace($expectedPattern)) {
        throw "Checkpoint manifest expectedOutput is empty."
    }

    Write-Stage "Locating expected checkpoint artifact: $expectedPattern"
    $artifacts = @(Get-ChildItem -LiteralPath $goldenDir -File -Recurse -Filter $expectedPattern)
    if ($artifacts.Count -ne 1) {
        throw "Expected exactly one '$expectedPattern' artifact; found $($artifacts.Count)."
    }

    $artifact = $artifacts[0]
    $artifactJson = Read-JsonFile $artifact.FullName
    if ($null -eq $artifactJson) {
        throw "Expected artifact is not valid JSON: $($artifact.FullName)"
    }

    if ($null -ne $artifactJson.Safety) {
        if (
            $artifactJson.Safety.AlternateMappingAllowed -eq $true -or
            $artifactJson.Safety.MappingPromotionAllowed -eq $true
        ) {
            throw "Artifact safety contract unexpectedly allows alternate mapping/promotion."
        }

        if ([string]$artifactJson.Safety.ProductionRsc7Bake -ne "BLOCKED") {
            throw "Artifact safety contract no longer blocks production RSC7 bake."
        }
    }

    if ($checkpoint -eq "v0.7.56A") {
        if ($null -eq $artifactJson.Summary) {
            throw "v0.7.56A artifact Summary is missing."
        }
        if ($artifactJson.Summary.OfflineGatePass -ne $true) {
            throw "v0.7.56A offline semantic gate failed. Inspect expected artifact before any RedM work."
        }
        if ([int]$artifactJson.Summary.Trials -ne 30 -or [int]$artifactJson.Summary.GeneratedResources -ne 60) {
            throw "v0.7.56A calibration cardinality mismatch; expected 30 trial pairs and 60 YCD resources."
        }
        if ($artifactJson.Summary.NormalizationGatePass -ne $true -or
            $artifactJson.Summary.TargetOnlyDeltaGatePass -ne $true -or
            $artifactJson.Summary.ReopenGatePass -ne $true) {
            throw "v0.7.56A Gate-1/Gate-2/reopen verification is incomplete."
        }
        if ([string]$artifactJson.Summary.RuntimeCacheIdentityGate -ne "NOT_RUN" -or
            [string]$artifactJson.Summary.TrueLocalRotationGate -ne "NOT_RUN") {
            throw "v0.7.56A offline stage must not claim runtime cache/local-rotation evidence."
        }
        if ([string]$artifactJson.Safety.V0756B -ne "LOCKED") {
            throw "v0.7.56B unexpectedly unlocked before runtime calibration."
        }
    }

    $summary = [ordered]@{
        schemaVersion = 1
        status = "COMPLETE_EVIDENCE_READY"
        completedAt = (Get-Date).ToString("o")
        repositoryHead = $head
        branch = [string]$Config.branch
        checkpoint = $checkpointAlpha
        gate = "PASS"
        build = "PASS"
        goldenDeer = "PASS"
        expectedArtifact = $artifact.FullName
        artifactSummary = $artifactJson.Summary
        readyForRsc7Bake = $false
        productionRsc7Bake = "BLOCKED"
        note = "Autopilot validates execution and evidence production only. It does not promote a scientific mapping."
        runDirectory = $CurrentRunDir
    }

    $summaryPath = Join-Path $CurrentRunDir "summary.json"
    [System.IO.File]::WriteAllText(
        $summaryPath,
        ($summary | ConvertTo-Json -Depth 12) + [Environment]::NewLine,
        [System.Text.UTF8Encoding]::new($false)
    )

    Write-State ([ordered]@{
        status = "SUCCESS"
        lastSuccessfulAt = (Get-Date).ToString("o")
        lastSuccessfulHead = $head
        lastSuccessfulCheckpoint = $checkpointAlpha
        lastSuccessfulScientificFingerprint = $scientificFingerprint
        lastRunDirectory = $CurrentRunDir
        lastArtifact = $artifact.FullName
        lastSummary = $summaryPath
    })

    Write-Stage "AUTOPILOT SUCCESS"
    Write-Stage "Artifact: $($artifact.FullName)"
    Write-Stage "Summary: $summaryPath"
    exit 0
}
catch {
    $message = $_.Exception.Message
    Write-Stage "FAILED: $message"

    if ($null -ne $CurrentRunDir) {
        Write-State ([ordered]@{
            status = "FAILED"
            failedAt = (Get-Date).ToString("o")
            error = $message
            lastRunDirectory = $CurrentRunDir
        })
    }

    exit 1
}
finally {
    if ($TranscriptStarted) {
        try { Stop-Transcript | Out-Null } catch {}
    }
    if ($null -ne $LockStream) {
        $LockStream.Dispose()
    }
}
