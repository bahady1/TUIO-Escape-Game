// Token 5 - Magnifying glass (YELLOW), just the ring.
// Outer diameter 180 mm, band width 16 mm (inner opening 148 mm), nothing in the middle,
// no top layer: printed in one piece, all yellow.
include <tokens_common.scad>

ring_aussen_d = 180;   // outer diameter
ring_breite   = 16;    // width of the band  -> inner diameter = 180 - 2 * 16 = 148
ring_hoehe    = 10;    // height (same as the other tokens; change to 20 for a 2 cm tall ring)
ring_kante    = 1.0;   // chamfer on all four edges

module ring_profil() {
    ra = ring_aussen_d / 2;
    ri = ra - ring_breite;
    c  = ring_kante;
    h  = ring_hoehe;
    polygon([[ri + c, 0], [ra - c, 0], [ra, c], [ra, h - c], [ra - c, h],
             [ri + c, h], [ri, h - c], [ri, c]]);
}

color(GELB) rotate_extrude($fn = 240) ring_profil();
