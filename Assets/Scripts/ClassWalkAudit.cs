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

    static IEnumerable<Route> Routes()
    {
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

