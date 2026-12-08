// Key token (new look) - a normal house / cylinder key, no disk under it (YELLOW, one piece).
// Shape like a modern door key: a rounded head, a blade with two grooves along it, cuts (teeth) on one
// edge and an angled tip. Lies flat on the table.
//
// The HOLE is in the centre of the head. The 48 mm Scape X sticker goes under the head, centred on the hole,
// and covers it from below (it still lies flat on the table). Tracked point = centre of the head.
// About 155 x 58 mm, 6 mm high.
include <tokens_common.scad>

kopf_l    = 76;    // head length (along the key)
kopf_b    = 58;    // head width
dicke     = 6;     // head thickness
loch_d    = 18;    // key-ring hole, in the centre of the head
sticker_d = 48;
sticker_mitte = [0, 0];   // sticker centre = head centre (it covers the hole from below)

blatt_l   = 74;    // blade length (from the head edge)
blatt_b   = 22;    // blade width
blatt_h   = 5;     // blade thickness
rille_t   = 1.0;   // depth of the grooves along the blade
// cuts on the lower edge: [position along the blade, depth]
schnitte  = [[12, 6], [24, 3.5], [36, 7], [48, 4], [60, 5.5]];
schnitt_b = 8;     // width of a cut at the edge
spitze    = 10;    // length of the angled tip

x_blatt = kopf_l / 2 - 6;   // the blade starts a little inside the head

module blatt2d() {
    x0 = x_blatt; x1 = x_blatt + blatt_l;
    yo = blatt_b / 2; yu = -blatt_b / 2;
    difference() {
        // blade with the angled tip (the top edge stays straight, the tip slopes down to the cut edge)
        polygon([[x0, yo], [x1, yo], [x1 + 2, yo - 3], [x1 - spitze + 4, yu], [x0, yu]]);
        // cuts: trapezoids with a flat bottom
        for (s = schnitte) {
            x = kopf_l / 2 + s[0];
            polygon([[x - schnitt_b / 2, yu - 0.1], [x + schnitt_b / 2, yu - 0.1],
                     [x + schnitt_b / 4, yu + s[1]], [x - schnitt_b / 4, yu + s[1]]]);
        }
    }
    // shoulder: a small step where the blade meets the head (on the cut side)
    translate([x0, yu - 3]) offset(r = 1) offset(delta = -1) square([10, blatt_b / 2 + 3]);
}

color(GELB) difference() {
    union() {
        // head with a soft chamfer on the top edge
        hull() {
            linear_extrude(dicke - 1) kopf2d_aussen();
            linear_extrude(dicke) offset(delta = -1) kopf2d_aussen();
        }
        linear_extrude(blatt_h) blatt2d();
    }
    // hole through the head
    translate([0, 0, -1]) cylinder(d = loch_d, h = dicke + 2, $fn = 64);
    // line across the head, just before the blade (like on a real key)
    translate([kopf_l / 2 - 14, -kopf_b / 2, dicke - 0.8]) cube([1.2, kopf_b, 1]);
    // two grooves along the blade
    for (y = [-3, 4.5]) translate([kopf_l / 2 + 2, y - 1, blatt_h - rille_t]) cube([blatt_l - spitze - 6, 2, rille_t + 0.1]);
}

module kopf2d_aussen() scale([kopf_l / kopf_b, 1]) circle(d = kopf_b, $fn = 180);

// Preview only: where the sticker goes (not exported - '%' is ignored in STL export).
%translate([sticker_mitte[0], sticker_mitte[1], -0.6]) cylinder(d = sticker_d, h = 0.5, $fn = 96);
