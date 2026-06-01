using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Rage;
using Rage.Native;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using LSPD_First_Response.Engine.Scripting.Entities;
using System.Drawing;

namespace _1803StandardCallouts
{
    [CalloutInfo("SVPD Traffic Stop Backup Required", CalloutProbability.Medium)]
    public class TrafficStopBackupSVPD : Callout
    {
        private static readonly string[] CopList = { "S_M_Y_COP_01", "S_F_Y_COP_01" };
        private static string[] CopCars; // Will be loaded from INI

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
        private LHandle _pursuit;
        private bool _pursuitCreated;
        private bool _scene1, _scene2, _scene3, _scene4;
        private bool _notificationDisplayed;
        private static readonly Random Rnd = new Random();

        // Scene 1 entities
        private Vehicle _towTruck;
        private Ped _towDriver;

        // ================= INI LOADER =================
        private static string[] LoadCopCars()
        {
            string iniPath = @"plugins\LSPDFR\1803 Standard Callouts.ini";

            if (!File.Exists(iniPath))
            {
                Game.LogTrivial("[TrafficStopBackup] INI not found, using POLICE fallback.");
                return new[] { "POLICE" };
            }

            InitializationFile ini = new InitializationFile(iniPath);
            ini.Create();

            string raw = ini.ReadString("SVPD", "Vehicles", "POLICE");

            return raw
                .Split(',')
                .Select(v => v.Trim())
                .Where(v => !string.IsNullOrEmpty(v))
                .ToArray();
        }

        public override bool OnBeforeCalloutDisplayed()
        {
            CopCars = LoadCopCars();

            Tuple<Vector3, float>[] spawnLocations =
            {
                Tuple.Create(new Vector3(2471.31f, 2929.05f, 40.33f), 310.99f),
                Tuple.Create(new Vector3(2863.36f, 4293.89f, 49.90f), 196.62f),
                Tuple.Create(new Vector3(2735.24f, 5010.83f, 37.16f), 198.05f),
                Tuple.Create(new Vector3(2472.64f, 5663.70f, 44.89f), 22.88f),
                Tuple.Create(new Vector3(2484.76f, 5510.42f, 44.35f), 197.49f),
                Tuple.Create(new Vector3(2530.93f, 5096.61f, 43.68f), 76.28f),
                Tuple.Create(new Vector3(2790.46f, 3310.48f, 55.52f), 136.57f),
                Tuple.Create(new Vector3(1440.29f, 6480.21f, 20.32f), 75.15f),
                Tuple.Create(new Vector3(409.85f, 6558.41f, 26.93f), 264.48f),
                Tuple.Create(new Vector3(-592.75f, 5673.12f, 38.02f), 154.79f),
                Tuple.Create(new Vector3(-1433.77f, 5049.10f, 61.01f), 300.36f),
                Tuple.Create(new Vector3(-2244.31f, 4294.07f, 46.78f), 147.23f)
            };

            int nearestIndex = 0;
            float nearestDist = float.MaxValue;

            for (int i = 0; i < spawnLocations.Length; i++)
            {
                float dist = Game.LocalPlayer.Character.Position.DistanceTo(spawnLocations[i].Item1);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestIndex = i;
                }
            }

            var location = LocationChooser.GetClosestTrafficStopLocation("SVPD", 2000f);
            _spawnPoint = location.position;
            float spawnHeading = location.heading;

            // Spawn vehicles
            _vCop = new Vehicle(CopCars[Rnd.Next(CopCars.Length)], _spawnPoint, spawnHeading);
            _vV = new Vehicle(VCars[Rnd.Next(VCars.Length)], _vCop.GetOffsetPosition(new Vector3(0f, 10f, 0f)), _vCop.Heading);

            _vCop.IsSirenOn = true;
            _vCop.IsSirenSilent = true;

            // Pick scenario
            int scenario = Rnd.Next(1, 5);
            _scene1 = scenario == 1;
            _scene2 = scenario == 2;
            _scene3 = scenario == 3;
            _scene4 = scenario == 4;

            // Show callout
            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 100f);
            CalloutMessage = "Traffic Stop Backup Required";
            CalloutPosition = _spawnPoint;

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification(
                "web_lossantospolicedept", "web_lossantospolicedept",
                "~w~Backup Required", "~y~Traffic Stop",
                "~b~Dispatch:~w~ Officer requests backup for a traffic stop.");

            _cop = new Ped(CopList[Rnd.Next(CopList.Length)], _spawnPoint, 0f)
            {
                IsPersistent = true,
                BlockPermanentEvents = true
            };
            _cop.Inventory.GiveNewWeapon("WEAPON_PISTOL", 500, true);
            _cop.WarpIntoVehicle(_vCop, -1);

            _v = new Ped(_spawnPoint)
            {
                IsPersistent = true,
                BlockPermanentEvents = true
            };
            _v.WarpIntoVehicle(_vV, -1);

            _blip = new Blip(_vCop);
            _blip.Color = Color.Green;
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
                    }
                });
            }

            // SCENE 2
            if (_scene2 && !_notificationDisplayed && _cop.DistanceTo(player) < 25f && player.IsOnFoot)
            {
                _notificationDisplayed = true;
                GameFiber.StartNew(() =>
                {
                    _cop.Tasks.LeaveVehicle(_vCop, LeaveVehicleFlags.LeaveDoorOpen);
                    GameFiber.Wait(600);
                    Game.DisplayNotification("You are now in control on the traffic stop");
                    GameFiber.Wait(600);
                    Functions.DisplayVehicleRecord(_vV, true);
                });
            }

            // SCENE 3 Pursuit
            if (_scene3 && !_pursuitCreated && _cop.DistanceTo(player) < 25f)
            {
                _pursuitCreated = true;
                GameFiber.StartNew(() =>
                {
                    _v.Tasks.CruiseWithVehicle(40f, VehicleDrivingFlags.Emergency);
                    _pursuit = Functions.CreatePursuit();
                    Functions.AddPedToPursuit(_pursuit, _v);
                    Functions.SetPursuitIsActiveForPlayer(_pursuit, true);
                });
            }

            // ---------------- SCENE 4: COP WALKS TO DRIVER SIDE, WRITES TICKET, RETURNS AND ENTERS VEHICLE ----------------
            if (_scene4 && !_notificationDisplayed && _cop.DistanceTo(player) < 25f)
            {
                _notificationDisplayed = true;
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
                                Game.LogTrivial("[Scene4] Warping cop into vehicle...");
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
                            Game.LogTrivial("[Scene4] Cop never entered vehicle, ending callout...");
                            End();
                        }
                    }
                    catch (Exception e)
                    {
                        Game.LogTrivial($"[TrafficStopBackupSVPD] Scene 4 Error: {e.Message}");
                        Game.LogTrivial($"[TrafficStopBackupSVPD] Stack trace: {e.StackTrace}");
                        End();
                    }
                });
            }

            if (player.IsDead || (_v && (_v.IsDead || Functions.IsPedArrested(_v))))
                End();

            base.Process();
        }

        // End callout
        public override void End()
        {
            if (_cop) _cop.Dismiss();
            if (_v) _v.Dismiss();
            if (_vV) _vV.Dismiss();
            if (_vCop) _vCop.Dismiss();
            if (_blip) _blip.Delete();
            if (_towTruck) _towTruck.Dismiss();
            if (_towDriver) _towDriver.Dismiss();

            Game.DisplayNotification(
                "web_lossantospolicedept", "web_lossantospolicedept",
                "~w~Traffic Stop", "~y~Backup Request",
                "~b~You:~w~ Dispatch, we're Code 4. Show me 10-8.");

            base.End();
        }

       
    }
}
