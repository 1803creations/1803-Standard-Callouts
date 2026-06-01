using System;
using System.Linq;
using System.IO;
using Rage;
using Rage.Native;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using LSPD_First_Response.Engine.Scripting.Entities;
using System.Drawing;

namespace _1803StandardCallouts
{
    [CalloutInfo("LSSD Traffic Stop Backup Required", CalloutProbability.Medium)]
    public class TrafficStopBackupLSSD : Callout
    {
        private static readonly string[] CopList = { "S_M_Y_SHERIFF_01", "S_F_Y_SHERIFF_01" };
        private static string[] CopCars;

        private static readonly string[] VCars =
        {
            "16CHARGER","BALLER","BALLER2","BISON","BISON2","BJXL","CAVALCADE","CHEETAH","COGCABRIO",
            "ASEA","ADDER","FELON","FELON2","ZENTORNO","WARRENER","RAPIDGT","INTRUDER","FELTZER2",
            "FQ2","RANCHERXL","REBEL","SCHWARZER","COQUETTE","CARBONIZZARE","EMPEROR","SULTAN",
            "EXEMPLAR","MASSACRO","DOMINATOR","ASTEROPE","PRAIRIE","NINEF","WASHINGTON","CHINO",
            "CASCO","INFERNUS","ZTYPE","DILETTANTE","VIRGO","F620","PRIMO","SULTAN","EXEMPLAR",
            "F620","FELON2","FELON","SENTINEL","WINDSOR","DOMINATOR","DUKES","GAUNTLET","VIRGO",
            "ADDER","BUFFALO","ZENTORNO","MASSACRO"
        };

        // Hardcoded LSSD Traffic Stop Locations
        private static readonly (Vector3 position, float heading)[] LSSDLocations =
        {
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
            (new Vector3(-1940.944f, 657.573f, 123.814f), 152.401f)
        };

        private Ped _cop;
        private Ped _v;
        private Vehicle _vCop;
        private Vehicle _vV;
        private Blip _blip;
        private Vector3 _spawnPoint;
        private float _spawnHeading;
        private LHandle _pursuit;
        private bool _pursuitCreated;
        private bool _scene1, _scene2, _scene3, _scene4;
        private bool _notificationDisplayed;
        private static readonly Random Rnd = new Random();

        private Vehicle _towTruck;
        private Ped _towDriver;

        // ================= INI LOADER =================
        private static string[] LoadCopCars()
        {
            string iniPath = @"plugins\LSPDFR\1803 Standard Callouts.ini";

            if (!File.Exists(iniPath))
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] INI not found, using SHERIFF fallback.");
                return new[] { "SHERIFF" };
            }

            InitializationFile ini = new InitializationFile(iniPath);
            ini.Create();

            string raw = ini.ReadString("LSSD", "Vehicles", "SHERIFF,SHERIFF2");

            return raw.Split(',')
                      .Select(v => v.Trim())
                      .Where(v => !string.IsNullOrEmpty(v))
                      .ToArray();
        }

        // ================= Get Closest LSSD Location =================
        private static (Vector3 position, float heading) GetClosestLSSDLocation(float maxDistance = 2000f)
        {
            try
            {
                Vector3 playerPos = Game.LocalPlayer.Character.Position;

                // Find closest spawn within max distance
                var closest = LSSDLocations
                    .Where(s => s.position.DistanceTo(playerPos) <= maxDistance)
                    .OrderBy(s => s.position.DistanceTo(playerPos))
                    .FirstOrDefault();

                if (closest.position != Vector3.Zero)
                {
                    float distance = closest.position.DistanceTo(playerPos);
                    Game.LogTrivial($"[TrafficStopBackupLSSD] Closest LSSD location at {distance:F0}m away");
                    return closest;
                }
                else
                {
                    // Fallback to random if none within range
                    Game.LogTrivial($"[TrafficStopBackupLSSD] No LSSD locations within {maxDistance}m, picking random.");
                    var fallback = LSSDLocations[Rnd.Next(LSSDLocations.Length)];
                    float distance = fallback.position.DistanceTo(playerPos);
                    Game.LogTrivial($"[TrafficStopBackupLSSD] Random fallback at {distance:F0}m away");
                    return fallback;
                }
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[TrafficStopBackupLSSD] Error getting location: {ex.Message}");
                // Return first location as fallback
                return LSSDLocations[0];
            }
        }

        public override bool OnBeforeCalloutDisplayed()
        {
            // Load LSSD vehicles from INI
            CopCars = LoadCopCars();
            Game.LogTrivial($"[TrafficStopBackupLSSD] Loaded {CopCars.Length} LSSD vehicles from INI");

            var location = LocationChooser.GetClosestTrafficStopLocation("LSSD", 2000f);
            _spawnPoint = location.position;
            _spawnHeading = location.heading;

            if (_spawnPoint == Vector3.Zero)
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] Failed to get LSSD location");
                return false;
            }

            Game.LogTrivial($"[TrafficStopBackupLSSD] Using LSSD location at X={_spawnPoint.X:F1}, Y={_spawnPoint.Y:F1}, Z={_spawnPoint.Z:F1}, Heading={_spawnHeading:F1}");

            // Spawn LSSD vehicle
            _vCop = new Vehicle(CopCars[Rnd.Next(CopCars.Length)], _spawnPoint, _spawnHeading);
            if (!_vCop.Exists())
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] Failed to spawn LSSD vehicle");
                return false;
            }

            // Spawn suspect vehicle in front of LSSD vehicle
            _vV = new Vehicle(VCars[Rnd.Next(VCars.Length)],
                              _vCop.GetOffsetPosition(new Vector3(0f, 10f, 0f)),
                              _vCop.Heading);

            if (!_vV.Exists())
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] Failed to spawn suspect vehicle");
                _vCop.Delete();
                return false;
            }

            // Set LSSD vehicle lights
            _vCop.IsSirenOn = true;
            _vCop.IsSirenSilent = true;

            // Random scenario selection
            int scenario = Rnd.Next(1, 5);
            _scene1 = scenario == 1;
            _scene2 = scenario == 2;
            _scene3 = scenario == 3;
            _scene4 = scenario == 4;

            Game.LogTrivial($"[TrafficStopBackupLSSD] Selected scenario {scenario}");

            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 100f);
            CalloutMessage = "Traffic Stop Backup Required";
            CalloutPosition = _spawnPoint;

            // Play dispatch audio
            Functions.PlayScannerAudioUsingPosition(
                "ATTENTION_ALL_UNITS IN_OR_ON_POSITION CRIME_SUSPECT_ON_THE_RUN",
                _spawnPoint
            );

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification(
                "web_lossantospolicedept", "web_lossantospolicedept",
                "~w~Backup Required", "~y~Traffic Stop",
                "~b~Dispatch:~w~ LSSD deputy requests backup for a traffic stop.");

            // Spawn LSSD deputy
            _cop = new Ped(CopList[Rnd.Next(CopList.Length)], _spawnPoint, _spawnHeading)
            {
                IsPersistent = true,
                BlockPermanentEvents = true
            };

            if (!_cop.Exists())
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] Failed to spawn LSSD deputy");
                _vCop.Delete();
                _vV.Delete();
                return false;
            }

            _cop.Inventory.GiveNewWeapon("WEAPON_PISTOL", 500, true);
            _cop.WarpIntoVehicle(_vCop, -1);

            // Spawn suspect
            _v = new Ped(_spawnPoint)
            {
                IsPersistent = true,
                BlockPermanentEvents = true
            };

            if (!_v.Exists())
            {
                Game.LogTrivial("[TrafficStopBackupLSSD] Failed to spawn suspect");
                _cop.Delete();
                _vCop.Delete();
                _vV.Delete();
                return false;
            }

            _v.WarpIntoVehicle(_vV, -1);

            // Create route blip
            _blip = new Blip(_vCop)
            {
                Color = Color.Green,
                Scale = 0.8f
            };
            _blip.EnableRoute(Color.Green);

            return base.OnCalloutAccepted();
        }

        public override void Process()
        {
            Ped player = Game.LocalPlayer.Character;

            // ---------------- SCENE 1: Tow + Taxi ----------------
            if (_scene1 && !_notificationDisplayed && _cop.DistanceTo(player) < 35f)
            {
                _notificationDisplayed = true;
                Game.LogTrivial("[TrafficStopBackupLSSD] Starting Scene 1 (Tow + Taxi)");

                GameFiber.StartNew(() =>
                {
                    try
                    {
                        // Stop pulled-over vehicle
                        if (_vV.Exists())
                        {
                            _vV.IsEngineOn = false;
                            NativeFunction.CallByName<uint>("SET_VEHICLE_FORWARD_SPEED", _vV, 0f);
                            _vV.Position -= _vV.ForwardVector * 0.5f;
                        }

                        // Cop and suspect exit vehicles
                        if (_cop.Exists() && _cop.IsInAnyVehicle(false))
                            _cop.Tasks.LeaveVehicle(_vCop, LeaveVehicleFlags.LeaveDoorOpen);

                        if (_v.Exists() && _v.IsInAnyVehicle(false))
                            _v.Tasks.LeaveVehicle(_vV, LeaveVehicleFlags.LeaveDoorOpen);

                        GameFiber.Wait(500);

                        // Position them beside car
                        Vector3 sidePos = _vV.GetOffsetPositionRight(1.5f);
                        _cop.Position = sidePos + new Vector3(0.2f, 0f, 0f);
                        _v.Position = sidePos + new Vector3(-0.2f, 0f, 0f);

                        NativeFunction.CallByName<uint>("TASK_TURN_PED_TO_FACE_ENTITY", _cop, _v, -1);
                        NativeFunction.CallByName<uint>("TASK_TURN_PED_TO_FACE_ENTITY", _v, _cop, -1);

                        _cop.Tasks.PlayAnimation("amb@world_human_cop_idles@male@idle_a", "idle_b", 1f, AnimationFlags.Loop);
                        _v.Tasks.PlayAnimation("gestures@m@standing@casual", "gesture_point", 1f, AnimationFlags.Loop);

                        GameFiber.Wait(1000);

                        Game.DisplaySubtitle("~b~Deputy:~w~ We are towing this car and I am calling a Taxi for the driver...", 5000);

                        // Tow Truck
                        Vector3 towPos = _vV.GetOffsetPositionFront(8f);
                        _towTruck = new Vehicle("TOWTRUCK2", towPos, _vV.Heading)
                        {
                            IsPersistent = true,
                            IsEngineOn = true,
                            IsSirenOn = true
                        };

                        GameFiber.Wait(500);

                        // Tow Driver
                        Vector3 driverPos = _towTruck.Position + new Vector3(0f, 0f, 1f);
                        _towDriver = new Ped("S_M_M_AutoShop_01", driverPos, _towTruck.Heading)
                        {
                            IsPersistent = true,
                            BlockPermanentEvents = true
                        };

                        GameFiber.Wait(500);
                        _towDriver.WarpIntoVehicle(_towTruck, -1);
                        GameFiber.Wait(1000);

                        if (_towTruck.Exists() && _vV.Exists())
                            NativeFunction.CallByName<uint>("SET_VEHICLE_TOW_TRUCK_VEHICLE", _towTruck, _vV);

                        // Tow truck drives away
                        _towDriver.Tasks.CruiseWithVehicle(15f, VehicleDrivingFlags.Emergency);

                        // Taxi spawn
                        Vector3 taxiSpawn = _v.Position.Around(10f);
                        Vehicle taxi = new Vehicle("TAXI", taxiSpawn, _v.Heading);
                        Ped taxiDriver = new Ped("S_M_Y_CabDriver_01", taxiSpawn, _v.Heading)
                        {
                            IsPersistent = true
                        };
                        taxiDriver.WarpIntoVehicle(taxi, -1);

                        GameFiber.Wait(500);

                        // Ped enters taxi
                        if (_v.Exists() && taxi.Exists())
                        {
                            _v.Tasks.Clear();
                            _v.WarpIntoVehicle(taxi, -1);
                            _v.Tasks.CruiseWithVehicle(20f, VehicleDrivingFlags.None);
                        }

                        // End callout when ped is far
                        GameFiber.StartNew(() =>
                        {
                            while (_v && _v.Exists())
                            {
                                if (_v.DistanceTo(Game.LocalPlayer.Character.Position) > 100f)
                                {
                                    End();
                                    break;
                                }
                                GameFiber.Yield();
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        Game.LogTrivial($"[Scene1] Error: {ex}");
                        End();
                    }
                });
            }

            // ---------------- SCENE 2: Player takes over traffic stop ----------------
            if (_scene2 && !_notificationDisplayed && _cop.DistanceTo(player) < 25f && player.IsOnFoot)
            {
                _notificationDisplayed = true;
                Game.LogTrivial("[TrafficStopBackupLSSD] Starting Scene 2 (Player takes over)");

                GameFiber.StartNew(() =>
                {
                    try
                    {
                        _cop.Tasks.LeaveVehicle(_vCop, LeaveVehicleFlags.LeaveDoorOpen);
                        GameFiber.Wait(600);
                        Game.DisplayNotification("You are now in control of the traffic stop");
                        GameFiber.Wait(600);
                        Functions.DisplayVehicleRecord(_vV, true);
                    }
                    catch (Exception ex)
                    {
                        Game.LogTrivial($"[Scene2] Error: {ex}");
                    }
                });
            }

            // ---------------- SCENE 3: Pursuit ----------------
            if (_scene3 && !_pursuitCreated && _cop.DistanceTo(player) < 25f)
            {
                _pursuitCreated = true;
                Game.LogTrivial("[TrafficStopBackupLSSD] Starting Scene 3 (Pursuit)");

                GameFiber.StartNew(() =>
                {
                    try
                    {
                        // Suspect flees
                        _v.Tasks.CruiseWithVehicle(40f, VehicleDrivingFlags.Emergency);

                        // Create pursuit
                        _pursuit = Functions.CreatePursuit();
                        Functions.AddPedToPursuit(_pursuit, _v);
                        Functions.SetPursuitIsActiveForPlayer(_pursuit, true);

                        // Request backup
                        Functions.RequestBackup(
                            Game.LocalPlayer.Character.Position,
                            LSPD_First_Response.EBackupResponseType.Pursuit,
                            LSPD_First_Response.EBackupUnitType.LocalUnit
                        );
                    }
                    catch (Exception ex)
                    {
                        Game.LogTrivial($"[Scene3] Error: {ex}");
                    }
                });
            }

            // ---------------- SCENE 4: Deputy writes ticket, then leaves ----------------
            if (_scene4 && !_notificationDisplayed && _cop.DistanceTo(player) < 25f)
            {
                _notificationDisplayed = true;
                Game.LogTrivial("[TrafficStopBackupLSSD] Starting Scene 4 (Ticket writing)");

                GameFiber.StartNew(() =>
                {
                    try
                    {
                        // Exit cop's vehicle
                        if (_cop.Exists() && _cop.IsInAnyVehicle(false))
                        {
                            _cop.Tasks.LeaveVehicle(_vCop, LeaveVehicleFlags.LeaveDoorOpen);
                            GameFiber.Wait(1500);
                        }

                        GameFiber.Wait(500);

                        // Walk to driver side of pulled-over car
                        Vector3 driverSide = _vV.GetOffsetPosition(new Vector3(-1f, 0f, 0f));

                        // Clear any existing tasks first
                        _cop.Tasks.Clear();

                        // Use native function to walk to position
                        NativeFunction.CallByName<uint>("TASK_GO_TO_COORD_ANY_MEANS", _cop,
                            driverSide.X, driverSide.Y, driverSide.Z,
                            1.0f, 0, 0, 786603, -1f);

                        // Wait until cop reaches the position
                        int timeout = 0;
                        while (_cop.Exists() && _cop.DistanceTo(driverSide) > 1.5f && timeout < 100)
                        {
                            GameFiber.Wait(100);
                            timeout++;
                        }

                        // Face the vehicle
                        if (_cop.Exists() && _vV.Exists())
                        {
                            NativeFunction.CallByName<uint>("TASK_TURN_PED_TO_FACE_ENTITY", _cop, _vV, -1);
                            GameFiber.Wait(800);
                        }

                        // Simulate writing a ticket
                        if (_cop.Exists())
                        {
                            _cop.Tasks.PlayAnimation("amb@world_human_clipboard@male@idle_b", "idle_b", 1.0f, AnimationFlags.Loop);
                        }
                        GameFiber.Wait(10000);

                        // Show notification
                        Game.DisplaySubtitle("~b~Deputy:~w~ I'm writing you a ticket...", 3000);
                        GameFiber.Wait(3000); // Wait for 3 seconds

                        // Clear animation
                        if (_cop.Exists()) _cop.Tasks.Clear();

                        // Now walk back to the COP CAR
                        // Get a position near the driver door of the cop car
                        Vector3 nearCopCar = _vCop.GetOffsetPosition(new Vector3(-1.5f, 1.5f, 0f));

                        if (_cop.Exists())
                        {
                            _cop.Tasks.Clear();
                            NativeFunction.CallByName<uint>("TASK_GO_TO_COORD_ANY_MEANS", _cop,
                                nearCopCar.X, nearCopCar.Y, nearCopCar.Z,
                                1.0f, 0, 0, 786603, -1f);
                        }

                        // Wait until near the cop car
                        timeout = 0;
                        while (_cop.Exists() && _cop.DistanceTo(nearCopCar) > 2.5f && timeout < 150)
                        {
                            GameFiber.Wait(100);
                            timeout++;
                        }

                        // Face the cop car
                        if (_cop.Exists() && _vCop.Exists())
                        {
                            _cop.Tasks.Clear();
                            NativeFunction.CallByName<uint>("TASK_TURN_PED_TO_FACE_ENTITY", _cop, _vCop, -1);
                            GameFiber.Wait(800);
                        }

                        // Try to enter the vehicle
                        if (_cop.Exists() && _vCop.Exists())
                        {
                            // First, make sure the door is accessible
                            // Open the front left door (driver door)
                            _vCop.Doors[0].Open(true); // Door index 0 is usually driver door
                            GameFiber.Wait(300);

                            // Clear any remaining tasks
                            _cop.Tasks.Clear();
                            GameFiber.Wait(100);

                            // Enter vehicle (driver seat is -1)
                            _cop.Tasks.EnterVehicle(_vCop, -1);

                            // Wait for entry
                            int enterTimeout = 0;
                            while (_cop.Exists() && _vCop.Exists() &&
                                   !_cop.IsInVehicle(_vCop, false) &&
                                   enterTimeout < 50)
                            {
                                GameFiber.Wait(100);
                                enterTimeout++;
                            }

                            // If still not in vehicle, warp them
                            if (_cop.Exists() && _vCop.Exists() && !_cop.IsInVehicle(_vCop, false))
                            {
                                Game.LogTrivial("[Scene4] Warping deputy into vehicle...");
                                _cop.WarpIntoVehicle(_vCop, -1);
                            }
                        }

                        // Make sure cop is actually in the vehicle
                        if (_cop.Exists() && _vCop.Exists() && _cop.IsInVehicle(_vCop, false))
                        {
                            // Close the door
                            _vCop.Doors[0].Close(true);

                            // Turn off siren/lights
                            _vCop.IsSirenOn = false;
                            _vCop.IsSirenSilent = true;
                            _vCop.IsEngineOn = true;

                            GameFiber.Wait(1000);

                            // Pulled-over driver drives off
                            if (_v.Exists() && _vV.Exists())
                            {
                                // Make sure suspect is in their vehicle
                                if (!_v.IsInVehicle(_vV, false))
                                {
                                    _v.WarpIntoVehicle(_vV, -1);
                                }

                                _vV.IsEngineOn = true;
                                _v.Tasks.Clear();
                                // Drive away slowly
                                Vector3 driveAwayPos = _vV.Position + _vV.ForwardVector * 100f;
                                _v.Tasks.DriveToPosition(driveAwayPos, 12f, VehicleDrivingFlags.Normal);
                            }

                            GameFiber.Wait(2000); // Wait 2 seconds

                            // Cop drives away
                            if (_cop.Exists() && _vCop.Exists())
                            {
                                _cop.Tasks.Clear();
                                // Drive away in the opposite direction
                                Vector3 driveAwayPos = _vCop.Position - _vCop.ForwardVector * 100f;
                                _cop.Tasks.DriveToPosition(driveAwayPos, 15f, VehicleDrivingFlags.Normal);
                            }

                            // End callout after 5 seconds
                            GameFiber.Wait(5000);
                            End();
                        }
                        else
                        {
                            // If cop never got in vehicle, end anyway
                            Game.LogTrivial("[Scene4] Deputy never entered vehicle, ending callout...");
                            End();
                        }
                    }
                    catch (Exception e)
                    {
                        Game.LogTrivial($"[TrafficStopBackupLSSD] Scene 4 Error: {e.Message}");
                        Game.LogTrivial($"[TrafficStopBackupLSSD] Stack trace: {e.StackTrace}");
                        End();
                    }
                });
            }

            // End conditions
            if (player.IsDead || (_v && (_v.IsDead || Functions.IsPedArrested(_v))))
                End();

            base.Process();
        }

        // End callout
        public override void End()
        {
            try
            {
                if (_cop) _cop.Dismiss();
                if (_v) _v.Dismiss();
                if (_vV) _vV.Dismiss();
                if (_vCop) _vCop.Dismiss();
                if (_blip) _blip.Delete();
                if (_towTruck) _towTruck.Dismiss();
                if (_towDriver) _towDriver.Dismiss();

                if (_pursuit != null)
                {
                    Functions.ForceEndPursuit(_pursuit);
                }

                Game.DisplayNotification(
                    "web_lossantospolicedept", "web_lossantospolicedept",
                    "~w~Traffic Stop", "~y~Backup Request",
                    "~b~You:~w~ Dispatch, LSSD is Code 4. Show me 10-8.");

                Game.LogTrivial("[TrafficStopBackupLSSD] Callout ended");
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[TrafficStopBackupLSSD] Error in End(): {ex.Message}");
            }

            base.End();
        }
    }
}
