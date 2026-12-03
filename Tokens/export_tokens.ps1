# Exports every token as two STLs (black base + coloured top) and a preview image.
# Usage (PowerShell, from this folder):  ./export_tokens.ps1
param([string]$OpenScad = "Z:\Program Files\OpenSCAD\openscad.exe")

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $here "stl"
$img  = Join-Path $here "preview"
New-Item -ItemType Directory -Force $out, $img | Out-Null

$tokens = @(
    @{ file = "token_lab_computer.scad"; name = "token_lab_computer"; colour = "green"  },
    @{ file = "token_server.scad";       name = "token_server";       colour = "blue"   },
    @{ file = "token_key.scad";          name = "token_key";          colour = "yellow" },
    @{ file = "token_hand.scad";         name = "token_hand";         colour = "yellow" },
    @{ file = "token_hand_smooth.scad";  name = "token_hand_smooth";  colour = "yellow" },
    @{ file = "token_hand_portal.scad";  name = "token_hand_portal";  colour = "yellow" }
)

# Magnifying-glass ring: one piece, one colour.
$ring = Join-Path $here "token_magnifier_ring.scad"
& $OpenScad -o (Join-Path $out "token_magnifier_ring_yellow.stl") $ring 2>&1 | Out-Null
& $OpenScad -o (Join-Path $img "token_magnifier_ring.png") --imgsize=900,900 --camera=0,0,0,50,0,30,420 --colorscheme=Tomorrow $ring 2>&1 | Out-Null
"token_magnifier_ring_yellow.stl               exported"

foreach ($t in $tokens) {
    $src = Join-Path $here $t.file
    $jobs = @(
        @{ part = "base"; target = Join-Path $out "$($t.name)_base_black.stl" },
        @{ part = "top";  target = Join-Path $out "$($t.name)_top_$($t.colour).stl" },
        @{ part = "all";  target = Join-Path $out "$($t.name)_single_extruder.stl" }
    )
    foreach ($j in $jobs) {
        & $OpenScad -o $j.target "-Dpart=\`"$($j.part)\`"" $src 2>&1 | Out-Null
        "{0,-45} {1,10:N0} bytes" -f (Split-Path -Leaf $j.target), (Get-Item $j.target).Length
    }
    $png = Join-Path $img "$($t.name).png"
    & $OpenScad -o $png --imgsize=900,900 --camera=0,0,8,50,0,30,150 --colorscheme=Tomorrow $src 2>&1 | Out-Null
    "{0,-45} preview" -f (Split-Path -Leaf $png)
}
