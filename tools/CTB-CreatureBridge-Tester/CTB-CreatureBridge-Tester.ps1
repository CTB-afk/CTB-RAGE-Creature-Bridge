# CTB RAGE Creature Bridge - Windows Tester
# Milestone 02 analyzer UI v0.2.3. Runs on Windows PowerShell 5.1+ without installation.

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$script:Rows = New-Object System.Collections.Generic.List[object]
$script:LastManifest = $null

$SupportedExtensions = @('.yft','.ydd','.ydr','.ytd','.ycd','.yed','.yld','.ybn','.ymt','.xml','.meta','.awc','.rpf')
$InteractionWords = @('skin','skinning','carcass','gore','pelt','pickup','pick_up','carry','carried','putdown','put_down','stow','satchel','horse','mount','remove','field_dress','butcher')
$HostSuggestions = @{
    'deer'='a_c_deer'
    'wolf'='a_c_coyote'
    'coyote'='a_c_coyote'
    'dog'='a_c_shepherd'
    'cougar'='a_c_mtlion'
    'mountainlion'='a_c_mtlion'
    'lion'='a_c_mtlion'
    'boar'='a_c_boar'
    'pig'='a_c_pig'
    'cow'='a_c_cow'
}

function Classify-Asset([string]$name,[string]$ext) {
    $n = $name.ToLowerInvariant()
    foreach ($w in $InteractionWords) {
        if ($n.Contains($w)) { return 'Interaction' }
    }
    switch ($ext.ToLowerInvariant()) {
        '.yft' { 'Fragment / Creature' }
        '.ydd' { 'Drawable Dictionary' }
        '.ydr' { 'Drawable' }
        '.ytd' { 'Texture Dictionary' }
        '.ycd' { 'Animation Dictionary' }
        '.yed' { 'Expression Dictionary' }
        '.yld' { 'Cloth Dictionary' }
        '.ybn' { 'Collision / Bounds' }
        '.ymt' { 'Metadata' }
        '.xml' { 'Metadata XML' }
        '.meta' { 'Metadata' }
        '.awc' { 'Audio Container' }
        '.rpf' { 'RPF Archive' }
        default { 'Other' }
    }
}

function Get-Evidence([string]$name,[string]$seed,[string]$kind) {
    $n = $name.ToLowerInvariant(); $s = $seed.ToLowerInvariant()
    if ($s -and $n.Contains($s)) { return @('95','seed-name match') }
    if ($kind -eq 'Interaction') { return @('80','interaction keyword') }
    return @('55','supported RAGE asset extension')
}

function Browse-Folder([System.Windows.Forms.TextBox]$box) {
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = 'Select a game/export/extracted asset folder'
    $dlg.ShowNewFolderButton = $false
    if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { $box.Text = $dlg.SelectedPath }
}

function Add-Log([string]$text) {
    $stamp = Get-Date -Format 'HH:mm:ss'
    $txtLog.AppendText("[$stamp] $text`r`n")
    $txtLog.SelectionStart = $txtLog.TextLength
    $txtLog.ScrollToCaret()
}

function Scan-Folder([string]$game,[string]$folder,[string]$seed) {
    if (-not (Test-Path -LiteralPath $folder -PathType Container)) {
        [System.Windows.Forms.MessageBox]::Show("Folder does not exist:`r`n$folder",'CTB Creature Bridge',[System.Windows.Forms.MessageBoxButtons]::OK,[System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }
    Add-Log "Scanning ${game}: $folder"
    $countBefore = $script:Rows.Count
    try {
        Get-ChildItem -LiteralPath $folder -File -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
            $ext = $_.Extension.ToLowerInvariant()
            if ($SupportedExtensions -notcontains $ext) { return }
            $kind = Classify-Asset $_.Name $ext
            $ev = Get-Evidence $_.Name $seed $kind
            $rel = $_.FullName.Substring($folder.Length).TrimStart([char[]]'\/')
            $row = [PSCustomObject]@{
                Game=$game; Kind=$kind; Name=$_.Name; Extension=$ext; RelativePath=$rel; FullPath=$_.FullName; Confidence=[int]$ev[0]; Evidence=$ev[1]
            }
            $script:Rows.Add($row)
            $item = New-Object System.Windows.Forms.ListViewItem($game)
            [void]$item.SubItems.Add($kind)
            [void]$item.SubItems.Add($_.Name)
            [void]$item.SubItems.Add($rel)
            [void]$item.SubItems.Add([string]$row.Confidence)
            [void]$item.SubItems.Add($row.Evidence)
            [void]$listAssets.Items.Add($item)
        }
    } catch {
        Add-Log "Scan error: $($_.Exception.Message)"
    }
    $added = $script:Rows.Count - $countBefore
    Add-Log "Scan complete. Added $added assets."
    $newRows = @($script:Rows | Select-Object -Skip $countBefore)
    if ($newRows.Count -gt 0 -and @($newRows | Where-Object Extension -ne '.rpf').Count -eq 0) {
        Add-Log 'NOTE: This looks like a raw game folder. This tester currently sees the RPF containers but does not parse assets inside them yet. Use extracted/exported animal asset folders for the Golden Deer preflight.'
    }
    Update-Summary $seed
}

function Update-Summary([string]$seed) {
    $rdr = @($script:Rows | Where-Object Game -eq 'RDR2')
    $gta = @($script:Rows | Where-Object Game -eq 'GTA5')
    $groups = $script:Rows | Group-Object Kind | Sort-Object Count -Descending
    $gtaHostName = ''
    $key = $seed.ToLowerInvariant().Replace('_','').Replace('-','')
    foreach ($k in $HostSuggestions.Keys) { if ($key.Contains($k)) { $gtaHostName=$HostSuggestions[$k]; break } }
    $hostStatus = 'No host suggestion yet.'
    if ($gtaHostName) {
        $matches = @($gta | Where-Object { $_.Name.ToLowerInvariant().Contains($gtaHostName.ToLowerInvariant()) })
        $hostStatus = if ($matches.Count -gt 0) { "Suggested GTA host: $gtaHostName (candidate files found: $($matches.Count))" } else { "Suggested GTA host: $gtaHostName (no filename candidate found in selected GTA folder)" }
    }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('CTB RAGE CREATURE BRIDGE - TEST REPORT')
    $lines.Add('======================================')
    $lines.Add("Creature seed: $seed")
    $lines.Add("RDR2 assets: $($rdr.Count)")
    $lines.Add("GTA5 assets: $($gta.Count)")
    $lines.Add($hostStatus)
    $lines.Add('')
    $lines.Add('Asset categories:')
    foreach ($g in $groups) { $lines.Add(('  {0,-28} {1,5}' -f $g.Name,$g.Count)) }
    $lines.Add('')
    $required = @('Fragment / Creature','Drawable Dictionary','Texture Dictionary','Animation Dictionary')
    $lines.Add('Golden Deer preflight:')
    foreach ($r in $required) {
        $yes = @($rdr | Where-Object Kind -eq $r).Count -gt 0
        $lines.Add(('  {0,-28} {1}' -f $r, $(if($yes){'FOUND'}else{'MISSING / NOT SCANNED'})))
    }
    $interactionCount = @($rdr | Where-Object Kind -eq 'Interaction').Count
    $lines.Add(('  {0,-28} {1}' -f 'Interaction candidates', $interactionCount))
    $lines.Add('')
    $lines.Add('Engine status: ANALYZER MODE')
    $lines.Add('Binary RSC7/RSC8 conversion is being connected to the CodeX bridge engine in Milestone 02.')
    $lines.Add('This tester already verifies asset discovery, manifests and host preflight without modifying your game files.')
    $txtSummary.Text = ($lines -join "`r`n")
}

function Reset-Scan {
    $script:Rows.Clear(); $listAssets.Items.Clear(); $txtSummary.Clear(); $script:LastManifest=$null
    Add-Log 'Cleared current scan.'
}

function Export-Manifest([string]$seed) {
    if ($script:Rows.Count -eq 0) {
        [System.Windows.Forms.MessageBox]::Show('Scan at least one folder first.') | Out-Null
        return
    }

    try {
        $gtaHostName = $null
        $key = $seed.ToLowerInvariant().Replace('_','').Replace('-','')
        foreach ($k in $HostSuggestions.Keys) {
            if ($key.Contains($k)) {
                $gtaHostName = [string]$HostSuggestions[$k]
                break
            }
        }

        # Windows PowerShell 5.1 can throw ArgumentException when a generic List[object]
        # is embedded directly in a PSCustomObject/hashtable. Copy it into a plain Object[] first.
        $assetsArray = New-Object object[] $script:Rows.Count
        for ($i = 0; $i -lt $script:Rows.Count; $i++) {
            $assetsArray[$i] = $script:Rows[$i]
        }

        $rdrCount = ($assetsArray | Where-Object { $_.Game -eq 'RDR2' } | Measure-Object).Count
        $gtaCount = ($assetsArray | Where-Object { $_.Game -eq 'GTA5' } | Measure-Object).Count
        $interactionCount = ($assetsArray | Where-Object { $_.Kind -eq 'Interaction' } | Measure-Object).Count

        # Ordered hashtables serialize cleanly in Windows PowerShell 5.1 and avoid
        # the generic-list binder issue seen with nested PSCustomObject construction.
        $manifest = [ordered]@{
            schema = 'ctb-creature-manifest-v0.2.3'
            generatedUtc = (Get-Date).ToUniversalTime().ToString('o')
            creatureSeed = $seed
            suggestedGtaHost = $gtaHostName
            analyzerMode = $true
            assets = $assetsArray
            counts = [ordered]@{
                total = [int]$assetsArray.Length
                rdr2 = [int]$rdrCount
                gta5 = [int]$gtaCount
                interactions = [int]$interactionCount
            }
        }

        $dlg = New-Object System.Windows.Forms.SaveFileDialog
        $dlg.Filter = 'JSON manifest (*.json)|*.json'
        $dlg.FileName = "CTB-$seed-manifest.json"
        if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {
            $json = $manifest | ConvertTo-Json -Depth 7
            [System.IO.File]::WriteAllText($dlg.FileName, $json, (New-Object System.Text.UTF8Encoding($false)))
            $script:LastManifest = $dlg.FileName
            Add-Log "Manifest saved: $($dlg.FileName)"
            [System.Windows.Forms.MessageBox]::Show("Manifest exported successfully:`r`n$($dlg.FileName)",'CTB Creature Bridge') | Out-Null
        }
    }
    catch {
        $message = $_.Exception.Message
        Add-Log "Manifest export error: $message"
        [System.Windows.Forms.MessageBox]::Show("Manifest export failed:`r`n$message",'CTB Creature Bridge',[System.Windows.Forms.MessageBoxButtons]::OK,[System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
    }
}

function Check-Environment {
    $items = New-Object System.Collections.Generic.List[string]
    $items.Add("Windows: $([Environment]::OSVersion.VersionString)")
    $items.Add("PowerShell: $($PSVersionTable.PSVersion)")
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    $items.Add("dotnet SDK/Runtime command: $(if($dotnet){$dotnet.Source}else{'not found'})")
    $items.Add("RDR2 folder selected: $(if(Test-Path $txtRdr.Text){'YES'}else{'NO'})")
    $items.Add("GTA5 folder selected: $(if(Test-Path $txtGta.Text){'YES'}else{'NO'})")
    $items.Add('')
    $items.Add('Current tester: analyzer UI is operational.')
    $items.Add('Converter engine: pending CodeX build integration / real asset fixture validation.')
    [System.Windows.Forms.MessageBox]::Show(($items -join "`r`n"),'CTB Environment Check') | Out-Null
}

$form = New-Object System.Windows.Forms.Form
$form.Text='CTB RAGE Creature Bridge Tester - Milestone 02'
$form.StartPosition='CenterScreen'
$form.Size=New-Object System.Drawing.Size(1200,780)
$form.MinimumSize=New-Object System.Drawing.Size(1000,650)
$form.Font=New-Object System.Drawing.Font('Segoe UI',9)

$lblTitle=New-Object System.Windows.Forms.Label; $lblTitle.Text='CTB RAGE Creature Bridge Tester'; $lblTitle.Font=New-Object System.Drawing.Font('Segoe UI',16,[System.Drawing.FontStyle]::Bold); $lblTitle.AutoSize=$true; $lblTitle.Location=New-Object System.Drawing.Point(18,14); $form.Controls.Add($lblTitle)
$lblMode=New-Object System.Windows.Forms.Label; $lblMode.Text='Milestone 02 - Analyzer / Golden Deer Preflight'; $lblMode.AutoSize=$true; $lblMode.Location=New-Object System.Drawing.Point(22,48); $form.Controls.Add($lblMode)

$lblSeed=New-Object System.Windows.Forms.Label; $lblSeed.Text='Creature seed:'; $lblSeed.AutoSize=$true; $lblSeed.Location=New-Object System.Drawing.Point(20,82); $form.Controls.Add($lblSeed)
$txtSeed=New-Object System.Windows.Forms.TextBox; $txtSeed.Text='deer'; $txtSeed.Location=New-Object System.Drawing.Point(125,78); $txtSeed.Width=180; $form.Controls.Add($txtSeed)

$lblRdr=New-Object System.Windows.Forms.Label; $lblRdr.Text='RDR2 assets:'; $lblRdr.AutoSize=$true; $lblRdr.Location=New-Object System.Drawing.Point(20,116); $form.Controls.Add($lblRdr)
$txtRdr=New-Object System.Windows.Forms.TextBox; $txtRdr.Location=New-Object System.Drawing.Point(125,112); $txtRdr.Width=760; $txtRdr.Anchor='Top,Left,Right'; $form.Controls.Add($txtRdr)
$btnRdr=New-Object System.Windows.Forms.Button; $btnRdr.Text='Browse'; $btnRdr.Location=New-Object System.Drawing.Point(895,110); $btnRdr.Width=80; $btnRdr.Anchor='Top,Right'; $btnRdr.Add_Click({Browse-Folder $txtRdr}); $form.Controls.Add($btnRdr)
$btnScanRdr=New-Object System.Windows.Forms.Button; $btnScanRdr.Text='Scan RDR2'; $btnScanRdr.Location=New-Object System.Drawing.Point(985,110); $btnScanRdr.Width=170; $btnScanRdr.Anchor='Top,Right'; $btnScanRdr.Add_Click({Scan-Folder 'RDR2' $txtRdr.Text $txtSeed.Text}); $form.Controls.Add($btnScanRdr)

$lblGta=New-Object System.Windows.Forms.Label; $lblGta.Text='GTA5 assets:'; $lblGta.AutoSize=$true; $lblGta.Location=New-Object System.Drawing.Point(20,150); $form.Controls.Add($lblGta)
$txtGta=New-Object System.Windows.Forms.TextBox; $txtGta.Location=New-Object System.Drawing.Point(125,146); $txtGta.Width=760; $txtGta.Anchor='Top,Left,Right'; $form.Controls.Add($txtGta)
$btnGta=New-Object System.Windows.Forms.Button; $btnGta.Text='Browse'; $btnGta.Location=New-Object System.Drawing.Point(895,144); $btnGta.Width=80; $btnGta.Anchor='Top,Right'; $btnGta.Add_Click({Browse-Folder $txtGta}); $form.Controls.Add($btnGta)
$btnScanGta=New-Object System.Windows.Forms.Button; $btnScanGta.Text='Scan GTA5'; $btnScanGta.Location=New-Object System.Drawing.Point(985,144); $btnScanGta.Width=170; $btnScanGta.Anchor='Top,Right'; $btnScanGta.Add_Click({Scan-Folder 'GTA5' $txtGta.Text $txtSeed.Text}); $form.Controls.Add($btnScanGta)

$btnClear=New-Object System.Windows.Forms.Button; $btnClear.Text='Clear'; $btnClear.Location=New-Object System.Drawing.Point(20,184); $btnClear.Width=90; $btnClear.Add_Click({Reset-Scan}); $form.Controls.Add($btnClear)
$btnManifest=New-Object System.Windows.Forms.Button; $btnManifest.Text='Export Manifest JSON'; $btnManifest.Location=New-Object System.Drawing.Point(120,184); $btnManifest.Width=170; $btnManifest.Add_Click({Export-Manifest $txtSeed.Text}); $form.Controls.Add($btnManifest)
$btnEnv=New-Object System.Windows.Forms.Button; $btnEnv.Text='Environment Check'; $btnEnv.Location=New-Object System.Drawing.Point(300,184); $btnEnv.Width=150; $btnEnv.Add_Click({Check-Environment}); $form.Controls.Add($btnEnv)
$btnRefresh=New-Object System.Windows.Forms.Button; $btnRefresh.Text='Refresh Summary'; $btnRefresh.Location=New-Object System.Drawing.Point(460,184); $btnRefresh.Width=140; $btnRefresh.Add_Click({Update-Summary $txtSeed.Text}); $form.Controls.Add($btnRefresh)

$tabs=New-Object System.Windows.Forms.TabControl; $tabs.Location=New-Object System.Drawing.Point(20,225); $tabs.Size=New-Object System.Drawing.Size(1135,490); $tabs.Anchor='Top,Bottom,Left,Right'; $form.Controls.Add($tabs)
$tabAssets=New-Object System.Windows.Forms.TabPage; $tabAssets.Text='Assets'; $tabs.TabPages.Add($tabAssets)
$tabSummary=New-Object System.Windows.Forms.TabPage; $tabSummary.Text='Golden Deer / Summary'; $tabs.TabPages.Add($tabSummary)
$tabLog=New-Object System.Windows.Forms.TabPage; $tabLog.Text='Log'; $tabs.TabPages.Add($tabLog)

$listAssets=New-Object System.Windows.Forms.ListView; $listAssets.View='Details'; $listAssets.FullRowSelect=$true; $listAssets.GridLines=$true; $listAssets.Dock='Fill';
[void]$listAssets.Columns.Add('Game',70); [void]$listAssets.Columns.Add('Kind',155); [void]$listAssets.Columns.Add('Name',220); [void]$listAssets.Columns.Add('Relative Path',440); [void]$listAssets.Columns.Add('Confidence',80); [void]$listAssets.Columns.Add('Evidence',150); $tabAssets.Controls.Add($listAssets)
$txtSummary=New-Object System.Windows.Forms.TextBox; $txtSummary.Multiline=$true; $txtSummary.ReadOnly=$true; $txtSummary.ScrollBars='Both'; $txtSummary.Dock='Fill'; $txtSummary.Font=New-Object System.Drawing.Font('Consolas',10); $tabSummary.Controls.Add($txtSummary)
$txtLog=New-Object System.Windows.Forms.TextBox; $txtLog.Multiline=$true; $txtLog.ReadOnly=$true; $txtLog.ScrollBars='Vertical'; $txtLog.Dock='Fill'; $txtLog.Font=New-Object System.Drawing.Font('Consolas',9); $tabLog.Controls.Add($txtLog)

$status=New-Object System.Windows.Forms.StatusStrip
$statusLabel=New-Object System.Windows.Forms.ToolStripStatusLabel
$statusLabel.Text='Ready - this build does not modify RDR2/GTA5 files.'
[void]$status.Items.Add($statusLabel); $form.Controls.Add($status)

Add-Log 'CTB Creature Bridge Tester started.'
Add-Log 'Select extracted/exported RDR2 and GTA5 asset folders, then scan.'
Update-Summary $txtSeed.Text
[void]$form.ShowDialog()
