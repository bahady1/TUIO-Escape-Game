# Converts the first mesh of a .glb (glTF binary) to an ASCII STL so OpenSCAD can import() it.
# Usage: ./glb_to_stl.ps1 -In hand.glb -Out hand.stl
param([string]$In, [string]$Out)
Add-Type -Language CSharp -ReferencedAssemblies System.Web.Extensions -TypeDefinition @"
using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public static class Glb
{
    public static string Convert(string inPath, string outPath)
    {
        var b = File.ReadAllBytes(inPath);
        int jsonLen = BitConverter.ToInt32(b, 12);
        var json = Encoding.UTF8.GetString(b, 20, jsonLen);
        int binStart = 20 + jsonLen + 8;
        var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var root = (Dictionary<string, object>)ser.DeserializeObject(json);
        var accessors = (object[])root["accessors"];
        var views = (object[])root["bufferViews"];
        var mesh = (Dictionary<string, object>)((object[])root["meshes"])[0];
        var prim = (Dictionary<string, object>)((object[])mesh["primitives"])[0];
        var attrs = (Dictionary<string, object>)prim["attributes"];
        int posAcc = (int)attrs["POSITION"], idxAcc = (int)prim["indices"];

        float[] rawPos = ReadFloats(b, binStart, (Dictionary<string, object>)accessors[posAcc], views, 3);
        int[] rawIdx = ReadIndices(b, binStart, (Dictionary<string, object>)accessors[idxAcc], views);

        // 1) Weld vertices that share a position (glTF splits them at UV seams).
        var map = new Dictionary<string, int>();
        var posList = new List<float>();
        var remap = new int[rawPos.Length / 3];
        for (int i = 0; i < remap.Length; i++)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "{0:F4}|{1:F4}|{2:F4}", rawPos[i * 3], rawPos[i * 3 + 1], rawPos[i * 3 + 2]);
            int id;
            if (!map.TryGetValue(key, out id))
            {
                id = posList.Count / 3;
                map[key] = id;
                posList.Add(rawPos[i * 3]); posList.Add(rawPos[i * 3 + 1]); posList.Add(rawPos[i * 3 + 2]);
            }
            remap[i] = id;
        }
        var tris = new List<int>();
        for (int t = 0; t + 2 < rawIdx.Length; t += 3)
        {
            int a = remap[rawIdx[t]], c1 = remap[rawIdx[t + 1]], c2 = remap[rawIdx[t + 2]];
            if (a == c1 || c1 == c2 || a == c2) continue;   // degenerate after welding
            tris.Add(a); tris.Add(c1); tris.Add(c2);
        }

        // 2) Find boundary edges (used by one triangle) and close every hole with a fan cap.
        var edgeCount = new Dictionary<long, int>();
        Func<int, int, long> ek = (x, y) => x < y ? ((long)x << 32) | (uint)y : ((long)y << 32) | (uint)x;
        for (int t = 0; t < tris.Count; t += 3)
            for (int k = 0; k < 3; k++)
            {
                long e = ek(tris[t + k], tris[t + (k + 1) % 3]);
                int n; edgeCount.TryGetValue(e, out n); edgeCount[e] = n + 1;
            }
        var next = new Dictionary<int, int>();
        int nonManifold = 0;
        foreach (var kv in edgeCount) if (kv.Value > 2) nonManifold++;
        for (int t = 0; t < tris.Count; t += 3)
            for (int k = 0; k < 3; k++)
            {
                int a = tris[t + k], c = tris[t + (k + 1) % 3];
                if (edgeCount[ek(a, c)] == 1) next[a] = c;
            }
        int holes = 0, capTris = 0;
        var visited = new HashSet<int>();
        foreach (int start in new List<int>(next.Keys))
        {
            if (visited.Contains(start)) continue;
            var loop = new List<int>();
            int v = start;
            while (!visited.Contains(v) && next.ContainsKey(v)) { visited.Add(v); loop.Add(v); v = next[v]; }
            if (loop.Count < 3) continue;
            double cx = 0, cy = 0, cz = 0;
            foreach (int p in loop) { cx += posList[p * 3]; cy += posList[p * 3 + 1]; cz += posList[p * 3 + 2]; }
            int centre = posList.Count / 3;
            posList.Add((float)(cx / loop.Count)); posList.Add((float)(cy / loop.Count)); posList.Add((float)(cz / loop.Count));
            for (int i = 0; i < loop.Count; i++)
            {
                int a = loop[i], c = loop[(i + 1) % loop.Count];
                tris.Add(c); tris.Add(a); tris.Add(centre);     // reversed: faces outward
                capTris++;
            }
            holes++;
        }
        float[] pos = posList.ToArray();
        int[] idx = tris.ToArray();
        string report = string.Format(" | welded {0} -> {1} vertices, closed {2} hole(s) with {3} triangles, non-manifold edges: {4}",
            rawPos.Length / 3, pos.Length / 3, holes, capTris, nonManifold);

        var ci = CultureInfo.InvariantCulture;
        using (var w = new StreamWriter(outPath))
        {
            w.WriteLine("solid hand");
            for (int t = 0; t + 2 < idx.Length; t += 3)
            {
                w.WriteLine("facet normal 0 0 0\nouter loop");
                for (int k = 0; k < 3; k++)
                {
                    int v = idx[t + k] * 3;
                    w.WriteLine(string.Format(ci, "vertex {0} {1} {2}", pos[v], pos[v + 1], pos[v + 2]));
                }
                w.WriteLine("endloop\nendfacet");
            }
            w.WriteLine("endsolid hand");
        }
        return string.Format("{0} vertices, {1} triangles", pos.Length / 3, idx.Length / 3) + report;
    }

    static int Off(Dictionary<string, object> acc, object[] views, out int stride)
    {
        var view = (Dictionary<string, object>)views[(int)acc["bufferView"]];
        int off = view.ContainsKey("byteOffset") ? (int)view["byteOffset"] : 0;
        if (acc.ContainsKey("byteOffset")) off += (int)acc["byteOffset"];
        stride = view.ContainsKey("byteStride") ? (int)view["byteStride"] : 0;
        return off;
    }

    static float[] ReadFloats(byte[] b, int bin, Dictionary<string, object> acc, object[] views, int comps)
    {
        int stride; int off = bin + Off(acc, views, out stride);
        if (stride == 0) stride = comps * 4;
        int n = (int)acc["count"];
        var r = new float[n * comps];
        for (int i = 0; i < n; i++)
            for (int c = 0; c < comps; c++) r[i * comps + c] = BitConverter.ToSingle(b, off + i * stride + c * 4);
        return r;
    }

    static int[] ReadIndices(byte[] b, int bin, Dictionary<string, object> acc, object[] views)
    {
        int stride; int off = bin + Off(acc, views, out stride);
        int n = (int)acc["count"], type = (int)acc["componentType"];
        var r = new int[n];
        for (int i = 0; i < n; i++)
            r[i] = type == 5125 ? (int)BitConverter.ToUInt32(b, off + i * 4)
                 : type == 5123 ? BitConverter.ToUInt16(b, off + i * 2) : b[off + i];
        return r;
    }
}
"@
[Glb]::Convert((Resolve-Path $In).Path, $Out)
