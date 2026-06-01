using System;
using System.Linq;
using Rage;

namespace _1803StandardCallouts
{
    public static class LocationChooser
    {
        // ================= All spawn points combined =================
        private static readonly (Vector3 pos, float heading)[] AllSpawns =
        {
            // Sandy Shores/Grapeseed Area
            (new Vector3(2414.94f, 3937.05f, 35.80f), 334.23f),
            (new Vector3(2467.29f, 4386.85f, 35.55f), 160.57f),
            (new Vector3(2661.18f, 4804.91f, 33.10f), 313.96f),
            (new Vector3(2974.36f, 4526.39f, 48.59f), 173.20f),
            (new Vector3(2782.182f, 4537.769f, 55.00f), 14.626f),
            (new Vector3(2668.800f, 4955.232f, 44.00f), 11.227f),
            (new Vector3(2603.198f, 5286.061f, 44.00f), 17.229f),
            (new Vector3(2722.210f, 4377.139f, 47.00f), 300.105f),
            (new Vector3(2471.31f, 2929.05f, 40.33f), 310.99f),
            (new Vector3(2735.24f, 5010.83f, 37.16f), 198.05f),
            (new Vector3(2472.64f, 5663.70f, 44.89f), 22.88f),
            (new Vector3(2484.76f, 5510.42f, 44.35f), 197.49f),
            (new Vector3(2800.569f, 3410.840f, 55.265f), 334.474f),
            (new Vector3(1913.825f, 3626.379f, 33.324f), 297.283f),
            
            // Blaine/Paleto/Great Ocean Highway
            (new Vector3(3.77f, 6400.67f, 30.85f), 143.21f),
            (new Vector3(-593.35f, 5673.33f, 37.79f), 159.0f),
            (new Vector3(-2395.07f, 3827.19f, 23.71f), 50.84f),
            (new Vector3(1842.502f, 6371.044f, 40.054f), 79.999f),
            (new Vector3(1401.671f, 6489.430f, 19.703f), 76.983f),
            (new Vector3(571.797f, 6556.521f, 27.462f), 84.742f),
            (new Vector3(-965.713f, 5417.881f, 38.817f), 118.630f),
            (new Vector3(-1445.328f, 5071.627f, 61.249f), 127.512f),
            (new Vector3(-2244.31f, 4294.07f, 46.78f), 147.23f),
            (new Vector3(-2231.715f, 4319.681f, 47.999f), 158.729f),
            
            // Senora Local Roads
            (new Vector3(862.90f, 2705.95f, 40.25f), 88.12f),
            (new Vector3(237.97f, 2963.86f, 42.23f), 5.61f),
            (new Vector3(-673.35f, 2845.63f, 29.48f), 120.68f),
            (new Vector3(1805.17f, 2332.38f, 55.91f), 200.97f),
            (new Vector3(584.89f, 2334.08f, 48.52f), 237.15f),
            (new Vector3(2071.439f, 3055.153f, 45.603f), 243.161f),
            
            // LS South/Port Area
            (new Vector3(869.32f, -2092.50f, 30.13f), 352.10f),
            (new Vector3(788.75f, -2113.26f, 28.95f), 354.53f),
            (new Vector3(336.71f, -2224.86f, 10.84f), 257.41f),
            (new Vector3(312.54f, -2498.57f, 5.76f), 185.23f),
            (new Vector3(-55.97f, -2615.07f, 5.79f), 93.26f),
            (new Vector3(-402.12f, -2762.43f, 5.78f), 197.66f),
            
            // LS NE Highway
            (new Vector3(1585.724f, -994.692f, 59.576f), 299.646f),
            (new Vector3(2467.166f, -156.913f, 88.435f), 334.078f),
            (new Vector3(2554.416f, 777.331f, 89.473f), 14.106f),
            (new Vector3(2568.631f, 483.713f, 108.058f), 181.073f),
            (new Vector3(1377.448f, 688.062f, 78.825f), 140.195f),
            (new Vector3(1817.543f, 2133.373f, 54.093f), 188.367f),
            
            // LS Coastal West
            (new Vector3(-2438.295f, -234.612f, 15.937f), 242.858f),
            (new Vector3(-3002.615f, 422.426f, 14.522f), 174.479f),
            (new Vector3(-1833.71f, -243.92f, 40.34f), 37.68f),
            (new Vector3(-2109.14f, -293.34f, 12.72f), 260.46f),
            (new Vector3(-2816.33f, 2217.85f, 28.04f), 113.83f),
            
            // LS Central
            (new Vector3(-454.835f, -545.044f, 25.118f), 340.849f),
            (new Vector3(1132.927f, -1876.680f, 30.579f), 202.668f),
            (new Vector3(93.53f, -141.05f, 54.80f), 342.33f),
            (new Vector3(-12.62f, -1147.51f, 27.08f), 271.00f),
            (new Vector3(-692.38f, -648.07f, 30.68f), 87.90f),
            (new Vector3(85.09f, -1442.00f, 28.97f), 50.17f),
            
            // LS West/Sheriff/Ranger
            (new Vector3(-1698.002f, 867.090f, 146.550f), 330.646f),
            (new Vector3(-1530.274f, 1414.908f, 122.534f), 313.971f),
            (new Vector3(-1472.943f, 2030.788f, 64.130f), 27.114f),
            (new Vector3(-1363.992f, 2161.210f, 51.292f), 329.349f),
            (new Vector3(-1153.751f, 2641.986f, 15.755f), 133.056f),
            (new Vector3(-1940.944f, 657.573f, 123.814f), 152.401f),
            
            // LSIA Area
            (new Vector3(-848.91f, -2232.03f, 17.27f), 127.91f),
            (new Vector3(-1018.27f, -2481.37f, 19.65f), 148.94f),
            (new Vector3(-1020.92f, -2504.28f, 13.35f), 148.61f),
            (new Vector3(-871.255f, -2421.678f, 13.473f), 71.364f),
            (new Vector3(-1047.148f, -2715.130f, 13.209f), 240.530f),
            (new Vector3(-868.342f, -2633.694f, 13.490f), 328.651f),
            (new Vector3(-572.982f, -2211.542f, 5.464f), 139.273f),
            (new Vector3(-1000.008f, -2098.143f, 11.864f), 101.621f),
            (new Vector3(-1093.378f, -2025.239f, 12.553f), 213.849f),
            (new Vector3(-781.195f, -2177.081f, 15.272f), 133.228f),
            (new Vector3(-1081.490f, -2589.566f, 19.605f), 150.086f),
            
            // Blaine Park Ranger
            (new Vector3(-2205.00f, 2313.70f, 32.68f), 119.81f),
            (new Vector3(-1398.83f, 5102.84f, 60.52f), 121.63f),
            (new Vector3(-670.55f, 5894.67f, 16.16f), 348.36f),
            (new Vector3(1400.65f, 4485.89f, 51.61f), 262.84f),
            (new Vector3(2941.37f, 5048.36f, 30.17f), 95.21f)
        };

        private static readonly (Vector3 pos, float heading)[] BlaineTrafficStopSpawns =
        {
            (new Vector3(2471.31f, 2929.05f, 40.33f), 310.99f),
            (new Vector3(2863.36f, 4293.89f, 49.90f), 196.62f),
            (new Vector3(2735.24f, 5010.83f, 37.16f), 198.05f),
            (new Vector3(2472.64f, 5663.70f, 44.89f), 22.88f),
            (new Vector3(2484.76f, 5510.42f, 44.35f), 197.49f),
            (new Vector3(2530.93f, 5096.61f, 43.68f), 76.28f),
            (new Vector3(2790.46f, 3310.48f, 55.52f), 136.57f),
            (new Vector3(1440.29f, 6480.21f, 20.32f), 75.15f),
            (new Vector3(409.85f, 6558.41f, 26.93f), 264.48f),
            (new Vector3(-592.75f, 5673.12f, 38.02f), 154.79f),
            (new Vector3(-1433.77f, 5049.10f, 61.01f), 300.36f),
            (new Vector3(-2244.31f, 4294.07f, 46.78f), 147.23f)
        };

        private static readonly (Vector3 pos, float heading)[] SahpTrafficStopSpawns =
        {
            (new Vector3(1853.82f, 3669.52f, 33.52f), 210.42f),
            (new Vector3(1212.26f, 2706.54f, 38.00f), 90.11f),
            (new Vector3(2557.38f, 427.90f, 108.62f), 180.55f),
            (new Vector3(-315.42f, 6134.91f, 31.48f), 45.02f),
            (new Vector3(-2195.74f, 4288.66f, 49.17f), 145.77f)
        };

        private static readonly (Vector3 pos, float heading)[] LspdCityTrafficStopSpawns =
        {
            (new Vector3(869.32f, -2092.50f, 30.13f), 352.10f),
            (new Vector3(788.75f, -2113.26f, 28.95f), 354.53f),
            (new Vector3(336.71f, -2224.86f, 10.84f), 257.41f),
            (new Vector3(312.54f, -2498.57f, 5.76f), 185.23f),
            (new Vector3(-55.97f, -2615.07f, 5.79f), 93.26f),
            (new Vector3(-402.12f, -2762.43f, 5.78f), 197.66f),
            (new Vector3(-454.835f, -545.044f, 25.118f), 340.849f),
            (new Vector3(1132.927f, -1876.680f, 30.579f), 202.668f),
            (new Vector3(93.53f, -141.05f, 54.80f), 342.33f),
            (new Vector3(-12.62f, -1147.51f, 27.08f), 271.00f),
            (new Vector3(-692.38f, -648.07f, 30.68f), 87.90f),
            (new Vector3(85.09f, -1442.00f, 28.97f), 50.17f),
            (new Vector3(-848.91f, -2232.03f, 17.27f), 127.91f),
            (new Vector3(-1018.27f, -2481.37f, 19.65f), 148.94f),
            (new Vector3(-1020.92f, -2504.28f, 13.35f), 148.61f)
        };

        private static readonly (Vector3 pos, float heading)[] LspdHighwayTrafficStopSpawns =
        {
            (new Vector3(1585.724f, -994.692f, 59.576f), 299.646f),
            (new Vector3(2467.166f, -156.913f, 88.435f), 334.078f),
            (new Vector3(2554.416f, 777.331f, 89.473f), 14.106f),
            (new Vector3(2568.631f, 483.713f, 108.058f), 181.073f),
            (new Vector3(1377.448f, 688.062f, 78.825f), 140.195f),
            (new Vector3(1817.543f, 2133.373f, 54.093f), 188.367f)
        };

        private static readonly (Vector3 pos, float heading)[] LsiaTrafficStopSpawns =
        {
            (new Vector3(-848.91f, -2232.03f, 17.27f), 127.91f),
            (new Vector3(-1018.27f, -2481.37f, 19.65f), 148.94f),
            (new Vector3(-1020.92f, -2504.28f, 13.35f), 148.61f),
            (new Vector3(-871.255f, -2421.678f, 13.473f), 71.364f),
            (new Vector3(-1047.148f, -2715.130f, 13.209f), 240.530f),
            (new Vector3(-868.342f, -2633.694f, 13.490f), 328.651f),
            (new Vector3(-572.982f, -2211.542f, 5.464f), 139.273f),
            (new Vector3(-1000.008f, -2098.143f, 11.864f), 101.621f),
            (new Vector3(-1093.378f, -2025.239f, 12.553f), 213.849f),
            (new Vector3(-781.195f, -2177.081f, 15.272f), 133.228f),
            (new Vector3(-1081.490f, -2589.566f, 19.605f), 150.086f)
        };

        private static readonly (Vector3 pos, float heading)[] LssdTrafficStopSpawns =
        {
            (new Vector3(-2438.295f, -234.612f, 15.937f), 242.858f),
            (new Vector3(-3002.615f, 422.426f, 14.522f), 174.479f),
            (new Vector3(-1833.71f, -243.92f, 40.34f), 37.68f),
            (new Vector3(-2109.14f, -293.34f, 12.72f), 260.46f),
            (new Vector3(-2816.33f, 2217.85f, 28.04f), 113.83f),
            (new Vector3(-1698.002f, 867.090f, 146.550f), 330.646f),
            (new Vector3(-1530.274f, 1414.908f, 122.534f), 313.971f),
            (new Vector3(-1472.943f, 2030.788f, 64.130f), 27.114f),
            (new Vector3(-1363.992f, 2161.210f, 51.292f), 329.349f),
            (new Vector3(-1153.751f, 2641.986f, 15.755f), 133.056f),
            (new Vector3(-1940.944f, 657.573f, 123.814f), 152.401f)
        };

        public static (Vector3 position, float heading) GetClosestTrafficStopLocation(string agency, float maxDistance = 2000f)
        {
            var spawns = GetTrafficStopSpawns(agency);
            Vector3 playerPos = Game.LocalPlayer.Character.Position;

            var closest = spawns
                .Where(s => s.pos.DistanceTo(playerPos) <= maxDistance)
                .OrderBy(s => s.pos.DistanceTo(playerPos))
                .FirstOrDefault();

            if (closest.pos == Vector3.Zero)
            {
                closest = spawns
                    .OrderBy(s => s.pos.DistanceTo(playerPos))
                    .FirstOrDefault();
            }

            return OffsetToRightShoulder(closest);
        }

        private static (Vector3 pos, float heading)[] GetTrafficStopSpawns(string agency)
        {
            switch ((agency ?? string.Empty).ToUpperInvariant())
            {
                case "LSPD":
                    return LspdCityTrafficStopSpawns.Concat(LspdHighwayTrafficStopSpawns).ToArray();
                case "LSIA":
                    return LsiaTrafficStopSpawns;
                case "LSSD":
                    return LssdTrafficStopSpawns;
                case "SAHP":
                    return SahpTrafficStopSpawns.Concat(LspdHighwayTrafficStopSpawns).ToArray();
                case "BCSO":
                case "BCRP":
                case "SVPD":
                    return BlaineTrafficStopSpawns;
                default:
                    return AllSpawns;
            }
        }

        // ================= Get Random Location (near player but not too close) =================
        public static (Vector3 position, float heading) GetRandomLocation(float minDistance = 300f, float maxDistance = 2000f)
        {
            try
            {
                Vector3 playerPos = Game.LocalPlayer.Character.Position;
                var random = new Random();

                // Log player position for debugging
                Game.LogTrivial($"[LocationChooser] Player at: X={playerPos.X:F1}, Y={playerPos.Y:F1}, Z={playerPos.Z:F1}");

                // Try to find locations within the preferred range (not too close, not too far)
                var validSpawns = AllSpawns
                    .Where(s => s.pos.DistanceTo(playerPos) >= minDistance &&
                                s.pos.DistanceTo(playerPos) <= maxDistance)
                    .ToArray();

                if (validSpawns.Length > 0)
                {
                    // Found locations in preferred range, pick one
                    var spawn = validSpawns[random.Next(validSpawns.Length)];
                    float distance = spawn.pos.DistanceTo(playerPos);
                    Game.LogTrivial($"[LocationChooser] Found {validSpawns.Length} locations {minDistance}-{maxDistance}m away");
                    Game.LogTrivial($"[LocationChooser] Selected location at {distance:F0}m away");
                    return OffsetToRightShoulder(spawn);
                }

                // If no locations in preferred range, try a wider range
                Game.LogTrivial($"[LocationChooser] No locations {minDistance}-{maxDistance}m away, trying wider range...");

                // Try for locations at least minDistance away but up to 3000m
                var widerRangeSpawns = AllSpawns
                    .Where(s => s.pos.DistanceTo(playerPos) >= minDistance &&
                                s.pos.DistanceTo(playerPos) <= 3000f)
                    .ToArray();

                if (widerRangeSpawns.Length > 0)
                {
                    var spawn = widerRangeSpawns[random.Next(widerRangeSpawns.Length)];
                    float distance = spawn.pos.DistanceTo(playerPos);
                    Game.LogTrivial($"[LocationChooser] Selected location at {distance:F0}m away (wider range)");
                    return OffsetToRightShoulder(spawn);
                }

                // Ultimate fallback - closest location that's at least somewhat away
                Game.LogTrivial("[LocationChooser] No suitable locations found, finding best available...");

                var bestOption = AllSpawns
                    .Where(s => s.pos.DistanceTo(playerPos) >= 150f) // At least 150m away
                    .OrderBy(s => s.pos.DistanceTo(playerPos))
                    .FirstOrDefault();

                if (bestOption.pos != Vector3.Zero)
                {
                    float distance = bestOption.pos.DistanceTo(playerPos);
                    Game.LogTrivial($"[LocationChooser] Using best available at {distance:F0}m away");
                    return OffsetToRightShoulder(bestOption);
                }

                // Last resort - random location
                Game.LogTrivial("[LocationChooser] Using random fallback");
                var fallback = AllSpawns[random.Next(AllSpawns.Length)];
                return OffsetToRightShoulder(fallback);
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[LocationChooser] Error: {ex.Message}");
                // Return a safe default location
                return OffsetToRightShoulder((new Vector3(2471.31f, 2929.05f, 40.33f), 310.99f));
            }
        }

        // ================= Get All Locations =================
        public static (Vector3 pos, float heading)[] GetAllLocations()
        {
            return AllSpawns.Select(OffsetToRightShoulder).ToArray();
        }

        // ================= Get Total Location Count =================
        public static int GetTotalLocationCount()
        {
            return AllSpawns.Length;
        }

        private static (Vector3 position, float heading) OffsetToRightShoulder((Vector3 pos, float heading) spawn)
        {
            return (OffsetToRightShoulder(spawn.pos, spawn.heading, 15f), spawn.heading);
        }

        private static Vector3 OffsetToRightShoulder(Vector3 position, float heading, float meters)
        {
            double radians = heading * Math.PI / 180.0;
            return position + new Vector3((float)Math.Cos(radians) * meters, -(float)Math.Sin(radians) * meters, 0f);
        }

        // ================= Simple validation =================
        public static bool IsLocationValid(Vector3 position)
        {
            try
            {
                if (AllSpawns.Any(s => s.pos == position || OffsetToRightShoulder(s).position == position))
                {
                    return true;
                }

                Vector3 nearestStreet = World.GetNextPositionOnStreet(position);
                return nearestStreet != Vector3.Zero && nearestStreet.DistanceTo(position) <= 50f;
            }
            catch
            {
                return false;
            }
        }
    }
}
