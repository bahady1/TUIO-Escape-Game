# LAB 24 – Tokens and their roles

| Object | ID | Role in the game |
|---|---|---|
| **Eye** (yellow, black pupil) | **1** | Put the eye on something and turn the eye clockwise: the camera travels towards that thing (it really gets closer, the thing stays under the eye); turn back to travel back. In a close-up, turning it back flies out again. |
| **X token** (green) | **3** | Turn it to look towards the east / west wall (server racks / poster printer). Lift it and the view glides back to straight down. |
| **Key** (yellow, no base) | **11** | Opens the exit door (planned). |
| **Y token** (blue) | **13** | Turn it to look towards the north / south wall (3D printer / closets). Turn both for corners. Lift it to glide back. Zoomed into a room with the eye (about 1.2x), both lean tokens look at that room's own walls; turning past a full lean looks flatter at the wall. |
| **Hand** (yellow, 3D grabbing hand) | **15** | Zoomed in, place it right in front of the switchbox to open Puzzle 1 (a ring around it fills, then the camera flies in). |
| **Hint** | **20** | Place it on the table to see a hint next to it; every new placement shows the next hint. Lift it to hide the hint. Without it there is no text on the table. |

Finger: slide the switchbox knobs up / down; tap to advance the intro and to start the game after the tutorial.

**Tutorial (after the story):** for each token the room is blurred except a glowing circle that shows where to
put it. The players try all five: X (look east/west), Y (look north/south), eye (move towards the clue
poster and back out), hand (hold it until the ring is full) and hint (see a practice hint, lift to hide it).
A tap then starts the timer.

**Changing an ID:** edit `Assets/StreamingAssets/tokens.json` (in a build: `<Game>_Data/StreamingAssets/tokens.json`),
save, and start the game.
