# Tokens

| Object | ID | Parts |
|---|---|---|
| X (view east / west) | 5 | `view_x_base_black.stl` (black) + `view_x_top_green.stl` (green) – or `view_x_single_extruder_black_green.stl` |
| Y (view north / south) | 7 | `view_y_base_black.stl` (black) + `view_y_top_blue.stl` (blue) – or `view_y_single_extruder_black_blue.stl` |
| Eye | 1 | `eye_base_black.stl` (black pupil) + `eye_top_yellow.stl` (yellow) – or `eye_single_extruder_black_yellow.stl` |
| Key | 4 | `key_yellow.stl` (yellow, one piece) |
| Hand | 6 | `hand_base_black.stl` (black) + `hand_top_yellow.stl` (yellow) – or `hand_single_extruder_black_yellow.stl` |

Single extruder: change filament from black to the colour at Z = 10 mm.

Source files: `view_x.scad`, `view_y.scad`, `eye.scad`, `key.scad`, `hand.scad` (all use `base.scad`).
