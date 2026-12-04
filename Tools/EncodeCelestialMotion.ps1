# AI-assisted: Claude Code, 04.12.2026, turns the Celestial kit's frame sequences into the game's WebM videos. Reviewed by: pending.
#
# Encodes Tuana's Celestial UI kit animations (11_Motion) into VP8 WebM videos with alpha for Unity's VideoPlayer,
# into Assets/_Project/UI/Celestial/Motion. Run it again whenever the kit's frames change, then run
# Ashes > UI > Build Celestial Motion in Unity.
#
#   .\Tools\EncodeCelestialMotion.ps1 -Motion "C:\...\AshesForAGoddess_UI_Celestial\11_Motion" -Work "C:\Temp\CelestialFrames"
#
# What it makes (30 fps, a keyframe every second so loops and holds can seek):
#   V_Cel_Opening.webm         1920x1080  overlay only (286 frames)
#   V_Cel_Eclipse.webm         1920x2160  overlay on top, scene matte below (R = scene A, G = scene B) (139)
#   V_Cel_EmberBurn.webm       1920x2160  same (109)
#   V_Cel_AstrolabeIris.webm   1920x2160  same (97)
#   V_Cel_LoadingRitual.webm   1920x2160  same (217); the baked text ("THE THRONE HALL", the %, the proverb) is masked
#                              out of the overlay first, because the game draws them live
# Notes from 04.12.2026: Unity refused a stacked 1920x2160 video at ~19 Mbit/s, so Loading uses 9 Mbit/s; masking
# inside the same ffmpeg graph as the stacking also gave an unimportable file, so the mask is applied to PNGs first.
param(
    [Parameter(Mandatory = $true)][string]$Motion,
    [Parameter(Mandatory = $true)][string]$Work,
    [string]$Out = (Join-Path $PSScriptRoot "..\Assets\_Project\UI\Celestial\Motion"),
    [string]$Ffmpeg = "ffmpeg"
)
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force $Work, $Out | Out-Null
Add-Type -AssemblyName System.Drawing

function Unzip([string]$name, [string[]]$zips) {
    $dir = Join-Path $Work $name
    New-Item -ItemType Directory -Force $dir | Out-Null
    foreach ($z in $zips) { foreach ($f in (Get-ChildItem $z)) { Expand-Archive $f.FullName -DestinationPath $dir -Force } }
    return $dir
}

$opening = Unzip "Opening" @("$Motion\01_Opening\frames_overlay\*.zip")
$eclipse = Unzip "Eclipse" @("$Motion\02_Transition_Eclipse\frames_overlay\*.zip")
$eclipseM = Unzip "EclipseMatte" @("$Motion\02_Transition_Eclipse\Eclipse_Matte_PNG_1920x1080_30fps.zip")
$burn = Unzip "Burn" @("$Motion\03_Transition_EmberBurn\frames_overlay\*.zip")
$burnM = Unzip "BurnMatte" @("$Motion\03_Transition_EmberBurn\Burn_Matte_PNG_1920x1080_30fps.zip")
$iris = Unzip "Iris" @("$Motion\04_Transition_AstrolabeIris\Iris_Overlay_PNG_1920x1080_30fps.zip")
$irisM = Unzip "IrisMatte" @("$Motion\04_Transition_AstrolabeIris\Iris_Matte_PNG_1920x1080_30fps.zip")
$loading = Unzip "Loading" @("$Motion\06_LoadingRitual\frames_overlay\*.zip")
$loadingM = Unzip "LoadingMatte" @("$Motion\06_LoadingRitual\Loading_Matte_PNG_1920x1080_30fps.zip")

# Loading text mask: white keeps, black removes. Ring text r 238-270 around (960,540), the % (ellipse inside the
# dust ring), the proverb strip; edges blurred so nothing shows a hard cut.
$mask = Join-Path $Work "loading_textmask.png"
$bmp = New-Object System.Drawing.Bitmap 1920, 1080
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.Clear([System.Drawing.Color]::White)
$black = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::Black)
$ring = New-Object System.Drawing.Drawing2D.GraphicsPath
$ring.AddEllipse(960 - 270, 540 - 270, 540, 540); $ring.AddEllipse(960 - 238, 540 - 238, 476, 476)
$g.FillPath($black, $ring)
$g.FillEllipse($black, 960 - 86, 545 - 40, 172, 80)
$g.FillRectangle($black, 526, 862, 868, 56)
$g.Dispose(); $bmp.Save($mask); $bmp.Dispose()
$masked = Join-Path $Work "LoadingMasked"
New-Item -ItemType Directory -Force $masked | Out-Null
& $Ffmpeg -v error -y -framerate 30 -i "$loading\Loading_Overlay_%04d.png" -loop 1 -framerate 30 -i $mask `
    -filter_complex "[0:v]format=rgba,split[o][oa];[1:v]format=gray,gblur=sigma=2.5[mk];[oa]alphaextract[a];[a][mk]blend=all_mode=multiply:shortest=1[a2];[o][a2]alphamerge,format=rgba[v]" `
    -map "[v]" -frames:v 217 -start_number 0 "$masked\Loading_Masked_%04d.png"

function Encode([string]$name, [string]$overlay, [string]$matte, [string[]]$rate) {
    $target = Join-Path $Out ("V_Cel_" + $name + ".webm")
    $argv = @("-v", "error", "-y", "-framerate", "30", "-i", $overlay)
    if ($matte) {
        $argv += @("-framerate", "30", "-i", $matte, "-filter_complex", "[0:v]format=rgba[o];[1:v]format=rgba[m];[o][m]vstack=inputs=2[v]", "-map", "[v]")
    } else {
        $argv += @("-vf", "format=rgba")
    }
    $argv += @("-r", "30", "-c:v", "libvpx", "-pix_fmt", "yuva420p", "-auto-alt-ref", "0") + $rate +
        @("-deadline", "good", "-cpu-used", "2", "-g", "30", "-an", $target)
    & $Ffmpeg @argv
    "{0}: {1:N1} MB" -f (Split-Path $target -Leaf), ((Get-Item $target).Length / 1MB)
}

$high = @("-crf", "8", "-b:v", "14M")
$loadingRate = @("-crf", "10", "-b:v", "9M", "-maxrate", "12M", "-bufsize", "12M")
Encode "Opening" "$opening\Opening_Overlay_%04d.png" $null $high
Encode "Eclipse" "$eclipse\Eclipse_Overlay_%04d.png" "$eclipseM\Eclipse_Matte_%04d.png" $high
Encode "EmberBurn" "$burn\Burn_Overlay_%04d.png" "$burnM\Burn_Matte_%04d.png" $high
Encode "AstrolabeIris" "$iris\Iris_Overlay_%04d.png" "$irisM\Iris_Matte_%04d.png" $high
Encode "LoadingRitual" "$masked\Loading_Masked_%04d.png" "$loadingM\Loading_Matte_%04d.png" $loadingRate
"Done. In Unity: Ashes > UI > Build Celestial Motion."
