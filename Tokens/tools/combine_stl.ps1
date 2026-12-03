# Combines several ASCII STL files into one STL, each moved by its own X/Y offset (mm).
# Usage: ./combine_stl.ps1 -Out all.stl -Parts @(@{ file = "a.stl"; x = 0; y = 0 }, ...)
param([string]$Out, [object[]]$Parts)
Add-Type -Language CSharp -TypeDefinition @"
using System;
using System.IO;
using System.Globalization;

public static class StlCombine
{
    public static int Append(StreamWriter w, string path, double dx, double dy)
    {
        var ci = CultureInfo.InvariantCulture;
        int tris = 0;
        foreach (var raw in File.ReadLines(path))
        {
            var t = raw.Trim();
            if (t.StartsWith("solid") || t.StartsWith("endsolid")) continue;
            if (t.StartsWith("vertex"))
            {
                var s = t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                double x = double.Parse(s[1], ci) + dx, y = double.Parse(s[2], ci) + dy, z = double.Parse(s[3], ci);
                w.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", x, y, z));
                continue;
            }
            if (t.StartsWith("facet")) tris++;
            w.WriteLine(t);
        }
        return tris;
    }
}
"@
$w = New-Object IO.StreamWriter($Out)
$w.WriteLine("solid lab24_tokens")
$total = 0
foreach ($p in $Parts) {
    $n = [StlCombine]::Append($w, (Resolve-Path $p.file).Path, [double]$p.x, [double]$p.y)
    "{0,-45} at ({1,6}, {2,6})  {3,6} triangles" -f (Split-Path -Leaf $p.file), $p.x, $p.y, $n
    $total += $n
}
$w.WriteLine("endsolid lab24_tokens")
$w.Close()
"total: $total triangles -> $Out"
