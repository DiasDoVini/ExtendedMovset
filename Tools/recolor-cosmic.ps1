# Repaints a vanilla sprite in the cosmic palette: every pixel is placed on a night-sky
# ramp by its brightness, from the deep violet void through magenta and teal up to
# starlight, and a sparse speckle of gold stands in for stars. The sprite's own shading
# survives because only the colour is replaced, never the shape.
#
# Usage:
#   recolor-cosmic.ps1 -Source in.png -Output out.png [-SpeckleRate 29] [-Gamma 1.0]
param(
    [Parameter(Mandatory = $true)][string]$Source,
    [Parameter(Mandatory = $true)][string]$Output,
    [int]$SpeckleRate = 29,
    [string]$Gamma = "1.0"
)

$invariant = [System.Globalization.CultureInfo]::InvariantCulture
$gammaValue = [double]::Parse($Gamma, $invariant)

Add-Type -AssemblyName System.Drawing

# The ramp, as brightness stops. Matches AstralFx's CosmicPalette.
$stops = @(
    @(0.00, 18, 8, 40),
    @(0.30, 125, 55, 215),
    @(0.58, 235, 75, 195),
    @(0.80, 75, 215, 235),
    @(1.00, 245, 238, 255)
)
$speckle = @(255, 214, 120)

function Get-Ramp([double]$t) {
    for ($i = 0; $i -lt $stops.Count - 1; $i++) {
        $a = $stops[$i]
        $b = $stops[$i + 1]
        if ($t -le $b[0] -or $i -eq $stops.Count - 2) {
            $span = [Math]::Max(0.0001, $b[0] - $a[0])
            $k = [Math]::Min(1.0, [Math]::Max(0.0, ($t - $a[0]) / $span))
            return @(
                [int]($a[1] + ($b[1] - $a[1]) * $k),
                [int]($a[2] + ($b[2] - $a[2]) * $k),
                [int]($a[3] + ($b[3] - $a[3]) * $k))
        }
    }
    return @($stops[-1][1], $stops[-1][2], $stops[-1][3])
}

$image = [System.Drawing.Bitmap]::FromFile((Resolve-Path $Source))

# The sprite's own darkest and brightest pixels, so the ramp spans all of it.
$low = 1.0
$high = 0.0
for ($y = 0; $y -lt $image.Height; $y++) {
    for ($x = 0; $x -lt $image.Width; $x++) {
        $p = $image.GetPixel($x, $y)
        if ($p.A -lt 16) { continue }
        $v = (0.299 * $p.R + 0.587 * $p.G + 0.114 * $p.B) / 255.0
        if ($v -lt $low) { $low = $v }
        if ($v -gt $high) { $high = $v }
    }
}
$span = [Math]::Max(0.01, $high - $low)

$result = New-Object System.Drawing.Bitmap $image.Width, $image.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

for ($y = 0; $y -lt $image.Height; $y++) {
    for ($x = 0; $x -lt $image.Width; $x++) {
        $p = $image.GetPixel($x, $y)

        if ($p.A -lt 16) {
            $result.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(0, 0, 0, 0))
            continue
        }

        $v = (0.299 * $p.R + 0.587 * $p.G + 0.114 * $p.B) / 255.0
        $t = [Math]::Pow(($v - $low) / $span, $gammaValue)
        $rgb = Get-Ramp $t

        # A fixed scatter of gold stars on the lit parts, never on the outline.
        if ($SpeckleRate -gt 0 -and $t -gt 0.35) {
            $hash = (([long]$x * 73856093) -bxor ([long]$y * 19349663)) -band 0x7fffffff
            if (($hash % $SpeckleRate) -eq 0) { $rgb = $speckle }
        }

        $result.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($p.A, $rgb[0], $rgb[1], $rgb[2]))
    }
}

$image.Dispose()
$result.Save($Output, [System.Drawing.Imaging.ImageFormat]::Png)
$result.Dispose()
Write-Output "Salvo: $Output"
