param(
  [string]$Game = 'C:\Users\sererererererererer\Desktop\Baldi''s Basics Plus 0.14.3',
  [string]$Out = '',
  [string]$Src = '',
  [string]$Core = 'C:\Users\sererererererererer\Desktop\Baldi''s Basics Plus\BepInEx\core'
)

$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'BALDI_Data\Managed'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if ([string]::IsNullOrEmpty($Src)) { $Src = $PSScriptRoot }
if ([string]::IsNullOrEmpty($Out)) { $Out = Split-Path $PSScriptRoot -Parent }
if (-not (Test-Path $Out)) { New-Item -ItemType Directory -Path $Out | Out-Null }
$out = Join-Path $Out 'FunCheat.dll'

$refs = @(
  (Join-Path $core 'BepInEx.dll'),
  (Join-Path $core '0Harmony.dll'),
  (Join-Path $managed 'Assembly-CSharp.dll'),
  (Join-Path $managed 'UnityEngine.dll'),
  (Join-Path $managed 'UnityEngine.CoreModule.dll'),
  (Join-Path $managed 'UnityEngine.IMGUIModule.dll'),
  (Join-Path $managed 'UnityEngine.InputLegacyModule.dll'),
  (Join-Path $managed 'UnityEngine.ImageConversionModule.dll'),
  (Join-Path $managed 'UnityEngine.TextRenderingModule.dll'),
  (Join-Path $managed 'UnityEngine.PhysicsModule.dll'),
  (Join-Path $managed 'UnityEngine.AudioModule.dll'),
  (Join-Path $managed 'UnityEngine.AnimationModule.dll'),
  (Join-Path $managed 'UnityEngine.ParticleSystemModule.dll'),
  (Join-Path $managed 'UnityEngine.AIModule.dll'),
  (Join-Path $managed 'UnityEngine.UIModule.dll'),
  (Join-Path $managed 'UnityEngine.UI.dll'),
  (Join-Path $managed 'UnityEngine.JSONSerializeModule.dll'),
  (Join-Path $managed 'netstandard.dll')
)
foreach ($r in $refs) { if (-not (Test-Path $r)) { throw "Missing reference: $r" } }

$music = Join-Path $Src 'NullStyleMusic.wav'
if (-not (Test-Path $music)) { throw "Missing music resource: $music" }

$sprite = Join-Path $Src 'NullSprite.png'
if (-not (Test-Path $sprite)) { throw "Missing sprite resource: $sprite" }

$scary = Join-Path $Src 'ScaryPitch.wav'
if (-not (Test-Path $scary)) { throw "Missing scary sound resource: $scary" }

$floor6 = Join-Path $Src 'Floor6Music.wav'
if (-not (Test-Path $floor6)) { throw "Missing floor 6 music resource: $floor6" }

$fireAlarm = Join-Path $Src 'FireAlarm.wav'
if (-not (Test-Path $fireAlarm)) { throw "Missing fire alarm resource: $fireAlarm" }

$fireTexture = Join-Path $Src 'FireTexture.png'
if (-not (Test-Path $fireTexture)) { throw "Missing fire texture resource: $fireTexture" }

$creditsMusic = Join-Path $Src 'CreditsMusic.wav'
if (-not (Test-Path $creditsMusic)) { throw "Missing credits music resource: $creditsMusic" }

$creditsBackground = Join-Path $Src 'CreditsBackground.png'
if (-not (Test-Path $creditsBackground)) { throw "Missing credits background resource: $creditsBackground" }

$nullFinale = Join-Path $Src 'NullStyleFinale.wav'
if (-not (Test-Path $nullFinale)) { throw "Missing null style finale resource: $nullFinale" }

$bloodyBaldi = Join-Path $Src 'BloodyBaldi.png'
if (-not (Test-Path $bloodyBaldi)) { throw "Missing bloody Baldi resource: $bloodyBaldi" }

$doorSign = Join-Path $Src 'DoorSign.png'
if (-not (Test-Path $doorSign)) { throw "Missing door sign resource: $doorSign" }

$bloodyPlaytime = Join-Path $Src 'BloodyPlaytime.png'
if (-not (Test-Path $bloodyPlaytime)) { throw "Missing bloody Playtime resource: $bloodyPlaytime" }

$style99Wavs = @(
  'Style99_PrincipalF1.wav',
  'Style99_PrincipalF4a.wav',
  'Style99_PrincipalF4b.wav',
  'Style99_PlaytimeMeet.wav',
  'Style99_PlaytimeFarewell.wav',
  'Style99_PlaytimeF6.wav',
  'Style99_BaldiF3.wav',
  'Style99_BaldiF6.wav',
  'BaldiVoice.wav',
  'BaldiVoiceEn.wav'
)
foreach ($w in $style99Wavs) {
  $p = Join-Path $Src $w
  if (-not (Test-Path $p)) { throw "Missing 99 Style voice resource: $p" }
}

$noteRu = Join-Path $Src 'NullNoteRu.png'
if (-not (Test-Path $noteRu)) { throw "Missing Null note (RU) resource: $noteRu" }

$noteEn = Join-Path $Src 'NullNoteEn.png'
if (-not (Test-Path $noteEn)) { throw "Missing Null note (EN) resource: $noteEn" }

$files = @(Get-ChildItem -Path $Src -Filter '*.cs' | ForEach-Object { $_.FullName })
if ($files.Count -eq 0) { throw "No C# sources in $Src" }

# WAV-ресурсы сжимаем gzip'ом (без потерь) и распаковываем уже в игре.
# Звук остаётся бит-в-бит тем же, но DLL заметно меньше.
$gzDir = Join-Path (Split-Path $out -Parent) 'resources_gz'
if (Test-Path $gzDir) { Remove-Item $gzDir -Recurse -Force }
New-Item -ItemType Directory -Path $gzDir | Out-Null

function Compress-Resource([string]$Path, [string]$Name) {
  $dst = Join-Path $gzDir ($Name + '.gz')
  $in = [System.IO.File]::OpenRead($Path)
  $outStream = [System.IO.File]::Create($dst)
  $gz = New-Object System.IO.Compression.GZipStream($outStream, [System.IO.Compression.CompressionLevel]::Optimal)
  $buf = New-Object byte[] 81920
  while (($n = $in.Read($buf, 0, $buf.Length)) -gt 0) { $gz.Write($buf, 0, $n) }
  $gz.Dispose(); $outStream.Dispose(); $in.Dispose()
  return $dst
}

$musicGz = Compress-Resource $music 'NullStyleMusic.wav'
$scaryGz = Compress-Resource $scary 'ScaryPitch.wav'
$floor6Gz = Compress-Resource $floor6 'Floor6Music.wav'
$fireAlarmGz = Compress-Resource $fireAlarm 'FireAlarm.wav'
$creditsMusicGz = Compress-Resource $creditsMusic 'CreditsMusic.wav'
$nullFinaleGz = Compress-Resource $nullFinale 'NullStyleFinale.wav'
$style99Gz = @{}
foreach ($w in $style99Wavs) {
  $style99Gz[$w] = Compress-Resource (Join-Path $Src $w) $w
}

$argList = @('/nologo', '/target:library', '/platform:anycpu', '/langversion:5',
  '/codepage:65001', '/optimize+', ('/out:' + $out))
foreach ($r in $refs) { $argList += ('/r:' + $r) }
$argList += ('/resource:' + $musicGz + ',OpenCodeCheats.NullStyleMusic.wav')
$argList += ('/resource:' + $sprite + ',OpenCodeCheats.NullSprite.png')
$argList += ('/resource:' + $scaryGz + ',OpenCodeCheats.ScaryPitch.wav')
$argList += ('/resource:' + $floor6Gz + ',OpenCodeCheats.Floor6Music.wav')
$argList += ('/resource:' + $fireAlarmGz + ',OpenCodeCheats.FireAlarm.wav')
$argList += ('/resource:' + $fireTexture + ',OpenCodeCheats.FireTexture.png')
$argList += ('/resource:' + $creditsMusicGz + ',OpenCodeCheats.CreditsMusic.wav')
$argList += ('/resource:' + $creditsBackground + ',OpenCodeCheats.CreditsBackground.png')
$argList += ('/resource:' + $nullFinaleGz + ',OpenCodeCheats.NullStyleFinale.wav')
$argList += ('/resource:' + $bloodyBaldi + ',OpenCodeCheats.BloodyBaldi.png')
$argList += ('/resource:' + $doorSign + ',OpenCodeCheats.DoorSign.png')
$argList += ('/resource:' + $bloodyPlaytime + ',OpenCodeCheats.BloodyPlaytime.png')
foreach ($w in $style99Wavs) {
  $argList += ('/resource:' + $style99Gz[$w] + ',OpenCodeCheats.' + $w)
}
$argList += ('/resource:' + $noteRu + ',OpenCodeCheats.NullNoteRu.png')
$argList += ('/resource:' + $noteEn + ',OpenCodeCheats.NullNoteEn.png')
$argList += $files

Write-Output "Compiling against: $Game"
& $csc @argList
if ($LASTEXITCODE -ne 0) { throw "csc failed with code $LASTEXITCODE" }
Get-Item $out | Select-Object FullName, Length, LastWriteTime
