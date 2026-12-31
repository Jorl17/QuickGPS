// Notices that the player sets a waypoint while the map is open. The player can remove it again before
// closing the map, and scripts don't run in the meantime, so the map has to be watched while it is open.
// It has no game calls, so it can be tested without the game.

namespace QuickGPS
{
    class WaypointWatch
    {
        bool watching;
        int known;

        // waypoint: the number of its marker, or 0. True once for every waypoint that is set.
        public bool Check(bool paused, int waypoint)
        {
            if (!paused)
            {
                watching = false;
                return false;
            }
            if (!watching)
            {
                watching = true;
                known = waypoint;
                return false;
            }
            if (waypoint == known) return false;
            known = waypoint;
            return waypoint != 0;
        }
    }
}
