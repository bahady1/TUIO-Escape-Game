using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuioUnity.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom.EditorTools
{
    /// <summary>
    /// Menu: Escape Room > Build Escape Room Scene
    ///
    /// Builds Assets/EscapeRoom/Scenes/EscapeRoom.unity:
    ///   - Main Lab (x -6..0) and Server Room (x 0..6), each 6 x 6 m, 3.2 m high
    ///   - a wall between them (x = 0) with a door in the middle
    ///   - the uploaded FBX models placed in both rooms + a few extra props
    ///   - two cameras: left half of the table = lab, right half = server room
    ///   - TangibleInput (object 1 turns the lab view, object 2 the server view), TUIO session, bottom HUD
    ///
    /// Running it again rebuilds the scene from scratch (move props afterwards by hand if you like).
    /// </summary>
    public static class EscapeRoomBuilder
    {
        const string Root = "Assets/EscapeRoom";
        const string ModelDir = Root + "/Models/";
        const string MatDir = Root + "/Materials";
        const string ScenePath = Root + "/Scenes/EscapeRoom.unity";

        // Room dimensions in metres.
        const float RoomW = 6f;    // along X, each room
        const float RoomD = 6f;    // along Z
        const float RoomH = 3.2f;
        const float WallT = 0.4f;   // thick walls read clearly from the bird's-eye view
        const float DoorW = 1.2f;
        const float DoorH = 2.2f;
        const float ExitDoorX = -4.9f;   // centre of the exit door in the lab's south wall


        enum Wall { North, East, South, West }
        enum Fit { Height, Longest }

        sealed class Room
        {
            public string Name;
            public float XMin, XMax;
            public Transform Root;
            public Transform Props;
            public float CenterX => (XMin + XMax) * 0.5f;
        }

        // Materials
        static Material _labWall, _labFloor, _labCeiling, _srvWall, _srvFloor, _srvCeiling;
        static Material _door, _doorFrame, _metal, _darkPlastic, _lampWhite, _lampBlue, _screen, _ledRed, _ledGreen,
            _whiteboard, _red, _wood, _wallCap, _ground, _labBand, _rug, _hazard;
        static Material[] _posters;
        static Material _lampOff, _emergencyMat, _clueMat, _panelMat;
        static Material[] _knobMats;

        // Puzzle 1 art (Assets/EscapeRoom/Puzzle1)
        const string PuzzleDir = Root + "/Puzzle1/";
        static readonly string[] SlotKnobColors = { "blue", "black", "red", "yellow", "green", "yellow", "black", "blue" };
        static Sprite _panelSprite;
        static Sprite[] _slotKnobSprites;

        // Collected while building, wired into PowerController / SwitchPuzzle.
        static List<Light> _lamps, _emergencyLights;
        static List<Renderer> _lampRenderers, _emergencyRenderers;
        static Renderer _switchFace, _clueRenderer;
        static Transform[] _switchKnobs;

        [MenuItem("Escape Room/Build Escape Room Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);
            ImportPuzzleArt();
            CreateMaterials();
            _lamps = new List<Light>();
            _emergencyLights = new List<Light>();
            _lampRenderers = new List<Renderer>();
            _emergencyRenderers = new List<Renderer>();
            _switchFace = null;
            _switchKnobs = null;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.20f, 0.23f);

            var building = new GameObject("Building").transform;
            // Dark ground around the building, so nothing ever looks into a void.
            Box("Ground", building, new Vector3(0f, -0.12f, 0f), new Vector3(60f, 0.1f, 60f), _ground);
            var lab = NewRoom("Main Lab", -RoomW, 0f, building);
            var srv = NewRoom("Server Room", 0f, RoomW, building);

            BuildShell(lab, _labFloor, _labWall, _labCeiling, outerWest: true, outerEast: false);
            BuildShell(srv, _srvFloor, _srvWall, _srvCeiling, outerWest: false, outerEast: true);
            var door = BuildDividerAndDoor(building);

            FurnishLab(lab);
            FurnishServerRoom(srv);

            // ----- game objects -----
            var systems = new GameObject("Game").transform;

            var session = CreateTuioSession(systems);
            var inputGo = new GameObject("Tangible Input");
            inputGo.transform.SetParent(systems, false);
            var input = inputGo.AddComponent<TangibleInput>();
            input.session = session;

            var birdView = CreateBirdView(systems);

            var hudGo = new GameObject("Game HUD");
            hudGo.transform.SetParent(systems, false);
            var hud = hudGo.AddComponent<GameHUD>();
            hud.birdView = birdView;
            hud.startTimerOnPlay = false; // the tutorial (after the intro) starts the game
            hud.hintTokenId = 20;          // see StreamingAssets/tokens.json
            hud.hints = new[]
            {
                "The switchbox in the server room controls the power. The lab has the clue.",
                "Zoom in with the ring to read the old circuit poster in the lab.",
                "Zoom in, then put the hand token right in front of the switchbox to open it.",
                "Slide each knob up or down with your finger - up, middle or down.",
                "Turn the ring back (zoom out) to leave the switchbox.",
            };

            var power = systems.gameObject.AddComponent<PowerController>();
            power.lamps = _lamps;
            power.lampRenderers = _lampRenderers;
            power.lampOffMaterial = _lampOff;
            power.emergencyLights = _emergencyLights;
            power.emergencyRenderers = _emergencyRenderers;
            power.startPowered = true; // the power fails during the intro

            var puzzleGo = new GameObject("Puzzle 1 - Switchbox");
            puzzleGo.transform.SetParent(systems, false);
            var puzzle = puzzleGo.AddComponent<SwitchPuzzle>();
            puzzle.panelFace = _switchFace;
            puzzle.worldKnobs = _switchKnobs;
            puzzle.worldKnobTravel = SwitchTravelLocal;
            puzzle.handTokenId = 15;   // see StreamingAssets/tokens.json
            puzzle.ringTokenId = 1;

            var musicGo = new GameObject("Background Music");
            musicGo.transform.SetParent(systems, false);
            musicGo.AddComponent<AudioSource>();
            var music = musicGo.AddComponent<BackgroundMusic>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/EscapeRoomLoop.wav");
            if (music.clip == null) Debug.LogWarning("[EscapeRoom] Missing " + Root + "/Audio/EscapeRoomLoop.wav");

            var introGo = new GameObject("Intro Dialogue");
            introGo.transform.SetParent(systems, false);
            introGo.AddComponent<IntroDialogue>();

            var tutorialGo = new GameObject("Tutorial");
            tutorialGo.transform.SetParent(systems, false);
            var tutorial = tutorialGo.AddComponent<Tutorial>();
            tutorial.birdView = birdView;
            tutorial.posterRenderer = _clueRenderer;

            door.name = "Door (Lab <-> Server Room)";

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            ConfigurePlayer();
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = birdView.gameObject;
            Debug.Log("[EscapeRoom] Scene built: " + ScenePath +
                      "  |  Play: A/D = look west/east, arrows = look north/south, wheel = travel towards what is under the mouse, G = hand token, T = hint token, Space = skip tutorial step.");
        }

        [MenuItem("Escape Room/Set Game View hint (QHD 2560x1440)", priority = 20)]
        static void GameViewHint()
        {
            EditorUtility.DisplayDialog("QHD Game View",
                "In the Game view, open the resolution dropdown, press '+', and add a Fixed Resolution of 2560 x 1440 " +
                "(or pick '16:9 Aspect'). The player build already starts at 2560 x 1440 full screen.", "OK");
        }

        // =====================================================================================================
        // Rooms

        static Room NewRoom(string name, float xMin, float xMax, Transform parent)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var props = new GameObject("Props").transform;
            props.SetParent(root, false);
            return new Room { Name = name, XMin = xMin, XMax = xMax, Root = root, Props = props };
        }

        static void BuildShell(Room r, Material floor, Material wall, Material ceiling, bool outerWest, bool outerEast)
        {
            var shell = new GameObject("Shell").transform;
            shell.SetParent(r.Root, false);
            float cx = r.CenterX;

            bool server = r.Name.StartsWith("Server");
            Box("Floor", shell, new Vector3(cx, -0.05f, 0f), new Vector3(RoomW, 0.1f, RoomD), floor);
            HideFromTop(Box("Ceiling", shell, new Vector3(cx, RoomH + 0.05f, 0f), new Vector3(RoomW, 0.1f, RoomD), ceiling));
            WallWithCap("Wall North", shell, new Vector3(cx, RoomH / 2f, RoomD / 2f), new Vector3(RoomW, RoomH, WallT), wall);
            // The lab's south wall has the exit door in it.
            float? exit = server ? null : ExitDoorX;
            if (exit.HasValue) SouthWallWithDoor(shell, r, exit.Value, wall);
            else WallWithCap("Wall South", shell, new Vector3(cx, RoomH / 2f, -RoomD / 2f), new Vector3(RoomW, RoomH, WallT), wall);
            if (outerWest) WallWithCap("Wall West", shell, new Vector3(r.XMin, RoomH / 2f, 0f), new Vector3(WallT, RoomH, RoomD + WallT), wall);
            if (outerEast) WallWithCap("Wall East", shell, new Vector3(r.XMax, RoomH / 2f, 0f), new Vector3(WallT, RoomH, RoomD + WallT), wall);

            // Skirting boards on every inner wall face (not across the door in the divider).
            var skirt = server ? _metal : _doorFrame;
            float inZ = RoomD / 2f - WallT / 2f - 0.01f;
            float innerLen = RoomW - WallT;
            float innerCx = cx;   // each room has one outer wall and the divider, both WallT / 2 deep on the inside
            Box("Skirting N", shell, new Vector3(cx, 0.06f, inZ), new Vector3(RoomW, 0.12f, 0.02f), skirt);
            StripAlongX("Skirting S", shell, r.XMin, r.XMax, 0.06f, -inZ, 0.12f, 0.02f, skirt, exit);
            float outerX = outerWest ? r.XMin + WallT / 2f + 0.01f : r.XMax - WallT / 2f - 0.01f;
            Box("Skirting Outer", shell, new Vector3(outerX, 0.06f, 0f), new Vector3(0.02f, 0.12f, RoomD - WallT), skirt);

            if (!server)
            {
                // Lab: two-tone walls - a calm painted band on the lower part with a wooden rail on top.
                const float bandH = 0.9f;
                Box("Wall Band N", shell, new Vector3(innerCx, bandH / 2f, inZ - 0.005f), new Vector3(innerLen, bandH, 0.01f), _labBand);
                StripAlongX("Wall Band S", shell, innerCx - innerLen / 2f, innerCx + innerLen / 2f, bandH / 2f, -inZ + 0.005f, bandH, 0.01f, _labBand, exit);
                Box("Wall Band Outer", shell, new Vector3(outerX + (outerWest ? 0.005f : -0.005f), bandH / 2f, 0f), new Vector3(0.01f, bandH, RoomD - WallT), _labBand);
                Box("Rail N", shell, new Vector3(innerCx, bandH, inZ - 0.015f), new Vector3(innerLen, 0.04f, 0.03f), _wood);
                StripAlongX("Rail S", shell, innerCx - innerLen / 2f, innerCx + innerLen / 2f, bandH, -inZ + 0.015f, 0.04f, 0.03f, _wood, exit);
                Box("Rail Outer", shell, new Vector3(outerX + (outerWest ? 0.015f : -0.015f), bandH, 0f), new Vector3(0.03f, 0.04f, RoomD - WallT), _wood);
            }

            // Ceiling lamps + lights.
            var lampMat = server ? _lampBlue : _lampWhite;
            var lights = new GameObject("Lights").transform;
            lights.SetParent(r.Root, false);
            for (int i = -1; i <= 1; i += 2)
            {
                // Lights without shadows shine through walls, so the lamp next to the divider casts shadows
                // and the far one has a short range. That keeps each room's light inside the room.
                bool nearDivider = server ? i < 0 : i > 0;
                var lamp = Box("Ceiling Lamp", lights, new Vector3(cx + i * 1.4f, RoomH - 0.02f, 0f), new Vector3(1.2f, 0.04f, 0.5f), lampMat);
                HideFromTop(lamp);
                var l = PointLight("Lamp Light", lights, new Vector3(cx + i * 1.4f, RoomH - 0.7f, 0f),
                    server ? new Color(0.65f, 0.8f, 1f) : new Color(1f, 0.96f, 0.9f), server ? 1.7f : 2.3f, nearDivider ? 9f : 5.5f);
                l.shadows = nearDivider ? LightShadows.Soft : LightShadows.None;
                _lamps.Add(l);
                _lampRenderers.Add(lamp.GetComponent<Renderer>());
            }

            // Emergency lighting (only on while the power is out): small red lamp on the far wall + a dim red light.
            float farX = server ? r.XMax - WallT / 2f - 0.05f : r.XMin + WallT / 2f + 0.05f;
            var eLamp = Box("Emergency Lamp", lights, new Vector3(farX, RoomH - 0.35f, 0f), new Vector3(0.08f, 0.12f, 0.4f), _emergencyMat);
            _emergencyRenderers.Add(eLamp.GetComponent<Renderer>());
            var e = PointLight("Emergency Light", lights, new Vector3(cx + (server ? 0.6f : -0.6f), RoomH - 0.5f, 0f),
                new Color(1f, 0.35f, 0.25f), 0.9f, 8f);
            e.shadows = LightShadows.Soft; // shadows stop it shining through the divider wall
            _emergencyLights.Add(e);
            // Off in the editor (scene starts powered); PowerController switches them at runtime.
            e.enabled = false;
            eLamp.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>A strip along X (skirting, band, rail) from x0 to x1, with a gap for a door centred at gapX.</summary>
        static void StripAlongX(string name, Transform parent, float x0, float x1, float y, float z, float h, float d, Material mat, float? gapX)
        {
            if (!gapX.HasValue)
            {
                Box(name, parent, new Vector3((x0 + x1) / 2f, y, z), new Vector3(x1 - x0, h, d), mat);
                return;
            }
            float g0 = gapX.Value - DoorW / 2f - 0.08f, g1 = gapX.Value + DoorW / 2f + 0.08f;   // door + frame
            if (g0 > x0) Box(name + " A", parent, new Vector3((x0 + g0) / 2f, y, z), new Vector3(g0 - x0, h, d), mat);
            if (x1 > g1) Box(name + " B", parent, new Vector3((g1 + x1) / 2f, y, z), new Vector3(x1 - g1, h, d), mat);
        }

        /// <summary>The lab's south (outer) wall with the exit door: wall pieces around the opening, a frame, the
        /// door (opens outwards, Door component - call Open() when the players have escaped) and a green EXIT sign.</summary>
        static void SouthWallWithDoor(Transform shell, Room r, float doorX, Material wall)
        {
            float z = -RoomD / 2f;
            float x0 = r.XMin, x1 = r.XMax;
            float o0 = doorX - DoorW / 2f, o1 = doorX + DoorW / 2f;
            WallWithCap("Wall South A", shell, new Vector3((x0 + o0) / 2f, RoomH / 2f, z), new Vector3(o0 - x0, RoomH, WallT), wall);
            WallWithCap("Wall South B", shell, new Vector3((o1 + x1) / 2f, RoomH / 2f, z), new Vector3(x1 - o1, RoomH, WallT), wall);
            WallWithCap("Wall South Lintel", shell, new Vector3(doorX, DoorH + (RoomH - DoorH) / 2f, z), new Vector3(DoorW, RoomH - DoorH, WallT), wall);
            Box("Exit Threshold", shell, new Vector3(doorX, 0.005f, z), new Vector3(DoorW, 0.01f, WallT), _metal);

            // Frame around the opening.
            float frameD = WallT + 0.04f;
            Box("Exit Frame Left", shell, new Vector3(o0 - 0.04f, DoorH / 2f, z), new Vector3(0.08f, DoorH, frameD), _doorFrame);
            Box("Exit Frame Right", shell, new Vector3(o1 + 0.04f, DoorH / 2f, z), new Vector3(0.08f, DoorH, frameD), _doorFrame);
            Box("Exit Frame Top", shell, new Vector3(doorX, DoorH + 0.04f, z), new Vector3(DoorW + 0.16f, 0.08f, frameD), _doorFrame);

            // Door: hinge on the west side, panel towards +X; Door turns it +Y, which swings it outwards (-Z).
            var doorRoot = new GameObject("Exit Door");
            doorRoot.transform.SetParent(shell, false);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(doorRoot.transform, false);
            hinge.localPosition = new Vector3(o0, 0f, z);
            Box("Door Panel", hinge, new Vector3(DoorW / 2f, DoorH / 2f, 0f), new Vector3(DoorW - 0.02f, DoorH - 0.02f, 0.06f), _door);
            Box("Push Bar", hinge, new Vector3(DoorW / 2f, 1.0f, 0.06f), new Vector3(DoorW - 0.3f, 0.05f, 0.05f), _metal);
            Box("Handle Outside", hinge, new Vector3(DoorW - 0.15f, 1.05f, -0.06f), new Vector3(0.16f, 0.04f, 0.04f), _metal);
            var door = doorRoot.AddComponent<Door>();
            door.hinge = hinge;

            // Green EXIT sign above the door, on the inside.
            float inZ = z + WallT / 2f;
            Box("Exit Sign", shell, new Vector3(doorX, DoorH + 0.45f, inZ + 0.04f), new Vector3(0.6f, 0.22f, 0.06f), _ledGreen);
            Box("Exit Sign Back", shell, new Vector3(doorX, DoorH + 0.45f, inZ + 0.01f), new Vector3(0.66f, 0.28f, 0.02f), _darkPlastic);
        }

        static GameObject BuildDividerAndDoor(Transform parent)
        {
            var div = new GameObject("Divider Wall").transform;
            div.SetParent(parent, false);

            // Two layers so each side keeps its room colour. Door opening is centred at z = 0.
            float half = WallT / 2f;
            DividerLayer(div, -half / 2f, half, _labWall, "Lab Side");
            DividerLayer(div, half / 2f, half, _srvWall, "Server Side");
            // Dark cap on top, like the outer walls (the door opening stays open below the lintel).
            Box("Divider Cap", div, new Vector3(0f, RoomH + 0.01f, 0f), new Vector3(WallT, 0.02f, RoomD - WallT), _wallCap);
            // Threshold strip in the doorway.
            Box("Threshold", div, new Vector3(0f, 0.005f, 0f), new Vector3(WallT, 0.01f, DoorW), _metal);

            // Frame around the opening.
            float frameT = WallT + 0.04f;
            Box("Frame Left", div, new Vector3(0f, DoorH / 2f, -DoorW / 2f - 0.04f), new Vector3(frameT, DoorH, 0.08f), _doorFrame);
            Box("Frame Right", div, new Vector3(0f, DoorH / 2f, DoorW / 2f + 0.04f), new Vector3(frameT, DoorH, 0.08f), _doorFrame);
            Box("Frame Top", div, new Vector3(0f, DoorH + 0.04f, 0f), new Vector3(frameT, 0.08f, DoorW + 0.16f), _doorFrame);

            // Door: hinge on the -Z side, panel extends towards +Z.
            var doorRoot = new GameObject("Door");
            doorRoot.transform.SetParent(div, false);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(doorRoot.transform, false);
            hinge.localPosition = new Vector3(0f, 0f, -DoorW / 2f);
            Box("Door Panel", hinge, new Vector3(0f, DoorH / 2f, DoorW / 2f), new Vector3(0.06f, DoorH - 0.02f, DoorW - 0.02f), _door);
            Box("Handle Lab", hinge, new Vector3(-0.06f, 1.05f, DoorW - 0.15f), new Vector3(0.04f, 0.04f, 0.16f), _metal);
            Box("Handle Server", hinge, new Vector3(0.06f, 1.05f, DoorW - 0.15f), new Vector3(0.04f, 0.04f, 0.16f), _metal);
            Box("Window", hinge, new Vector3(0f, 1.65f, DoorW / 2f), new Vector3(0.07f, 0.4f, 0.3f), _darkPlastic);
            var door = doorRoot.AddComponent<Door>();
            door.hinge = hinge;

            // Keypad on the lab side (puzzle device) and card reader + warning lamp on the server side.
            Box("Keypad (Lab)", div, new Vector3(-half - 0.02f, 1.3f, -DoorW / 2f - 0.35f), new Vector3(0.04f, 0.26f, 0.18f), _darkPlastic);
            Box("Keypad Screen", div, new Vector3(-half - 0.045f, 1.37f, -DoorW / 2f - 0.35f), new Vector3(0.01f, 0.06f, 0.14f), _ledRed);
            Box("Card Reader (Server)", div, new Vector3(half + 0.02f, 1.3f, DoorW / 2f + 0.35f), new Vector3(0.04f, 0.2f, 0.12f), _darkPlastic);
            var lamp = Box("Warning Lamp", div, new Vector3(half + 0.05f, DoorH + 0.3f, 0f), new Vector3(0.1f, 0.12f, 0.3f), _ledRed);
            lamp.AddComponent<BlinkingLight>();

            return doorRoot;
        }

        static void DividerLayer(Transform parent, float x, float thickness, Material mat, string name)
        {
            float seg = (RoomD - DoorW) / 2f;
            float zc = DoorW / 2f + seg / 2f;
            Box(name + " A", parent, new Vector3(x, RoomH / 2f, -zc), new Vector3(thickness, RoomH, seg), mat);
            Box(name + " B", parent, new Vector3(x, RoomH / 2f, zc), new Vector3(thickness, RoomH, seg), mat);
            Box(name + " Lintel", parent, new Vector3(x, DoorH + (RoomH - DoorH) / 2f, 0f), new Vector3(thickness, RoomH - DoorH, DoorW), mat);
        }

        // =====================================================================================================
        // Furniture

        static void FurnishLab(Room r)
        {
            var p = r.Props;

            // North wall: two work tables with the 3D printer and a rag, AC above, poster.
            var tableA = OnWall("Table.fbx", "Table A", r, Wall.North, -4.3f, 0f, 0.75f, Fit.Height);
            var tableB = OnWall("Table.fbx", "Table B", r, Wall.North, -1.8f, 0f, 0.75f, Fit.Height);
            OnTop("3dprinter.fbx", "3D Printer", p, tableA, 0f, 0f, 0f, 0.5f, Fit.Height);
            OnTop("Rag.fbx", "Rag", p, tableB, 0.4f, 0.05f, 25f, 0.4f, Fit.Longest);
            OnWall("AC.fbx", "Air Conditioner", r, Wall.North, -4.3f, 2.35f, 1.0f, Fit.Longest);
            CluePoster(r, -1.8f);
            var poster1 = OnWall("Poster1.fbx", "Poster 1", r, Wall.West, 2.2f, 1.35f, 0.9f, Fit.Longest);

            // West wall: poster printer and a poster.
            OnWall("Poster printer.fbx", "Poster Printer", r, Wall.West, 0.7f, 0f, 1.6f, Fit.Longest);
            var poster2 = OnWall("Poster2.fbx", "Poster 2", r, Wall.West, -1.8f, 1.3f, 0.9f, Fit.Longest);

            // South wall: the exit door (in the shell, at ExitDoorX), whiteboard, closet (where the shelf used to be).
            Whiteboard(r, -2.9f);
            OnWall("Closet.fbx", "Closet", r, Wall.South, -1.0f, 0f, 2.0f, Fit.Height);

            // East wall (divider with the door): poster.
            var poster3 = OnWall("Poster3.fbx", "Poster 3", r, Wall.East, 1.9f, 1.3f, 0.9f, Fit.Longest);

            // Free standing armchair on a rug.
            Floor("Armchair.fbx", "Armchair", p, -5.0f, -1.0f, 60f, 1.0f, Fit.Height);
            Box("Rug", p, new Vector3(-4.6f, 0.004f, -0.8f), new Vector3(1.8f, 0.008f, 1.3f), _rug);

            ApplyPosterMaterial(poster1, _posters[0]);
            ApplyPosterMaterial(poster2, _posters[1]);
            ApplyPosterMaterial(poster3, _posters[2]);
        }

        static void FurnishServerRoom(Room r)
        {
            var p = r.Props;

            // East wall: row of server racks (count adapts to the model's width).
            var first = OnWall("server.fbx", "Server Rack 1", r, Wall.East, 0f, 0f, 2.0f, Fit.Height, thinAlongZ: false);
            if (first != null)
            {
                float width = LocalBounds(first).size.x + 0.05f;
                int count = Mathf.Clamp(Mathf.FloorToInt((RoomD - 0.8f) / width), 1, 5);
                float start = -(count - 1) * width / 2f;
                first.transform.position = WallPoint(r, Wall.East, start, 0f, LocalBounds(first).size.z);
                for (int i = 1; i < count; i++)
                {
                    var rack = OnWall("server.fbx", "Server Rack " + (i + 1), r, Wall.East, start + i * width, 0f, 2.0f, Fit.Height, thinAlongZ: false);
                    if (rack != null) AddRackLeds(rack.transform, i);
                }
                AddRackLeds(first.transform, 0);
            }

            // North wall: terminal desk + AC.
            TerminalDesk(r, 3.0f);
            OnWall("AC.fbx", "Air Conditioner", r, Wall.North, 3.0f, 2.35f, 1.0f, Fit.Longest);

            // South wall: closet, shelf, bin.
            OnWall("Closet.fbx", "Closet", r, Wall.South, 4.8f, 0f, 2.0f, Fit.Height);
            OnWall("shelf.fbx", "Shelf", r, Wall.South, 2.1f, 0f, 1.8f, Fit.Height);
            Switchbox(r, 3.55f);
            Floor("Bin1.fbx", "Bin", p, 1.2f, -2.5f, 0f, 0.6f, Fit.Height);

            // Yellow/black safety line on the floor in front of the server racks.
            float lineX = r.XMax - WallT / 2f - 1.25f;
            Box("Safety Line", p, new Vector3(lineX, 0.004f, 0f), new Vector3(0.08f, 0.008f, RoomD - WallT - 0.6f), _hazard);

            // Extra props: cable tray under the ceiling, fire extinguisher by the door.
            HideFromTop(Box("Cable Tray", p, new Vector3(r.CenterX + 0.3f, RoomH - 0.25f, 2.2f), new Vector3(RoomW - 1.2f, 0.08f, 0.4f), _metal));
            HideFromTop(Box("Cable Tray Drop", p, new Vector3(RoomW - 0.4f, RoomH - 0.6f, 2.2f), new Vector3(0.4f, 0.7f, 0.08f), _metal));
            var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ext.name = "Fire Extinguisher";
            ext.transform.SetParent(p, false);
            ext.transform.localPosition = new Vector3(0.3f, 0.3f, -1.4f);
            ext.transform.localScale = new Vector3(0.16f, 0.3f, 0.16f);
            ext.GetComponent<Renderer>().sharedMaterial = _red;
        }

        // ---------- Puzzle 1 ----------

        const float SwitchW = 0.9f;
        const float SwitchH = SwitchW * 1972f / 1437f;       // SwitchPanel.png aspect
        const float SwitchTravelLocal = 112f / 1972f * SwitchH;

        /// <summary>Old circuit drawing (Clue1.png, the clue), on the lab's north wall.</summary>
        static void CluePoster(Room r, float along)
        {
            var root = new GameObject("Clue Poster (Power Sequence)").transform;
            root.SetParent(r.Props, false);
            float z = RoomD / 2f - WallT / 2f;
            const float w = 0.78f, h = w * 2400f / 1792f;
            Box("Backing", root, new Vector3(along, 1.2f + h / 2f, z - 0.006f), new Vector3(w + 0.04f, h + 0.04f, 0.01f), _darkPlastic);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Poster";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = new Vector3(along, 1.2f + h / 2f, z - 0.013f); // quad faces -Z = into the lab
            quad.transform.localScale = new Vector3(w, h, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = _clueMat;
            _clueRenderer = quad.GetComponent<Renderer>();
        }

        /// <summary>Wall switchbox with 8 knobs in the server room (puzzle 1).</summary>
        static void Switchbox(Room r, float along)
        {
            var root = new GameObject("Switchbox (Puzzle 1)").transform;
            root.SetParent(r.Props, false);
            float wallZ = -(RoomD / 2f - WallT / 2f);
            const float centerY = 1.35f, depth = 0.12f;
            Box("Cabinet", root, new Vector3(along, centerY, wallZ + depth / 2f), new Vector3(SwitchW + 0.06f, SwitchH + 0.06f, depth), _darkPlastic);
            Box("Conduit", root, new Vector3(along, centerY + SwitchH / 2f + (RoomH - centerY - SwitchH / 2f) / 2f, wallZ + 0.04f),
                new Vector3(0.06f, RoomH - centerY - SwitchH / 2f, 0.06f), _metal);

            // Face: rotated 180 degrees so the quad's front points into the room (+Z).
            var face = new GameObject("Face").transform;
            face.SetParent(root, false);
            face.localPosition = new Vector3(along, centerY, wallZ + depth + 0.002f);
            face.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(face, false);
            panel.transform.localScale = new Vector3(SwitchW, SwitchH, 1f);
            panel.GetComponent<Renderer>().sharedMaterial = _panelMat;
            _switchFace = panel.GetComponent<Renderer>();

            float[] slotX = { 260f, 568f, 874f, 1182f };
            float[] rowY = { 858f, 1480f };
            _switchKnobs = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                var knob = GameObject.CreatePrimitive(PrimitiveType.Quad);
                knob.name = $"Knob {i + 1} ({SlotKnobColors[i]})";
                Object.DestroyImmediate(knob.GetComponent<Collider>());
                knob.transform.SetParent(face, false);
                knob.transform.localPosition = new Vector3((slotX[i % 4] / 1437f - 0.5f) * SwitchW, (0.5f - rowY[i / 4] / 1972f) * SwitchH, -0.004f);
                knob.transform.localScale = new Vector3(172f / 1437f * SwitchW, 176f / 1972f * SwitchH, 1f);
                knob.GetComponent<Renderer>().sharedMaterial = _knobMats[i];
                _switchKnobs[i] = knob.transform;
            }
        }

        static void ImportPuzzleArt()
        {
            SetupTexture(PuzzleDir + "SwitchPanel.png", sprite: true);
            foreach (var c in SlotKnobColors.Distinct()) SetupTexture(PuzzleDir + $"Knobs/knob_{c}.png", sprite: true);
            SetupTexture(PuzzleDir + "Clue1.png", sprite: false);

            _panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PuzzleDir + "SwitchPanel.png");
            _slotKnobSprites = SlotKnobColors.Select(c => AssetDatabase.LoadAssetAtPath<Sprite>(PuzzleDir + $"Knobs/knob_{c}.png")).ToArray();
            if (_panelSprite == null) Debug.LogWarning("[EscapeRoom] Missing " + PuzzleDir + "SwitchPanel.png");
        }

        static void SetupTexture(string path, bool sprite)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti)
            {
                Debug.LogWarning("[EscapeRoom] Texture not found: " + path);
                return;
            }
            bool changed = false;
            if (sprite && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
            if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
            if (sprite && ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
            if (changed) ti.SaveAndReimport();
        }

        static Material TexMat(string name, Texture tex, bool alphaClip, float emission)
        {
            var m = Mat(name, Color.white, 0.25f, 0f, emission > 0f ? (Color?)(Color.white * emission) : null);
            if (tex == null) return m;
            m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (emission > 0f) m.SetTexture("_EmissionMap", tex);
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Whiteboard(Room r, float along)
        {
            var root = new GameObject("Whiteboard").transform;
            root.SetParent(r.Props, false);
            float z = -(RoomD / 2f - WallT / 2f);
            Box("Board", root, new Vector3(along, 1.45f, z + 0.02f), new Vector3(1.8f, 1.1f, 0.03f), _whiteboard);
            Box("Frame", root, new Vector3(along, 1.45f, z + 0.01f), new Vector3(1.86f, 1.16f, 0.02f), _metal);
            Box("Tray", root, new Vector3(along, 0.88f, z + 0.06f), new Vector3(1.2f, 0.03f, 0.08f), _metal);
        }

        static void TerminalDesk(Room r, float along)
        {
            var root = new GameObject("Terminal Desk").transform;
            root.SetParent(r.Props, false);
            float z = RoomD / 2f - WallT / 2f - 0.4f;
            Box("Desk Top", root, new Vector3(along, 0.74f, z), new Vector3(1.6f, 0.04f, 0.7f), _darkPlastic);
            Box("Leg L", root, new Vector3(along - 0.75f, 0.36f, z), new Vector3(0.05f, 0.72f, 0.65f), _metal);
            Box("Leg R", root, new Vector3(along + 0.75f, 0.36f, z), new Vector3(0.05f, 0.72f, 0.65f), _metal);
            Box("Monitor", root, new Vector3(along, 1.08f, z + 0.18f), new Vector3(0.7f, 0.42f, 0.04f), _darkPlastic);
            Box("Screen", root, new Vector3(along, 1.08f, z + 0.155f), new Vector3(0.64f, 0.36f, 0.01f), _screen);
            Box("Stand", root, new Vector3(along, 0.83f, z + 0.2f), new Vector3(0.06f, 0.14f, 0.06f), _metal);
            Box("Keyboard", root, new Vector3(along, 0.77f, z - 0.1f), new Vector3(0.45f, 0.02f, 0.15f), _darkPlastic);
        }

        static void AddRackLeds(Transform rack, int seed)
        {
            var b = LocalBounds(rack.gameObject);
            var rnd = new System.Random(seed * 31 + 7);
            // LEDs on the side of the rack facing the room (holder +Z).
            for (int i = 0; i < 6; i++)
            {
                float y = 0.5f + i * 0.22f;
                float x = (float)(rnd.NextDouble() - 0.5) * b.size.x * 0.6f;
                var led = Box("LED", rack, new Vector3(x, y, b.max.z + 0.01f), new Vector3(0.03f, 0.03f, 0.01f), i % 3 == 0 ? _ledRed : _ledGreen);
                var blink = led.AddComponent<BlinkingLight>();
                blink.onChance = 0.8f;
            }
        }

        // =====================================================================================================
        // Model placement helpers

        /// <summary>Loads a model, scales it to 'size' metres and puts its bottom-centre at the holder origin.</summary>
        static GameObject LoadModel(string file, string label, float size, Fit fit, bool thinAlongZ)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + file);
            if (prefab == null)
            {
                Debug.LogWarning($"[EscapeRoom] Model not found: {ModelDir}{file}");
                return null;
            }

            var holder = new GameObject(label);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(holder.transform, false);

            var b = LocalBounds(holder);
            if (thinAlongZ && b.size.z > b.size.x)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * model.transform.localRotation;
                b = LocalBounds(holder);
            }

            float current = fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (current > 1e-5f) model.transform.localScale *= size / current;

            b = LocalBounds(holder);
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            return holder;
        }

        /// <summary>Against a wall, facing into the room. 'along' = world X for North/South walls, world Z for East/West.</summary>
        static GameObject OnWall(string file, string label, Room r, Wall wall, float along, float bottomY, float size, Fit fit,
            bool thinAlongZ = true, bool flip = false)
        {
            var h = LoadModel(file, label, size, fit, thinAlongZ);
            if (h == null) return null;
            float depth = LocalBounds(h).size.z;
            h.transform.SetParent(r.Props, false);
            h.transform.SetPositionAndRotation(WallPoint(r, wall, along, bottomY, depth),
                Quaternion.LookRotation(WallNormal(wall)) * Quaternion.Euler(0f, flip ? 180f : 0f, 0f));
            return h;
        }

        static GameObject Floor(string file, string label, Transform parent, float x, float z, float yaw, float size, Fit fit)
        {
            var h = LoadModel(file, label, size, fit, false);
            if (h == null) return null;
            h.transform.SetParent(parent, false);
            h.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
            return h;
        }

        static GameObject OnTop(string file, string label, Transform parent, GameObject surface, float offsetX, float offsetZ,
            float yaw, float size, Fit fit)
        {
            if (surface == null) return null;
            var h = LoadModel(file, label, size, fit, false);
            if (h == null) return null;
            var sb = WorldBounds(surface);
            h.transform.SetParent(parent, false);
            h.transform.SetPositionAndRotation(new Vector3(sb.center.x + offsetX, sb.max.y, sb.center.z + offsetZ),
                surface.transform.rotation * Quaternion.Euler(0f, yaw, 0f));
            return h;
        }

        static Vector3 WallNormal(Wall w) => w switch
        {
            Wall.North => Vector3.back,
            Wall.South => Vector3.forward,
            Wall.East => Vector3.left,
            _ => Vector3.right,
        };

        static Vector3 WallPoint(Room r, Wall wall, float along, float y, float depth)
        {
            float off = depth / 2f + 0.02f;
            float inner = WallT / 2f;
            return wall switch
            {
                Wall.North => new Vector3(along, y, RoomD / 2f - inner - off),
                Wall.South => new Vector3(along, y, -RoomD / 2f + inner + off),
                Wall.East => new Vector3(r.XMax - inner - off, y, along),
                _ => new Vector3(r.XMin + inner + off, y, along),
            };
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Bounds in the holder's local space (exact for meshes, via their 8 local corners).</summary>
        static Bounds LocalBounds(GameObject holder)
        {
            var inv = holder.transform.worldToLocalMatrix;
            bool any = false;
            var b = new Bounds();
            foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                var p = inv.MultiplyPoint3x4(smr.bounds.center);
                if (!any) { b = new Bounds(p, smr.bounds.size); any = true; }
                else b.Encapsulate(new Bounds(p, smr.bounds.size));
            }
            return b;
        }

        /// <summary>The poster FBX files reference textures that are not included, so give them a visible clue material.</summary>
        static void ApplyPosterMaterial(GameObject poster, Material posterMat)
        {
            if (poster == null) return;
            foreach (var rend in poster.GetComponentsInChildren<Renderer>())
            {
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.color : Color.white;
                    bool dark = c.r + c.g + c.b < 0.15f;
                    bool image = m.name.Contains("Monster") || m.name.Contains("Girl") || m.name.Contains("Lght");
                    if (dark || image || mats.Length == 1)
                    {
                        mats[i] = posterMat;
                        changed = true;
                    }
                }
                if (changed) rend.sharedMaterials = mats;
            }
        }

        // =====================================================================================================
        // Cameras, TUIO, primitives

        /// <summary>Objects on this layer (ceilings, ceiling lamps, cable tray) are not drawn by the top camera.</summary>
        const int HiddenFromTopLayer = 31;

        static BirdViewController CreateBirdView(Transform parent)
        {
            var go = new GameObject("Bird View");
            go.transform.SetParent(parent, false);

            var camGo = new GameObject("Bird View Camera");
            camGo.transform.SetParent(go.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.cullingMask = ~(1 << HiddenFromTopLayer);
            cam.rect = new Rect(0f, 0f, 1f, 1f); // full screen, no bar
            camGo.AddComponent<AudioListener>();

            var view = go.AddComponent<BirdViewController>();
            view.viewCamera = cam;
            view.labTokenId = 3;      // see StreamingAssets/tokens.json
            view.serverTokenId = 13;
            view.ringTokenId = 1;
            // The building is the box the players look into: rim = outer wall edges, camera stays between the inner faces.
            view.boxMin = new Vector2(-RoomW - WallT / 2f, -RoomD / 2f - WallT / 2f);
            view.boxMax = new Vector2(RoomW + WallT / 2f, RoomD / 2f + WallT / 2f);
            view.boxTop = RoomH;
            view.innerMin = new Vector2(-RoomW + WallT / 2f, -RoomD / 2f + WallT / 2f);
            view.innerMax = new Vector2(RoomW - WallT / 2f, RoomD / 2f - WallT / 2f);
            // Inside of each room (the divider at x = 0 is WallT thick) - for leaning inside a room.
            view.rooms = new[]
            {
                new Rect(-RoomW + WallT / 2f, -RoomD / 2f + WallT / 2f, RoomW - WallT, RoomD - WallT),   // Main Lab
                new Rect(WallT / 2f, -RoomD / 2f + WallT / 2f, RoomW - WallT, RoomD - WallT),            // Server Room
            };
            cam.fieldOfView = view.fieldOfView;
            view.SnapToOverview();
            return view;
        }

        static void HideFromTop(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = HiddenFromTopLayer;
        }

        static TuioSessionBehaviour CreateTuioSession(Transform parent)
        {
            var go = new GameObject("TUIO 1.1 Session");
            go.transform.SetParent(parent, false);
            var session = go.AddComponent<TuioSessionBehaviour>();

            // Same settings as the session in SampleScene (TUIO 1.1, WebSocket, 10.0.0.20).
            var so = new SerializedObject(session);
            SetInt(so, "<TuioVersion>k__BackingField", 0);
            SetInt(so, "<ConnectionType>k__BackingField", 1);
            SetInt(so, "<UdpPort>k__BackingField", 3333);
            var ip = so.FindProperty("_ipAddress");
            if (ip != null) ip.stringValue = "10.0.0.20";
            so.ApplyModifiedPropertiesWithoutUndo();
            return session;
        }

        static void SetInt(SerializedObject so, string path, int value)
        {
            var p = so.FindProperty(path);
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = value;
            else p.intValue = value;
        }

        /// <summary>Cube primitive. 'center' is local to the parent (all room groups sit at the world origin).</summary>
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // =====================================================================================================
        // Materials, project settings

        static void CreateMaterials()
        {
            _labWall = Mat("Lab Wall", new Color(0.86f, 0.87f, 0.84f));
            _labCeiling = Mat("Lab Ceiling", new Color(0.92f, 0.92f, 0.92f));
            _srvWall = Mat("Server Wall", new Color(0.22f, 0.26f, 0.32f));
            _srvCeiling = Mat("Server Ceiling", new Color(0.3f, 0.32f, 0.35f));
            _door = Mat("Door", new Color(0.55f, 0.36f, 0.2f), 0.35f);
            _doorFrame = Mat("Door Frame", new Color(0.3f, 0.3f, 0.32f), 0.4f);
            _wood = Mat("Wood", new Color(0.6f, 0.45f, 0.3f));
            _metal = Mat("Metal", new Color(0.62f, 0.64f, 0.67f), 0.6f, 0.8f);
            _darkPlastic = Mat("Dark Plastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            _whiteboard = Mat("Whiteboard", new Color(0.97f, 0.97f, 0.97f), 0.8f);
            _red = Mat("Red Paint", new Color(0.8f, 0.08f, 0.06f), 0.6f);
            _lampWhite = Mat("Lamp White", Color.white, 0.5f, 0f, new Color(1f, 0.97f, 0.9f) * 2f);
            _lampBlue = Mat("Lamp Blue", new Color(0.8f, 0.9f, 1f), 0.5f, 0f, new Color(0.6f, 0.8f, 1f) * 1.5f);
            _screen = Mat("Screen", new Color(0.05f, 0.2f, 0.25f), 0.9f, 0f, new Color(0.1f, 0.8f, 0.9f) * 1.3f);
            _ledRed = Mat("LED Red", new Color(1f, 0.1f, 0.05f), 0.5f, 0f, new Color(1f, 0.1f, 0.05f) * 3f);
            _ledGreen = Mat("LED Green", new Color(0.1f, 1f, 0.2f), 0.5f, 0f, new Color(0.1f, 1f, 0.2f) * 3f);
            _lampOff = Mat("Lamp Off", new Color(0.32f, 0.33f, 0.35f), 0.4f);
            _emergencyMat = Mat("Emergency Lamp", new Color(1f, 0.15f, 0.1f), 0.5f, 0f, new Color(1f, 0.15f, 0.1f) * 2.5f);
            _wallCap = Mat("Wall Cap", new Color(0.3f, 0.32f, 0.35f), 0.3f);
            _ground = Mat("Ground", new Color(0.05f, 0.055f, 0.06f), 0.1f);
            _labBand = Mat("Lab Wall Band", new Color(0.52f, 0.6f, 0.58f), 0.3f);
            _rug = Mat("Rug", new Color(0.45f, 0.18f, 0.16f), 0.05f);
            _hazard = TiledMat("Safety Line", StripeTexture("SafetyStripes"), new Vector2(1f, 24f), 0.3f);

            // Tiled floors: lab = light vinyl tiles, server room = raised floor panels (some perforated).
            _labFloor = TiledMat("Lab Floor", TileTexture("LabFloorTiles", new Color(0.62f, 0.64f, 0.66f), new Color(0.48f, 0.5f, 0.53f), false),
                new Vector2(RoomW / 1.2f, RoomD / 1.2f), 0.45f);
            _srvFloor = TiledMat("Server Floor", TileTexture("ServerFloorPanels", new Color(0.2f, 0.215f, 0.235f), new Color(0.34f, 0.36f, 0.39f), true),
                new Vector2(RoomW / 1.2f, RoomD / 1.2f), 0.5f);

            // Faint emission keeps the clue and the switchbox readable while the power is out.
            _clueMat = TexMat("Clue Poster", AssetDatabase.LoadAssetAtPath<Texture2D>(PuzzleDir + "Clue1.png"), false, 0.35f);
            _panelMat = TexMat("Switch Panel", AssetDatabase.LoadAssetAtPath<Texture2D>(PuzzleDir + "SwitchPanel.png"), true, 0.25f);
            var knobMatByColor = new Dictionary<string, Material>();
            foreach (var c in SlotKnobColors.Distinct())
                knobMatByColor[c] = TexMat("Knob " + c, AssetDatabase.LoadAssetAtPath<Texture2D>(PuzzleDir + $"Knobs/knob_{c}.png"), true, 0.3f);
            _knobMats = SlotKnobColors.Select(c => knobMatByColor[c]).ToArray();

            _posters = new[]
            {
                Mat("Poster A (drop image in Base Map)", new Color(0.95f, 0.75f, 0.2f), 0.2f),
                Mat("Poster B (drop image in Base Map)", new Color(0.25f, 0.55f, 0.95f), 0.2f),
                Mat("Poster C (drop image in Base Map)", new Color(0.85f, 0.3f, 0.45f), 0.2f),
            };
            AssetDatabase.SaveAssets();
        }

        /// <summary>A wall box with a thin dark cap on top - gives the crisp outline of a floor plan from above.</summary>
        static GameObject WallWithCap(string name, Transform parent, Vector3 center, Vector3 size, Material mat)
        {
            var wall = Box(name, parent, center, size, mat);
            Box(name + " Cap", parent, new Vector3(center.x, center.y + size.y / 2f + 0.01f, center.z), new Vector3(size.x, 0.02f, size.z), _wallCap);
            return wall;
        }

        const string TexDir = MatDir + "/Textures";

        /// <summary>Material with a repeating texture (tiling = repeats across one face of the box).</summary>
        static Material TiledMat(string name, Texture2D tex, Vector2 tiling, float smoothness)
        {
            var m = Mat(name, Color.white, smoothness);
            if (tex == null) return m;
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling);
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>2 x 2 floor tiles with grout lines and slightly different tones; "perforated" adds a dot grid to one panel.</summary>
        static Texture2D TileTexture(string file, Color tile, Color grout, bool perforated)
        {
            const int N = 512, half = N / 2, groutPx = 5;
            var px = new Color32[N * N];
            var rnd = new System.Random(file.Length * 7919 + file[0]);
            var tones = new float[4];
            for (int i = 0; i < 4; i++) tones[i] = 0.94f + (float)rnd.NextDouble() * 0.1f;
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int tx = x % half, ty = y % half;
                bool isGrout = tx < groutPx || ty < groutPx;
                int q = (x / half) + 2 * (y / half);
                Color c = tile * tones[q];
                // Faint speckle so the tiles do not look flat.
                c *= 0.97f + 0.06f * Mathf.PerlinNoise(x * 0.09f + q * 7f, y * 0.09f);
                if (perforated && q == 3 && !isGrout)
                {
                    int gx = (tx - 24) % 18, gy = (ty - 24) % 18;
                    bool inside = tx > 20 && tx < half - 20 && ty > 20 && ty < half - 20;
                    if (inside && gx >= 0 && gy >= 0 && (gx - 9) * (gx - 9) + (gy - 9) * (gy - 9) < 12) c *= 0.45f;
                }
                if (isGrout) c = grout;
                else if (tx < groutPx + 3 || ty < groutPx + 3) c = Color.Lerp(c, grout, 0.35f);   // bevel
                c.a = 1f;
                px[y * N + x] = c;
            }
            return SaveTexture(file, N, N, px);
        }

        /// <summary>Diagonal yellow / black warning stripes.</summary>
        static Texture2D StripeTexture(string file)
        {
            const int N = 64;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = ((x + y) / (N / 2)) % 2 == 0 ? new Color32(235, 190, 30, 255) : new Color32(25, 25, 25, 255);
            return SaveTexture(file, N, N, px);
        }

        static Texture2D SaveTexture(string file, int w, int h, Color32[] px)
        {
            EnsureFolder(TexDir);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            string path = $"{TexDir}/{file}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string name, Color color, float smoothness = 0.25f, float metallic = 0f, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddSceneToBuildSettings(string path)
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void ConfigurePlayer()
        {
            // QHD table display.
            PlayerSettings.defaultScreenWidth = 2560;
            PlayerSettings.defaultScreenHeight = 1440;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        }
    }
}
