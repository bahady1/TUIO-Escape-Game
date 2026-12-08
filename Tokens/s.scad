// ==========================================
// Tangible Table Token: Hand on 60mm Base
// ==========================================

$fn = 64; // Smoothness of curves

// --- Parameters (in mm) ---
base_diameter   = 60;   // Fits within 60x60 mm footprint
base_height     = 6;    // Thickness of the base
base_chamfer    = 1.2;  // Top edge bevel for smooth handling

// Bottom recess (for felt pad, conductive foam, or TUIO fiducial marker)
add_recess      = true;
recess_diameter = 46;
recess_depth    = 1.2;

// Hand proportions
hand_scale      = 1.0;  // Overall scale multiplier for the hand
hand_thickness  = 6.5;  // Extrusion depth/thickness of the hand
hand_tilt_angle = 12;   // Slight backward tilt (degrees) for visibility & grip

// --- Main Assembly ---
tangible_hand_token();

module tangible_hand_token() {
    // 1. Black Circular Base
    color("#1e1e1e")
    difference() {
        // Main cylinder with chamfered top
        union() {
            cylinder(d = base_diameter, h = base_height - base_chamfer);
            translate([0, 0, base_height - base_chamfer])
                cylinder(d1 = base_diameter, d2 = base_diameter - (base_chamfer * 2), h = base_chamfer);
        }
        
        // Optional bottom recess for marker / protective pad
        if (add_recess) {
            translate([0, 0, -0.05])
                cylinder(d = recess_diameter, h = recess_depth + 0.05);
        }
    }

    // 2. Stylized Upright Hand
    color("#f2f2f2")
    translate([0, -2, base_height - 0.5]) // Slight overlap for solid manifold union
    rotate([90 - hand_tilt_angle, 0, 0])
    scale([hand_scale, hand_scale, hand_scale])
    stylized_hand(thickness = hand_thickness);
}

// --- Helper Modules ---

// Rounded capsule segment between two 2D points
module capsule_2d(p1, p2, r1, r2) {
    hull() {
        translate(p1) circle(r = r1);
        translate(p2) circle(r = r2);
    }
}

// 3D Hand geometry built from smooth, rounded hulls
module stylized_hand(thickness = 6.5) {
    r_round = 1.8; // Edge rounding radius
    
    minkowski() {
        linear_extrude(height = max(0.1, thickness - 2 * r_round), center = true) {
            union() {
                // Wrist / Pedestal connection
                hull() {
                    translate([-6, 0]) circle(r = 4.5);
                    translate([6, 0])  circle(r = 4.5);
                    translate([-7, 8]) circle(r = 5.0);
                    translate([7, 8])  circle(r = 5.0);
                }

                // Palm
                hull() {
                    translate([-7.5, 8])  circle(r = 5.0);
                    translate([7.5, 8])   circle(r = 5.0);
                    translate([-9.5, 19]) circle(r = 4.2);
                    translate([9.0, 18])  circle(r = 4.2);
                }

                // Thumb (angled outward to the left)
                capsule_2d([-7.5, 10], [-15.5, 17.5], 3.4, 2.6);

                // Index Finger
                capsule_2d([-8.5, 19], [-10.0, 34.5], 2.7, 2.2);

                // Middle Finger
                capsule_2d([-2.8, 20], [-3.0, 38.0], 2.8, 2.3);

                // Ring Finger
                capsule_2d([2.8, 19.5], [3.5, 35.5], 2.7, 2.2);

                // Pinky Finger
                capsule_2d([8.2, 17.5], [10.0, 29.5], 2.4, 1.9);
            }
        }
        // Smooths all sharp edges for comfortable handling & clean 3D printing
        sphere(r = r_round, $fn = 24);
    }
}