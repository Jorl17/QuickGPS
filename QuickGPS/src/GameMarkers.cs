// Reads the markers on the map from the game's memory. The game has no command that tells whether a
// marker has the route, and asking for every icon takes too long to do it all the time.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace QuickGPS
{
    class GameMarker
    {
        public int Id;              // the number that the game's commands use
        public int Icon, Type, Display;
        public int Address;
        public bool ShortRange, HasRoute, Friendly;
        public float X, Y, Z;
    }

    class GameMarkers
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")]
        static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, IntPtr size, out IntPtr read);
        [DllImport("kernel32.dll")]
        static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] buffer, IntPtr size, out IntPtr written);

        // The function that tests a flag of a marker: it loads the marker from the table (its address is at
        // TableAt) and then the flags from FlagsOffset. -1 is any byte.
        static readonly int[] FlagTest =
        {
            0x8B, 0x44, 0x24, 0x04, 0x8B, 0x04, 0x85, -1, -1, -1, -1, 0x80, 0x78, 0x08, 0x00, 0x75, 0x0C, 0xA1, -1, -1, -1, -1,
            0x8B, 0x04, 0x85, -1, -1, -1, -1, 0x0F, 0xB7, 0x40, 0x20, 0x85, 0x44, 0x24, 0x08
        };
        const int TableAt = 7;
        // The function that ends the route line of a marker that the game removes. The state of the line is at
        // LineStateAt and the number of its marker at LineMarkerAt.
        static readonly int[] LineEnd =
        {
            0x8B, 0x0D, -1, -1, -1, -1, 0x85, 0xC9, 0x74, 0x1E, 0x83, 0xF9, 0x05, 0x74, 0x19, 0x83, 0xF9, 0x04, 0x74, 0x14,
            0xA1, -1, -1, -1, -1, 0x33, 0xD2, 0x3B, 0x44, 0x24, 0x04, 0x0F, 0x44, 0xCA, 0x89, 0x0D, -1, -1, -1, -1, 0xC3
        };
        const int LineStateAt = 2, LineMarkerAt = 21;
        const int TableSize = 1500;
        const int MarkerSize = 0x60;
        const int FlagsOffset = 0x20, PositionOffset = 0x30, TypeOffset = 0x48, DisplayOffset = 0x4C, IconOffset = 0x5C;
        const int FriendlyFlag = 0x2, ShortRangeFlag = 0x8, RouteFlag = 0x10;

        readonly byte[] table = new byte[TableSize * 4];
        readonly byte[] marker = new byte[MarkerSize];
        readonly byte[] icon = new byte[4];
        int tableAddress, lineStateAddress, lineMarkerAddress;

        // False when this version of the game isn't known.
        public bool Available { get { return tableAddress != 0; } }

        public GameMarkers()
        {
            int start = GetModuleHandle(null).ToInt32();
            byte[] header = new byte[0x1000];
            if (!Read(start, header)) return;
            int pe = BitConverter.ToInt32(header, 0x3C);
            if (pe < 0 || pe + 0x54 > header.Length) return;
            int codeSize = BitConverter.ToInt32(header, pe + 0x1C), codeStart = BitConverter.ToInt32(header, pe + 0x2C);
            if (codeSize <= 0 || codeSize > 0x4000000) return;
            byte[] code = new byte[codeSize];
            byte[] page = new byte[0x1000];
            for (int at = 0; at + page.Length <= codeSize; at += page.Length)
                if (Read(start + codeStart + at, page)) Buffer.BlockCopy(page, 0, code, at, page.Length);
            int found = Find(code, FlagTest);
            if (found >= 0) tableAddress = BitConverter.ToInt32(code, found + TableAt);
            found = Find(code, LineEnd);
            if (found < 0) return;
            lineStateAddress = BitConverter.ToInt32(code, found + LineStateAt);
            lineMarkerAddress = BitConverter.ToInt32(code, found + LineMarkerAt);
        }

        // The only place with this code, or -1.
        static int Find(byte[] code, int[] pattern)
        {
            int found = -1;
            for (int i = 0; i + pattern.Length <= code.Length; i++)
            {
                if (code[i] != pattern[0] || code[i + 1] != pattern[1]) continue;
                int k = 2;
                while (k < pattern.Length && (pattern[k] < 0 || pattern[k] == code[i + k])) k++;
                if (k < pattern.Length) continue;
                if (found >= 0) return -1;
                found = i;
            }
            return found;
        }

        static bool Read(int address, byte[] buffer)
        {
            IntPtr read;
            return ReadProcessMemory(GetCurrentProcess(), new IntPtr(address), buffer, new IntPtr(buffer.Length), out read) && read.ToInt32() == buffer.Length;
        }

        // Hides a marker and its route line without a game command, because no script runs while the map is
        // open. The script removes the marker afterwards.
        public void Hide(GameMarker m)
        {
            byte[] now = new byte[4], hidden = BitConverter.GetBytes((int)GTA.BlipDisplay.Hidden);
            int index = m.Id & 0xFFFF;
            if (!Read(tableAddress + index * 4, now) || BitConverter.ToInt32(now, 0) != m.Address) return;
            IntPtr written;
            WriteProcessMemory(GetCurrentProcess(), new IntPtr(m.Address + DisplayOffset), hidden, new IntPtr(4), out written);
            if (lineStateAddress == 0 || !Read(lineMarkerAddress, now) || BitConverter.ToInt32(now, 0) != index) return;
            if (!Read(lineStateAddress, now)) return;
            int state = BitConverter.ToInt32(now, 0);
            if (state == 0 || state == 4 || state == 5) return;   // as in the function of the game
            WriteProcessMemory(GetCurrentProcess(), new IntPtr(lineStateAddress), new byte[4], new IntPtr(4), out written);
        }

        // All markers, or null when they can't be read.
        public List<GameMarker> Scan()
        {
            if (!Available || !Read(tableAddress, table)) return null;
            List<GameMarker> all = new List<GameMarker>();
            for (int i = 0; i < TableSize; i++)
            {
                int address = BitConverter.ToInt32(table, i * 4);
                if (address == 0 || !Read(address, marker)) continue;
                int flags = BitConverter.ToUInt16(marker, FlagsOffset);
                GameMarker m = new GameMarker();
                m.Address = address;
                m.Id = BitConverter.ToUInt16(marker, 0) << 16 | i;
                m.Icon = Read(BitConverter.ToInt32(marker, IconOffset) + 4, icon) ? BitConverter.ToInt32(icon, 0) : -1;
                m.Type = BitConverter.ToInt32(marker, TypeOffset);
                m.Display = BitConverter.ToInt32(marker, DisplayOffset);
                m.ShortRange = (flags & ShortRangeFlag) != 0;
                m.HasRoute = (flags & RouteFlag) != 0;
                m.Friendly = (flags & FriendlyFlag) != 0;
                m.X = BitConverter.ToSingle(marker, PositionOffset);
                m.Y = BitConverter.ToSingle(marker, PositionOffset + 4);
                m.Z = BitConverter.ToSingle(marker, PositionOffset + 8);
                all.Add(m);
            }
            return all;
        }
    }
}
