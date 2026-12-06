# Erzeugt _de_patch\data aus dem Uebersetzungsordner (_translation).
#   data\text\<Datei>.tsv   : id<TAB>Deutsch (LocalizeText)
#   data\story\<Szene>.tsv  : TXT_...<TAB>Deutsch (Story-Dialoge)
#   data\subs\<Name>.txt    : komplette deutsche Untertitel-Datei
#   data\bundles.tsv        : id, md5, Groesse, Art, Asset-Name, Datendatei der zu patchenden octo-Bundles
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$tl   = Join-Path (Split-Path -Parent $root) '_translation'
$data = Join-Path $root 'data'
Add-Type -Path (Join-Path $tl 'lib\octolist.cs')
$utf8 = New-Object Text.UTF8Encoding $false

if (Test-Path $data) { Remove-Item $data -Recurse -Force }
$null = New-Item -ItemType Directory "$data\text", "$data\story", "$data\subs"

# Texte
$nt = 0
foreach ($t in Get-ChildItem "$tl\tsv" -Filter *.tsv) {
  if (-not (Test-Path (Join-Path $tl "en\$($t.BaseName).json"))) { continue }
  $lines = [IO.File]::ReadAllLines($t.FullName, $utf8) | Where-Object { $_ -match '^\d+\t' }
  if (-not $lines) { continue }
  [IO.File]::WriteAllLines("$data\text\$($t.Name)", [string[]]$lines, $utf8); $nt++
}

# Bundles
$entries = [OctoList]::Load((Join-Path $tl 'octo_list.bin'), 'X:\')
$story = @{}; foreach ($e in $entries) { if ($e.Name -match '^data/dungeoncontentluascript/\d+/en/dat_asset_lua_script_(.+)\.a$') { $story[$Matches[1]] = $e } }
$subs = $entries | Where-Object { $_.Name -match '^moviesubtitles/.*_en\.a$' }
$out = New-Object Collections.Generic.List[string]
$out.Add("# id`tmd5`tsize`tkind`tname`tdata")
foreach ($f in Get-ChildItem "$tl\story_de" -Filter *.tsv) {
  $e = $story[$f.BaseName]; if (-not $e) { Write-Warning "kein Bundle: $($f.Name)"; continue }
  Copy-Item $f.FullName "$data\story\$($f.Name)"
  $out.Add("$($e.Id)`t$($e.Md5)`t$($e.Size)`tstory`t$($e.Name)`tstory\$($f.Name)")
}
foreach ($f in Get-ChildItem "$tl\subs_de" -Filter *.txt) {
  $e = $subs | Where-Object { $_.Name -like "*/$($f.BaseName).a" } | Select-Object -First 1
  if (-not $e) { Write-Warning "kein Bundle: $($f.Name)"; continue }
  Copy-Item $f.FullName "$data\subs\$($f.Name)"
  $out.Add("$($e.Id)`t$($e.Md5)`t$($e.Size)`tsubs`t$($e.Name)`tsubs\$($f.Name)")
}
[IO.File]::WriteAllLines("$data\bundles.tsv", $out, $utf8)
"$nt Textdateien, $($out.Count - 1) Bundles"
