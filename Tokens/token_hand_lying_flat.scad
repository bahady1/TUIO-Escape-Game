// Hand token - a hand lying FLAT on the table, back of the hand up, fingers spread, NO base disk
// (YELLOW, one piece). Made as a smooth "pillow" relief of a hand outline: flat bottom, rounded edges,
// the back of the hand higher (12 mm) than the fingers (8 mm).
// The 48 mm Scape X sticker goes under the back of the hand, centred on [0, 0] (the tracked point).
// About 115 x 140 mm.
include <tokens_common.scad>

hs        = 1.0;   // overall scale (1.0 = the back of the hand is just big enough for the sticker)
hand_h    = 12;    // height of the back of the hand
finger_h  = 8;     // height of the fingers and the thumb
schritte  = 26;    // smoothness of the rounded edges (more = smoother, slower)
sticker_d = 48;

$fn = 48;
module c(p, d) translate(p) circle(d = d);

// ---------- 2D outlines ----------
// back of the hand + wrist (cut off straight at the wrist)
module ruecken2d() {
    intersection() {
        hull() {
            c([-24, 30], 16); c([-8, 35], 16); c([8, 33], 16); c([23, 27], 14);   // knuckles
            c([-27, -10], 18); c([25, -12], 16);                                  // sides of the hand
            c([-17, -32], 16); c([15, -32], 16);                                  // where the wrist starts
            c([-14, -58], 16); c([13, -58], 16);                                  // wrist
        }
        translate([-100, -54]) square(200);
    }
}

// a finger from knuckle k in direction a (degrees, + = towards the thumb), 3 segments, width w at the base
module finger2d(k, a, l, w) {
    d  = [-sin(a), cos(a)];
    j1 = k + d * l[0]; j2 = j1 + d * l[1]; t = j2 + d * (l[2] - w * 0.3);
    hull() { c(k, w);         c(j1, w * 0.92); }
    hull() { c(j1, w * 0.92); c(j2, w * 0.85); }
    hull() { c(j2, w * 0.85); c(t, w * 0.78); }
}

module finger_alle2d() {
    finger2d([-22, 30], 13,  [25, 16, 12], 16.5);   // index
    finger2d([ -7, 33],  4,  [28, 18, 13], 17);     // middle
    finger2d([  8, 31], -6,  [26, 17, 12], 16);     // ring
    finger2d([ 22, 27], -17, [20, 13, 10], 14);     // little finger
    hull() { c([-24, -14], 22); c([-38, 0], 19); }  // ball of the thumb
    finger2d([-38, 0], 52, [16, 14, 12], 18);        // thumb
}

// ---------- "pillow": rounded relief of a 2D outline (quarter-ellipse edge, flat top) ----------
module kissen(h, rand) {
    for (i = [0 : schritte - 1]) {
        f0 = i / schritte;                         // 0 .. 1 up the edge
        z0 = h * f0;
        // how far the outline is pulled in at this height: rounded edge + a gentle dome on top
        ein = rand * (0.4 * f0 + 0.6 * (1 - sqrt(1 - pow(f0, 2))));
        translate([0, 0, z0]) linear_extrude(h / schritte + 0.01) offset(r = -ein) children();
    }
}

color(GELB) scale([hs, hs, 1]) {
    kissen(hand_h, 26) ruecken2d();       // wide rounding -> domed back of the hand
    kissen(finger_h, 8) finger_alle2d();
}

// Preview only: where the sticker goes ('%' is not exported).
%translate([0, 0, -0.6]) cylinder(d = sticker_d, h = 0.5, $fn = 96);
