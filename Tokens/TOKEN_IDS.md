# LAB 24 – Tokens, TUIO IDs and roles

This sheet says **which Scape X sticker goes under which 3D-printed token**, what each token does in
the game, and **where on the table** it is used.

## How the table sees a token
- Each token has a **Scape X sticker** (Ø 48 mm, 0.5 mm, conductive foil) on its flat 60 mm bottom.
- The table recognises the sticker's pattern and sends its **ID**, its **position** and its **rotation**
  to Unity over TUIO. Unity never sees the 3D-printed shape – that is only for the players.
- The sticker sheet (Interactive Scape manual, page 23) – the black "C" is the part the table reads:

![Scape X sticker IDs 1-24](docs/scape_x_sticker_ids.png)

**Telling stickers apart:** IDs **1–12** are a plain "C"; IDs **13–24** are the same "C" **with a dot**
on the left. Within each half, the arc is **thin**, **medium** or **very thick**. The IDs below are chosen
so that no two tokens look alike: thin vs. very thick, dot vs. no dot.

## Token ↔ ID

| Token (3D print) | Colour | Sticker ID | Sticker look | Easy to recognise because |
|---|---|---|---|---|
| **Eye** (replaces the ring; sticker under the iris) | yellow + black pupil | **1** | thin "C", no dot | the only thin arc without a dot |
| **X token** (was the lab token) | green | **3** | very thick "C", no dot | the only very thick arc without a dot |
| **Y token** (was the server token) | blue | **13** | thin "C" **with dot** | thin + dot |
| **Hand token** (collect items) | yellow | **15** | very thick "C" **with dot** | thick + dot |
| **Key token** (house key, sticker under the head) | yellow | **11** | medium "C", shorter arc, no dot | medium arc, no dot |
| **Hint token** | (your choice) | **20** | "C" **with dot** (same arc as ID 8) | check on the sticker sheet that it differs from 13 / 15 |

Free IDs for new tokens: **2, 4–10, 12, 14, 16–19, 21–24** – pick ones that do not look like the stickers above
and add them to this table.

## Position on the table and role of each token

One bird's-eye camera shows both rooms on the whole table. There is no bar - only a small timer at the bottom
centre, and hint text only while the hint token is on the table.

| Token | Where it is used | What the player does | What happens in the game |
|---|---|---|---|
| **X token (ID 3)** | anywhere on the table | **turn** it | the view turns towards the east / west wall (server racks, poster printer); lifting it glides back to straight down |
| **Y token (ID 13)** | anywhere on the table | **turn** it | the view turns towards the north / south wall (3D printer, closets); both together reach the corners; zoomed into a room (about 1.2x) both lean tokens look at that room's own walls |
| **Eye (ID 1)** | pupil on the spot you want to look at | **turn** it | the camera travels towards the thing under the centre of the eye (clockwise), back when turned back; in the switchbox close-up, turning back flies out |
| **Hand (ID 15)** | right **in front of the switchbox** (server room, south wall), zoomed in | **place** it | the camera flies into Puzzle 1 (touching only the top of the box does not count) |
| **Hint (ID 20)** | anywhere on the table | **place** it | a hint card appears next to it; each new placement shows the next hint; lift it to hide |
| **Key (ID 11)** | on the **exit door** | place it | *planned:* unlock the door – **not implemented in the game yet** |

Fingers: slide the switchbox knobs up / down; tap to advance the intro and to start the game after the tutorial.

Right after the story a short **tutorial** blurs the room except a glowing circle where the next token goes, and
the players try all five tokens (X, Y, eye on the clue poster, hand, hint) before the timer starts.

## Changing an ID
All IDs are in **`Assets/StreamingAssets/tokens.json`** (in a build: `<Game>_Data/StreamingAssets/tokens.json`).
Change the `"id"`, save, start the game – no Unity changes needed.

Check: put each token on the table in Play mode – the Console prints
`[EscapeRoom] Tangible <id> placed on the table.` and the number must match this sheet.

## Sticking the stickers on
- Centre the sticker on the token's flat bottom (60 mm base, 48 mm sticker = 6 mm margin all round).
  For a flush fit set `marker_d = 48.5`, `marker_tiefe = 0.6` in `tokens_common.scad` and re-export.
- Rotation is measured relatively, so the direction of the "C" does not matter for turning; still, stick
  all of them the same way (opening towards the token's front) so they behave alike.
- Write the ID on the base with a marker pen so the team can tell tokens apart without the table.
