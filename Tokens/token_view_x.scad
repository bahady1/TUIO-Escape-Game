// Token 1 (new look) - "X" view token (GREEN). Turn it to look towards the east / west walls.
// Pictogram: a big X with an arrow on each side (left / right = the direction the view moves).
// Smooth gear rim on top = "turn me"; round black base (sticker underneath, as before).
include <tokens_common.scad>

buchstabe_gr = 22;   // letter height in mm
pfeil_abstand = 17;  // distance of the arrows from the centre

module pfeil2d() {   // small rounded triangle pointing to +X
    offset(r = 0.8) polygon([[3.2, 0], [-2.2, 3.8], [-2.2, -3.8]]);
}

module view_x2d() {
    text("X", size = buchstabe_gr, font = "Liberation Sans:style=Bold", halign = "center", valign = "center");
    translate([ pfeil_abstand, 0]) pfeil2d();
    translate([-pfeil_abstand, 0]) rotate(180) pfeil2d();
}

token(GRUEN, gezahnt = false) {
    zahn_rand();
    linear_extrude(motiv_h) view_x2d();
}
