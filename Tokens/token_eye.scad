// Token (replaces the magnifier ring) - the EYE (YELLOW + black pupil). Put it on what you want to see
// and turn it: the camera travels towards the spot under the eye's centre.
//
// Shape: an almond-shaped eye, 90 x ~57 mm with the lashes - lid band, lashes on the upper lid, a SOLID
// iris (with engraved fibres on top) and a black pupil with an empty (sunken) highlight.
// The whole iris circle is solid, so the 48 mm Scape X sticker goes under it (centre of the eye).
//
// Two colours: part = "base" -> the black pupil, part = "top" -> everything yellow.
include <tokens_common.scad>

auge_breite = 90;    // corner to corner
auge_hoehe  = 50;    // lid to lid (outside, without lashes)
lid_breite  = 6;     // width of the lid band
hoehe       = 10;    // height of lids, lashes and iris (same as the 10 mm disks of the other tokens)
iris_d      = 50;    // solid iris (48 mm sticker underneath + 1 mm margin)
pupille_d   = 22;
pupille_h   = 11;    // pupil stands 1 mm above the iris
glanz_d     = 6;     // the highlight: an empty pocket in the pupil (not through - the sticker stays covered)
glanz_tief  = 2;
fasern      = 24;    // engraved fibre lines on top of the iris
faser_tief  = 0.8;
wimpern     = 7;
wimper_lang = 6;

a  = auge_breite / 2;
b  = auge_hoehe / 2;
Rc = (a * a + b * b) / (2 * b);
d  = Rc - b;

module mandel(r) {
    intersection() {
        translate([0, -d]) circle(r = r, $fn = 360);
        translate([0,  d]) circle(r = r, $fn = 360);
    }
}

module lider2d() {
    offset(r = 1) offset(delta = -1) difference() { mandel(Rc); mandel(Rc - lid_breite); }
}

module wimpern2d() {
    a0 = atan2(d, a);
    for (i = [0 : wimpern - 1]) {
        w = 90 + (i - (wimpern - 1) / 2) * (180 - 2 * a0 - 24) / (wimpern - 1);
        kipp = (w - 90) * 0.35;
        translate([0, -d]) rotate(w) translate([Rc - 1.5, 0]) rotate(kipp)
            offset(r = 0.6) polygon([[0, -1.6], [wimper_lang, -0.3], [wimper_lang, 0.3], [0, 1.6]]);
    }
}

module iris3d() {
    difference() {
        cylinder(d = iris_d, h = hoehe, $fn = 180);
        // room for the black pupil
        translate([0, 0, -0.01]) cylinder(d = pupille_d, h = hoehe + 0.02, $fn = 96);
        // engraved fibres
        for (k = [0 : fasern - 1]) rotate(k * 360 / fasern)
            translate([pupille_d / 2 + 2, -0.5, hoehe - faser_tief]) cube([iris_d / 2 - pupille_d / 2 - 4, 1, faser_tief + 0.01]);
    }
}

if (part == "all" || part == "base")
    color(farbe_basis) difference() {
        cylinder(d = pupille_d, h = pupille_h, $fn = 96);
        translate([-pupille_d * 0.2, pupille_d * 0.2, pupille_h - glanz_tief])
            cylinder(d = glanz_d, h = glanz_tief + 0.01, $fn = 48);
    }
if (part == "all" || part == "top")
    color(GELB) {
        linear_extrude(hoehe) difference() { union() { lider2d(); wimpern2d(); } circle(d = iris_d - 0.5, $fn = 180); }
        iris3d();
    }
