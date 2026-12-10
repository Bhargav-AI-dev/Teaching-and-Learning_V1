# Downloads the allowlisted CC0 art/audio packs for the Sky Bridge lesson (SkyBridgeAssetManifest.json), verifies them
# and copies a curated subset into ThirdParty/. Run from the Unity project root, at preparation time only:
#   powershell -ExecutionPolicy Bypass -File "Assets/Game_Assets/Non Uniform Motion/SkyBridgeVR/Tools/DownloadSkyBridgeAssets.ps1"
# Archives are cached in Library/SkyBridgeAssetCache (outside Assets). Nothing from an archive is executed; only the
# listed model, texture, audio and license files are copied. Results go to ThirdParty/ASSET_PROVENANCE.md and
# Library/SkyBridgeAssetCache/acquisition.json.
param([string]$ProjectRoot = (Get-Location).Path)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$feature = Join-Path $ProjectRoot 'Assets/Game_Assets/Non Uniform Motion/SkyBridgeVR'
$manifest = Get-Content -Raw -Encoding UTF8 (Join-Path $feature 'Tools/SkyBridgeAssetManifest.json') | ConvertFrom-Json
$cache = Join-Path $ProjectRoot $manifest.cache
$thirdParty = Join-Path $feature 'ThirdParty'
New-Item -ItemType Directory -Force $cache | Out-Null
New-Item -ItemType Directory -Force $thirdParty | Out-Null
$allowedExt = @('.fbx', '.png', '.ogg', '.wav', '.txt')
$userAgent = 'TeachingAndLearning-SkyBridge-AssetFetcher/1.0 (educational Unity project; CC0 assets)'
$results = @()

function Get-Archive($pack) {
    foreach ($url in $pack.candidates) {
        $file = Join-Path $cache ($pack.id + '.zip')
        if ((Test-Path $file) -and ((Get-Item $file).Length -gt 0)) { return @{ file = $file; url = $url; cached = $true } }
        for ($try = 1; $try -le 3; $try++) {
            try {
                $request = [Net.HttpWebRequest]::Create($url)
                $request.UserAgent = $userAgent
                $request.Timeout = 60000
                $request.ReadWriteTimeout = 120000
                $response = $request.GetResponse()
                $final = $response.ResponseUri.AbsoluteUri
                if ($response.ResponseUri.Scheme -ne 'https') { throw "non-HTTPS final URL $final" }
                if ($response.ContentLength -gt $manifest.maxArchiveBytes) { throw "archive too large ($($response.ContentLength) bytes)" }
                $stream = $response.GetResponseStream()
                $out = [IO.File]::Create($file + '.part')
                $buffer = New-Object byte[] 65536; $total = 0
                while (($n = $stream.Read($buffer, 0, $buffer.Length)) -gt 0) {
                    $total += $n
                    if ($total -gt $manifest.maxArchiveBytes) { throw 'archive exceeded the size limit' }
                    $out.Write($buffer, 0, $n)
                }
                $out.Close(); $stream.Close(); $response.Close()
                Move-Item -Force ($file + '.part') $file
                return @{ file = $file; url = $final; cached = $false }
            } catch {
                if ($out) { $out.Close() }
                Remove-Item -ErrorAction SilentlyContinue ($file + '.part')
                Write-Warning "$($pack.id) try $try failed: $($_.Exception.Message)"
                Start-Sleep -Seconds (2 * $try)
            }
        }
    }
    return $null
}

function Test-Zip($file) {
    $bytes = New-Object byte[] 4
    $fs = [IO.File]::OpenRead($file); [void]$fs.Read($bytes, 0, 4); $fs.Close()
    return $bytes[0] -eq 0x50 -and $bytes[1] -eq 0x4B
}

foreach ($pack in $manifest.packs) {
    $entry = [ordered]@{ id = $pack.id; page = $pack.page; status = 'skipped'; url = ''; sha256 = ''; date = (Get-Date -Format 'yyyy-MM-dd'); files = @(); license = '' }
    if (-not $pack.candidates -or $pack.candidates.Count -eq 0) { $entry.status = 'no direct candidate (manual download from page)'; $results += $entry; continue }
    $got = Get-Archive $pack
    if ($null -eq $got) { $entry.status = 'download failed'; $results += $entry; continue }
    $entry.url = $got.url
    if (-not (Test-Zip $got.file)) { $entry.status = 'not a ZIP archive'; $results += $entry; continue }
    $entry.sha256 = (Get-FileHash -Algorithm SHA256 $got.file).Hash
    $zip = [IO.Compression.ZipFile]::OpenRead($got.file)
    try {
        $dest = Join-Path $thirdParty ($pack.creator + '/' + $pack.pack)
        foreach ($e in $zip.Entries) {
            $name = $e.FullName -replace '\\', '/'
            if ($name.EndsWith('/') -or $name.Contains('..') -or $name.StartsWith('/') -or $name -match '^[A-Za-z]:') { continue }
            $ext = [IO.Path]::GetExtension($name).ToLowerInvariant()
            if ($allowedExt -notcontains $ext) { continue }
            $wanted = $false
            if ($pack.select) { foreach ($s in $pack.select) { if ($name -ieq $s -or $name.EndsWith('/' + $s, [StringComparison]::OrdinalIgnoreCase)) { $wanted = $true } } }
            if ($pack.selectPatterns) { foreach ($p in $pack.selectPatterns) { if ($name.IndexOf($p, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $wanted = $true } } }
            if (-not $wanted) { continue }
            $relative = if ($name -match '(?i)license') { 'License.txt' } elseif ($ext -eq '.png' -and $name -match '(?i)/Textures/') { 'Textures/' + [IO.Path]::GetFileName($name) } else { [IO.Path]::GetFileName($name) }
            $target = [IO.Path]::GetFullPath((Join-Path $dest $relative))
            if (-not $target.StartsWith([IO.Path]::GetFullPath($dest))) { continue }
            New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($target)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($e, $target, $true)
            $entry.files += $relative
            if ($relative -eq 'License.txt') { $entry.license = (Get-Content -Raw $target) -replace '\s+', ' ' }
        }
    } finally { $zip.Dispose() }
    if ($entry.license -and $entry.license -notmatch '(?i)CC0|Creative Commons Zero|public domain') { $entry.status = 'license not CC0 - files removed'; Remove-Item -Recurse -Force $dest; $entry.files = @() }
    else { $entry.status = if ($entry.files.Count -gt 0) { 'imported' } else { 'downloaded, nothing selected' } }
    $results += $entry
}

$results | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $cache 'acquisition.json')

$md = @('# Sky Bridge third-party assets', '', 'All packs below are CC0 1.0 (public domain dedication, https://creativecommons.org/publicdomain/zero/1.0/).',
        'Credit is given anyway: **Kenney (www.kenney.nl)**. Raw files are kept unchanged; wrappers and URP materials live in `Generated/`.',
        'Written by `Tools/DownloadSkyBridgeAssets.ps1`.', '', '| Pack | Status | Final URL | SHA-256 | Date | Files |', '|---|---|---|---|---|---|')
foreach ($r in $results) { $md += "| [$($r.id)]($($r.page)) | $($r.status) | $($r.url) | ``$($r.sha256)`` | $($r.date) | $($r.files.Count) |" }
$md += ''
foreach ($r in $results) { if ($r.files.Count -gt 0) { $md += "## $($r.id)"; $md += ''; foreach ($f in $r.files) { $md += "- $f" }; $md += '' } }
$md | Set-Content -Encoding UTF8 (Join-Path $thirdParty 'ASSET_PROVENANCE.md')
$results | ForEach-Object { Write-Output ("{0}: {1} ({2} files)" -f $_.id, $_.status, $_.files.Count) }
