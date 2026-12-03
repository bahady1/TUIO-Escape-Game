// Token 4 - Hand for collecting items (YELLOW).
// Shape: the grabbing hand from hand.glb, palm down, as if reaching for an item.
// All four fingertips, the thumb tip and the wrist touch the disk; the palm arches above it.
// No rim (not a turning token).
//
// hand_source.stl is hand.glb converted with tools/glb_to_stl.ps1
// (seam vertices welded, open wrist end capped -> closed solid that OpenSCAD can combine).
include <tokens_common.scad>

hand_scale = 1.9;              // source is ~21.6 x 14.4 units -> ~41 x 27 mm on the 60 mm disk
hand_drehung = 0;              // turn the hand on the disk (degrees)

// Measured on hand_source.stl (source units):
src_mitte    = [0.49, 14.23];  // centre of the footprint (x, y)
src_boden    = -4.27;          // lowest point = thumb / finger tips
einsinken    = 0.25;           // tips sink this far into the disk -> small flat contact pads (~0.5 mm)
wrist_y      = [3.4, 5.6];     // wrist end of the hand (y range) that becomes the stand

module hand_src() import("hand_source.stl", convexity = 10);

// Fingertip areas (source units, measured on the underside height map of hand_source.stl):
// [x_min, x_max, y_min, y_max]. Each tip is extended straight down so every finger rests on the disk.
finger_spitzen = [
    [-7.2, -4.6, 19.5, 21.8],   // outer finger
    [-4.6, -1.6, 22.2, 25.1],   // next finger
    [-1.6,  2.0, 22.2, 25.1],   // middle finger (was ~1 mm above the disk)
    [ 2.0,  6.0, 22.2, 25.1]    // finger next to the thumb (was ~3 mm above the disk)
];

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

// Slice of the wrist, used to build the stand under it.
module wrist_slice() {
    intersection() {
        hand_src();
        translate([-20, wrist_y[0] - 1, -20]) cube([40, wrist_y[1] - wrist_y[0] + 1, 40]);
    }
}

// Hand in source units, contact plane at z = 0, everything below cut off.
module hand_on_plane() {
    intersection() {
        translate([-15, -15, 0]) cube([30, 30, 20]);
        translate([-src_mitte[0], -src_mitte[1], -(src_boden + einsinken)])
            union() {
                hand_src();
                // All four fingertips continue straight down to the disk.
                finger_stuetzen();
                // Forearm stand: the wrist continues straight down to the disk.
                hull() {
                    wrist_slice();
                    translate([0, 0, -10]) wrist_slice();
                }
            }
    }
}

module hand3d() {
    rotate(hand_drehung) scale(hand_scale) hand_on_plane();
}

token(GELB, gezahnt = false) {
    hand3d();
}
