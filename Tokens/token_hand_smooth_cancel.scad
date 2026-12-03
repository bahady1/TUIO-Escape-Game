// Token 4b - Hand for collecting items (YELLOW), version 2 "smooth wrist".
// Same grabbing hand from hand.glb as token_hand.scad (version 1, wrist pillar), but here the wrist
// has no pillar: the forearm bends down in a smooth arc and flows into the disk, like an arm
// reaching up out of the table. Fingertips and thumb tip touch the disk; the palm arches above it.
// No rim (not a turning token).
include <tokens_common.scad>

hand_scale   = 1.65;           // the bent forearm makes the footprint longer than version 1
hand_drehung = 0;              // turn the hand on the disk (degrees)

// Measured on hand_source.stl (source units):
src_boden    = -4.27;          // lowest point = thumb / finger tips
einsinken    = 0.25;           // tips sink this far into the disk -> small flat contact pads
wrist_y0     = 3.4;            // wrist end of the hand (capped)
slice_dicke  = 0.6;            // thickness of the wrist cross-section that is swept down
bogen_schritte = 12;           // smoothness of the bend
// Footprint after bending: y from about -4.7 (bent forearm) to 25.05 (fingertips), x -6.69 .. 7.68
src_mitte    = [0.49, 10.2];

ebene = src_boden + einsinken; // contact plane in source units

module hand_src() import("hand_source.stl", convexity = 10);

// Thin cross-section at the wrist end.
module wrist_slice() {
    intersection() {
        hand_src();
        translate([-20, wrist_y0 - 0.01, -20]) cube([40, slice_dicke, 40]);
    }
}

// Wrist slice turned down by angle a around an axis that lies on the contact plane under the wrist:
// a = 0 is the wrist itself, a = 90 points straight down into the disk.
module gebogen(a) {
    translate([0, wrist_y0, ebene]) rotate([a, 0, 0]) translate([0, -wrist_y0, -ebene]) children();
}

module unterarm_bogen() {
    for (i = [0 : bogen_schritte - 1])
        hull() {
            gebogen(90 * i / bogen_schritte) wrist_slice();
            gebogen(90 * (i + 1) / bogen_schritte) wrist_slice();
        }
    // continue a little further down so the arm is buried in the disk, not resting on it
    hull() {
        gebogen(90) wrist_slice();
        translate([0, 0, -3]) gebogen(90) wrist_slice();
    }
}

// Hand in source units, contact plane at z = 0, everything below cut off.
module hand_on_plane() {
    intersection() {
        translate([-16, -16, 0]) cube([32, 32, 20]);
        translate([-src_mitte[0], -src_mitte[1], -ebene])
            union() {
                hand_src();
                unterarm_bogen();
            }
    }
}

module hand3d() {
    rotate(hand_drehung) scale(hand_scale) hand_on_plane();
}

token(GELB, gezahnt = false) {
    hand3d();
}
