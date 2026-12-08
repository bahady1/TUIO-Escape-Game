// Hand token (December 2026) - the November grabbing hand (YELLOW), FLIPPED upside down:
// it lies on its back with the palm and the curled fingers facing up, like a hand held open to receive
// something. No wrist stand. The back of the hand is cut FLAT and sits on the black 60 mm disk.
// Sticker under the disk, as before. No rim (not a turning token).
//
// hand_source.stl is hand.glb converted with tools/glb_to_stl.ps1 (closed solid).
include <tokens_common.scad>

hand_scale   = 1.9;     // source is ~14 x 22 units -> ~27 x 41 mm on the 60 mm disk
hand_drehung = 0;       // turn the hand on the disk (degrees)
flach        = 2.0;     // how much of the back is cut off to make it flat (source units, x1.9 = mm)

// Measured on hand_source.stl after turning it over (source units):
src_mitte = [-0.5, 14.23];   // centre of the footprint (x, y) after the flip
src_oben  = 4.57;            // highest point before the flip = lowest after it (the back of the hand)

module hand_src() import("hand_source.stl", convexity = 10);

// Turned over (rotation about the long axis, not a mirror), back of the hand on z = 0, cut flat.
module hand_flach() {
    intersection() {
        translate([-20, -20, 0]) cube([40, 40, 30]);
        translate([-src_mitte[0], -src_mitte[1], src_oben - flach])
            rotate([0, 180, 0]) hand_src();
    }
}

module hand3d() {
    rotate(hand_drehung) scale(hand_scale) hand_flach();
}

token(GELB, gezahnt = false) {
    translate([0, 0, -0.01]) hand3d();
}
