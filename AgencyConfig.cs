using System;
using System.IO;
using System.Linq;
using Rage;

namespace _1803StandardCallouts
{
    internal static class AgencyConfig
    {
        private static readonly string IniPath =
            @"plugins\LSPDFR\1803 Standard Callouts.ini";

        public static string[] GetVehicles(string agency, string fallback = "POLICE")
        {
            if (!File.Exists(IniPath))
            {
                Game.LogTrivial($"[TrafficStopBackup] INI missing, using fallback for {agency}");
                return new[] { fallback };
            }

            InitializationFile ini = new InitializationFile(IniPath);
            ini.Create();

            string raw = ini.ReadString(agency, "Vehicles", fallback);

            return raw
                .Split(',')
                .Select(v => v.Trim())
                .Where(v => !string.IsNullOrEmpty(v))
                .ToArray();
        }
    }
}
