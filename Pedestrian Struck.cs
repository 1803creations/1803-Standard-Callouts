using System;
using System.Linq;
using System.Collections.Generic;
using Rage;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;
using System.Drawing;
using _1803StandardCallouts;

namespace _1803StandardCallouts
{
    [CalloutInfo("Pedestrian Struck", CalloutProbability.Medium)]
    public class PedestrianStruck : Callout
    {
        private Vector3 _spawnPoint;
        private float _spawnHeading;

        private Ped _victim;
        private Ped _driver;
        private Ped _witness;
        private Vehicle _strikingVehicle;
        private Blip _victimBlip;
        private Blip _vehicleBlip;
        private Blip _sceneBlip;

        private int _scenario;
        private bool _calloutEnded = false;
        private bool _driverFled = false;
        private bool _emsCalled = false;

        // Add pursuit handle for Scenario 3
        private LHandle _pursuit = null;

        private static readonly Random Rnd = new Random();

        // Vehicle models
        private readonly string[] VEHICLE_MODELS = {
            "BUFFALO", "FELON", "SENTINEL", "DOMINATOR", "RAPIDGT",
            "COQUETTE", "ASTEROPE", "WASHINGTON", "TAILGATER", "F620",
            "PREMIER", "INTRUDER", "PRIMO", "STANIER", "STRATUM", "FUGITIVE", "SURGE"
        };

        // Ped models
        private readonly string[] PED_MODELS = {
            "A_M_Y_Business_01", "A_M_Y_Business_02", "A_M_Y_Business_03",
            "A_F_Y_Business_01", "A_F_Y_Business_02", "A_F_Y_Business_03",
            "A_M_M_Business_01", "A_M_M_Hillbilly_01", "A_M_M_Hillbilly_02",
            "A_F_Y_Runner_01", "A_M_Y_Runner_01", "A_F_Y_Hiker_01", "A_M_Y_Hiker_01"
        };

        // ================= SETUP =================
        public override bool OnBeforeCalloutDisplayed()
        {
            var loc = LocationChooser.GetRandomLocation(300f, 1000f);
            _spawnPoint = loc.position;
            _spawnHeading = loc.heading;

            CalloutPosition = _spawnPoint;
            CalloutMessage = "Pedestrian Struck by Vehicle";
            CalloutAdvisory = "Respond to pedestrian struck on highway";

            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 60f);
            AddMinimumDistanceCheck(150f, _spawnPoint);

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification("~b~Dispatch:~w~ Pedestrian struck reported on highway. EMS notified.");

            // Randomly choose a scenario (1-3)
            _scenario = Rnd.Next(1, 4);

            SetupScene();

            _sceneBlip = new Blip(_spawnPoint, 50f);
            _sceneBlip.Color = Color.Red;
            _sceneBlip.EnableRoute(Color.Red);
            _sceneBlip.Name = "Pedestrian Struck";

            return base.OnCalloutAccepted();
        }

        // ================= LOOP =================
        public override void Process()
        {
            if (_calloutEnded) return;

            Ped player = Game.LocalPlayer.Character;
            if (!player.Exists() || player.IsDead)
            {
                End();
                return;
            }

            // Check player distance to scene
            float distanceToScene = player.Position.DistanceTo(_spawnPoint);

            // Scenario 3: Update fleeing vehicle blip position
            if (_scenario == 3 && _driverFled && _strikingVehicle != null && _strikingVehicle.Exists())
            {
                if (_vehicleBlip != null && _vehicleBlip.Exists())
                {
                    _vehicleBlip.Position = _strikingVehicle.Position;
                }
            }

            // Auto-call EMS when player arrives (all scenarios)
            if (distanceToScene < 30f && !_emsCalled)
            {
                _emsCalled = true;
                Game.DisplayNotification("~b~Dispatch:~w~ EMS is en route to your location. ETA 3 minutes.");
            }

            // Remove route blip when close
            if (_sceneBlip != null && _sceneBlip.Exists())
            {
                if (distanceToScene < 25f)
                {
                    _sceneBlip.DisableRoute();
                }
            }

            base.Process();
        }

        // ================= SCENE SETUP =================
        private void SetupScene()
        {
            try
            {
                // Spawn victim
                SpawnVictim();

                // Setup based on scenario
                switch (_scenario)
                {
                    case 1: // Driver stays on scene
                        SetupScenario1();
                        break;
                    case 2: // No driver, only victim
                        SetupScenario2();
                        break;
                    case 3: // Driver fled, vehicle blipped
                        SetupScenario3();
                        break;
                }
            }
            catch { }
        }

        private void SpawnVictim()
        {
            try
            {
                string victimModel = PED_MODELS[Rnd.Next(PED_MODELS.Length)];

                // Position victim in lane or on shoulder
                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 rightDir = new Vector3(
                    (float)Math.Cos(rad),
                    (float)Math.Sin(rad),
                    0f
                );

                // Victim in lane (not on shoulder)
                Vector3 victimPos = _spawnPoint + (rightDir * 1.5f);

                _victim = new Ped(victimModel, victimPos, _spawnHeading + 90f)
                {
                    IsPersistent = true,
                    IsInvincible = true, // Don't let them die before player arrives
                    BlockPermanentEvents = true
                };

                if (_victim.Exists())
                {
                    // Make victim appear injured
                    _victim.Health = 25;
                    _victim.Tasks.Clear();
                    _victim.Tasks.StandStill(-1);

                    // Victim blip
                    _victimBlip = _victim.AttachBlip();
                    _victimBlip.Color = Color.Red;
                    _victimBlip.Name = "Injured Pedestrian";
                    _victimBlip.Scale = 0.7f;
                }
            }
            catch { }
        }

        private void SetupScenario1()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Driver remains on scene. Approach with caution.");

                // Spawn striking vehicle
                string vehicleModel = VEHICLE_MODELS[Rnd.Next(VEHICLE_MODELS.Length)];

                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 rightDir = new Vector3(
                    (float)Math.Cos(rad),
                    (float)Math.Sin(rad),
                    0f
                );

                // Vehicle stopped ahead of victim
                Vector3 vehiclePos = _spawnPoint + (rightDir * 5f) + new Vector3(0f, -10f, 0f);

                _strikingVehicle = new Vehicle(vehicleModel, vehiclePos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsEngineOn = false
                };

                if (!_strikingVehicle.Exists()) return;

                // Add damage to front of vehicle
                AddVehicleDamage(_strikingVehicle);

                // Spawn driver outside vehicle, near victim
                Vector3 driverPos = _victim.Position + new Vector3(2f, 0f, 0f);

                _driver = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], driverPos, _spawnHeading + 180f)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.Tasks.Clear();
                    _driver.Tasks.StandStill(-1);

                    // Driver appears distressed
                    GameFiber.StartNew(() =>
                    {
                        GameFiber.Sleep(2000);
                        if (!_calloutEnded && _driver.Exists())
                        {
                            Game.DisplaySubtitle("Driver: ~b~Officer, I didn't see them! They just came out of nowhere!");
                        }
                    });
                }

                // Vehicle blip
                _vehicleBlip = _strikingVehicle.AttachBlip();
                _vehicleBlip.Color = Color.Blue;
                _vehicleBlip.Name = "Striking Vehicle";
                _vehicleBlip.Scale = 0.8f;

                Game.DisplayHelp("Driver on scene attempting to assist victim. Secure the area.");
            }
            catch { }
        }

        private void SetupScenario2()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ No vehicle on scene. Victim alone. Investigate for hit and run.");

                // No vehicle, no driver - just victim
                Game.DisplayHelp("Hit and run suspected. Victim requires immediate medical attention.");
            }
            catch { }
        }

        private void SetupScenario3()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Witness provided license plate. Vehicle last seen heading west.");

                // Spawn striking vehicle (already fled)
                string vehicleModel = VEHICLE_MODELS[Rnd.Next(VEHICLE_MODELS.Length)];

                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 vehicleDir = new Vector3(
                    (float)Math.Sin(rad),
                    -(float)Math.Cos(rad),
                    0f
                );

                // Vehicle spawns 300m away, already fleeing
                Vector3 vehicleSpawnPos = _spawnPoint + vehicleDir * 300f;

                _strikingVehicle = new Vehicle(vehicleModel, vehicleSpawnPos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsEngineOn = true
                };

                if (!_strikingVehicle.Exists()) return;

                // Add damage to front of vehicle
                AddVehicleDamage(_strikingVehicle);

                // Spawn driver
                _driver = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], vehicleSpawnPos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsInvincible = false,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.WarpIntoVehicle(_strikingVehicle, -1);

                    // Create LSPDFR pursuit for fleeing driver
                    CreatePursuitForDriver();

                    _driverFled = true;
                }

                // Spawn witness near scene
                Vector3 witnessPos = _spawnPoint + new Vector3(8f, 8f, 0f);
                _witness = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], witnessPos, _spawnHeading + 45f)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_witness.Exists())
                {
                    _witness.Tasks.StandStill(-1);

                    // Witness dialogue when player arrives
                    GameFiber.StartNew(() =>
                    {
                        Ped player = Game.LocalPlayer.Character;
                        while (!_calloutEnded && _witness.Exists())
                        {
                            if (player.Position.DistanceTo(_spawnPoint) < 25f)
                            {
                                Game.DisplaySubtitle("Witness: ~b~Officer! A silver car hit them and kept going! I got the plate!");
                                break;
                            }
                            GameFiber.Sleep(1000);
                        }
                    });
                }

                // Vehicle blip (already fleeing)
                _vehicleBlip = _strikingVehicle.AttachBlip();
                _vehicleBlip.Color = Color.Red; // Changed to red for pursuit
                _vehicleBlip.Name = "Fleeing Vehicle - Hit and Run";
                _vehicleBlip.Scale = 0.8f;
                _vehicleBlip.IsFriendly = false;

                Game.DisplayHelp("Witness provided vehicle description. Locate and stop the fleeing vehicle.");
            }
            catch { }
        }

        // ================= PURSUIT METHODS =================
        private void CreatePursuitForDriver()
        {
            try
            {
                // Try to create LSPDFR pursuit
                _pursuit = Functions.CreatePursuit();

                // Add the fleeing driver to the pursuit
                Functions.AddPedToPursuit(_pursuit, _driver);

                // Make it an active pursuit for the player
                Functions.SetPursuitIsActiveForPlayer(_pursuit, true);

                // Request backup for the pursuit
                Functions.RequestBackup(
                    _strikingVehicle.Position,
                    LSPD_First_Response.EBackupResponseType.Pursuit,
                    LSPD_First_Response.EBackupUnitType.LocalUnit
                );

                // Display pursuit notification
                Game.DisplayNotification("web_lossantospolicedept", "web_lossantospolicedept", "~b~Dispatch", "", "~r~Pursuit - Hit and Run");
                Game.DisplayNotification("All units respond to hit and run suspect.");
            }
            catch (Exception ex)
            {
                // Fallback if LSPDFR functions fail
                Game.LogTrivial($"Failed to create LSPDFR pursuit: {ex.Message}");

                // Regular fleeing as fallback
                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 vehicleDir = new Vector3(
                    (float)Math.Sin(rad),
                    -(float)Math.Cos(rad),
                    0f
                );

                Vector3 fleeTarget = _strikingVehicle.Position + vehicleDir * 1000f;
                _driver.Tasks.DriveToPosition(fleeTarget, 25f, VehicleDrivingFlags.Emergency);
            }
        }

        // ================= HELPER METHODS =================
        private void AddVehicleDamage(Vehicle vehicle)
        {
            try
            {
                if (!vehicle.Exists()) return;

                // Front-end damage
                vehicle.Health = 600;
                vehicle.EngineHealth = 400f;

                // Add some visual indication of impact
                if (Rnd.NextDouble() > 0.5)
                {
                    // Could add broken windshield effect via notification
                    GameFiber.StartNew(() =>
                    {
                        GameFiber.Sleep(3000);
                        if (!_calloutEnded)
                        {
                            Game.DisplayNotification("~o~Note:~w~ Vehicle shows front-end damage consistent with pedestrian impact.");
                        }
                    });
                }
            }
            catch { }
        }

        // ================= CLEANUP =================
        public override void End()
        {
            try
            {
                if (_calloutEnded) return;
                _calloutEnded = true;

                // If we created an LSPDFR pursuit in scenario 3, end it properly
                if (_scenario == 3 && _pursuit != null)
                {
                    try
                    {
                        // End the LSPDFR pursuit
                        Functions.ForceEndPursuit(_pursuit);
                    }
                    catch { }
                }

                // Clean up blips
                if (_victimBlip != null && _victimBlip.Exists())
                {
                    _victimBlip.Delete();
                }

                if (_vehicleBlip != null && _vehicleBlip.Exists())
                {
                    _vehicleBlip.Delete();
                }

                if (_sceneBlip != null && _sceneBlip.Exists())
                {
                    _sceneBlip.Delete();
                }

                // Clean up entities
                // Don't clean up fleeing vehicle/driver in scenario 3 if pursuit was created
                // LSPDFR will handle cleanup of pursuit participants
                if (_scenario != 3 || _pursuit == null)
                {
                    if (_driver != null && _driver.Exists())
                    {
                        _driver.Dismiss();
                    }

                    if (_strikingVehicle != null && _strikingVehicle.Exists())
                    {
                        _strikingVehicle.Dismiss();
                    }
                }

                if (_witness != null && _witness.Exists())
                {
                    _witness.Dismiss();
                }

                if (_victim != null && _victim.Exists())
                {
                    _victim.Dismiss();
                }

                Game.DisplayNotification("~b~Dispatch:~w~ Pedestrian strike call cleared. EMS handling medical.");
            }
            catch { }

            base.End();
        }

        public override void OnCalloutNotAccepted()
        {
            try
            {
                if (_victim != null && _victim.Exists())
                {
                    _victim.Dismiss();
                }

                if (_strikingVehicle != null && _strikingVehicle.Exists())
                {
                    _strikingVehicle.Dismiss();
                }

                if (_driver != null && _driver.Exists())
                {
                    _driver.Dismiss();
                }

                if (_witness != null && _witness.Exists())
                {
                    _witness.Dismiss();
                }
            }
            catch { }

            base.OnCalloutNotAccepted();
        }
    }
}