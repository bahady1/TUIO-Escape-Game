// Shared parts for the LAB 24 escape room TUIO tokens.
// Sizes follow kompass_scheibe_nis_v10.scad: 60 mm disk, 10 mm high, motif ~3 mm raised.
//
// Two colours: the disk (base) is printed black, everything above it (top) in the token colour.
//   part = "all"  -> coloured preview of the whole token
//   part = "base" -> only the black disk         (export as <object>_base_black.stl)
//   part = "top"  -> only the coloured top layer (export as <object>_top_<colour>.stl)
// Single-extruder printers: print "all" and pause / change filament at Z = scheibe_h (10 mm).

$fn = 96;

// ---------- Parameters ----------
scheibe_d    = 60;     // disk diameter (as in the example)
scheibe_h    = 10;     // disk height (as in the example)
kante        = 1.0;    // chamfer on top and bottom edge (comfortable to hold, no elephant foot)
motiv_h      = 3.0;    // height of the coloured pictogram above the disk
rand_h       = 3.0;    // height of the coloured rim
min_steg     = 1.6;    // smallest feature width used in the pictograms (durability)

// Optional pocket under the disk for a marker pad / sticker (0 = flat bottom).
marker_d     = 0;      // e.g. 40
marker_tiefe = 0;      // e.g. 0.6

// "Gear but smoother" for tokens that are turned: sinusoidal lobes, no sharp teeth.
zahn_anzahl  = 16;
zahn_amp_rand = 1.0;   // lobe depth of the coloured rim
zahn_amp_seite = 0.8;  // lobe depth of the black side (grip)
rand_breite  = 3.2;    // width of the coloured rim

part = "all";          // "all" | "base" | "top"

farbe_basis = [0.08, 0.08, 0.08];
GRUEN = [0.18, 0.62, 0.27];
BLAU  = [0.12, 0.44, 0.85];
GELB  = [0.96, 0.77, 0.10];

R = scheibe_d / 2;

// ---------- 2D helpers ----------
// Smooth gear outline: r(a) = r_mid + amp * cos(n * a)
module glatt_zahnrad(r_mid, amp, n = zahn_anzahl, steps = 360) {
    polygon([for (i = [0 : steps - 1])
        let (a = i * 360 / steps, r = r_mid + amp * cos(n * a)) [r * cos(a), r * sin(a)]]);
}

module rundes_rechteck(b, h, r) {
    offset(r) square([b - 2 * r, h - 2 * r], center = true);
}

// ---------- Base (black) ----------
// Extrudes a 2D outline with chamfered top and bottom edges.
module mit_fase(h, c, r_ref) {
    k = (r_ref - c) / r_ref;
    linear_extrude(c, scale = 1 / k) scale(k) children();
    translate([0, 0, c]) linear_extrude(h - 2 * c) children();
    translate([0, 0, h - c]) linear_extrude(c, scale = k) children();
}

// gezahnt = true: black side follows the smooth gear (grip for turning)
module basis(gezahnt = false) {
    difference() {
        if (gezahnt)
            mit_fase(scheibe_h, kante, R) glatt_zahnrad(R - zahn_amp_seite, zahn_amp_seite);
        else
            mit_fase(scheibe_h, kante, R) circle(r = R, $fn = 180);
        if (marker_d > 0 && marker_tiefe > 0)
            translate([0, 0, -0.01]) cylinder(d = marker_d, h = marker_tiefe + 0.01);
    }
}

// ---------- Top (colour) ----------
// Rim that follows the gear lobes, sitting on the flat top of the disk.
module zahn_rand() {
    r_mid = R - kante - zahn_amp_rand - 0.6;
    linear_extrude(rand_h)
        difference() {
            glatt_zahnrad(r_mid, zahn_amp_rand);
            circle(r = r_mid - zahn_amp_rand - rand_breite + 1, $fn = 180);
        }
}

// Plain round rim for tokens that are not turned (key, hand).
module glatter_rand() {
    linear_extrude(rand_h)
        difference() {
            circle(r = R - kante - 0.6, $fn = 180);
            circle(r = R - kante - 0.6 - 2.2, $fn = 180);
        }
}

// ---------- Assembly ----------
// children(0) = coloured top (rim + pictogram), built from z = 0 upwards.
module token(farbe, gezahnt) {
    if (part == "all" || part == "base")
        color(farbe_basis) basis(gezahnt);
    if (part == "all" || part == "top")
        color(farbe) translate([0, 0, scheibe_h]) children();
}
