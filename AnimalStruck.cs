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
    [CalloutInfo("Large Animal Struck", CalloutProbability.Low)]
    public class LargeAnimalStruck : Callout
    {
        private Vector3 _spawnPoint;
        private float _spawnHeading;

        private Ped _animal;
        private Ped _driver;
        private Ped _witness;
        private Vehicle _struckVehicle;
        private Blip _vehicleBlip;
        private Blip _animalBlip;

        private int _scenario;
        private bool _calloutEnded = false;
        private bool _driverFled = false;
        private bool _interactionStarted = false;
        private DateTime _interactionStartTime;

        private static readonly Random Rnd = new Random();

        // Animal models
        private readonly string[] ANIMAL_MODELS = {
            "a_c_deer",
            "a_c_boar",
            "a_c_coyote"
        };

        // Civilian vehicles - simple array
        private readonly string[] CIVILIAN_VEHICLES = {
            "ASEA", "FELON", "INFERNUS", "F620", "SENTINEL",
            "BUFFALO", "DOMINATOR", "RAPIDGT", "COQUETTE", "ASTEROPE", "WASHINGTON"
        };

        // Civilian ped models
        private readonly string[] CIVILIAN_PEDS = {
            "A_M_Y_Business_01", "A_F_Y_Hiker_01", "A_M_M_Skater_01",
            "A_F_M_Socialite_01", "A_M_Y_Business_02"
        };

        // ================= SETUP =================
        public override bool OnBeforeCalloutDisplayed()
        {
            var loc = LocationChooser.GetRandomLocation(300f, 1000f);
            _spawnPoint = loc.position;
            _spawnHeading = loc.heading;

            CalloutPosition = _spawnPoint;
            CalloutMessage = "Large Animal Struck by Vehicle";
            CalloutAdvisory = "Respond to reports of a large animal struck on the highway";

            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 60f);
            AddMinimumDistanceCheck(200f, _spawnPoint);

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification("~b~Dispatch:~w~ Animal struck reported on highway. Proceed with caution.");

            // Randomly choose a scenario (1, 2, or 3)
            _scenario = Rnd.Next(1, 4);

            SpawnAnimal();

            switch (_scenario)
            {
                case 1:
                    SetupScenario1();
                    break;
                case 2:
                    SetupScenario2();
                    break;
                case 3:
                    SetupScenario3();
                    break;
            }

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

            // Scenario 1: Driver fleeing
            if (_scenario == 1 && _struckVehicle != null && _struckVehicle.Exists() && !_driverFled)
            {
                // Make driver flee if player gets close
                if (distanceToScene < 100f)
                {
                    MakeDriverFlee();
                }

                // Update vehicle blip position
                if (_vehicleBlip != null && _vehicleBlip.Exists() && _struckVehicle.Exists())
                {
                    _vehicleBlip.Position = _struckVehicle.Position;
                }
            }

            // Scenario 3: Driver interaction
            if (_scenario == 3 && _driver != null && _driver.Exists() && !_interactionStarted)
            {
                if (distanceToScene < 15f && player.IsOnFoot)
                {
                    if (!_interactionStarted)
                    {
                        _interactionStarted = true;
                        _interactionStartTime = DateTime.Now;
                        Game.DisplayHelp("Approaching driver...");
                    }
                }
            }

            if (_interactionStarted)
            {
                double elapsedSeconds = (DateTime.Now - _interactionStartTime).TotalSeconds;

                if (elapsedSeconds >= 5 && elapsedSeconds < 6)
                {
                    // Driver speaks
                    Game.DisplaySubtitle("Driver: ~b~Officer, I'm so sorry... I didn't see it in time.");
                    GameFiber.StartNew(() =>
                    {
                        GameFiber.Sleep(3000);
                        Game.DisplaySubtitle("Driver: ~b~My car is damaged. I might need a tow truck.");
                    });
                }
            }

            base.Process();
        }

        // ================= SCENARIO SETUP =================
        private void SpawnAnimal()
        {
            try
            {
                string animalModel = ANIMAL_MODELS[Rnd.Next(ANIMAL_MODELS.Length)];

                _animal = new Ped(animalModel, _spawnPoint, _spawnHeading)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                // Make the animal appear dead
                if (_animal.Exists())
                {
                    _animal.Kill();
                }

                _animalBlip = _animal.AttachBlip();
                _animalBlip.Color = Color.Red;
                _animalBlip.Name = "Struck Animal";
                _animalBlip.Scale = 0.7f;
            }
            catch { }
        }

        private void SetupScenario1()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch Update:~w~ Witness reports driver fled scene. Vehicle last seen heading east.");

                // Spawn witness
                float witnessAngle = _spawnHeading + 90f;
                Vector3 witnessPos = _spawnPoint + new Vector3(5f, 5f, 0f);

                _witness = new Ped(CIVILIAN_PEDS[Rnd.Next(CIVILIAN_PEDS.Length)], witnessPos, witnessAngle)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_witness.Exists())
                {
                    _witness.Tasks.StandStill(-1);
                }

                // Spawn damaged vehicle (not at scene, already fled)
                string vehicleModel = CIVILIAN_VEHICLES[Rnd.Next(CIVILIAN_VEHICLES.Length)];

                // Vehicle spawns 200m away in direction of heading
                float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                Vector3 vehicleDir = new Vector3(
                    (float)Math.Sin(rad),
                    -(float)Math.Cos(rad),
                    0f
                );

                Vector3 vehicleSpawnPos = _spawnPoint + vehicleDir * 200f;

                _struckVehicle = new Vehicle(vehicleModel, vehicleSpawnPos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsEngineOn = true
                };

                if (!_struckVehicle.Exists()) return;

                // Add damage to vehicle
                AddRandomDamage(_struckVehicle);

                // Spawn driver
                _driver = new Ped(CIVILIAN_PEDS[Rnd.Next(CIVILIAN_PEDS.Length)], vehicleSpawnPos, _spawnHeading)
                {
                    IsPersistent = true,
                    IsInvincible = false,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.WarpIntoVehicle(_struckVehicle, -1);
                }

                // Make vehicle flee at moderate speed
                if (_driver.Exists())
                {
                    // Simple driving - just drive forward
                    Vector3 targetPosition = vehicleSpawnPos + vehicleDir * 1000f;
                    _driver.Tasks.DriveToPosition(targetPosition, 18f, VehicleDrivingFlags.Normal);
                }

                // Add blip to fleeing vehicle
                _vehicleBlip = _struckVehicle.AttachBlip();
                _vehicleBlip.Color = Color.Yellow;
                _vehicleBlip.Name = "Fleeing Vehicle";
                _vehicleBlip.Scale = 0.8f;
                _vehicleBlip.IsFriendly = false;

                Game.DisplayHelp("Witness reports driver fled scene. Locate and stop the damaged vehicle.");
            }
            catch { }
        }

        private void SetupScenario2()
        {
            Game.DisplayNotification("~y~Dispatch:~w~ No witnesses on scene. Secure the area and clear the animal.");

            // Just the dead animal, nothing else
            Game.DisplayHelp("Secure the area and arrange for animal removal.");
        }

        private void SetupScenario3()
        {
            try
            {
                Game.DisplayNotification("~y~Dispatch:~w~ Driver still on scene. Assess damage and assist as needed.");

                // Spawn damaged vehicle at scene
                string vehicleModel = CIVILIAN_VEHICLES[Rnd.Next(CIVILIAN_VEHICLES.Length)];

                // Park vehicle near animal at an angle (like it swerved)
                float vehicleAngle = _spawnHeading + 30f;
                Vector3 vehiclePos = _spawnPoint + new Vector3(3f, 3f, 0f);

                _struckVehicle = new Vehicle(vehicleModel, vehiclePos, vehicleAngle)
                {
                    IsPersistent = true,
                    IsEngineOn = false
                };

                if (!_struckVehicle.Exists()) return;

                // Add damage to vehicle
                AddRandomDamage(_struckVehicle);

                // Spawn driver near vehicle
                Vector3 driverPos = vehiclePos + new Vector3(2f, 0f, 0f);

                _driver = new Ped(CIVILIAN_PEDS[Rnd.Next(CIVILIAN_PEDS.Length)], driverPos, _spawnHeading + 180f)
                {
                    IsPersistent = true,
                    IsInvincible = true,
                    BlockPermanentEvents = true
                };

                if (_driver.Exists())
                {
                    _driver.Tasks.StandStill(-1);
                }

                Game.DisplayHelp("Approach the driver to get their statement.");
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

                if (_driver != null && _driver.Exists() && _struckVehicle != null && _struckVehicle.Exists())
                {
                    // Make driver flee more aggressively
                    _driver.Tasks.Clear();

                    float rad = MathHelper.ConvertDegreesToRadians(_spawnHeading);
                    Vector3 vehicleDir = new Vector3(
                        (float)Math.Sin(rad),
                        -(float)Math.Cos(rad),
                        0f
                    );

                    Vector3 fleePosition = _struckVehicle.Position + vehicleDir * 1000f;
                    _driver.Tasks.DriveToPosition(fleePosition, 25f, VehicleDrivingFlags.Emergency);
                }

                Game.DisplayNotification("~r~Vehicle spotted fleeing!~w~ In pursuit.");
            }
            catch { }
        }

        private void AddRandomDamage(Vehicle vehicle)
        {
            try
            {
                if (!vehicle.Exists()) return;

                // Simple damage - reduce health
                vehicle.Health = 500; // Damaged vehicle (normal is 1000)
                vehicle.EngineHealth = 200f; // Damaged engine

                // Add some visual damage
                if (Rnd.NextDouble() > 0.5)
                {
                    // Just reduce health more to show damage
                    vehicle.Health = 300;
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

                // Clean up blips
                if (_vehicleBlip != null && _vehicleBlip.Exists())
                {
                    _vehicleBlip.Delete();
                }

                if (_animalBlip != null && _animalBlip.Exists())
                {
                    _animalBlip.Delete();
                }

                // Clean up entities based on scenario
                // Don't clean up fleeing vehicle/driver in scenario 1 (let them escape)
                if (_scenario != 1)
                {
                    if (_driver != null && _driver.Exists())
                    {
                        _driver.Dismiss();
                    }

                    if (_struckVehicle != null && _struckVehicle.Exists())
                    {
                        _struckVehicle.Dismiss();
                    }
                }

                if (_witness != null && _witness.Exists())
                {
                    _witness.Dismiss();
                }

                if (_animal != null && _animal.Exists())
                {
                    _animal.Dismiss();
                }

                Game.DisplayNotification("~b~Dispatch:~w~ Animal strike call cleared.");
            }
            catch { }

            base.End();
        }

        public override void OnCalloutNotAccepted()
        {
            try
            {
                if (_animal != null && _animal.Exists())
                {
                    _animal.Dismiss();
                }
            }
            catch { }

            base.OnCalloutNotAccepted();
        }
    }
}