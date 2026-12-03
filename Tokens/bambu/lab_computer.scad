// Token 1 - Main computer lab (GREEN). Turned to look around the lab.
// Pictogram: computer monitor on a stand. Smooth gear rim on top = "turn me"; round black base.
include <tokens_common.scad>

module computer2d() {
    // Monitor with the screen cut out (black disk shows through as the screen)
    translate([0, 3.5])
        difference() {
            rundes_rechteck(30, 20, 2.2);
            rundes_rechteck(30 - 2 * 2.6, 20 - 2 * 2.6, 0.8);
        }
    // Small "window" on the screen so it reads as a display
    translate([-4.5, 6]) rundes_rechteck(12, 5, 0.8);
    translate([4.5, 0.6]) rundes_rechteck(7, 2.2, 0.6);
    // Stand and foot
    translate([0, -8.6]) square([4.4, 4.4], center = true);
    translate([0, -12]) rundes_rechteck(17, 3.2, 1.4);
}

token(GRUEN, gezahnt = false) {   // round black base, gear rim only on top
    zahn_rand();
    linear_extrude(motiv_h) computer2d();
}
