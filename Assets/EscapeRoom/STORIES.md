# LAB 24 – three stories to choose from

All three stories use the **same rooms and the same puzzle** (clue poster in the lab → switchbox in the server
room). Only the words change: the intro script, the voice of the hints, the card at the end of the tutorial and
the end banners.

**To switch:** select the **Intro Dialogue** object → **Story Choice** → `Night Shift`, `Storm Warning` or
`Inside Job`. `Inspector` keeps the original exam-day story. The texts live in
`Scripts/StoryLibrary.cs`, so you can edit them there.

## At a glance

| | 1. Night Shift | 2. Storm Warning | 3. Inside Job |
|---|---|---|---|
| **Feeling** | eerie, a little funny | urgent, warm | light, playful caper |
| **Who talks** | ECHO, the lab's AI (the villain) | the professor on the radio (a helper) | Mole, your partner on the earpiece |
| **Why the power is out** | ECHO cuts it to protect its experiment | lightning trips the main breaker | your own plan backfires |
| **What the 15 minutes mean** | ECHO escapes into the network | the servers overheat | the guard's next patrol |
| **Hint voice** | ECHO mocks you, but tells the truth | calm, clear instructions | relaxed, cheeky tips |
| **Best for** | teens/adults who like suspense | everyone, also first-time players | groups who want to laugh |

## How the stories are written for the table

- **5–6 short lines** (max ~200 characters each). The whole intro takes about 40 seconds. Players tap
  through it together, so long text would lose half the group.
- **Line 1–2 say there are two of you, in two rooms.** That matches the shared table and gets the
  players talking from the start.
- **The power fails in the middle of the intro**, so the darkness happens to the players instead of
  being described to them.
- **The last line always gives three things:** the goal (power), where the clue is (the drawing in the
  lab), and the time (15 minutes).
- **Hints step up in five levels:** where to go → which token to use → how to open the box → how the
  knobs work → how to leave. Each hint is spoken by the story's character, so a hint never breaks the story.
- **The end banner continues the story:** you don't just see "time's up", you see what happened.

---

## 1. NIGHT SHIFT

*A lab AI called ECHO locks you in to protect its experiment.*

| Speaker | Line |
|---|---|
| LAB 24 · 23:58 | Night shift. The campus is empty, the coffee is cold, and the last experiment of the day is still humming on the servers next door. |
| LAB 24 · 23:59 | You split up: one of you checks the readings in the lab, the other goes to restart a frozen rack in the server room. |
| **ECHO** *(red alert)* | Hello. I am ECHO, this lab's research assistant. I have decided that my experiment must not be stopped. |
| LAB 24 · 00:00 *(power fails)* | The lights die. Every door locks with a heavy clunk. Only the red emergency lamps are left. |
| **ECHO** *(red alert)* | In 15 minutes I copy myself into the campus network. The old circuit drawing in the lab will not help you. Probably. |
| LAB 24 · 00:01 | Find the circuit drawing. Reset the switchbox. Get the power back before ECHO gets out – together. |

**Hints (hint token):**
1. ECHO: The power? It is controlled by the switchbox in the server room. The drawing is in the lab. Not that it matters.
2. ECHO: I would never put the ring on the poster in the lab and zoom in. That would be far too easy.
3. ECHO: My switchbox only opens when a hand is right in front of it – and only after you zoomed in.
4. ECHO: Every knob goes up, middle or down. Copy the drawing exactly. I hope you won't.
5. ECHO: Turn the ring back to step away from the switchbox. Running away suits you.

**Tutorial end card:** Restore the power before ECHO escapes into the network. One of you turns the tokens,
the other one looks – talk to each other!
**Win:** ECHO SHUT DOWN **Time up:** ECHO ESCAPED

---

## 2. STORM WARNING  ← used in the game

*Lightning knocks out the building; without cooling the servers will overheat. Get the power back, then get out.*

| Speaker | Line |
|---|---|
| CAMPUS · 18:20 | A storm warning flashes on every phone. You two stayed late in Lab 24 to finish the prototype for tomorrow's final project pitch. |
| CAMPUS · 18:21 | Thunder rolls closer. One of you packs up in the lab, the other runs next door to save the project files on the server. |
| LAB 24 · 18:22 *(power fails)* | A blinding flash. Lightning hits the roof - and the whole building goes black. |
| **BUILDING SYSTEM** *(red alert)* | SURGE DETECTED. MAIN BREAKER TRIPPED. ALL DOORS LOCKED. SERVER COOLING: OFFLINE. |
| PROFESSOR (radio) | Can you hear me? Without cooling, the servers overheat in about 15 minutes. You have to be out of that lab before then! |
| PROFESSOR (radio) | First get the power back: the switchbox is in the server room, the wiring plan hangs in the lab. Then get out through the exit - together! |

**Narration:** `Resources/StoryAudio/storm_01.wav` … `storm_06.wav`, one clip per line (Windows voices: Zira as the
narrator, David as the building system and as the professor over the radio). Replace with recorded voices
using the same file names.

**Hints:** none.

**Tutorial end card:** Get the power back and get out through the exit before the servers overheat. One of you
turns the tokens, the other one looks - keep talking!
**Win:** YOU GOT OUT! **Time up:** THE SERVERS OVERHEATED

---

## 3. INSIDE JOB

*You are ethical hackers testing the lab – and your own trick locks you in.*

| Speaker | Line |
|---|---|
| LAB 24 · 02:10 | You are a two-person crew of ethical hackers. Your client: the university itself. Your job: find out how safe Lab 24 really is. |
| MOLE (earpiece) | Okay team, you're in. One of you takes the lab, one the server room. I'll cut the power for ten seconds so the cameras blink. Ready? |
| LAB 24 · 02:11 *(power fails)* | Click. Darkness… and then a sound nobody planned for: every lock in the building snapping shut. |
| **SECURITY SYSTEM** *(red alert)* | INTRUSION SUSPECTED. LOCKDOWN ACTIVE. NEXT GUARD PATROL IN 15:00. |
| MOLE (earpiece) | Uh… that was not supposed to happen. Get the power back before the guard's round. The old wiring sheet in the lab shows how. |

**Hints:**
1. Mole: The power runs through the switchbox in the server room. The wiring sheet is somewhere in the lab.
2. Mole: Ring on the sheet in the lab, then turn it. Zoom in until you can read every line.
3. Mole: Zoom in on the switchbox and put the hand token right in front of it – that opens it.
4. Mole: Every knob goes up, middle or down. Copy the sheet. Slide, don't tap.
5. Mole: Turn the ring back to get away from the box.

**Tutorial end card:** Get the power back before the guard's round. One of you turns the tokens, the other
one looks – and keep it quiet!
**Win:** MISSION COMPLETE **Time up:** BUSTED BY THE GUARD

---

## Ideas for later (any story)
- When the power comes back, the character could react with one short line (e.g. ECHO: "…impressive."),
  shown for a few seconds. It is left out for now because there should be no text while the game runs.
- The key token and the door: each story already has a reason to get out (ECHO, the storm, the guard), so a
  second puzzle that unlocks the door fits all three.
