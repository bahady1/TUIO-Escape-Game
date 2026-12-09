# LAB 24 – TUIO tokens (OpenSCAD)

## New designs (December 2026)

| Token | File | Colours | Sticker | Used for |
|---|---|---|---|---|
| **X** (view east / west) | `token_view_x.scad` | black disk + green X, side arrows, gear rim | under the disk | was the lab token (ID 5) |
| **Y** (view north / south) | `token_view_y.scad` | black disk + blue Y, up/down arrows, gear rim | under the disk | was the server token (ID 7) |
| **Eye** (replaces the ring) | `token_eye.scad` | yellow lids, lashes, solid iris + **black pupil** | under the **iris** (Ø 50) | was the ring (ID 1) |
| **Key** (house key, no base) | `token_key_plain.scad` | yellow, one piece | under the **head** (58 x 76) | key (ID 4) |
| **Hand, simple** (flat) | `token_hand_simple.scad` | black disk + flat yellow open hand | under the disk | hand (ID 6) |
| **Hand** (November hand, upside down, flat back) | `token_hand_flipped.scad` | black disk + yellow 3D hand | under the disk | hand (ID 6) |

- **Eye**: 90 x 55 mm (with the lashes), 10 mm high, the pupil 11 mm. Almond-shaped lid band with 7 lashes,
  a **solid** iris circle with engraved fibre lines, a black pupil with an **empty** highlight (a 2 mm deep
  pocket, not a through hole). The iris circle is solid all the way, so the 48 mm sticker goes under the
  centre of the eye. Two colours: `stl/token_eye_base_black.stl` (pupil) + `stl/token_eye_top_yellow.stl`.
  Note: the white of the eye (left / right of the iris) is open, but the iris itself now covers the table.
- **Key**: a normal house (cylinder) key, about 155 x 58 mm, 6 mm high, flat bottom: oval head, a blade
  with two grooves, five cuts on the lower edge and an angled tip. The 18 mm key-ring **hole is in the centre
  of the head**; the 48 mm sticker goes under the head, centred on the hole, and covers it from below
  (shown as a ghost disk in the OpenSCAD preview). Cuts: `schnitte`. `stl/token_key_plain_yellow.stl`.
- **X / Y**: same 60 mm disk and gear rim as before, the pictogram is a bold letter with arrows that show
  which way the view moves.
- **Hand, simple**: a flat open-hand outline (palm, four fingers, thumb), 3 mm raised on the 60 mm disk,
  like the pictograms on the other tokens. 13 mm high in total.
- **Hand**: the November grabbing hand (from `hand.glb`) **turned upside down**: it lies on its back with
  the palm and the curled fingers facing up. No wrist stand; the back of the hand is cut **flat** (`flach`)
  and sits on the 60 mm disk. About 41 x 27 mm, ~11 mm high. `hand_drehung` turns it on the disk.
- STLs are in `stl/` (`*_base_black`, `*_top_<colour>`, `*_single_extruder`), previews in `preview/`.
  The sticker IDs are listed in `TOKEN_IDS.md` (X 5, Y 7, eye 1, key 4, hand 6). The older designs below are kept for reference.

## Older designs

Four 3D-printed tokens for the escape room. Size follows `kompass_scheibe_nis_v10.scad`:
**60 mm round disk, 10 mm high**, coloured pictogram/rim raised **3 mm** on top (the 3D hand ~16 mm).

| Token | File | Top colour | Top rim | Used for |
|---|---|---|---|---|
| Main computer lab | `token_lab_computer.scad` | green | smooth gear (turn me) | turn to look around the lab (object 1) |
| Server room | `token_server.scad` | blue | smooth gear (turn me) | turn to look around the server room (object 2) |
| Door key | `token_key.scad` | yellow | none | door / lock interaction |
| Hand v1 (wrist pillar) | `token_hand.scad` | yellow | none | collecting items |
| Hand v2 (smooth wrist) | `token_hand_smooth.scad` | yellow | none | collecting items – alternative look |
| **Hand v3 (from below)** | `token_hand_portal.scad` | yellow + black collar | none | collecting items – final version |
| Magnifying glass | `token_magnifier_ring.scad` | yellow, one piece | – | magnifier (ring only) |

The token bases are plain round black disks. The magnifier is different: a single yellow ring,
**180 mm outer diameter, 16 mm band** (148 mm opening), 10 mm high, nothing in the middle and no top
layer (`ring_aussen_d`, `ring_breite`, `ring_hoehe`). Print it as one part: `stl/token_magnifier_ring_yellow.stl`.
It needs a print bed of at least 180 mm. If the table's marker pad is wider than the 20 mm band,
widen `ring_breite` or stick the marker on a small tab.

### The hand
Uses the grabbing hand from `hand.glb` (palm down, fingers curled). `tools/glb_to_stl.ps1` converts it to
`hand_source.stl`: duplicate seam vertices are welded and the open wrist end is capped, so it is a closed
solid. On the disk only the **fingertips, the thumb tip and the wrist** touch the surface; the palm
arches about 2 mm above it. Two versions:

- **v1 – `token_hand.scad`**: the wrist ends in a straight pillar down to the disk, and all four
  fingertips continue straight down so every finger (and the thumb) rests on the base.
- **v2 – `token_hand_smooth.scad`**: no pillar – the forearm bends down in a smooth arc and flows into
  the disk, like an arm reaching out of the table. Slightly smaller (`hand_scale` 1.65 vs 1.9) so the
  bent forearm still fits on the disk.
- **v3 – `token_hand_portal.scad`** (final): an arm coming up from under the table, through an opening
  in the base (a black collar, part of the base print), bending over at the wrist and reaching down so
  **all four fingers and the thumb** touch the surface. The palm stays clear of the base.

Size/turn: `hand_scale`, `hand_drehung` in each file.
`hand.glb` came from Sketchfab – check its licence and credit the author if required.

Shared geometry and all parameters: `tokens_common.scad`.

## Everything in one file
`all_tokens.stl` holds all final objects laid out side by side (magnifier ring, lab, server, key,
hand v3), about 320 × 200 mm. Hand v1/v2 stay available as separate files in `stl/`. An STL has no colours, so it is one-colour: for the two-colour
tokens use the separate `stl/*_base_black.stl` + `stl/*_top_*.stl` files. In the slicer, "split to
objects" separates the parts again. Rebuild it with `tools/combine_stl.ps1` after changing a token.

## Two colours
The disk is the **black base**, everything above Z = 10 mm is the **coloured top**.

- **Multi-material printer** (AMS / MMU): load `stl/<token>_base_black.stl` and
  `stl/<token>_top_<colour>.stl` together as one object with two parts, assign black and the colour.
- **Single extruder**: print `stl/<token>_single_extruder.stl` and add a filament change / pause at
  **Z = 10.0 mm** (start black, switch to the colour).

Regenerate everything: `./export_tokens.ps1` (OpenSCAD at `Z:\Program Files\OpenSCAD\openscad.exe`).
In OpenSCAD, set `part = "base"`, `"top"` or `"all"` to see each part.

Suggested print: 0.2 mm layers, 3 walls, 20 % infill, flat bottom on the bed.
Computer, server, key and the magnifier ring need **no supports**. Both **hands need supports** under the
arched palm, fingers and (v2) the bent forearm (tree supports; allow supports on the disk, not only on the
build plate).

## Checklist (2026_DAT_TUIO_checklist v1.2, section C)
| # | Requirement | How the tokens meet it |
|---|---|---|
| C1 | OpenSCAD source files | all `.scad` files are in this folder |
| C2 | Clear pictograms, no text | computer, server rack, key, 3D hand – no letters (the example's N/O/S/W were not reused) |
| C3 | ID, position, rotation | flat 60 mm bottom for the table marker; gear rim shows which tokens are turned |
| C4 | Durable | 10 mm solid disk, no feature thinner than ~1.6 mm, chamfered edges, pictograms fused to the disk |
| C5 | Reliable recognition | flat, even bottom; optional pocket for a marker pad (`marker_d`, `marker_tiefe`) |
| C6 | Easy to grasp, move, rotate | 10 mm high round edge; turning tokens show a wavy gear rim on top; the hand can be picked up by the hand itself |
| C7 | Configurable IDs | in the game – currently set in the Inspector (Lab View / Server View `Tangible Id`, switchbox `Ring Ids`), not yet via JSON/XML |
