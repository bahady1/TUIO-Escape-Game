

# Printing the tokens in Bambu Studio (two colours, AMS)

One shared base for every token + one coloured top per token. All files share the same coordinates,
so the top sits exactly on the base when loaded together.

| File | Filament |
|---|---|
| `base_black.stl` | black – the same base for every token |
| `top_lab_green.stl` | green – computer lab token |
| `top_server_blue.stl` | blue – server room token |
| `top_key_yellow.stl` | yellow – key token |
| `top_hand_yellow.stl` | yellow – hand token (v1, the favourite) |
| `magnifier_ring_yellow.stl` | yellow – magnifier ring, one piece, no base |
This is a suggestion by Claude of how the object with 2 colors could be printed in Bambu studio.


## One two-colour token
1. Put black, green, blue and yellow filament in the AMS.
2. **File → Import → Import 3MF/STL…** and select **`base_black.stl` and one `top_*.stl` together**
   (Ctrl-click both).
3. Bambu Studio asks *"Load these files as a single object with multiple parts?"* → **Yes**.
4. In the object list on the left, expand the object: it has two parts.
   Click the colour square next to each part and choose the filament
   (base → black, top → green / blue / yellow).
5. Slice and print. Repeat for the other tokens (each import again loads the same base).

Tip: to print several tokens on one plate, do steps 2–4 for each token; Bambu Studio places them
side by side (press **A** to auto-arrange).

## Magnifier ring
Import `magnifier_ring_yellow.stl` on its own and give it yellow. It is 180 mm wide – it fits the
256 mm plate of an X1/P1/A1, but not the 180 mm plate of an A1 mini.

## Settings
0.2 mm layers, 3 walls, 15–20 % infill. The hand needs **supports** (tree supports) under the palm
and fingers; the other tokens and the ring need none. Flat bottom on the plate.
