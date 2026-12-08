// Token 1 (new look) - "X" view token (GREEN). Turn it to look towards the east / west walls.
// Pictogram: a big X (no arrows).
// Smooth gear rim on top = "turn me"; round black base (sticker underneath, as before).
include <base.scad>

buchstabe_gr = 22;   // letter height in mm

module view_x2d() {
    text("X", size = buchstabe_gr, font = "Liberation Sans:style=Bold", halign = "center", valign = "center");
}

token(GRUEN, gezahnt = false) {
    zahn_rand();
    linear_extrude(motiv_h) view_x2d();
}
