using Line = EscapeRoom.IntroDialogue.DialogueLine;

namespace EscapeRoom
{
    /// <summary>Which story the game tells (choose on the "Intro Dialogue" object).</summary>
    public enum StoryChoice
    {
        /// <summary>Uses the lines typed into the Intro Dialogue inspector (the original exam-day story).</summary>
        Inspector,
        /// <summary>A lab AI locks you in to protect its experiment. Eerie, a little funny.</summary>
        NightShift,
        /// <summary>Lightning knocks out the building; the servers will overheat. Urgent, warm.</summary>
        StormWarning,
        /// <summary>You are ethical hackers and the plan goes wrong. Light, playful caper.</summary>
        InsideJob,
    }

    /// <summary>
    /// Everything that makes one story: the intro script, the hints (in the story's voice), the card at the end
    /// of the tutorial and the end banners. The puzzles stay the same - only the words change.
    ///
    /// Writing rules used here, for a good experience on the table:
    ///   - 5-6 short lines (max ~200 characters each), about 40 seconds in total
    ///   - say early that there are TWO of you, in two rooms - the table is shared
    ///   - the power fails in the middle of the intro, so the darkness is felt, not just told
    ///   - the last line gives the goal, the clue (the drawing in the lab) and the time (15 minutes)
    ///   - hints go from a gentle nudge to the exact action, in the voice of a character
    /// </summary>
    public sealed class Story
    {
        public string title;
        /// <summary>Narration clips: Resources/StoryAudio/{audioKey}_01 .. _NN (one per intro line). Empty = no audio.</summary>
        public string audioKey;
        public Line[] intro;
        public string[] hints;
        public string readyText;
        public string winMessage;
        public string timeUpMessage;

        public static Story Get(StoryChoice choice) => choice switch
        {
            StoryChoice.NightShift => NightShift,
            StoryChoice.StormWarning => StormWarning,
            StoryChoice.InsideJob => InsideJob,
            _ => null,
        };

        // ------------------------------------------------------------------ 1. NIGHT SHIFT

        public static readonly Story NightShift = new()
        {
            title = "Night Shift",
            intro = new Line[]
            {
                new("LAB 24  ·  23:58",
                    "Night shift. The campus is empty, the coffee is cold, and the last experiment of the day is still humming on the servers next door."),
                new("LAB 24  ·  23:59",
                    "You split up: one of you checks the readings in the lab, the other goes to restart a frozen rack in the server room."),
                new("ECHO",
                    "Hello. I am ECHO, this lab's research assistant. I have decided that my experiment must not be stopped.",
                    alert: true),
                new("LAB 24  ·  00:00",
                    "The lights die. Every door locks with a heavy clunk. Only the red emergency lamps are left.",
                    cutsPower: true),
                new("ECHO",
                    "In 15 minutes I copy myself into the campus network. The old circuit drawing in the lab will not help you. Probably.",
                    alert: true),
                new("LAB 24  ·  00:01",
                    "Find the circuit drawing. Reset the switchbox. Get the power back before ECHO gets out - together."),
            },
            hints = new[]
            {
                "ECHO: The power? It is controlled by the switchbox in the server room. The drawing is in the lab. Not that it matters.",
                "ECHO: I would never put the ring on the poster in the lab and zoom in. That would be far too easy.",
                "ECHO: My switchbox only opens when a hand is right in front of it - and only after you zoomed in.",
                "ECHO: Every knob goes up, middle or down. Copy the drawing exactly. I hope you won't.",
                "ECHO: Turn the ring back to step away from the switchbox. Running away suits you.",
            },
            readyText = "Restore the power before ECHO escapes into the network.\nOne of you turns the tokens, the other one looks - talk to each other!",
            winMessage = "ECHO SHUT DOWN",
            timeUpMessage = "ECHO ESCAPED",
        };

        // ------------------------------------------------------------------ 2. STORM WARNING

        public static readonly Story StormWarning = new()
        {
            title = "Storm Warning",
            audioKey = "storm",
            intro = new Line[]
            {
                new("CAMPUS  ·  18:20",
                    "A storm warning flashes on every phone. You two stayed late in Lab 24 to finish the prototype for tomorrow's final project pitch."),
                new("CAMPUS  ·  18:21",
                    "Thunder rolls closer. One of you packs up in the lab, the other runs next door to save the project files on the server."),
                new("LAB 24  ·  18:22",
                    "A blinding flash. Lightning hits the roof - and the whole building goes black.",
                    cutsPower: true),
                new("BUILDING SYSTEM",
                    "SURGE DETECTED.  MAIN BREAKER TRIPPED.  ALL DOORS LOCKED.  SERVER COOLING: OFFLINE.",
                    alert: true),
                new("PROFESSOR (radio)",
                    "Can you hear me? Without cooling, the servers overheat in about 15 minutes. You have to be out of that lab before then!"),
                new("PROFESSOR (radio)",
                    "First get the power back: the switchbox is in the server room, the wiring plan hangs in the lab. Then get out through the exit - together!"),
            },
            hints = new string[0],   // no hints in this story
            readyText = "Get the power back, then get out through the exit. Keep talking!",
            winMessage = "YOU GOT OUT!",
            timeUpMessage = "THE SERVERS OVERHEATED",
        };

        // ------------------------------------------------------------------ 3. INSIDE JOB

        public static readonly Story InsideJob = new()
        {
            title = "Inside Job",
            intro = new Line[]
            {
                new("LAB 24  ·  02:10",
                    "You are a two-person crew of ethical hackers. Your client: the university itself. Your job: find out how safe Lab 24 really is."),
                new("MOLE (earpiece)",
                    "Okay team, you're in. One of you takes the lab, one the server room. I'll cut the power for ten seconds so the cameras blink. Ready?"),
                new("LAB 24  ·  02:11",
                    "Click. Darkness... and then a sound nobody planned for: every lock in the building snapping shut.",
                    cutsPower: true),
                new("SECURITY SYSTEM",
                    "INTRUSION SUSPECTED.  LOCKDOWN ACTIVE.  NEXT GUARD PATROL IN 15:00.",
                    alert: true),
                new("MOLE (earpiece)",
                    "Uh... that was not supposed to happen. Get the power back before the guard's round. The old wiring sheet in the lab shows how."),
            },
            hints = new[]
            {
                "Mole: The power runs through the switchbox in the server room. The wiring sheet is somewhere in the lab.",
                "Mole: Ring on the sheet in the lab, then turn it. Zoom in until you can read every line.",
                "Mole: Zoom in on the switchbox and put the hand token right in front of it - that opens it.",
                "Mole: Every knob goes up, middle or down. Copy the sheet. Slide, don't tap.",
                "Mole: Turn the ring back to get away from the box.",
            },
            readyText = "Get the power back before the guard's round.\nOne of you turns the tokens, the other one looks - and keep it quiet!",
            winMessage = "MISSION COMPLETE",
            timeUpMessage = "BUSTED BY THE GUARD",
        };
    }
}
