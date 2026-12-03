// Token 4c - Hand for collecting items (YELLOW), version 3 "hand from below".
// The idea: an arm comes up from under the table, through an opening in the base (black collar),
// bends over at the wrist and reaches down so that ALL fingers touch the surface - like grabbing an item.
// Touching the base: the four fingertips, the thumb tip and the wrist/forearm (through the collar).
// NOT touching: the palm, which arches above the base.
// Hand v1 (token_hand.scad) and v2 (token_hand_smooth.scad) are unchanged.
include <tokens_common.scad>

hand_scale   = 1.65;
hand_drehung = 0;              // turn the hand on the disk (degrees)

// Measured on hand_source.stl (source units):
src_boden    = -4.27;          // lowest point = thumb / finger tips
einsinken    = 0.25;           // tips sink this far into the disk -> flat contact pads
wrist_y0     = 3.4;            // wrist end of the hand (capped)
slice_dicke  = 0.6;            // thickness of the wrist cross-section that is swept down
bogen_schritte = 14;           // smoothness of the bend
src_mitte    = [0.49, 10.2];   // footprint centre after the bend

// Black collar = the opening the arm comes through.
kragen_h      = 2.2;           // height above the disk (mm)
kragen_breite = 2.4;           // width of the collar band (mm)
kragen_spalt  = 0.3;           // gap between collar and arm (mm)

ebene = src_boden + einsinken; // contact plane in source units

// Fingertip areas [x_min, x_max, y_min, y_max] (source units, from the underside height map).
finger_spitzen = [
    [-7.2, -4.6, 19.5, 21.8],
    [-4.6, -1.6, 22.2, 25.1],
    [-1.6,  2.0, 22.2, 25.1],
    [ 2.0,  6.0, 22.2, 25.1]
];

module hand_src() import("hand_source.stl", convexity = 10);

module wrist_slice() {
    intersection() {
        hand_src();
        translate([-20, wrist_y0 - 0.01, -20]) cube([40, slice_dicke, 40]);
    }
}

// a = 0: wrist itself; a = 90: pointing straight down into the base.
module gebogen(a) {
    translate([0, wrist_y0, ebene]) rotate([a, 0, 0]) translate([0, -wrist_y0, -ebene]) children();
}

// Forearm: from straight down (coming out of the base) bending up into the wrist.
module unterarm() {
    for (i = [0 : bogen_schritte - 1])
        hull() {
            gebogen(90 * i / bogen_schritte) wrist_slice();
            gebogen(90 * (i + 1) / bogen_schritte) wrist_slice();
        }
    // the part below the surface: the arm continues down "under the table"
    hull() {
        gebogen(90) wrist_slice();
        translate([0, 0, -4]) gebogen(90) wrist_slice();
    }
}

// Every fingertip continues straight down to the surface.
module finger_stuetzen() {
    for (b = finger_spitzen)
        hull() {
            intersection() {
                hand_src();
                translate([b[0], b[2], -20]) cube([b[1] - b[0], b[3] - b[2], 40]);
            }
            translate([0, 0, -4])
                intersection() {
                    hand_src();
                    translate([b[0], b[2], -20]) cube([b[1] - b[0], b[3] - b[2], 40]);
                }
        }
}

module in_scheibe() {   // source units -> mm on the disk (z = 0 is the disk top)
    rotate(hand_drehung) scale(hand_scale) translate([-src_mitte[0], -src_mitte[1], -ebene]) children();
}

module hand3d() {
    intersection() {
        translate([-28, -28, 0]) cube([56, 56, 40]);
        in_scheibe() union() {
            hand_src();
            unterarm();
            finger_stuetzen();
        }
    }
}

// Footprint of the arm where it comes out of the base (2D, mm).
module arm_fuss2d() {
    projection(cut = true)
        translate([0, 0, -0.5]) intersection() {
            translate([-28, -28, 0]) cube([56, 56, 1]);
            in_scheibe() unterarm();
        }
}

module kragen() {
    linear_extrude(kragen_h)
        difference() {
            offset(r = kragen_spalt + kragen_breite) arm_fuss2d();
            offset(r = kragen_spalt) arm_fuss2d();
        }
}

// ---------- Assembly (the collar belongs to the black base) ----------
if (part == "all" || part == "base")
    color(farbe_basis) {
        basis(false);
        translate([0, 0, scheibe_h]) kragen();
    }
if (part == "all" || part == "top")
    color(GELB) translate([0, 0, scheibe_h]) hand3d();
