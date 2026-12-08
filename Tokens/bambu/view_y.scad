// Token 2 (new look) - "Y" view token (BLUE). Turn it to look towards the north / south walls.
// Pictogram: a big Y (no arrows).
// Smooth gear rim on top = "turn me"; round black base (sticker underneath, as before).
include <base.scad>

buchstabe_gr = 22;   // letter height in mm

module view_y2d() {
    text("Y", size = buchstabe_gr, font = "Liberation Sans:style=Bold", halign = "center", valign = "center");
}

token(BLAU, gezahnt = false) {
    zahn_rand();
    linear_extrude(motiv_h) view_y2d();
}
