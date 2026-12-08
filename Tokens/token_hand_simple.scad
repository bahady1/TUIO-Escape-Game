// Hand token - SIMPLE, FLAT version (YELLOW on the black 60 mm disk): an open hand outline (palm, four
// rounded fingers, thumb), raised 3 mm like the pictograms on the other tokens. Sticker under the disk.
include <tokens_common.scad>

hand_h  = motiv_h;   // 3 mm, same as the other pictograms
hs      = 1.0;       // scale of the hand outline

module kapsel(p1, p2, d) hull() { translate(p1) circle(d = d, $fn = 48); translate(p2) circle(d = d, $fn = 48); }

module hand2d() {
    scale(hs) translate([1.5, -2]) offset(r = 0.8) offset(delta = -0.8) union() {
        // palm, a bit narrower at the wrist
        hull() {
            translate([-6, -12]) circle(d = 6, $fn = 48);
            translate([ 6, -12]) circle(d = 6, $fn = 48);
            translate([-9.5, 3]) circle(d = 6, $fn = 48);
            translate([ 9.5, 3]) circle(d = 6, $fn = 48);
        }
        // fingers: [x at the knuckle, length, spread]
        for (f = [[-9, 11, -1.5], [-3, 14, -0.5], [3, 15, 0.5], [9, 12, 1.5]])
            kapsel([f[0], 4], [f[0] + f[2], 4 + f[1]], 5);
        // thumb
        kapsel([-8, -6], [-17, 3], 5.6);
        // wrist
        hull() { translate([-5, -17]) square([10, 1]); translate([-6, -12]) circle(d = 6, $fn = 48); translate([6, -12]) circle(d = 6, $fn = 48); }
    }
}

token(GELB, gezahnt = false) {
    linear_extrude(hand_h) hand2d();
}
