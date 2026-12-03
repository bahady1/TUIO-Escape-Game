// Token 2 - Server room (BLUE). Turned to look around the server room.
// Pictogram: server rack with four units (drive slot + status light each). Smooth gear rim on top = "turn me"; round black base.
include <tokens_common.scad>

rack_b = 20;
rack_h = 30;
einheiten = 4;

module server2d() {
    bay_h = (rack_h - 2 * 2.2 - (einheiten - 1) * 1.6) / einheiten;   // 2.2 frame, 1.6 shelves
    // Rack frame with the bays cut out
    difference() {
        rundes_rechteck(rack_b, rack_h, 2);
        for (i = [0 : einheiten - 1])
            translate([0, rack_h / 2 - 2.2 - bay_h / 2 - i * (bay_h + 1.6)])
                rundes_rechteck(rack_b - 2 * 2.2, bay_h, 0.6);
    }
    // In every bay: a drive slot and a status light
    for (i = [0 : einheiten - 1])
        translate([0, rack_h / 2 - 2.2 - bay_h / 2 - i * (bay_h + 1.6)]) {
            translate([-2.2, 0]) rundes_rechteck(8.4, min_steg, 0.6);
            translate([5, 0]) circle(d = 2.6, $fn = 32);
        }
    // Feet
    for (x = [-6.5, 6.5]) translate([x, -rack_h / 2 - 1]) square([3, 2.4], center = true);
}

token(BLAU, gezahnt = false) {   // round black base, gear rim only on top
    zahn_rand();
    linear_extrude(motiv_h) server2d();
}
