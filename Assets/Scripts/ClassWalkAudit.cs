#if CAMPUS_QA
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Call from CampusQA.Start after the campus has loaded, with Walk in automated mode.
// No runtime IO or references to the editor or to the Blender data directory.
public static class ClassWalkAudit
{
    // At() follows the fixed shell and doors. FurnitureAt() follows the teaching wall.
    // In A bays 01-03 and 08-10 the furniture turns around the room centre at Z=-1.673.
    struct Room
    {
        public readonly string id;
        public readonly bool office;
        public readonly float half;
        readonly Vector3 origin;
        readonly int sign;

        public Room(string id, bool office, float x, float y, float z, int sign, float half)
        {
            this.id = id;
            this.office = office;
            origin = new Vector3(x, y, z);
            this.sign = sign;
            this.half = half;
        }
        public Vector3 At(float u, float v) => origin + new Vector3(sign * u, 0f, sign * v);
        public Vector3 Inward => Vector3.forward * sign;
        public bool Turned => sign == -1 && !office && id[0] == 'A';
        public Vector3 FurnitureAt(float u, float v) => Turned ? At(-u, 3.346f - v) : At(u, v);
    }

    // rooms.json positions in Unity X,Y,Z order, local orientation, half structural bay.
    // A ground level has no 04-07. The orientation reverses on A's middle bays.
    static readonly Room[] Rooms = {
        new Room("A101", false, -46.3666649f, 0.00000f, 0.00000f, -1, 4.4333350f),
        new Room("A102", false, -37.5000000f, 0.00000f, 0.00000f, -1, 4.4333350f),
        new Room("A103", false, -28.6333332f, 0.00000f, 0.00000f, -1, 4.4333350f),
        new Room("A108", false, 26.1333332f, 0.00000f, 0.00000f, -1, 4.9333350f),
        new Room("A109", false, 36.0000000f, 0.00000f, 0.00000f, -1, 4.9333350f),
        new Room("A110", false, 45.8666649f, 0.00000f, 0.00000f, -1, 4.9333350f),
        new Room("A201", false, -46.3666649f, 3.80000f, 0.00000f, -1, 4.4333350f),
        new Room("A202", false, -37.5000000f, 3.80000f, 0.00000f, -1, 4.4333350f),
        new Room("A203", false, -28.6333332f, 3.80000f, 0.00000f, -1, 4.4333350f),
        new Room("A204", false, -13.7250004f, 3.80000f, 0.00000f, 1, 4.0750000f),
        new Room("A205", false, -5.5749998f, 3.80000f, 0.00000f, 1, 4.0750000f),
        new Room("A206", false, 2.5750000f, 3.80000f, 0.00000f, 1, 4.0750000f),
        new Room("A207", true, 10.7250004f, 3.80000f, 0.00000f, 1, 4.0750000f),
        new Room("A208", false, 26.1333332f, 3.80000f, 0.00000f, -1, 4.9333350f),
        new Room("A209", false, 36.0000000f, 3.80000f, 0.00000f, -1, 4.9333350f),
        new Room("A210", false, 45.8666649f, 3.80000f, 0.00000f, -1, 4.9333350f),
        new Room("A301", false, -46.3666649f, 7.60000f, 0.00000f, -1, 4.4333350f),
        new Room("A302", false, -37.5000000f, 7.60000f, 0.00000f, -1, 4.4333350f),
        new Room("A303", false, -28.6333332f, 7.60000f, 0.00000f, -1, 4.4333350f),
        new Room("A304", false, -13.7250004f, 7.60000f, 0.00000f, 1, 4.0750000f),
        new Room("A305", false, -5.5749998f, 7.60000f, 0.00000f, 1, 4.0750000f),
        new Room("A306", false, 2.5750000f, 7.60000f, 0.00000f, 1, 4.0750000f),
        new Room("A307", true, 10.7250004f, 7.60000f, 0.00000f, 1, 4.0750000f),
        new Room("A308", false, 26.1333332f, 7.60000f, 0.00000f, -1, 4.9333350f),
        new Room("A309", false, 36.0000000f, 7.60000f, 0.00000f, -1, 4.9333350f),
        new Room("A310", false, 45.8666649f, 7.60000f, 0.00000f, -1, 4.9333350f),
        new Room("A401", false, -46.3666649f, 11.40000f, 0.00000f, -1, 4.4333350f),
        new Room("A402", false, -37.5000000f, 11.40000f, 0.00000f, -1, 4.4333350f),
        new Room("A403", false, -28.6333332f, 11.40000f, 0.00000f, -1, 4.4333350f),
        new Room("A404", false, -13.7250004f, 11.40000f, 0.00000f, 1, 4.0750000f),
        new Room("A405", false, -5.5749998f, 11.40000f, 0.00000f, 1, 4.0750000f),
        new Room("A406", false, 2.5750000f, 11.40000f, 0.00000f, 1, 4.0750000f),
        new Room("A407", true, 10.7250004f, 11.40000f, 0.00000f, 1, 4.0750000f),
        new Room("A408", false, 26.1333332f, 11.40000f, 0.00000f, -1, 4.9333350f),
        new Room("A409", false, 36.0000000f, 11.40000f, 0.00000f, -1, 4.9333350f),
        new Room("A410", false, 45.8666649f, 11.40000f, 0.00000f, -1, 4.9333350f),
        new Room("A501", false, -46.3666649f, 15.20000f, 0.00000f, -1, 4.4333350f),
        new Room("A502", false, -37.5000000f, 15.20000f, 0.00000f, -1, 4.4333350f),
        new Room("A503", false, -28.6333332f, 15.20000f, 0.00000f, -1, 4.4333350f),
        new Room("A504", false, -13.7250004f, 15.20000f, 0.00000f, 1, 4.0750000f),
        new Room("A505", false, -5.5749998f, 15.20000f, 0.00000f, 1, 4.0750000f),
        new Room("A506", false, 2.5750000f, 15.20000f, 0.00000f, 1, 4.0750000f),
        new Room("A507", true, 10.7250004f, 15.20000f, 0.00000f, 1, 4.0750000f),
        new Room("A508", false, 26.1333332f, 15.20000f, 0.00000f, -1, 4.9333350f),
        new Room("A509", false, 36.0000000f, 15.20000f, 0.00000f, -1, 4.9333350f),
        new Room("A510", false, 45.8666649f, 15.20000f, 0.00000f, -1, 4.9333350f),
        new Room("B101", false, -46.3666649f, 1.90000f, 42.00000f, 1, 4.4333350f),
        new Room("B102", false, -37.5000000f, 1.90000f, 42.00000f, 1, 4.4333350f),
        new Room("B103", true, -28.6333332f, 1.90000f, 42.00000f, 1, 4.4333350f),
        new Room("B104", false, -13.9308758f, 1.90000f, 42.00000f, 1, 4.1461250f),
        new Room("B105", false, -5.6386247f, 1.90000f, 42.00000f, 1, 4.1461250f),
        new Room("B106", false, 2.6536250f, 1.90000f, 42.00000f, 1, 4.1461250f),
        new Room("B107", true, 10.9458752f, 1.90000f, 42.00000f, 1, 4.1461250f),
        new Room("B108", false, 23.5848751f, 1.90000f, 42.00000f, 1, 4.0978750f),
        new Room("B109", false, 31.7806244f, 1.90000f, 42.00000f, 1, 4.0978750f),
        new Room("B110", false, 39.9763756f, 1.90000f, 42.00000f, 1, 4.0978750f),
        new Room("B111", false, 48.1721230f, 1.90000f, 42.00000f, 1, 4.0978750f),
        new Room("B201", false, -46.3666649f, 5.70000f, 42.00000f, 1, 4.4333350f),
        new Room("B202", false, -37.5000000f, 5.70000f, 42.00000f, 1, 4.4333350f),
        new Room("B203", true, -28.6333332f, 5.70000f, 42.00000f, 1, 4.4333350f),
        new Room("B204", false, -13.9308758f, 5.70000f, 42.00000f, 1, 4.1461250f),
        new Room("B205", false, -5.6386247f, 5.70000f, 42.00000f, 1, 4.1461250f),
        new Room("B206", false, 2.6536250f, 5.70000f, 42.00000f, 1, 4.1461250f),
        new Room("B207", true, 10.9458752f, 5.70000f, 42.00000f, 1, 4.1461250f),
        new Room("B208", false, 23.5848751f, 5.70000f, 42.00000f, 1, 4.0978750f),
        new Room("B209", false, 31.7806244f, 5.70000f, 42.00000f, 1, 4.0978750f),
        new Room("B210", false, 39.9763756f, 5.70000f, 42.00000f, 1, 4.0978750f),
        new Room("B211", false, 48.1721230f, 5.70000f, 42.00000f, 1, 4.0978750f),
        new Room("B301", false, -46.3666649f, 9.50000f, 42.00000f, 1, 4.4333350f),
        new Room("B302", false, -37.5000000f, 9.50000f, 42.00000f, 1, 4.4333350f),
        new Room("B303", true, -28.6333332f, 9.50000f, 42.00000f, 1, 4.4333350f),
        new Room("B304", false, -13.9308758f, 9.50000f, 42.00000f, 1, 4.1461250f),
        new Room("B305", false, -5.6386247f, 9.50000f, 42.00000f, 1, 4.1461250f),
        new Room("B306", false, 2.6536250f, 9.50000f, 42.00000f, 1, 4.1461250f),
        new Room("B307", true, 10.9458752f, 9.50000f, 42.00000f, 1, 4.1461250f),
        new Room("B308", false, 23.5848751f, 9.50000f, 42.00000f, 1, 4.0978750f),
        new Room("B309", false, 31.7806244f, 9.50000f, 42.00000f, 1, 4.0978750f),
        new Room("B310", false, 39.9763756f, 9.50000f, 42.00000f, 1, 4.0978750f),
        new Room("B311", false, 48.1721230f, 9.50000f, 42.00000f, 1, 4.0978750f),
        new Room("B401", false, -46.3666649f, 13.30000f, 42.00000f, 1, 4.4333350f),
        new Room("B402", false, -37.5000000f, 13.30000f, 42.00000f, 1, 4.4333350f),
        new Room("B403", true, -28.6333332f, 13.30000f, 42.00000f, 1, 4.4333350f),
        new Room("B404", false, -13.9308758f, 13.30000f, 42.00000f, 1, 4.1461250f),
        new Room("B405", false, -5.6386247f, 13.30000f, 42.00000f, 1, 4.1461250f),
        new Room("B406", false, 2.6536250f, 13.30000f, 42.00000f, 1, 4.1461250f),
        new Room("B407", true, 10.9458752f, 13.30000f, 42.00000f, 1, 4.1461250f),
        new Room("B408", false, 23.5848751f, 13.30000f, 42.00000f, 1, 4.0978750f),
        new Room("B409", false, 31.7806244f, 13.30000f, 42.00000f, 1, 4.0978750f),
        new Room("B410", false, 39.9763756f, 13.30000f, 42.00000f, 1, 4.0978750f),
        new Room("B411", false, 48.1721230f, 13.30000f, 42.00000f, 1, 4.0978750f),
        new Room("B501", false, -46.3666649f, 17.10000f, 42.00000f, 1, 4.4333350f),
        new Room("B502", false, -37.5000000f, 17.10000f, 42.00000f, 1, 4.4333350f),
        new Room("B503", true, -28.6333332f, 17.10000f, 42.00000f, 1, 4.4333350f),
        new Room("B504", false, -13.9308758f, 17.10000f, 42.00000f, 1, 4.1461250f),
        new Room("B505", false, -5.6386247f, 17.10000f, 42.00000f, 1, 4.1461250f),
        new Room("B506", false, 2.6536250f, 17.10000f, 42.00000f, 1, 4.1461250f),
        new Room("B507", true, 10.9458752f, 17.10000f, 42.00000f, 1, 4.1461250f),
        new Room("B508", false, 23.5848751f, 17.10000f, 42.00000f, 1, 4.0978750f),
        new Room("B509", false, 31.7806244f, 17.10000f, 42.00000f, 1, 4.0978750f),
        new Room("B510", false, 39.9763756f, 17.10000f, 42.00000f, 1, 4.0978750f),
        new Room("B511", false, 48.1721230f, 17.10000f, 42.00000f, 1, 4.0978750f),
    };

    struct Stop
    {
        public readonly Vector3 point;
        public readonly string segment;
        public Stop(Vector3 p, string name) { point = p; segment = name; }
    }

    sealed class Route
    {
        public readonly string id;
        public readonly string kind;
        public readonly List<Stop> stops = new List<Stop>();
        public Room room;
        public bool Stairs => kind == "stairs";
        public Route(string id, string kind) { this.id = id; this.kind = kind; }
        public void Add(Vector3 p, string name) => stops.Add(new Stop(p, name));
        public void Add(float x, float h, float z, string name) => Add(new Vector3(x, h, z), name);
    }

    static Route Inside(Room r)
    {
        var route = new Route(r.id, r.office ? "office" : "classroom") { room = r };
        void At(float u, float v, string name) => route.Add(r.At(u, v), name);
        float q = r.half, door = q - 1.13f;
        At(door - .862f, -3.945f, "gallery");
        At(door, -3.945f, "gallery");
        At(door, -1.457f, "enter");
        if (r.office)
        {
            // Enter at the open double door. At the blackboard, turn into the aisle
            // between the chair backs. Leave via the run parallel to the corridor.
            float front = q - .669f, rear = -q + 1.055f;
            At(front, -1.425f, "entry-turn");
            At(front, 1.66f, "board-end");
            At(rear, 1.66f, "central");
            At(rear, 4.783f, "rear-to-window");
            At(-2.653f, 4.783f, "water-turn");
            At(-2.416f, 5.063f, "window-turn");
            At(front, 5.063f, "window-side");
            At(front, -1.67f, "board-return");
            At(rear, -1.67f, "door-side");
            At(rear, 1.66f, "rear-to-center");
            At(front, 1.66f, "central-return");
            At(front, -1.425f, "board-exit");
            At(door, -1.457f, "exit-turn");
        }
        else if (r.Turned)
        {
            // The open door now enters at the back of the room. Cross to the east
            // on the gallery-side aisle and pass between the lectern and display.
            // Return on the window-side aisle and cross the full rear of the room.
            void Furn(float u, float v, string name) => route.Add(r.FurnitureAt(u, v), name);
            float back = -q + .992f;
            Furn(back, 4.656f, "rear-entry");
            Furn(back, 3.196f, "gallery-turn");
            Furn(q - 2.56f, 3.196f, "gallery-aisle");
            Furn(q - 1.967f, 3.395f, "cart-to-lectern");
            Furn(q - .94f, 3.395f, "lectern-corner");
            Furn(q - .94f, 4.65f, "front-door-side");
            Furn(q - .755f, 4.395f, "east-board-turn");
            Furn(q - .755f, -1.281f, "east-board-passage");
            Furn(q - .94f, -1.322f, "front-window-turn");
            Furn(q - .94f, .237f, "front-window-side");
            Furn(back, .237f, "window-aisle");
            Furn(back, -1.62f, "rear-window-side");
            Furn(back, 4.656f, "rear-cross");
            At(door, -1.457f, "door-turn");
        }
        else
        {
            // The two tracks are centered in the openings next to the book trolleys.
            // Shift toward the window only after clearing the trolley by the fourth
            // desk from the back; the lectern projects into the unshifted line.
            const float near = .149f, far = 3.196f;
            float back = -q + .992f;
            At(q - .94f, -1.322f, "front-turn");
            At(q - .94f, near, "front-door-side");
            At(back, near, "door-aisle");
            At(back, -1.62f, "rear-door-side");
            At(back, 4.656f, "rear-cross");
            At(back, far, "rear-turn");
            At(q - 2.56f, far, "window-aisle");
            At(q - 1.967f, 3.395f, "cart-to-lectern");
            At(q - .94f, 3.395f, "lectern-corner");
            At(q - .94f, 4.65f, "front-window-side");
            At(q - .755f, 4.395f, "board-turn");
            At(q - .755f, -1.281f, "board-passage");
            At(door, -1.457f, "door-turn");
        }
        At(door, -3.945f, "exit");
        At(door - .862f, -3.945f, "gallery-return");
        return route;
    }

    static Route WestTower()
    {
        var route = new Route("B-West-1to5", "stairs");
        const float east = -58.98f, west = -61.86f;
        const float main = -58.206f, turn = -62.634f;
        const float south = 42.97675f, north = 45.95925f;
        route.Add(-57.241f, 1.90f, 38.24f, "B1");
        for (int i = 0; i < 4; ++i)
        {
            float h = 1.9f + 3.8f * i;
            string floor = "B" + (i + 1);
            route.Add(main, h, 38.24f, floor + "-link");
            route.Add(main, h, south, floor + "-approach");
            route.Add(east, h + .083f, south, floor + "-foot");
            route.Add(west, h + 1.90f, south, floor + "-west");
            route.Add(turn, h + 1.90f, south, floor + "-turn");
            route.Add(turn, h + 1.90f, north, floor + "-cross");
            route.Add(west, h + 1.983f, north, floor + "-second");
            route.Add(east, h + 3.80f, north, floor + "-east");
            route.Add(main, h + 3.80f, north, floor + "-top");
            route.Add(main, h + 3.80f, 38.24f, floor + "-out");
            route.Add(-57.241f, h + 3.80f, 38.24f, "B" + (i + 2));
        }
        return route;
    }

    static Route WestA(string name, float center)
    {
        var route = new Route(name, "stairs");
        float left = center - .96f, right = center + .96f;
        route.Add(center, 0, 3.82f, "A1");
        for (int i = 0; i < 4; ++i)
        {
            float h = 3.8f * i;
            string floor = "A" + (i + 1);
            route.Add(left, h, 3.82f, floor + "-link");
            route.Add(left, h, 5.16f, floor + "-approach");
            route.Add(left, h, 5.60f, floor + "-foot");
            route.Add(left, h + 1.90f, 8.68f, floor + "-north");
            route.Add(left, h + 1.90f, 9.86f, floor + "-landing");
            route.Add(right, h + 1.90f, 9.86f, floor + "-turn");
            route.Add(right, h + 1.90f, 8.68f, floor + "-second");
            route.Add(right, h + 3.8f, 5.60f, floor + "-south");
            route.Add(right, h + 3.8f, 5.16f, floor + "-top");
            route.Add(right, h + 3.8f, 3.82f, floor + "-out");
        }
        return route;
    }

    // Test the actual capsule, including the raised stall kerbs. Values in Unity axes.
    static Route WingWalk(string id, string kind, bool roundTrip, params float[] xyz)
    {
        var r = new Route(id, kind);
        for (int k = 0; k < xyz.Length; k += 3)
            r.Add(xyz[k], xyz[k+1], xyz[k+2], "toward-" + k/3);
        if (roundTrip)
            for (int k = xyz.Length - 6; k >= 0; k -= 3)
                r.Add(xyz[k], xyz[k+1], xyz[k+2], "return-" + k/3);
        return r;
    }

    static IEnumerable<Route> Wings1710()
    {
        yield return WingWalk("AE1F-wash","bath",true, 51.777f,0.009f,4.015f, 51.777f,0.009f,-3.273f, 52.38f,0.022f,-3.273f, 53.287f,0.022f,-3.273f, 54.02f,0.022f,-3.273f, 55.928f,0.022f,-3.273f);
        yield return WingWalk("AE1F-stall","stairs",true, 51.777f,0.009f,4.015f, 51.777f,0.009f,-3.273f, 52.38f,0.022f,-3.273f, 53.287f,0.022f,-3.273f, 53.287f,0.022f,-2.82f, 53.287f,0.158f,-2.671f, 53.287f,0.158f,-2.527f, 53.287f,0.32f,-2.426f, 53.287f,0.32f,-2.037f);
        yield return WingWalk("AE1M-wash","bath",true, 51.777f,0.009f,4.015f, 51.777f,0.009f,0.657f, 52.38f,0.022f,0.657f, 53.287f,0.022f,0.657f, 54.02f,0.022f,0.657f, 55.928f,0.022f,0.657f);
        yield return WingWalk("AE1M-stall","stairs",true, 51.777f,0.009f,4.015f, 51.777f,0.009f,0.657f, 52.38f,0.022f,0.657f, 53.287f,0.022f,0.657f, 53.287f,0.022f,1.045f, 53.287f,0.158f,1.194f, 53.287f,0.158f,1.338f, 53.287f,0.32f,1.439f, 53.287f,0.32f,1.893f);
        yield return WingWalk("AE2F-wash","bath",true, 51.777f,3.809f,4.015f, 51.777f,3.809f,-3.273f, 52.38f,3.822f,-3.273f, 53.287f,3.822f,-3.273f, 54.02f,3.822f,-3.273f, 55.928f,3.822f,-3.273f);
        yield return WingWalk("AE2F-stall","stairs",true, 51.777f,3.809f,4.015f, 51.777f,3.809f,-3.273f, 52.38f,3.822f,-3.273f, 53.287f,3.822f,-3.273f, 53.287f,3.822f,-2.82f, 53.287f,3.958f,-2.671f, 53.287f,3.958f,-2.527f, 53.287f,4.12f,-2.426f, 53.287f,4.12f,-2.037f);
        yield return WingWalk("AE2M-wash","bath",true, 51.777f,3.809f,4.015f, 51.777f,3.809f,0.657f, 52.38f,3.822f,0.657f, 53.287f,3.822f,0.657f, 54.02f,3.822f,0.657f, 55.928f,3.822f,0.657f);
        yield return WingWalk("AE2M-stall","stairs",true, 51.777f,3.809f,4.015f, 51.777f,3.809f,0.657f, 52.38f,3.822f,0.657f, 53.287f,3.822f,0.657f, 53.287f,3.822f,1.045f, 53.287f,3.958f,1.194f, 53.287f,3.958f,1.338f, 53.287f,4.12f,1.439f, 53.287f,4.12f,1.893f);
        yield return WingWalk("AE3F-wash","bath",true, 51.777f,7.609f,4.015f, 51.777f,7.609f,-3.273f, 52.38f,7.622f,-3.273f, 53.287f,7.622f,-3.273f, 54.02f,7.622f,-3.273f, 55.928f,7.622f,-3.273f);
        yield return WingWalk("AE3F-stall","stairs",true, 51.777f,7.609f,4.015f, 51.777f,7.609f,-3.273f, 52.38f,7.622f,-3.273f, 53.287f,7.622f,-3.273f, 53.287f,7.622f,-2.82f, 53.287f,7.758f,-2.671f, 53.287f,7.758f,-2.527f, 53.287f,7.92f,-2.426f, 53.287f,7.92f,-2.037f);
        yield return WingWalk("AE3M-wash","bath",true, 51.777f,7.609f,4.015f, 51.777f,7.609f,0.657f, 52.38f,7.622f,0.657f, 53.287f,7.622f,0.657f, 54.02f,7.622f,0.657f, 55.928f,7.622f,0.657f);
        yield return WingWalk("AE3M-stall","stairs",true, 51.777f,7.609f,4.015f, 51.777f,7.609f,0.657f, 52.38f,7.622f,0.657f, 53.287f,7.622f,0.657f, 53.287f,7.622f,1.045f, 53.287f,7.758f,1.194f, 53.287f,7.758f,1.338f, 53.287f,7.92f,1.439f, 53.287f,7.92f,1.893f);
        yield return WingWalk("AE4F-wash","bath",true, 51.777f,11.409f,4.015f, 51.777f,11.409f,-3.273f, 52.38f,11.422f,-3.273f, 53.287f,11.422f,-3.273f, 54.02f,11.422f,-3.273f, 55.928f,11.422f,-3.273f);
        yield return WingWalk("AE4F-stall","stairs",true, 51.777f,11.409f,4.015f, 51.777f,11.409f,-3.273f, 52.38f,11.422f,-3.273f, 53.287f,11.422f,-3.273f, 53.287f,11.422f,-2.82f, 53.287f,11.558f,-2.671f, 53.287f,11.558f,-2.527f, 53.287f,11.72f,-2.426f, 53.287f,11.72f,-2.037f);
        yield return WingWalk("AE4M-wash","bath",true, 51.777f,11.409f,4.015f, 51.777f,11.409f,0.657f, 52.38f,11.422f,0.657f, 53.287f,11.422f,0.657f, 54.02f,11.422f,0.657f, 55.928f,11.422f,0.657f);
        yield return WingWalk("AE4M-stall","stairs",true, 51.777f,11.409f,4.015f, 51.777f,11.409f,0.657f, 52.38f,11.422f,0.657f, 53.287f,11.422f,0.657f, 53.287f,11.422f,1.045f, 53.287f,11.558f,1.194f, 53.287f,11.558f,1.338f, 53.287f,11.72f,1.439f, 53.287f,11.72f,1.893f);
        yield return WingWalk("AE5F-wash","bath",true, 51.777f,15.209f,4.015f, 51.777f,15.209f,-3.273f, 52.38f,15.222f,-3.273f, 53.287f,15.222f,-3.273f, 54.02f,15.222f,-3.273f, 55.928f,15.222f,-3.273f);
        yield return WingWalk("AE5F-stall","stairs",true, 51.777f,15.209f,4.015f, 51.777f,15.209f,-3.273f, 52.38f,15.222f,-3.273f, 53.287f,15.222f,-3.273f, 53.287f,15.222f,-2.82f, 53.287f,15.358f,-2.671f, 53.287f,15.358f,-2.527f, 53.287f,15.52f,-2.426f, 53.287f,15.52f,-2.037f);
        yield return WingWalk("AE5M-wash","bath",true, 51.777f,15.209f,4.015f, 51.777f,15.209f,0.657f, 52.38f,15.222f,0.657f, 53.287f,15.222f,0.657f, 54.02f,15.222f,0.657f, 55.928f,15.222f,0.657f);
        yield return WingWalk("AE5M-stall","stairs",true, 51.777f,15.209f,4.015f, 51.777f,15.209f,0.657f, 52.38f,15.222f,0.657f, 53.287f,15.222f,0.657f, 53.287f,15.222f,1.045f, 53.287f,15.358f,1.194f, 53.287f,15.358f,1.338f, 53.287f,15.52f,1.439f, 53.287f,15.52f,1.893f);
        yield return WingWalk("AW1F-wash","bath",true, -51.777f,0.009f,4.015f, -51.777f,0.009f,-3.515f, -52.38f,0.022f,-3.515f, -53.287f,0.022f,-3.515f, -54.02f,0.022f,-3.515f, -55.928f,0.022f,-3.515f);
        yield return WingWalk("AW1F-stall","stairs",true, -51.777f,0.009f,4.015f, -51.777f,0.009f,-3.515f, -52.38f,0.022f,-3.515f, -53.287f,0.022f,-3.515f, -53.287f,0.022f,-3.968f, -53.287f,0.158f,-4.117f, -53.287f,0.158f,-4.261f, -53.287f,0.32f,-4.362f, -53.287f,0.32f,-4.751f);
        yield return WingWalk("AW1M-wash","bath",true, -51.777f,0.009f,4.015f, -51.777f,0.009f,0.415f, -52.38f,0.022f,0.415f, -53.287f,0.022f,0.415f, -54.02f,0.022f,0.415f, -55.928f,0.022f,0.415f);
        yield return WingWalk("AW1M-stall","stairs",true, -51.777f,0.009f,4.015f, -51.777f,0.009f,0.415f, -52.38f,0.022f,0.415f, -53.287f,0.022f,0.415f, -53.287f,0.022f,0.027f, -53.287f,0.158f,-0.122f, -53.287f,0.158f,-0.266f, -53.287f,0.32f,-0.367f, -53.287f,0.32f,-0.821f);
        yield return WingWalk("AW2F-wash","bath",true, -51.777f,3.809f,4.015f, -51.777f,3.809f,-3.515f, -52.38f,3.822f,-3.515f, -53.287f,3.822f,-3.515f, -54.02f,3.822f,-3.515f, -55.928f,3.822f,-3.515f);
        yield return WingWalk("AW2F-stall","stairs",true, -51.777f,3.809f,4.015f, -51.777f,3.809f,-3.515f, -52.38f,3.822f,-3.515f, -53.287f,3.822f,-3.515f, -53.287f,3.822f,-3.968f, -53.287f,3.958f,-4.117f, -53.287f,3.958f,-4.261f, -53.287f,4.12f,-4.362f, -53.287f,4.12f,-4.751f);
        yield return WingWalk("AW2M-wash","bath",true, -51.777f,3.809f,4.015f, -51.777f,3.809f,0.415f, -52.38f,3.822f,0.415f, -53.287f,3.822f,0.415f, -54.02f,3.822f,0.415f, -55.928f,3.822f,0.415f);
        yield return WingWalk("AW2M-stall","stairs",true, -51.777f,3.809f,4.015f, -51.777f,3.809f,0.415f, -52.38f,3.822f,0.415f, -53.287f,3.822f,0.415f, -53.287f,3.822f,0.027f, -53.287f,3.958f,-0.122f, -53.287f,3.958f,-0.266f, -53.287f,4.12f,-0.367f, -53.287f,4.12f,-0.821f);
        yield return WingWalk("AW3F-wash","bath",true, -51.777f,7.609f,4.015f, -51.777f,7.609f,-3.515f, -52.38f,7.622f,-3.515f, -53.287f,7.622f,-3.515f, -54.02f,7.622f,-3.515f, -55.928f,7.622f,-3.515f);
        yield return WingWalk("AW3F-stall","stairs",true, -51.777f,7.609f,4.015f, -51.777f,7.609f,-3.515f, -52.38f,7.622f,-3.515f, -53.287f,7.622f,-3.515f, -53.287f,7.622f,-3.968f, -53.287f,7.758f,-4.117f, -53.287f,7.758f,-4.261f, -53.287f,7.92f,-4.362f, -53.287f,7.92f,-4.751f);
        yield return WingWalk("AW3M-wash","bath",true, -51.777f,7.609f,4.015f, -51.777f,7.609f,0.415f, -52.38f,7.622f,0.415f, -53.287f,7.622f,0.415f, -54.02f,7.622f,0.415f, -55.928f,7.622f,0.415f);
        yield return WingWalk("AW3M-stall","stairs",true, -51.777f,7.609f,4.015f, -51.777f,7.609f,0.415f, -52.38f,7.622f,0.415f, -53.287f,7.622f,0.415f, -53.287f,7.622f,0.027f, -53.287f,7.758f,-0.122f, -53.287f,7.758f,-0.266f, -53.287f,7.92f,-0.367f, -53.287f,7.92f,-0.821f);
        yield return WingWalk("AW4F-wash","bath",true, -51.777f,11.409f,4.015f, -51.777f,11.409f,-3.515f, -52.38f,11.422f,-3.515f, -53.287f,11.422f,-3.515f, -54.02f,11.422f,-3.515f, -55.928f,11.422f,-3.515f);
        yield return WingWalk("AW4F-stall","stairs",true, -51.777f,11.409f,4.015f, -51.777f,11.409f,-3.515f, -52.38f,11.422f,-3.515f, -53.287f,11.422f,-3.515f, -53.287f,11.422f,-3.968f, -53.287f,11.558f,-4.117f, -53.287f,11.558f,-4.261f, -53.287f,11.72f,-4.362f, -53.287f,11.72f,-4.751f);
        yield return WingWalk("AW4M-wash","bath",true, -51.777f,11.409f,4.015f, -51.777f,11.409f,0.415f, -52.38f,11.422f,0.415f, -53.287f,11.422f,0.415f, -54.02f,11.422f,0.415f, -55.928f,11.422f,0.415f);
        yield return WingWalk("AW4M-stall","stairs",true, -51.777f,11.409f,4.015f, -51.777f,11.409f,0.415f, -52.38f,11.422f,0.415f, -53.287f,11.422f,0.415f, -53.287f,11.422f,0.027f, -53.287f,11.558f,-0.122f, -53.287f,11.558f,-0.266f, -53.287f,11.72f,-0.367f, -53.287f,11.72f,-0.821f);
        yield return WingWalk("AW5F-wash","bath",true, -51.777f,15.209f,4.015f, -51.777f,15.209f,-3.515f, -52.38f,15.222f,-3.515f, -53.287f,15.222f,-3.515f, -54.02f,15.222f,-3.515f, -55.928f,15.222f,-3.515f);
        yield return WingWalk("AW5F-stall","stairs",true, -51.777f,15.209f,4.015f, -51.777f,15.209f,-3.515f, -52.38f,15.222f,-3.515f, -53.287f,15.222f,-3.515f, -53.287f,15.222f,-3.968f, -53.287f,15.358f,-4.117f, -53.287f,15.358f,-4.261f, -53.287f,15.52f,-4.362f, -53.287f,15.52f,-4.751f);
        yield return WingWalk("AW5M-wash","bath",true, -51.777f,15.209f,4.015f, -51.777f,15.209f,0.415f, -52.38f,15.222f,0.415f, -53.287f,15.222f,0.415f, -54.02f,15.222f,0.415f, -55.928f,15.222f,0.415f);
        yield return WingWalk("AW5M-stall","stairs",true, -51.777f,15.209f,4.015f, -51.777f,15.209f,0.415f, -52.38f,15.222f,0.415f, -53.287f,15.222f,0.415f, -53.287f,15.222f,0.027f, -53.287f,15.358f,-0.122f, -53.287f,15.358f,-0.266f, -53.287f,15.52f,-0.367f, -53.287f,15.52f,-0.821f);
        yield return WingWalk("BE1F-wash","bath",true, 53.137f,1.909f,38.175f, 53.137f,1.909f,45.307f, 53.74f,1.922f,45.307f, 54.689f,1.922f,45.307f, 55.38f,1.922f,45.307f, 56.708f,1.922f,45.307f);
        yield return WingWalk("BE1F-stall","stairs",true, 53.137f,1.909f,38.175f, 53.137f,1.909f,45.307f, 53.74f,1.922f,45.307f, 54.689f,1.922f,45.307f, 54.689f,1.922f,45.76f, 54.689f,2.058f,45.909f, 54.689f,2.058f,46.053f, 54.689f,2.22f,46.154f, 54.689f,2.22f,46.543f);
        yield return WingWalk("BE1M-wash","bath",true, 53.137f,1.909f,38.175f, 53.137f,1.909f,41.377f, 53.74f,1.922f,41.377f, 54.689f,1.922f,41.377f, 55.38f,1.922f,41.377f, 56.708f,1.922f,41.377f);
        yield return WingWalk("BE1M-stall","stairs",true, 53.137f,1.909f,38.175f, 53.137f,1.909f,41.377f, 53.74f,1.922f,41.377f, 54.689f,1.922f,41.377f, 54.689f,1.922f,41.765f, 54.689f,2.058f,41.914f, 54.689f,2.058f,42.058f, 54.689f,2.22f,42.159f, 54.689f,2.22f,42.613f);
        yield return WingWalk("BE2F-wash","bath",true, 53.137f,5.709f,38.175f, 53.137f,5.709f,45.307f, 53.74f,5.722f,45.307f, 54.689f,5.722f,45.307f, 55.38f,5.722f,45.307f, 56.708f,5.722f,45.307f);
        yield return WingWalk("BE2F-stall","stairs",true, 53.137f,5.709f,38.175f, 53.137f,5.709f,45.307f, 53.74f,5.722f,45.307f, 54.689f,5.722f,45.307f, 54.689f,5.722f,45.76f, 54.689f,5.858f,45.909f, 54.689f,5.858f,46.053f, 54.689f,6.02f,46.154f, 54.689f,6.02f,46.543f);
        yield return WingWalk("BE2M-wash","bath",true, 53.137f,5.709f,38.175f, 53.137f,5.709f,41.377f, 53.74f,5.722f,41.377f, 54.689f,5.722f,41.377f, 55.38f,5.722f,41.377f, 56.708f,5.722f,41.377f);
        yield return WingWalk("BE2M-stall","stairs",true, 53.137f,5.709f,38.175f, 53.137f,5.709f,41.377f, 53.74f,5.722f,41.377f, 54.689f,5.722f,41.377f, 54.689f,5.722f,41.765f, 54.689f,5.858f,41.914f, 54.689f,5.858f,42.058f, 54.689f,6.02f,42.159f, 54.689f,6.02f,42.613f);
        yield return WingWalk("BE3F-wash","bath",true, 53.137f,9.509f,38.175f, 53.137f,9.509f,45.307f, 53.74f,9.522f,45.307f, 54.689f,9.522f,45.307f, 55.38f,9.522f,45.307f, 56.708f,9.522f,45.307f);
        yield return WingWalk("BE3F-stall","stairs",true, 53.137f,9.509f,38.175f, 53.137f,9.509f,45.307f, 53.74f,9.522f,45.307f, 54.689f,9.522f,45.307f, 54.689f,9.522f,45.76f, 54.689f,9.658f,45.909f, 54.689f,9.658f,46.053f, 54.689f,9.82f,46.154f, 54.689f,9.82f,46.543f);
        yield return WingWalk("BE3M-wash","bath",true, 53.137f,9.509f,38.175f, 53.137f,9.509f,41.377f, 53.74f,9.522f,41.377f, 54.689f,9.522f,41.377f, 55.38f,9.522f,41.377f, 56.708f,9.522f,41.377f);
        yield return WingWalk("BE3M-stall","stairs",true, 53.137f,9.509f,38.175f, 53.137f,9.509f,41.377f, 53.74f,9.522f,41.377f, 54.689f,9.522f,41.377f, 54.689f,9.522f,41.765f, 54.689f,9.658f,41.914f, 54.689f,9.658f,42.058f, 54.689f,9.82f,42.159f, 54.689f,9.82f,42.613f);
        yield return WingWalk("BE4F-wash","bath",true, 53.137f,13.309f,38.175f, 53.137f,13.309f,45.307f, 53.74f,13.322f,45.307f, 54.689f,13.322f,45.307f, 55.38f,13.322f,45.307f, 56.708f,13.322f,45.307f);
        yield return WingWalk("BE4F-stall","stairs",true, 53.137f,13.309f,38.175f, 53.137f,13.309f,45.307f, 53.74f,13.322f,45.307f, 54.689f,13.322f,45.307f, 54.689f,13.322f,45.76f, 54.689f,13.458f,45.909f, 54.689f,13.458f,46.053f, 54.689f,13.62f,46.154f, 54.689f,13.62f,46.543f);
        yield return WingWalk("BE4M-wash","bath",true, 53.137f,13.309f,38.175f, 53.137f,13.309f,41.377f, 53.74f,13.322f,41.377f, 54.689f,13.322f,41.377f, 55.38f,13.322f,41.377f, 56.708f,13.322f,41.377f);
        yield return WingWalk("BE4M-stall","stairs",true, 53.137f,13.309f,38.175f, 53.137f,13.309f,41.377f, 53.74f,13.322f,41.377f, 54.689f,13.322f,41.377f, 54.689f,13.322f,41.765f, 54.689f,13.458f,41.914f, 54.689f,13.458f,42.058f, 54.689f,13.62f,42.159f, 54.689f,13.62f,42.613f);
        yield return WingWalk("BE5F-wash","bath",true, 53.137f,17.109f,38.175f, 53.137f,17.109f,45.307f, 53.74f,17.122f,45.307f, 54.689f,17.122f,45.307f, 55.38f,17.122f,45.307f, 56.708f,17.122f,45.307f);
        yield return WingWalk("BE5F-stall","stairs",true, 53.137f,17.109f,38.175f, 53.137f,17.109f,45.307f, 53.74f,17.122f,45.307f, 54.689f,17.122f,45.307f, 54.689f,17.122f,45.76f, 54.689f,17.258f,45.909f, 54.689f,17.258f,46.053f, 54.689f,17.42f,46.154f, 54.689f,17.42f,46.543f);
        yield return WingWalk("BE5M-wash","bath",true, 53.137f,17.109f,38.175f, 53.137f,17.109f,41.377f, 53.74f,17.122f,41.377f, 54.689f,17.122f,41.377f, 55.38f,17.122f,41.377f, 56.708f,17.122f,41.377f);
        yield return WingWalk("BE5M-stall","stairs",true, 53.137f,17.109f,38.175f, 53.137f,17.109f,41.377f, 53.74f,17.122f,41.377f, 54.689f,17.122f,41.377f, 54.689f,17.122f,41.765f, 54.689f,17.258f,41.914f, 54.689f,17.258f,42.058f, 54.689f,17.42f,42.159f, 54.689f,17.42f,42.613f);
        yield return WingWalk("BW1F-wash","bath",true, -51.777f,1.909f,38.175f, -51.777f,1.909f,45.307f, -52.38f,1.922f,45.307f, -53.287f,1.922f,45.307f, -54.02f,1.922f,45.307f, -55.928f,1.922f,45.307f);
        yield return WingWalk("BW1F-stall","stairs",true, -51.777f,1.909f,38.175f, -51.777f,1.909f,45.307f, -52.38f,1.922f,45.307f, -53.287f,1.922f,45.307f, -53.287f,1.922f,44.854f, -53.287f,2.058f,44.705f, -53.287f,2.058f,44.561f, -53.287f,2.22f,44.46f, -53.287f,2.22f,44.071f);
        yield return WingWalk("BW1M-wash","bath",true, -51.777f,1.909f,38.175f, -51.777f,1.909f,41.377f, -52.38f,1.922f,41.377f, -53.287f,1.922f,41.377f, -54.02f,1.922f,41.377f, -55.928f,1.922f,41.377f);
        yield return WingWalk("BW1M-stall","stairs",true, -51.777f,1.909f,38.175f, -51.777f,1.909f,41.377f, -52.38f,1.922f,41.377f, -53.287f,1.922f,41.377f, -53.287f,1.922f,40.989f, -53.287f,2.058f,40.84f, -53.287f,2.058f,40.696f, -53.287f,2.22f,40.595f, -53.287f,2.22f,40.141f);
        yield return WingWalk("BW2F-wash","bath",true, -51.777f,5.709f,38.175f, -51.777f,5.709f,45.307f, -52.38f,5.722f,45.307f, -53.287f,5.722f,45.307f, -54.02f,5.722f,45.307f, -55.928f,5.722f,45.307f);
        yield return WingWalk("BW2F-stall","stairs",true, -51.777f,5.709f,38.175f, -51.777f,5.709f,45.307f, -52.38f,5.722f,45.307f, -53.287f,5.722f,45.307f, -53.287f,5.722f,44.854f, -53.287f,5.858f,44.705f, -53.287f,5.858f,44.561f, -53.287f,6.02f,44.46f, -53.287f,6.02f,44.071f);
        yield return WingWalk("BW2M-wash","bath",true, -51.777f,5.709f,38.175f, -51.777f,5.709f,41.377f, -52.38f,5.722f,41.377f, -53.287f,5.722f,41.377f, -54.02f,5.722f,41.377f, -55.928f,5.722f,41.377f);
        yield return WingWalk("BW2M-stall","stairs",true, -51.777f,5.709f,38.175f, -51.777f,5.709f,41.377f, -52.38f,5.722f,41.377f, -53.287f,5.722f,41.377f, -53.287f,5.722f,40.989f, -53.287f,5.858f,40.84f, -53.287f,5.858f,40.696f, -53.287f,6.02f,40.595f, -53.287f,6.02f,40.141f);
        yield return WingWalk("BW3F-wash","bath",true, -51.777f,9.509f,38.175f, -51.777f,9.509f,45.307f, -52.38f,9.522f,45.307f, -53.287f,9.522f,45.307f, -54.02f,9.522f,45.307f, -55.928f,9.522f,45.307f);
        yield return WingWalk("BW3F-stall","stairs",true, -51.777f,9.509f,38.175f, -51.777f,9.509f,45.307f, -52.38f,9.522f,45.307f, -53.287f,9.522f,45.307f, -53.287f,9.522f,44.854f, -53.287f,9.658f,44.705f, -53.287f,9.658f,44.561f, -53.287f,9.82f,44.46f, -53.287f,9.82f,44.071f);
        yield return WingWalk("BW3M-wash","bath",true, -51.777f,9.509f,38.175f, -51.777f,9.509f,41.377f, -52.38f,9.522f,41.377f, -53.287f,9.522f,41.377f, -54.02f,9.522f,41.377f, -55.928f,9.522f,41.377f);
        yield return WingWalk("BW3M-stall","stairs",true, -51.777f,9.509f,38.175f, -51.777f,9.509f,41.377f, -52.38f,9.522f,41.377f, -53.287f,9.522f,41.377f, -53.287f,9.522f,40.989f, -53.287f,9.658f,40.84f, -53.287f,9.658f,40.696f, -53.287f,9.82f,40.595f, -53.287f,9.82f,40.141f);
        yield return WingWalk("BW4F-wash","bath",true, -51.777f,13.309f,38.175f, -51.777f,13.309f,45.307f, -52.38f,13.322f,45.307f, -53.287f,13.322f,45.307f, -54.02f,13.322f,45.307f, -55.928f,13.322f,45.307f);
        yield return WingWalk("BW4F-stall","stairs",true, -51.777f,13.309f,38.175f, -51.777f,13.309f,45.307f, -52.38f,13.322f,45.307f, -53.287f,13.322f,45.307f, -53.287f,13.322f,44.854f, -53.287f,13.458f,44.705f, -53.287f,13.458f,44.561f, -53.287f,13.62f,44.46f, -53.287f,13.62f,44.071f);
        yield return WingWalk("BW4M-wash","bath",true, -51.777f,13.309f,38.175f, -51.777f,13.309f,41.377f, -52.38f,13.322f,41.377f, -53.287f,13.322f,41.377f, -54.02f,13.322f,41.377f, -55.928f,13.322f,41.377f);
        yield return WingWalk("BW4M-stall","stairs",true, -51.777f,13.309f,38.175f, -51.777f,13.309f,41.377f, -52.38f,13.322f,41.377f, -53.287f,13.322f,41.377f, -53.287f,13.322f,40.989f, -53.287f,13.458f,40.84f, -53.287f,13.458f,40.696f, -53.287f,13.62f,40.595f, -53.287f,13.62f,40.141f);
        yield return WingWalk("BW5F-wash","bath",true, -51.777f,17.109f,38.175f, -51.777f,17.109f,45.307f, -52.38f,17.122f,45.307f, -53.287f,17.122f,45.307f, -54.02f,17.122f,45.307f, -55.928f,17.122f,45.307f);
        yield return WingWalk("BW5F-stall","stairs",true, -51.777f,17.109f,38.175f, -51.777f,17.109f,45.307f, -52.38f,17.122f,45.307f, -53.287f,17.122f,45.307f, -53.287f,17.122f,44.854f, -53.287f,17.258f,44.705f, -53.287f,17.258f,44.561f, -53.287f,17.42f,44.46f, -53.287f,17.42f,44.071f);
        yield return WingWalk("BW5M-wash","bath",true, -51.777f,17.109f,38.175f, -51.777f,17.109f,41.377f, -52.38f,17.122f,41.377f, -53.287f,17.122f,41.377f, -54.02f,17.122f,41.377f, -55.928f,17.122f,41.377f);
        yield return WingWalk("BW5M-stall","stairs",true, -51.777f,17.109f,38.175f, -51.777f,17.109f,41.377f, -52.38f,17.122f,41.377f, -53.287f,17.122f,41.377f, -53.287f,17.122f,40.989f, -53.287f,17.258f,40.84f, -53.287f,17.258f,40.696f, -53.287f,17.42f,40.595f, -53.287f,17.42f,40.141f);
        yield return WingWalk("AE-1to5","stairs",false, 51.717f,0f,3.25f, 54.18f,0f,3.25f, 54.18f,0f,3.984f, 54.18f,1.9f,7.1f, 54.18f,1.9f,7.705f, 56.1f,1.9f,7.705f, 56.1f,1.9f,7.116f, 56.1f,3.8f,4f, 56.1f,3.8f,3.25f, 51.717f,3.8f,3.25f, 54.18f,3.8f,3.25f, 54.18f,3.8f,3.984f, 54.18f,5.7f,7.1f, 54.18f,5.7f,7.705f, 56.1f,5.7f,7.705f, 56.1f,5.7f,7.116f, 56.1f,7.6f,4f, 56.1f,7.6f,3.25f, 51.717f,7.6f,3.25f, 54.18f,7.6f,3.25f, 54.18f,7.6f,3.984f, 54.18f,9.5f,7.1f, 54.18f,9.5f,7.705f, 56.1f,9.5f,7.705f, 56.1f,9.5f,7.116f, 56.1f,11.4f,4f, 56.1f,11.4f,3.25f, 51.717f,11.4f,3.25f, 54.18f,11.4f,3.25f, 54.18f,11.4f,3.984f, 54.18f,13.3f,7.1f, 54.18f,13.3f,7.705f, 56.1f,13.3f,7.705f, 56.1f,13.3f,7.116f, 56.1f,15.2f,4f, 56.1f,15.2f,3.25f, 51.717f,15.2f,3.25f);
        yield return WingWalk("AE-5to1","stairs",false, 51.717f,15.2f,3.25f, 56.1f,15.2f,3.25f, 56.1f,15.2f,4f, 56.1f,13.3f,7.116f, 56.1f,13.3f,7.705f, 54.18f,13.3f,7.705f, 54.18f,13.3f,7.1f, 54.18f,11.4f,3.984f, 54.18f,11.4f,3.25f, 51.717f,11.4f,3.25f, 56.1f,11.4f,3.25f, 56.1f,11.4f,4f, 56.1f,9.5f,7.116f, 56.1f,9.5f,7.705f, 54.18f,9.5f,7.705f, 54.18f,9.5f,7.1f, 54.18f,7.6f,3.984f, 54.18f,7.6f,3.25f, 51.717f,7.6f,3.25f, 56.1f,7.6f,3.25f, 56.1f,7.6f,4f, 56.1f,5.7f,7.116f, 56.1f,5.7f,7.705f, 54.18f,5.7f,7.705f, 54.18f,5.7f,7.1f, 54.18f,3.8f,3.984f, 54.18f,3.8f,3.25f, 51.717f,3.8f,3.25f, 56.1f,3.8f,3.25f, 56.1f,3.8f,4f, 56.1f,1.9f,7.116f, 56.1f,1.9f,7.705f, 54.18f,1.9f,7.705f, 54.18f,1.9f,7.1f, 54.18f,0f,3.984f, 54.18f,0f,3.25f, 51.717f,0f,3.25f);
        yield return WingWalk("BE-1to5","stairs",false, 53.15f,1.9f,38.139f, 58.383f,1.9f,38.139f, 58.383f,1.9f,46.095f, 58.974f,1.9f,46.095f, 62.09f,3.8f,46.095f, 62.651f,3.8f,46.095f, 62.651f,3.8f,43.77f, 62.106f,3.8f,43.77f, 58.99f,5.7f,43.77f, 58.383f,5.7f,43.77f, 58.383f,5.7f,38.139f, 53.15f,5.7f,38.139f, 58.383f,5.7f,38.139f, 58.383f,5.7f,46.095f, 58.974f,5.7f,46.095f, 62.09f,7.6f,46.095f, 62.651f,7.6f,46.095f, 62.651f,7.6f,43.77f, 62.106f,7.6f,43.77f, 58.99f,9.5f,43.77f, 58.383f,9.5f,43.77f, 58.383f,9.5f,38.139f, 53.15f,9.5f,38.139f, 58.383f,9.5f,38.139f, 58.383f,9.5f,46.095f, 58.974f,9.5f,46.095f, 62.09f,11.4f,46.095f, 62.651f,11.4f,46.095f, 62.651f,11.4f,43.77f, 62.106f,11.4f,43.77f, 58.99f,13.3f,43.77f, 58.383f,13.3f,43.77f, 58.383f,13.3f,38.139f, 53.15f,13.3f,38.139f, 58.383f,13.3f,38.139f, 58.383f,13.3f,46.095f, 58.974f,13.3f,46.095f, 62.09f,15.2f,46.095f, 62.651f,15.2f,46.095f, 62.651f,15.2f,43.77f, 62.106f,15.2f,43.77f, 58.99f,17.1f,43.77f, 58.383f,17.1f,43.77f, 58.383f,17.1f,38.139f, 53.15f,17.1f,38.139f);
        yield return WingWalk("BE-5to1","stairs",false, 53.15f,17.1f,38.139f, 58.383f,17.1f,38.139f, 58.383f,17.1f,43.77f, 58.99f,17.1f,43.77f, 62.106f,15.2f,43.77f, 62.651f,15.2f,43.77f, 62.651f,15.2f,46.095f, 62.09f,15.2f,46.095f, 58.974f,13.3f,46.095f, 58.383f,13.3f,46.095f, 58.383f,13.3f,38.139f, 53.15f,13.3f,38.139f, 58.383f,13.3f,38.139f, 58.383f,13.3f,43.77f, 58.99f,13.3f,43.77f, 62.106f,11.4f,43.77f, 62.651f,11.4f,43.77f, 62.651f,11.4f,46.095f, 62.09f,11.4f,46.095f, 58.974f,9.5f,46.095f, 58.383f,9.5f,46.095f, 58.383f,9.5f,38.139f, 53.15f,9.5f,38.139f, 58.383f,9.5f,38.139f, 58.383f,9.5f,43.77f, 58.99f,9.5f,43.77f, 62.106f,7.6f,43.77f, 62.651f,7.6f,43.77f, 62.651f,7.6f,46.095f, 62.09f,7.6f,46.095f, 58.974f,5.7f,46.095f, 58.383f,5.7f,46.095f, 58.383f,5.7f,38.139f, 53.15f,5.7f,38.139f, 58.383f,5.7f,38.139f, 58.383f,5.7f,43.77f, 58.99f,5.7f,43.77f, 62.106f,3.8f,43.77f, 62.651f,3.8f,43.77f, 62.651f,3.8f,46.095f, 62.09f,3.8f,46.095f, 58.974f,1.9f,46.095f, 58.383f,1.9f,46.095f, 58.383f,1.9f,38.139f, 53.15f,1.9f,38.139f);
    }

    static IEnumerable<Route> Routes()
    {
        if (Walk.HasArg("-wings1710"))
        {
            foreach (var leg in Wings1710()) yield return leg;
            yield break;
        }
        foreach (var room in Rooms) yield return Inside(room);
        int i = 0;
        foreach (var z in new[] { -1.36f, .23f, 2.06f, 4.221f })
        {
            // The last line is inside the column row, clear of the pier at x=-17.26.
            var r = new Route("A1-open-" + (++i), "hall");
            r.Add(-20.813f, 0f, z, "west");
            r.Add(17.347f, 0f, z, "west-to-east");
            yield return r;
        }
        foreach (var r in new[] { WestA("A-WestEnd-1to5", -55.14f),
                                  WestA("A-WestHall-1to5", -19.86f), WestTower() })
        {
            yield return r;
            var down = new Route(r.id.Replace("1to5", "5to1"), "stairs");
            for (int j = r.stops.Count - 1; j >= 0; --j)
                down.Add(r.stops[j].point, "down-" + r.stops[j].segment);
            yield return down;
        }
    }

    sealed class Session
    {
        readonly CharacterController cc;
        readonly Transform player;
        readonly Action<string> log;
        readonly RaycastHit[] hits = new RaycastHit[16];
        int pass, classrooms, offices, halls, stairs, count, frames, steps, rays, batch, turned;
        const float MaxStep = .04f;
        const int MovesPerFrame = 480;
        public Session(CharacterController controller, Action<string> print)
        {
            cc = controller;
            player = controller.transform;
            log = print;
        }

        // Reposition only between independent routes and in finally. During a route
        // the transform is never corrected, including when a waypoint is missed.
        void Place(Vector3 position, Quaternion rotation)
        {
            cc.enabled = false;
            player.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        bool Surface(Vector3 start, Vector3 direction, float length, out RaycastHit nearest)
        {
            ++rays;
            nearest = default;
            int n = Physics.RaycastNonAlloc(start, direction, hits, length,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; ++i)
            {
                var c = hits[i].collider;
                if (!c || c == cc || Physics.GetIgnoreLayerCollision(c.gameObject.layer, cc.gameObject.layer)) continue;
                if (hits[i].distance >= best) continue;
                best = hits[i].distance;
                nearest = hits[i];
            }
            return best < float.PositiveInfinity;
        }

        // Negative controls guard against passing through an absent set of obstacles.
        string Fixtures(Room r)
        {
            float q = r.half;
            for (int i = -1; i <= 1; i += 2)
            {
                var start = r.At(-q + 1.13f + i * .263f, -3.16f) + Vector3.up * 1.27f;
                if (!Surface(start, r.Inward, 1.04f, out var hit))
                    return $"rear-door leaf={i} missing at {start:F3}";
                if (Mathf.Abs(hit.distance - .614f) > .093f)
                    return $"rear-door leaf={i} distance={hit.distance:F3} at {hit.point:F3}";
            }
            float x = r.office ? .182f : q - 1.934f - .152f * Mathf.Max(2 * q - 8.15f, 0);
            var high = r.FurnitureAt(x, r.office ? .631f : .788f) + Vector3.up * 1.33f;
            if (!Surface(high, Vector3.down, 1.25f, out var desk))
                return $"desktop missing at {high:F3}";
            float top = 1.33f - desk.distance;
            if (top < .728f || top > 1.10f)
                return $"desktop elevation={top:F3} at {desk.point:F3}";
            if (r.Turned)
            {
                // Independent targets on the seat pan and the bare part of the lectern.
                var chair = r.FurnitureAt(x - .44f, .788f) + Vector3.up * 1.33f;
                if (!Surface(chair, Vector3.down, 1.25f, out var pan) ||
                    Mathf.Abs(1.33f - pan.distance - .4675f) > .035f)
                    return $"seat missing or displaced at {chair:F3} distance={pan.distance:F3}";
                var stand = r.FurnitureAt(q - 1.36f, 2.17f) + Vector3.up * 1.33f;
                if (!Surface(stand, Vector3.down, 1.25f, out var wood) ||
                    Mathf.Abs(1.33f - wood.distance - .9675f) > .035f)
                    return $"lectern missing or displaced at {stand:F3} distance={wood.distance:F3}";
                // The fixed centre display sits 287 mm in front of the east grid line.
                // A plain plaster wall in its place must fail this check.
                var eye = r.FurnitureAt(q - 1f, 1.673f) + Vector3.up * 1.65f;
                if (!Surface(eye, Vector3.right, .81f, out var display) ||
                    Mathf.Abs(display.distance - .713f) > .05f)
                    return $"east display missing or displaced at {eye:F3} distance={display.distance:F3}";
            }
            return null;
        }

        public IEnumerator Execute()
        {
            var oldPosition = player.position;
            var oldRotation = player.rotation;
            try
            {
                log($"CLASSWALK START rooms={Rooms.Length} radius={cc.radius:F3} height={cc.height:F3} center={cc.center:F3} skin={cc.skinWidth:F3} stepOffset={cc.stepOffset:F3} moveLimit={MaxStep:F3}");
                foreach (var r in Routes())
                {
                    ++count;
                    int initialStep = steps, initialRays = rays, complete = 0, sides = 0;
                    var first = r.stops[0].point;
                    Place(first + Vector3.up * .076f, oldRotation);
                    cc.Move(Vector3.down * .167f);
                    var p = player.position;
                    float drift = 0, lift = 0, distance = 0, fall = -2.7f;
                    string issue = null;
                    string control = r.room.id != null ? Fixtures(r.room) : null;
                    Vector3 wanted = first, got = p;
                    if (!cc.isGrounded || Mathf.Abs(first.y - p.y) > .075f ||
                        Vector2.Distance(new Vector2(first.x, first.z), new Vector2(p.x, p.z)) > .03f)
                        issue = "origin";
                    string segment = "origin";
                    for (int k = 1; k < r.stops.Count && issue == null; ++k)
                    {
                        var previous = r.stops[k - 1].point;
                        var stop = r.stops[k];
                        segment = stop.segment;
                        Vector3 dir = stop.point - previous;
                        dir.y = 0;
                        float length = dir.magnitude;
                        int n = Mathf.Max(1, Mathf.CeilToInt(length / MaxStep));
                        var delta = dir / n;
                        float dt = length / (n * 2.74f);
                        for (int j = 1; j <= n; ++j)
                        {
                            // Same grounded downward speed, gravity and walk speed as Walk.Update.
                            if (cc.isGrounded) fall = -2.7f;
                            fall = Mathf.Max(-29f, fall - 19.6f * dt);
                            var flags = cc.Move(delta + Vector3.up * (fall * dt));
                            ++steps;
                            ++batch;
                            if ((flags & CollisionFlags.Sides) != 0) ++sides;
                            wanted = Vector3.Lerp(previous, stop.point, (float)j / n);
                            got = player.position;
                            var error = got - wanted;
                            float height = Mathf.Abs(error.y);
                            error.y = 0;
                            float plane = error.magnitude;
                            drift = Mathf.Max(drift, plane);
                            lift = Mathf.Max(lift, height);
                            if (plane > (r.Stairs ? .12f : .050f)) issue = "drift";
                            else if (height > (r.Stairs ? .285f : .075f)) issue = "height";
                            else if ((flags & CollisionFlags.Above) != 0) issue = "head";
                            // A sloping reference line on stairs differs from a physical tread
                            // by up to one riser. Require an actual surface under the avatar.
                            else if (r.Stairs || j == n || j % 4 == 1 || !cc.isGrounded)
                            {
                                var start = new Vector3(got.x, wanted.y + .41f, got.z);
                                if (!Surface(start, Vector3.down, .82f, out var support)) issue = "no-floor";
                                else if (Mathf.Abs(support.point.y - wanted.y) > (r.Stairs ? .202f : .051f))
                                    issue = $"floor={support.point.y:F3}";
                            }
                            if (issue != null) break;
                            distance += length / n;
                            if (batch >= MovesPerFrame)
                            {
                                batch = 0;
                                ++frames;
                                yield return null;
                            }
                        }
                        if (issue == null) ++complete;
                    }
                    bool valid = issue == null && control == null;
                    if (valid)
                    {
                        ++pass;
                        if (r.kind == "classroom") ++classrooms;
                        if (r.room.Turned) ++turned;
                        if (r.kind == "office") ++offices;
                        if (r.kind == "hall") ++halls;
                        if (r.Stairs) ++stairs;
                    }
                    string failure = issue == null ? "" : $" failed={segment}:{issue} target={wanted:F3} actual={got:F3}";
                    if (control != null) failure += " fixture=" + control;
                    log($"CLASSWALK {(valid ? "PASS" : "FAIL")} {r.id} {r.kind} segments={complete}/{r.stops.Count - 1} moves={steps - initialStep} rays={rays - initialRays} sides={sides} planned_m={distance:F2} maxXZ={drift:F4} maxY={lift:F4}" + failure);
                }
            }
            finally
            {
                Place(oldPosition, oldRotation);
            }
            log($"CLASSWALK EAST {turned}/30 routes with chair, desk, lectern and display");
            if (Walk.HasArg("-wings1710"))
            {
                bool completeWings = count == 84 && pass == 84 && stairs == 44;
                log($"CLASSWALK END {(completeWings ? "PASS" : "FAIL")} {pass}/{count} wings=40+40+4 raised={stairs}/44 moves={steps} rays={rays} yields={frames}");
                yield break;
            }
            bool ok = count == 111 && pass == count && classrooms == 87 && offices == 14 && halls == 4 && stairs == 6 && turned == 30;
            log($"CLASSWALK END {(ok ? "PASS" : "FAIL")} {pass}/{count} classrooms={classrooms}/87 offices={offices}/14 hall={halls}/4 stairs={stairs}/6 moves={steps} rays={rays} yields={frames}");
        }
    }

    public static IEnumerator Run(Walk walk, Action<string> log)
    {
        if (log == null) throw new ArgumentNullException(nameof(log));
        var cc = walk ? walk.GetComponent<CharacterController>() : null;
        if (!walk || !walk.Automated || walk.Flying || !cc || !cc.enabled || !cc.gameObject.activeInHierarchy || !cc.detectCollisions)
        {
            log("CLASSWALK END FAIL automode and grounded controller with live collisions required");
            yield break;
        }
        var sequence = new Session(cc, log).Execute();
        try
        {
            while (sequence.MoveNext()) yield return sequence.Current;
        }
        finally
        {
            (sequence as IDisposable)?.Dispose();
        }
    }
}
#endif

