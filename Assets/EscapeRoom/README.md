# Escape Room – Tangible Table (nis_ias_tuio, QHD 2560x1440)

## Open / rebuild
- Scene: `Assets/EscapeRoom/Scenes/EscapeRoom.unity` (first scene in Build Settings).
- Menu **Escape Room > Build Escape Room Scene** rebuilds the whole scene from scratch
  (this overwrites manual changes in that scene, so tweak `EscapeRoomBuilder.cs` or save a copy first).
- Game view: add a fixed resolution of **2560 x 1440**. Player builds start at 2560x1440 full screen.

## Layout and camera
Main Lab (x -6..0) and Server Room (x 0..6) are **one open space** - there is no wall between them any more
(the lab's light vinyl floor ends at x = 0, where the server room's raised floor starts).

**Exit door:** in the lab's south (outer) wall, at the west end (`ExitDoorX` = -4.9 in the builder), with a frame,
a push bar and a green EXIT sign above it. It is the way out of the game: the `Exit Door` object (under
`Main Lab > Shell`) has a `Door` component - call `Open()` when the players escape; it swings outwards.
The lab's south wall now has (west to east): exit door, whiteboard, closet. The shelf and both bins are gone.

Look: 40 cm thick walls with a dark cap on top (a clear floor-plan outline from above), tiled floors (lab:
light vinyl tiles, server room: raised-floor panels, some perforated), skirting boards, a two-tone lab wall
with a wooden rail, a rug under the armchair, a yellow/black safety line in front of the server racks, and dark ground around the building. Floor textures are generated into
`Materials/Textures` by the builder.

One **bird's-eye camera** (`Game > Bird View`, `BirdViewController`) shows both rooms and fills the
**whole table** (no bar at the edges). Ceilings, ceiling lamps and the cable tray are on layer 31, which this camera
does not draw, so you can see into the rooms.

**Looking into a box:** the table is the open top of the building. In the overview the camera looks straight
down and the outer wall tops sit on the screen edges. The two lean tokens work together like a **joystick** that
slides the spot you look at along the walls, like leaning over a real box: the head moves back a little, comes
down and **turns to face that spot**, so the wall and what stands or hangs there are seen nearly face-on (no
stretched, smeared walls). The picture is always cropped to stay inside the opening, so the outside of the
building is never shown. **Lifting** a lean token off the table glides the view back to straight down.

| Token | Turn it to … |
|---|---|
| **X token** (green) | look towards the **east / west** wall (e.g. the server racks / the poster printer) |
| **Y token** (blue) | look towards the **north / south** wall (e.g. the 3D printer / the closets). Turn both to look into a corner or along a wall. |
| **Eye** (replaces the ring) | put it on what you want to see and turn it clockwise: the camera **travels towards that thing** (a real camera move, not a lens zoom) – it stays under the eye and grows. Turn back to travel back. |

To read something on a wall: lean towards that wall, put the ring on the thing, turn the ring.

**Deep lean:** the lean tokens can be turned further than a full lean (up to `Lean Limit`, 1.8x). Past the full
lean the head comes even lower (`Deep Lean Height`) for a flatter, more face-on look at the wall.

**Room mode:** once the ring has moved the camera about **1.2x closer** into one room (`Room Zoom` = 0.2), the
lean tokens work **inside that room**: the head is above that room and the joystick looks at that room's own
walls (in the lab: the 3D printer and clue poster on the north wall, the poster printer on the west wall; in the server room: the racks, the switchbox, the closets). Turning the ring back out of the room
returns to the whole building. Settings: `Room Zoom`, `Room Eye Distance`, `Room Max Fov`, and `Rooms` (inside of
each room, set by the builder).

Settings on `Bird View`: `Degrees For Full Lean` (bigger = calmer), `Lean Limit`, `Deep Lean Height`, `Max Lean` (how far the head moves sideways),
`Turn To Wall` (0 = only looks down, 1 = faces the wall), `Wall Aim Height`, `Lean Height` (how far the head comes
down when leaning), `Wall Focus` (smaller = the spot looked at stays nearer the middle of the screen, closer view),
`Return When Lifted`, `Return Seconds`, `Eye Distance` (higher = flatter, less stretched overview),
`Degrees For Full Zoom`, `Closest Share` / `Closest Distance` (how close the ring can take the camera),
`Smoothing`, `Invert X / Y / Zoom`. The box
rectangle (`Box Min / Max`, `Box Top`, `Inner Min / Max`) is set by the builder from the room size.

## Game flow
1. **Intro** (`Intro Dialogue` object): the story is **read out loud** while it types itself out. The game
   uses **Storm Warning** (`Story Choice`; see `STORIES.md`): lightning trips the breaker, the doors lock, and
   the players must get the power back **and get out through the exit** before the servers overheat.
   - **Display:** plain text, no boxes, over a darkened room - shown **twice**, once for each long side of the
     table (the top copy is turned around), so both players can read it.
   - **Controls:** a tap anywhere finishes the line, the next tap goes on. **◀ BACK** (bottom-left on each
     side) goes to the previous line; going back before the blackout turns the lights on again.
     Keyboard: `Space` / `Enter` / `→` next, `Backspace` / `←` back.
   - **Narration:** one clip per line in `Resources/StoryAudio/storm_01.wav` … `storm_06.wav` (made with the
     Windows voices: narrator, a robotic building system, the professor over the radio). Replace them with
     recorded voices any time - same file names. `Voice Volume` sets the loudness; the text types along
     with the voice.
   - **No hints** in this story: the hint token, the `H` key and the tutorial's hint step are switched off.
   The lights fail on line 3, the building system announces the lockdown in red on line 4, and after the last
   line the **tutorial** starts.
2. **Tutorial** (`Tutorial` object) - hands-on, before the timer runs. For each token the room is **blurred**
   except one clear, glowing circle with the token's name (written for both sides): that is where to put it. As
   soon as the token is on the table the blur clears and **one short line** says what to do. The instructions
   are plain text, no boxes, shown at **both long sides** of the table (the top copy is turned around), with
   a thin line that fills up as they do it:
   1. **X** token (green) -> turn it until you have leaned left / right far enough (`Lean Goal`);
   2. **Y** token (blue) -> turn it until you have leaned up / down far enough;
   3. **eye** -> the circle sits on the **clue poster**; turn the eye until the camera has moved close to the
      poster (`Ring Zoom Goal`, the first clue), then turn it back to move away (`Ring Back Goal`);
   4. **hand** token -> hold it still until the ring around it is full (how things are opened);
   5. **hint** token -> a practice hint appears next to it; lift it to hide it.
   Then **tap** to start: the view returns to the overview and the 15-minute timer starts.
   Spots: `Green / Blue / Hand / Hint Spot`, `Spot Radius`; blur: `Blur Downscale`, `Blur Brightness`
   (the blur shader is `Resources/TutorialSpotlight.shader`). Game master: `Space` skips the current step.
3. **Darkness** (`Game` object > `PowerController`): ceiling lamps off, red emergency lights on.
4. **Puzzle 1 - Switchbox** (`Puzzle 1 - Switchbox` object, `SwitchPuzzle`)
   - Clue: the circuit poster on the lab's north wall. Lean towards the north wall, put the ring on the
     poster and turn it: the camera travels towards it like anywhere else (no automatic fly-in). Turn the ring
     back to move away.
   - Switchbox: server room, south wall.
   - **Getting in:** zoom in with the ring (at least `Min Zoom To Enter`), then put the **hand token** on the
     table so it touches the **front** of the switchbox – just on its top / the wall is not enough – and hold
     it there briefly (`Hold Seconds`) - a ring around the hand fills up (no text). The camera **flies** down and
     turns to face the switchbox. (Dim, empty ring = the hand is in place but you must zoom in first.)
   - **Knobs:** slide a knob **up or down with a finger** – it follows the finger and snaps to
     up / middle / down when you let go. A plain tap does nothing.
   - Solution `{ 1, 0, 1, 0, 2, 0, 1, 2 }` (0 = up, 1 = middle, 2 = down; top row L->R, then bottom row)
     -> **lights turn on**, the panel on the switchbox shows POWER ON, and the camera flies back after a few seconds.
   - **Leaving:** turn the ring back (zoom out, `Exit Turn Degrees`) – the camera flies back to the bird's-eye
     view. Move the hand away before it can open the switchbox again.
   - `OnSolved` event on `SwitchPuzzle` for the next puzzle.

## Background music
`Background Music` object (`BackgroundMusic` + `AudioSource`) loops `Audio/EscapeRoomLoop.wav`, an original
24 s track (80 BPM drone, Am-F-Dm-E pad, heartbeat, ticking clock, plucked arpeggio). It fades in at start,
speeds up slightly in the last minute and fades out when time runs out. Replace the clip or change `Volume`
in the inspector.

## Interface (GameHUD)
No bars and **no text while the game runs** - only a small **timer** at the bottom centre (from the moment the
tutorial ends) and the end banners (TIME'S UP / YOU ESCAPED).

**Hints only with the hint token (ID 20):** while it stands on the table, a hint card appears next to it
(above it, or below it near the top edge). Every time it is placed again, the **next** hint from the
`Hints` list is shown; lifting it hides the card. Hints used are counted and shown on the win banner.

From any script:
```csharp
GameHUD.Instance.ShowNextHint();      // next entry from the Hints list (centre of the screen)
GameHUD.Instance.Win();               // stops timer, shows "YOU ESCAPED!"
GameHUD.Instance.TimeUp += () => { /* lock everything */ };
```
Timer length, hint lines, hint token ID and colours are on the **Game HUD** object.
## Tangibles / TUIO
- **TUIO 1.1 Session** object: TUIO 1.1, WebSocket, 10.0.0.20 (same as SampleScene). Change there if needed.
- **Token IDs** come from **`Assets/StreamingAssets/tokens.json`** (read by `TokenConfig.cs` at start):
  ring (eye) 1, lab (X) 5, key 4, server (Y) 7, hand 6, hint 20.
  Change an `"id"` there, save, start the game – no Inspector or code changes. In a build the file is
  `<Game>_Data/StreamingAssets/tokens.json`. If the file is missing, the Inspector values are used.
- **Tangible Input** logs every marker id that is placed on the table, so you can find which ids
  your physical objects have. Finger touches arrive as taps and as drags (`PointerDown/Moved/Up`).

## Testing without the table
- `A` / `D`: turn the lab token (look towards the west / east wall)
- `Left` / `Right` arrows: turn the server token (look towards the north / south wall)
- Mouse wheel: turn the ring at the mouse position (the camera travels towards what is under the mouse)
- `G`: place / remove the hand token at the mouse (it follows the mouse)
- `T`: place / remove the hint token at the mouse (shows the next hint)
- `R`: place / remove the ring at the mouse; `E` / `Q`: turn it +90° / -90°
- Drag with the left mouse button: slide a knob in the switchbox close-up
- `H`: next hint in the middle of the screen for a few seconds (game master).
- Click, `Space` or `Enter`: advance the intro. `Space`: skip a tutorial step.

## Assets
- `Models/` – the uploaded FBX files (scaled & placed automatically by the builder).
- `Materials/` – generated materials. The poster FBX files point to textures that were not included,
  so posters use `Poster A/B/C` materials: drop your clue image into their **Base Map**.
- `Puzzle1/` – switchbox panel, knob sprites and `Clue1.png` (the circuit clue poster in the lab).
