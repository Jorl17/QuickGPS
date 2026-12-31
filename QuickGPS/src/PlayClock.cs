// The time that the player has played, in milliseconds. Scripts don't run while the game is paused, so a
// long time between two ticks is a pause. It has no game calls, so it can be tested without the game.

namespace QuickGPS
{
    class PlayClock
    {
        const int LongestTickMs = 1000;

        bool started;
        int last;

        public int Now { get; private set; }

        public void Tick(int time)
        {
            int passed = started ? unchecked(time - last) : 0;
            Now = unchecked(Now + (passed > LongestTickMs ? LongestTickMs : passed));
            last = time;
            started = true;
        }
    }
}
