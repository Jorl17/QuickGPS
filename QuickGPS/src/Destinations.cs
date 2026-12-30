// Decides when a route is set to a place that the game shows on the map without a route
// (RouteToDestinations). It has no game calls, so it can be tested without the game.
//
// The game has two ways to do this:
// - Highlighted places. Shops, bars and so on are on the map all the time, but at the edge of the radar
//   only when they are near. When you agree to go to a strip club with a friend, the game highlights the
//   strip clubs: they stay on the radar from any distance.
// - Mission markers. Most missions set a route to their marker, but some don't.

using System.Collections.Generic;

namespace QuickGPS
{
    // A marker on the map, as far as these decisions need it.
    class MapMarker
    {
        public int Id;              // stays the same as long as the marker exists
        public int Icon;
        public bool IsPlace;        // a shop, bar, safehouse and so on
        public bool Highlighted;    // on the radar from any distance
        public bool IsObjective;    // of a mission: not a place, contact, companion or the player's own marker
        public bool IsPoint;        // at a fixed point, not on a person or vehicle
        public float Distance;      // from the player
    }

    class Situation
    {
        public bool OnMission;      // also true while the player is out with a friend
        public bool IsPassenger;    // a taxi highlights the place that the player selects for the ride
        public bool OnRoad;         // not in a boat or helicopter
        public bool GameHasRoute;
        public bool KnowsGameRoute; // whether GameHasRoute could be read
        public bool PlayerHasRoute; // the player chose a route or waypoint
        public bool GoingToMeeting; // the route still leads to the friend or date
        public bool GoingToPlace;   // the route leads to the place that Check returned last
    }

    // Finds the place that the player agreed to go to.
    class HighlightedPlace
    {
        const int SettleMs = 1000;    // the game can change several markers one after the other
        const float NearM = 60.0f;    // closer than this, no route is needed
        const int None = -1;

        bool started;
        int kind = None, since;       // the icon of all highlighted places, and since when
        int handled = None;           // the kind for which we already decided
        int target;                   // the last place that we returned

        public string Reason = "";
        public bool TargetIsGone;     // the place of the route is not highlighted any more

        public MapMarker Check(int now, List<MapMarker> markers, Situation s)
        {
            int count = 0, icon = None;
            bool sameKind = true, targetIsHere = false;
            MapMarker nearest = null;
            foreach (MapMarker m in markers)
            {
                if (!m.IsPlace || !m.Highlighted) continue;
                if (count++ == 0) icon = m.Icon;
                else if (m.Icon != icon) sameKind = false;
                if (m.Id == target) targetIsHere = true;
                if (nearest == null || m.Distance < nearest.Distance) nearest = m;
            }
            // Outside missions, the game also highlights a whole kind of shop when it explains it.
            if (!sameKind || (count > 1 && !s.OnMission)) icon = None;

            if (icon != kind || !started)
            {
                kind = icon;
                since = now;
            }
            if (!started)
            {
                started = true;
                if (!s.OnMission) handled = kind;   // it was there before the game was loaded
            }
            // On another island, the game highlights the places there instead, so we choose again.
            TargetIsGone = s.GoingToPlace && !targetIsHere;
            if (TargetIsGone) handled = None;
            if (unchecked(now - since) < SettleMs) return null;
            if (kind == None)
            {
                handled = None;
                return null;
            }
            if (s.IsPassenger)
            {
                handled = kind;
                return null;
            }
            if (kind == handled) return null;
            if (s.GoingToMeeting || s.GameHasRoute) return null;   // first to the friend, then to the place
            handled = kind;
            if (s.PlayerHasRoute && !s.OnMission) return Refuse("place highlighted, but the player has a route");
            if (nearest.Distance < NearM) return Refuse("place highlighted, already close");
            Reason = "route to the highlighted place";
            target = nearest.Id;
            return nearest;
        }

        MapMarker Refuse(string why)
        {
            Reason = why;
            return null;
        }
    }

    // Finds the only place where a mission sends the player, when the mission has no route.
    class MissionDestination
    {
        const int SettleMs = 4000;    // a mission can set its route a little later than its marker
        const float NearM = 60.0f;

        readonly Dictionary<int, bool> handled = new Dictionary<int, bool>();
        int candidate, since;
        bool hasCandidate;

        public string Reason = "";

        public MapMarker Check(int now, List<MapMarker> markers, Situation s)
        {
            MapMarker only = null;
            int count = 0;
            foreach (MapMarker m in markers)
            {
                if (!m.IsObjective) continue;
                count++;
                only = m;
            }
            if (!s.OnMission) handled.Clear();
            if (count != 1 || !only.IsPoint || !s.OnMission || !s.OnRoad || s.IsPassenger || !s.KnowsGameRoute || s.GameHasRoute || s.PlayerHasRoute
                || s.GoingToMeeting || s.GoingToPlace || handled.ContainsKey(only.Id))
            {
                hasCandidate = false;
                return null;
            }
            if (!hasCandidate || candidate != only.Id)
            {
                hasCandidate = true;
                candidate = only.Id;
                since = now;
                return null;
            }
            if (unchecked(now - since) < SettleMs) return null;
            handled[only.Id] = true;
            hasCandidate = false;
            if (only.Distance < NearM) return null;
            Reason = "route to the marker of the mission";
            return only;
        }
    }
}
