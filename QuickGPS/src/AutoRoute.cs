// Decides when a route is set after a phone call (RouteAfterCall). It has no game calls, so it can be
// tested without the game.
//
// When you arrange to meet someone on the phone, the game puts a new marker on the map but no route.
// So the markers on the map are remembered when a call starts, and a marker that is new during the
// call or shortly after it is where to go.

using System.Collections.Generic;

namespace QuickGPS
{
    // A marker on the map, as far as this decision needs it.
    class CallMarker
    {
        public int Id;            // stays the same as long as the marker exists
        public bool Ignore;       // shops, the player's own waypoint, QuickGPS's marker
        public bool IsMeeting;    // a date or a named person, so surely what the call was about
        public bool IsArranged;   // a meeting that the player just agreed to, so it comes before a route chosen earlier
        public bool OnVehicle;
        public float X, Y;
        public float Distance;    // from the player
    }

    class AutoRoute
    {
        public const int AfterCallMs = 20000;   // how long after a call a new marker still belongs to it
        public const int SettleMs = 1000;       // a new marker is watched this long before it's used
        public const int OtherMarkerMs = 4000;  // any other marker has to wait this long after the call for a better one
        const float NearM = 60.0f;              // closer than this, no route is needed
        const float DrivingM = 3.0f;            // a vehicle that moved this far is coming to the player

        readonly Dictionary<int, bool> before = new Dictionary<int, bool>();
        readonly Dictionary<int, Candidate> candidates = new Dictionary<int, Candidate>();
        bool wasCalling, watching;
        int callEnded;

        class Candidate
        {
            public int Seen;
            public float X, Y;
        }

        // What happened, for the log.
        public string Reason = "";

        // True while the markers have to be read: during a call and shortly after it.
        public bool Update(int now, bool calling, bool onMission)
        {
            if (calling && !wasCalling)
            {
                // A mission sets its own routes. Only its state at the start counts, because meeting a
                // friend can itself count as a mission once it's arranged.
                watching = !onMission;
                before.Clear();
                candidates.Clear();
                Reason = watching ? "call started" : "call during a mission, ignored";
                started = watching;
            }
            if (!calling && wasCalling) callEnded = now;
            wasCalling = calling;
            if (watching && !calling && unchecked(now - callEnded) > AfterCallMs)
            {
                watching = false;
                Reason = "no new marker";
            }
            return watching;
        }

        bool started;   // the next markers are the ones from before the call

        // Returns the marker to route to, or null. hasRoute: the player already chose where to go. Only an
        // arranged meeting comes before that.
        public CallMarker Check(int now, List<CallMarker> markers, bool hasRoute)
        {
            if (!watching) return null;
            if (started)
            {
                started = false;
                foreach (CallMarker m in markers) before[m.Id] = true;
                return null;
            }

            CallMarker best = null;
            foreach (CallMarker m in markers)
            {
                if (m.Ignore || before.ContainsKey(m.Id)) continue;
                Candidate c;
                if (!candidates.TryGetValue(m.Id, out c))
                {
                    c = new Candidate();
                    c.Seen = now;
                    c.X = m.X;
                    c.Y = m.Y;
                    candidates[m.Id] = c;
                    continue;
                }
                if (unchecked(now - c.Seen) < SettleMs) continue;
                if (m.Distance < NearM)
                {
                    Skip(m, "marker is already close");
                    continue;
                }
                float dx = m.X - c.X, dy = m.Y - c.Y;
                if (m.OnVehicle && dx * dx + dy * dy > DrivingM * DrivingM)
                {
                    Skip(m, "vehicle is coming to the player");
                    continue;
                }
                if (best == null || Rank(m) > Rank(best) || (Rank(m) == Rank(best) && m.Distance < best.Distance)) best = m;
            }
            if (best == null) return null;
            if (!best.IsMeeting && (wasCalling || unchecked(now - callEnded) < OtherMarkerMs)) return null;
            watching = false;   // one route per call
            if (hasRoute && !best.IsArranged)
            {
                Reason = "the player already has a route";
                return null;
            }
            Reason = "route set";
            return best;
        }

        static int Rank(CallMarker m) { return m.IsArranged ? 2 : m.IsMeeting ? 1 : 0; }

        void Skip(CallMarker m, string why)
        {
            before[m.Id] = true;
            Reason = why;
        }
    }
}
