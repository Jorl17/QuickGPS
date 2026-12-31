// Tells whether a friend is waiting for the player. The marker of a friend looks the same as the marker of a
// person who has a mission. The game places the markers for missions in its main script, but every outing,
// lift and delivery has a script of its own, which runs from the call until the end.

using GTA;

namespace QuickGPS
{
    static class PickUps
    {
        class Friend
        {
            public BlipIcon Icon;
            public string[] Scripts;
            public Friend(BlipIcon icon, params string[] scripts) { Icon = icon; Scripts = scripts; }
        }

        static readonly Friend[] Friends =
        {
            new Friend(BlipIcon.Person_Roman, "RomanDarts", "RomanDrink", "RomanEat", "RomanPool", "RomanShow", "RomanStrip", "RomanTenPin"),
            new Friend(BlipIcon.Person_LittleJacob, "JacobDarts", "JacobDrink", "JacobEat", "JacobPool", "JacobShow", "JacobStrip", "JacobLift", "jacob_gun_car"),
            new Friend(BlipIcon.Person_Brucie, "BrucieBoat", "BrucieDrink", "BrucieEat", "BrucieShow", "BrucieStrip", "BrucieTenPin", "BrucieLift", "BrucieCopter", "brucie_heli"),
            new Friend(BlipIcon.Person_Dwayne, "DwayneDrink", "DwayneEat", "DwayneShow", "DwayneStrip", "DwayneTenPin"),
            new Friend(BlipIcon.Person_Packie, "PackieDarts", "PackieDrink", "PackiePool", "PackieShow", "PackieStrip", "PackieTenPin"),
        };
        const string FromHospital = "HospitalPickUp";   // the same script for every friend

        public static bool IsWaiting(BlipIcon icon)
        {
            if (icon == BlipIcon.Activity_Date) return true;
            foreach (Friend friend in Friends)
            {
                if (friend.Icon != icon) continue;
                foreach (string script in friend.Scripts)
                    if (IsRunning(script)) return true;
            }
            return IsRunning(FromHospital);
        }

        static bool IsRunning(string script)
        {
            return GTA.Native.Function.Call<int>("GET_NUMBER_OF_INSTANCES_OF_STREAMED_SCRIPT", script) > 0;
        }
    }
}
