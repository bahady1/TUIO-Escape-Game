// Token 3 - Door key (YELLOW).
// Pictogram: classic door key. No rim (not a turning token).
include <tokens_common.scad>

key_scale = 1.25;   // fills the disk better; outermost point stays inside the rim

module schluessel2d() {
    scale(key_scale) rotate(-30) {
        // Bow (ring) with a hole
        translate([-11, 0])
            difference() {
                circle(d = 15, $fn = 64);
                circle(d = 7, $fn = 48);
            }
        // Shaft
        translate([4.5, 0]) square([20, 3.6], center = true);
        // Bits (teeth)
        translate([11.4, -3.4]) square([3, 4], center = true);
        translate([7.0, -2.9]) square([2.4, 3], center = true);
        // Collar between bow and shaft
        translate([-2.5, 0]) square([2.2, 6], center = true);
    }
}

token(GELB, gezahnt = false) {
    linear_extrude(motiv_h) schluessel2d();
}
