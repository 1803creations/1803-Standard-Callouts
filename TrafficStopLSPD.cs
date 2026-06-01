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
    [CalloutInfo("LSPD Traffic Stop Backup Required", CalloutProbability.Medium)]
    public class TrafficStopBackupLSPD : Callout
    {
        private static readonly string[] CopList = { "S_M_Y_COP_01", "S_F_Y_COP_01" };
        private static string[] CopCars;

        protected virtual string AgencyCode => "LSPD";
        protected virtual string AgencyDisplayName => "LSPD";
        protected virtual string AgencyLogName => "TrafficStopBackupLSPD";
        protected virtual string VehicleIniSection => "LSPD";
        protected virtual string VehicleFallback => "POLICE,POLICE2,POLICE3";
        protected virtual Color RouteColor => Color.Blue;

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
        private string[] LoadCopCars()
        {
            string iniPath = @"plugins\LSPDFR\1803 Standard Callouts.ini";

            if (!File.Exists(iniPath))
            {
                Game.LogTrivial($"[{AgencyLogName}] INI not found, using POLICE fallback.");
                return new[] { "POLICE" };
            }

            InitializationFile ini = new InitializationFile(iniPath);
            ini.Create();

            string raw = ini.ReadString(VehicleIniSection, "Vehicles", VehicleFallback);

            return raw.Split(',')
                      .Select(v => v.Trim())
                      .Where(v => !string.IsNullOrEmpty(v))
                      .ToArray();
        }

        public override bool OnBeforeCalloutDisplayed()
        {
            // Load LSPD vehicles from INI
            CopCars = LoadCopCars();
            Game.LogTrivial($"[{AgencyLogName}] Loaded {CopCars.Length} {AgencyDisplayName} vehicles from INI");

            var location = LocationChooser.GetClosestTrafficStopLocation(AgencyCode, 2000f);
            _spawnPoint = location.position;
            _spawnHeading = location.heading;

            if (_spawnPoint == Vector3.Zero)
            {
                Game.LogTrivial($"[{AgencyLogName}] Failed to get {AgencyDisplayName} location");
                return false;
            }

            Game.LogTrivial($"[{AgencyLogName}] Using {AgencyDisplayName} location at X={_spawnPoint.X:F1}, Y={_spawnPoint.Y:F1}, Z={_spawnPoint.Z:F1}, Heading={_spawnHeading:F1}");

            // Spawn LSPD vehicle
            _vCop = new Vehicle(CopCars[Rnd.Next(CopCars.Length)], _spawnPoint, _spawnHeading);
            if (!_vCop.Exists())
            {
                Game.LogTrivial($"[{AgencyLogName}] Failed to spawn {AgencyDisplayName} vehicle");
                return false;
            }

            // Spawn suspect vehicle in front of LSPD vehicle
            _vV = new Vehicle(VCars[Rnd.Next(VCars.Length)],
                              _vCop.GetOffsetPosition(new Vector3(0f, 10f, 0f)),
                              _vCop.Heading);

            if (!_vV.Exists())
            {
                Game.LogTrivial($"[{AgencyLogName}] Failed to spawn suspect vehicle");
                _vCop.Delete();
                return false;
            }

            // Set LSPD vehicle lights
            _vCop.IsSirenOn = true;
            _vCop.IsSirenSilent = true;

            // Random scenario selection
            int scenario = Rnd.Next(1, 5);
            _scene1 = scenario == 1;
            _scene2 = scenario == 2;
            _scene3 = scenario == 3;
            _scene4 = scenario == 4;

            Game.LogTrivial($"[{AgencyLogName}] Selected scenario {scenario}");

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
                $"~b~Dispatch:~w~ {AgencyDisplayName} officer requests backup for a traffic stop.");

            // Spawn LSPD officer
            _cop = new Ped(CopList[Rnd.Next(CopList.Length)], _spawnPoint, _spawnHeading)
            {
                IsPersistent = true,
                BlockPermanentEvents = true
            };

            if (!_cop.Exists())
            {
                Game.LogTrivial($"[{AgencyLogName}] Failed to spawn {AgencyDisplayName} officer");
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
                Game.LogTrivial($"[{AgencyLogName}] Failed to spawn suspect");
                _cop.Delete();
                _vCop.Delete();
                _vV.Delete();
                return false;
            }

            _v.WarpIntoVehicle(_vV, -1);

            // Create route blip
            _blip = new Blip(_vCop)
            {
                Color = RouteColor,
                Scale = 0.8f
            };
            _blip.EnableRoute(RouteColor);

            return base.OnCalloutAccepted();
        }

        public override void Process()
        {
            Ped player = Game.LocalPlayer.Character;

            // ---------------- SCENE 1: Tow + Taxi ----------------
            if (_scene1 && !_notificationDisplayed && _cop.DistanceTo(player) < 35f)
            {
                _notificationDisplayed = true;
                Game.LogTrivial($"[{AgencyLogName}] Starting Scene 1 (Tow + Taxi)");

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

                        Game.DisplaySubtitle("~b~Officer:~w~ We are towing this car and I am calling a Taxi for the driver...", 5000);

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
                Game.LogTrivial($"[{AgencyLogName}] Starting Scene 2 (Player takes over)");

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
                Game.LogTrivial($"[{AgencyLogName}] Starting Scene 3 (Pursuit)");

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

            // ---------------- SCENE 4: Officer writes ticket, then leaves ----------------
            if (_scene4 && !_notificationDisplayed && _cop.DistanceTo(player) < 25f)
            {
                _notificationDisplayed = true;
                Game.LogTrivial($"[{AgencyLogName}] Starting Scene 4 (Ticket writing)");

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
                        Game.DisplaySubtitle("~b~Officer:~w~ I'm writing you a ticket...", 3000);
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
                                Game.LogTrivial("[Scene4] Warping officer into vehicle...");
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
                            Game.LogTrivial("[Scene4] Officer never entered vehicle, ending callout...");
                            End();
                        }
                    }
                    catch (Exception e)
                    {
                        Game.LogTrivial($"[TrafficStopBackupLSPD] Scene 4 Error: {e.Message}");
                        Game.LogTrivial($"[TrafficStopBackupLSPD] Stack trace: {e.StackTrace}");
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
                    $"~b~You:~w~ Dispatch, {AgencyDisplayName} is Code 4. Show me 10-8.");

                Game.LogTrivial($"[{AgencyLogName}] Callout ended");
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[{AgencyLogName}] Error in End(): {ex.Message}");
            }

            base.End();
        }
    }
}
