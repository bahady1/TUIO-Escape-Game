// Token 2 (new look) - "Y" view token (BLUE). Turn it to look towards the north / south walls.
// Pictogram: a big Y with an arrow above and below (up / down = the direction the view moves).
// Smooth gear rim on top = "turn me"; round black base (sticker underneath, as before).
include <tokens_common.scad>

buchstabe_gr = 22;   // letter height in mm
pfeil_abstand = 17;  // distance of the arrows from the centre

module pfeil2d() {   // small rounded triangle pointing to +X
    offset(r = 0.8) polygon([[3.2, 0], [-2.2, 3.8], [-2.2, -3.8]]);
}

module view_y2d() {
    text("Y", size = buchstabe_gr, font = "Liberation Sans:style=Bold", halign = "center", valign = "center");
    translate([0,  pfeil_abstand]) rotate(90) pfeil2d();
    translate([0, -pfeil_abstand]) rotate(-90) pfeil2d();
}

token(BLAU, gezahnt = false) {
    zahn_rand();
    linear_extrude(motiv_h) view_y2d();
}
