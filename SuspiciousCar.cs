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
    [CalloutInfo("Suspicious Vehicle", CalloutProbability.Medium)]
    public class SuspiciousVehicle : Callout
    {
        private Vector3 _spawnPoint;
        private float _spawnHeading;

        private Vehicle _suspiciousVehicle;
        private Ped _driver;
        private Blip _vehicleBlip;
        private Blip _sceneBlip;

        private int _scenario;
        private bool _calloutEnded = false;
        private bool _driverFled = false;
        private bool _interactionStarted = false;
        private DateTime _interactionStartTime;
        private bool _medicalCalled = false;

        // LSPDFR pursuit handle
        private LHandle _pursuit = null;

        private static readonly Random Rnd = new Random();

        // Vehicle models - various civilian vehicles
        private readonly string[] VEHICLE_MODELS = {
            "BUFFALO", "FELON", "SENTINEL", "DOMINATOR", "RAPIDGT",
            "COQUETTE", "ASTEROPE", "WASHINGTON", "TAILGATER", "F620",
            "PREMIER", "INTRUDER", "PRIMO", "STANIER", "STRATUM", "FUGITIVE", "SURGE"
        };

        // Ped models
        private readonly string[] PED_MODELS = {
            "A_M_Y_Business_01", "A_M_Y_Business_02", "A_M_Y_Business_03",
            "A_F_Y_Business_01", "A_F_Y_Business_02", "A_F_Y_Business_03",
            "A_M_M_Business_01", "A_M_M_Hillbilly_01", "A_M_M_Hillbilly_02"
        };

        // ================= SETUP =================
        public override bool OnBeforeCalloutDisplayed()
        {
            var loc = LocationChooser.GetRandomLocation(300f, 1000f);
            _spawnPoint = loc.position;
            _spawnHeading = loc.heading;

            CalloutPosition = _spawnPoint;
            CalloutMessage = "Suspicious Vehicle";
            CalloutAdvisory = "Check on vehicle stopped on highway shoulder";

            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 60f);
            AddMinimumDistanceCheck(150f, _spawnPoint);

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification("~b~Dispatch:~w~ Vehicle reported stopped on highway shoulder. Investigate.");

            // Randomly choose a scenario (1-4)
            _scenario = Rnd.Next(1, 5);

            SetupVehicle();

            _sceneBlip = new Blip(_spawnPoint, 40f);
            _sceneBlip.Color = Color.Yellow;
            _sceneBlip.EnableRoute(Color.Yellow);
            _sceneBlip.Name = "Suspicious Vehicle";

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

            // Scenario 2: Driver on phone
            if (_scenario == 2 && _driver != null && _driver.Exists() && !_interactionStarted)
            {
                if (distanceToScene < 20f)
                {
                    if (!_interactionStarted)
                    {
                        _interactionStarted = true;
                        _interactionStartTime = DateTime.Now;
                        Game.DisplayHelp("Approaching driver on phone...");
                    }
                }

                if (_interactionStarted)
                {
                    double elapsedSeconds = (DateTime.Now - _interactionStartTime).TotalSeconds;

                    if (elapsedSeconds >= 5 && elapsedSeconds < 6)
                    {
                        // Driver speaks
                        Game.DisplaySubtitle("Driver: ~b~Just a minute officer... *finishes call*");
                        GameFiber.StartNew(() =>
                        {
                            GameFiber.Sleep(2000);
                            Game.DisplaySubtitle("Driver: ~b~Sorry about that. Had to take an important call.");
                        });
                    }
                }
            }

            // Scenario 3: Medical attention
            if (_scenario == 3 && _driver != null && _driver.Exists())
            {
                if (distanceToScene < 15f && !_medicalCalled)
                {
                    _medicalCalled = true;
                    Game.DisplayNotification("~r~Medical Emergency:~w~ Driver appears unconscious. Requesting EMS.");

                    // Make driver appear passed out - simple method
                    _driver.Health = 20;

                    // Add EMS notification after delay
                    GameFiber.StartNew(() =>
                    {
                        GameFiber.Sleep(5000);
                        if (!_calloutEnded)
                        {
                            Game.DisplayNotification("~b~Dispatch:~w~ EMS en route to your location. ETA 2 minutes.");
                        }
                    });
                }
            }

            // Scenario 4: Driver flees
            if (_scenario == 4 && _driver != null && _driver.Exists() && !_driverFled)
            {
                if (distanceToScene < 30f)
                {
                    MakeDriverFlee();
                }

                // Update vehicle blip position if fleeing
                if (_driverFled && _vehicleBlip != null && _vehicleBlip.Exists() && _suspiciousVehicle.Exists())
                {
                    _vehicleBlip.Position = _suspiciousVehicle.Position;
                }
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

        // ================= VEHICLE SETUP =================
        private void SetupVehicle()
        {
            try
            {
                string vehicleModel = VEHICLE_MODELS[Rnd.Next(VEHICLE_MODELS.Length)];

                // Position vehicle on shoulder (slightly off road)
                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 rightDir = new Vector3(
                    (float)Math.Cos(rad),
                    (float)Math.Sin(rad),
                    0f
                );

                // Move vehicle to shoulder (right side of road)
                Vector3 vehiclePos = _spawnPoint + (rightDir * 5f);

                _suspiciousVehicle = new Vehicle(vehicleModel, vehiclePos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsEngineOn = false
                };

                if (!_suspiciousVehicle.Exists()) return;

                // Setup based on scenario
                switch (_scenario)
                {
                    case 1: // Empty car
                        SetupScenario1();
                        break;
                    case 2: // Driver on phone
                        SetupScenario2();
                        break;
                    case 3: // Medical attention
                        SetupScenario3();
                        break;
                    case 4: // Driver flees
                        SetupScenario4();
                        break;
                }

                // Add vehicle blip
                _vehicleBlip = _suspiciousVehicle.AttachBlip();
                _vehicleBlip.Color = Color.Orange;
                _vehicleBlip.Name = "Suspicious Vehicle";
                _vehicleBlip.Scale = 0.8f;
            }
            catch { }
        }

        private void SetupScenario1()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Vehicle appears abandoned on shoulder.");

                // Simple method to indicate open door - just leave driver out of car
                // We won't spawn driver at all for empty car scenario

                // Add some items to make it look suspicious
                if (Rnd.NextDouble() > 0.5)
                {
                    // Just notify about luggage
                    Game.DisplayHelp("~y~Note:~w~ Luggage found near vehicle. Vehicle appears abandoned.");
                }

                Game.DisplayHelp("Investigate abandoned vehicle. Check for registration and signs of trouble.");
            }
            catch { }
        }

        private void SetupScenario2()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Driver appears to be on cell phone in vehicle.");

                // Spawn driver
                Vector3 driverPos = _suspiciousVehicle.GetOffsetPosition(new Vector3(-1f, 0f, 0f));
                _driver = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], driverPos, _spawnHeading + 90f)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.WarpIntoVehicle(_suspiciousVehicle, -1);

                    // Make driver appear to be on phone - use basic animation
                    _driver.Tasks.Clear();
                    _driver.Tasks.StandStill(-1);

                    // Turn on interior light if available
                    try
                    {
                        _suspiciousVehicle.IsInteriorLightOn = true;
                    }
                    catch { }
                }

                Game.DisplayHelp("Driver appears to be on phone. Approach and investigate.");
            }
            catch { }
        }

        private void SetupScenario3()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Driver appears unresponsive in vehicle.");

                // Spawn driver
                Vector3 driverPos = _suspiciousVehicle.GetOffsetPosition(new Vector3(-1f, 0f, 0f));
                _driver = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], driverPos, _spawnHeading + 90f)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.WarpIntoVehicle(_suspiciousVehicle, -1);

                    // Make driver appear slumped over wheel
                    _driver.Health = 25;
                    _driver.Tasks.Clear();
                    _driver.Tasks.StandStill(-1);

                    // Simple head position - just turn slightly
                    _driver.Heading = _suspiciousVehicle.Heading - 30f;
                }

                Game.DisplayHelp("Driver appears unresponsive. Check for medical emergency.");
            }
            catch { }
        }

        private void SetupScenario4()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Occupant in vehicle appears nervous. Use caution.");

                // Spawn driver
                Vector3 driverPos = _suspiciousVehicle.GetOffsetPosition(new Vector3(-1f, 0f, 0f));
                _driver = new Ped(PED_MODELS[Rnd.Next(PED_MODELS.Length)], driverPos, _spawnHeading + 90f)
                {
                    IsPersistent = true,
                    IsInvincible = false,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.WarpIntoVehicle(_suspiciousVehicle, -1);

                    // Keep engine off initially
                    _suspiciousVehicle.IsEngineOn = false;

                    // Make driver look around nervously
                    _driver.Tasks.Clear();
                    _driver.Tasks.StandStill(-1);
                }

                Game.DisplayHelp("Approach with caution. Occupant appears suspicious.");
            }
            catch { }
        }

        // ================= HELPER METHODS =================
        private void MakeDriverFlee()
        {
            try
            {
                if (_driverFled) return;
                _driverFled = true;

                if (_driver != null && _driver.Exists() && _suspiciousVehicle != null && _suspiciousVehicle.Exists())
                {
                    Game.DisplayNotification("~r~Vehicle fleeing!~w~ In pursuit.");

                    // Start engine and flee
                    _suspiciousVehicle.IsEngineOn = true;

                    // Clear driver tasks
                    _driver.Tasks.Clear();

                    // Calculate flee direction (forward along highway)
                    float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                    Vector3 fleeDir = new Vector3(
                        (float)Math.Sin(rad),
                        -(float)Math.Cos(rad),
                        0f
                    );

                    Vector3 fleePosition = _suspiciousVehicle.Position + fleeDir * 1000f;

                    // Try to create LSPDFR pursuit
                    bool pursuitCreated = false;

                    try
                    {
                        // Create LSPDFR pursuit
                        _pursuit = Functions.CreatePursuit();

                        // Add the fleeing driver to the pursuit
                        Functions.AddPedToPursuit(_pursuit, _driver);

                        // Make it an active pursuit for the player
                        Functions.SetPursuitIsActiveForPlayer(_pursuit, true);

                        // Request backup for the pursuit
                        Functions.RequestBackup(
                            _suspiciousVehicle.Position,
                            LSPD_First_Response.EBackupResponseType.Pursuit,
                            LSPD_First_Response.EBackupUnitType.LocalUnit
                        );

                        // Display pursuit notification
                        Game.DisplayNotification("web_lossantospolicedept", "web_lossantospolicedept", "~b~Dispatch", "", "~r~Pursuit in Progress");
                        Game.DisplayNotification("All units respond to pursuit.");

                        pursuitCreated = true;
                    }
                    catch (Exception ex)
                    {
                        // Fallback if LSPDFR functions fail
                        Game.LogTrivial($"Failed to create LSPDFR pursuit: {ex.Message}");
                    }

                    // If LSPDFR pursuit wasn't created, use basic fleeing
                    if (!pursuitCreated)
                    {
                        FleeWithoutPursuit();
                    }

                    // Also update scene blip
                    if (_sceneBlip != null && _sceneBlip.Exists())
                    {
                        _sceneBlip.DisableRoute();
                        _sceneBlip.Delete();
                        _sceneBlip = null;
                    }
                }
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"Error in MakeDriverFlee: {ex.Message}");
                // Fallback to basic fleeing
                FleeWithoutPursuit();
            }
        }

        // Fallback fleeing method without LSPDFR pursuit system
        private void FleeWithoutPursuit()
        {
            try
            {
                if (_driver != null && _driver.Exists() && _suspiciousVehicle != null && _suspiciousVehicle.Exists())
                {
                    float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                    Vector3 fleeDir = new Vector3(
                        (float)Math.Sin(rad),
                        -(float)Math.Cos(rad),
                        0f
                    );

                    Vector3 fleePosition = _suspiciousVehicle.Position + fleeDir * 1000f;

                    // Flee aggressively
                    _driver.Tasks.DriveToPosition(fleePosition, 30f, VehicleDrivingFlags.Emergency);

                    // Change blip to red to indicate pursuit
                    if (_vehicleBlip != null && _vehicleBlip.Exists())
                    {
                        _vehicleBlip.Color = Color.Red;
                        _vehicleBlip.Name = "Fleeing Vehicle";
                        _vehicleBlip.IsFriendly = false;
                    }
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

                // If we created an LSPDFR pursuit, end it properly
                if (_pursuit != null)
                {
                    try
                    {
                        // End the LSPDFR pursuit
                        Functions.ForceEndPursuit(_pursuit);
                    }
                    catch { }
                }

                // Clean up blips
                if (_vehicleBlip != null && _vehicleBlip.Exists())
                {
                    _vehicleBlip.Delete();
                }

                if (_sceneBlip != null && _sceneBlip.Exists())
                {
                    _sceneBlip.Delete();
                }

                // Clean up entities
                // Don't clean up fleeing vehicle/driver in scenario 4 if pursuit was created
                // LSPDFR will handle cleanup of pursuit participants
                if (_scenario != 4 || _pursuit == null)
                {
                    if (_driver != null && _driver.Exists())
                    {
                        _driver.Dismiss();
                    }

                    if (_suspiciousVehicle != null && _suspiciousVehicle.Exists())
                    {
                        _suspiciousVehicle.Dismiss();
                    }
                }

                Game.DisplayNotification("~b~Dispatch:~w~ Suspicious vehicle call cleared.");
            }
            catch { }

            base.End();
        }

        public override void OnCalloutNotAccepted()
        {
            try
            {
                if (_suspiciousVehicle != null && _suspiciousVehicle.Exists())
                {
                    _suspiciousVehicle.Dismiss();
                }

                if (_driver != null && _driver.Exists())
                {
                    _driver.Dismiss();
                }
            }
            catch { }

            base.OnCalloutNotAccepted();
        }
    }
}