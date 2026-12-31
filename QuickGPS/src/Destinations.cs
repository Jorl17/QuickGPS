// Decides when a route is set to a place that the game shows on the map without a route
// (RouteToDestinations). It has no game calls, so it can be tested without the game.
//
// The game has two ways to do this:
// - Highlighted places. Shops, bars and so on are on the map all the time, but at the edge of the radar
//   only when they are near. When you agree to go to a strip club with a friend, the game highlights the
//   strip clubs: they stay on the radar from any distance. It can also highlight shops, for example the gun
//   shops in the part of the city where the player is, but the player has not agreed to go there.
// - Mission markers. Most missions set a route to their marker, but some don't. For example, when the
//   player loses a companion, the game often shows only the marker of that person.

using System;
using System.Collections.Generic;

namespace QuickGPS
{
    // A marker on the map, as far as these decisions need it.
    class MapMarker
    {
        public int Id;              // stays the same as long as the marker exists
        public int Icon;
        public bool IsPlace;        // where friends go together: a bar, restaurant and so on, but not a shop
        public bool Highlighted;    // on the radar from any distance
        public bool IsObjective;    // of a mission: not a place, the police or the player's own marker
        public bool IsFriendly;     // a person or vehicle on the player's side
        public bool IsPoint;        // at a fixed point, not on a person or vehicle
        public float X, Y;
        public float Distance;      // from the player
    }

    class Situation
    {
        public bool OnMission;      // also true while the player is out with a friend
        public bool IsPassenger;    // a taxi highlights the place that the player selects for the ride
        public bool OnRoad;         // not in a boat or helicopter
        public bool GameHasRoute;
        public bool KnowsGameRoute; // whether GameHasRoute could be read
        public int HiddenRoute;     // the marker that has the game's route but is hidden at the moment, or 0
        public bool PlayerHasRoute; // the player chose a route or waypoint
        public int PlayerChoseAt;   // when
        public bool GoingToMeeting; // the route leads to the friend or date
        public bool GoingToPlace;   // the route leads to the place that HighlightedPlace returned last
        public bool GoingToObjective;   // the route leads to the marker that MissionDestination returned last
    }

    // Finds the place that the player agreed to go to.
    class HighlightedPlace
    {
        const int SettleMs = 1000;    // the game can change several markers one after the other
        const float NearM = 60.0f;    // closer than this, no route is needed
        const int None = -1;

        int kind = None, since;       // the icon of all highlighted places, and since when
        int handled = None;           // the kind for which we already decided
        int target;                   // the last place that we returned
        float targetX, targetY;

        public string Reason = "";
        public bool TargetIsGone;     // the place of the route is not highlighted any more

        public MapMarker Check(int now, List<MapMarker> markers, Situation s)
        {
            int count = 0, icon = None;
            bool sameKind = true;
            MapMarker nearest = null, here = null;
            foreach (MapMarker m in markers)
            {
                if (!m.IsPlace || !m.Highlighted) continue;
                if (count++ == 0) icon = m.Icon;
                else if (m.Icon != icon) sameKind = false;
                // The game can remove the marker of a place and add a new one at the same point.
                if (m.Id == target || (here == null && m.X == targetX && m.Y == targetY)) here = m;
                if (nearest == null || m.Distance < nearest.Distance) nearest = m;
            }
            if (!sameKind || !s.OnMission) icon = None;
            if (icon != kind)
            {
                kind = icon;
                since = now;
            }
            // On another island, the game highlights the places there instead, so we choose again.
            TargetIsGone = s.GoingToPlace && here == null;
            if (s.GoingToPlace && here != null) target = here.Id;
            // A route of the game replaces ours, so we choose again after it.
            if (TargetIsGone || (s.GoingToPlace && s.GameHasRoute)) handled = None;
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
            if (s.GoingToMeeting || s.GoingToObjective || s.GameHasRoute) return null;   // first to the friend, then to the place
            handled = kind;
            if (s.PlayerHasRoute && unchecked(s.PlayerChoseAt - since) > 0) return Refuse("place highlighted, but the player chose a route after that");
            if (nearest.Distance < NearM) return Refuse("place highlighted, already close");
            Reason = "route to the highlighted place";
            target = nearest.Id;
            targetX = nearest.X;
            targetY = nearest.Y;
            return nearest;
        }

        // Another route has replaced ours for a while. After it, we choose the place again.
        public void Forget() { handled = None; }

        MapMarker Refuse(string why)
        {
            Reason = why;
            return null;
        }
    }

    // Finds the friend or date again after the route to them was removed. The game can remove their marker and
    // add a new one at the same point, or show a route of its own for a while.
    class Meeting
    {
        const int WaitMs = 120000;    // a marker that is away for longer belongs to another meeting
        const float NearM = 60.0f;    // closer than this, the player has arrived
        const float SamePointM = 1.0f;

        bool active;
        int icon, lastSeen;
        float x, y;

        // The player agreed to meet the person with this marker.
        public void Start(int now, int icon, float x, float y)
        {
            active = true;
            lastSeen = now;
            this.icon = icon;
            this.x = x;
            this.y = y;
        }

        // The player does not want to go there now.
        public void Stop() { active = false; }

        public MapMarker Check(int now, List<MapMarker> markers, Situation s)
        {
            if (s.PlayerHasRoute || s.GoingToPlace) active = false;   // the player wants to go somewhere else, or the friend is there
            if (!active) return null;
            MapMarker marker = null;
            foreach (MapMarker m in markers)
                if (m.Icon == icon && Math.Abs(m.X - x) < SamePointM && Math.Abs(m.Y - y) < SamePointM) marker = m;
            if (marker == null)
            {
                if (unchecked(now - lastSeen) > WaitMs) active = false;
                return null;
            }
            lastSeen = now;
            if (marker.Distance < NearM) active = false;
            if (!active || s.GoingToMeeting || s.GoingToObjective || s.GameHasRoute || s.IsPassenger) return null;
            return marker;
        }
    }

    // Finds the only place, person or vehicle to which a mission sends the player, when the mission has no
    // route. A marker comes before a route or waypoint that the player chose before it appeared.
    class MissionDestination
    {
        const int SettleMs = 2000;    // the game can change several markers one after the other
        const float NearM = 60.0f;
        const float MovedM = 3.0f;    // a target that is not friendly and moved this far is one to chase

        class Known
        {
            public int Seen;          // when it appeared
            public bool Handled;      // we already decided about it
        }

        Dictionary<int, Known> known = new Dictionary<int, Known>();
        readonly HashSet<int> before = new HashSet<int>();   // shown before the mission, for example people who have missions
        MapMarker candidate;
        int since;
        int target;                   // the last marker that we returned
        int interrupted;              // the marker from which our route took the game's route

        public string Reason = "";
        public bool TargetIsGone;     // the marker of the route is not shown any more

        // The player gets back to this marker after our route.
        public void Interrupt(int id) { if (id != 0) interrupted = id; }

        public MapMarker Check(int now, List<MapMarker> markers, Situation s)
        {
            Dictionary<int, Known> shown = new Dictionary<int, Known>();
            MapMarker objective = null, friend = null, earlier = null;
            int objectives = 0, friends = 0;
            if (!s.OnMission)
            {
                before.Clear();
                foreach (MapMarker m in markers) before.Add(m.Id);
            }
            if (s.OnMission)
            {
                foreach (MapMarker m in markers)
                {
                    if (!m.IsObjective || before.Contains(m.Id)) continue;
                    Known k;
                    if (!known.TryGetValue(m.Id, out k))
                    {
                        k = new Known();
                        k.Seen = now;
                    }
                    shown[m.Id] = k;
                    if (m.Id == interrupted) earlier = m;
                    if (m.IsFriendly)
                    {
                        friends++;
                        friend = m;
                    }
                    else
                    {
                        objectives++;
                        objective = m;
                    }
                }
            }
            else interrupted = 0;
            known = shown;   // a marker that was hidden and is shown again counts as new
            TargetIsGone = s.GoingToObjective && !known.ContainsKey(target);

            MapMarker only = earlier != null ? earlier : objectives == 1 ? objective : objectives == 0 && friends == 1 ? friend : null;
            if (only == null || !s.OnRoad || s.IsPassenger || !s.KnowsGameRoute || s.GameHasRoute || s.GoingToMeeting
                || (s.GoingToPlace && !only.IsFriendly) || (s.GoingToObjective && only.Id == target))
            {
                candidate = null;
                return null;
            }
            Known state = known[only.Id];
            if (only.Distance < NearM)
            {
                state.Handled = false;   // when it moves away again, it needs a route again
                candidate = null;
                return null;
            }
            if (state.Handled) return null;
            if (s.PlayerHasRoute && unchecked(s.PlayerChoseAt - state.Seen) > 0)
            {
                state.Handled = true;
                return null;
            }
            if (candidate == null || candidate.Id != only.Id || (!only.IsPoint && !only.IsFriendly && Moved(candidate, only)))
            {
                candidate = only;
                since = now;
                return null;
            }
            if (unchecked(now - since) < SettleMs) return null;
            state.Handled = true;
            candidate = null;
            if (only.Id == interrupted) interrupted = 0;
            target = only.Id;
            Reason = only.IsFriendly ? "route to the companion" : "route to the marker of the mission";
            return only;
        }

        static bool Moved(MapMarker a, MapMarker b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return dx * dx + dy * dy > MovedM * MovedM;
        }
    }
}
