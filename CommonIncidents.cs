using System;
using System.Collections.Generic;
using System.Drawing;
using Rage;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;

namespace _1803StandardCallouts
{
    public abstract class CommonIncidentCallout : Callout
    {
        protected static readonly Random Rnd = new Random();

        protected Vector3 SpawnPoint;
        protected float SpawnHeading;
        protected bool CalloutEnded;
        protected Blip SceneBlip;
        protected LHandle Pursuit;

        private readonly List<Ped> _peds = new List<Ped>();
        private readonly List<Vehicle> _vehicles = new List<Vehicle>();
        private readonly List<Blip> _blips = new List<Blip>();

        protected readonly string[] CivilianPeds =
        {
            "A_M_Y_Business_01", "A_M_Y_Business_02", "A_M_M_Business_01",
            "A_F_Y_Business_01", "A_F_Y_Business_02", "A_M_Y_Skater_01",
            "A_M_Y_StWhi_01", "A_F_Y_Tourist_01", "A_M_M_Tourist_01",
            "A_M_Y_Downtown_01", "A_F_Y_Hipster_01", "A_M_M_Skidrow_01"
        };

        protected readonly string[] CivilianVehicles =
        {
            "BUFFALO", "FELON", "SENTINEL", "DOMINATOR", "ASTEROPE",
            "WASHINGTON", "TAILGATER", "PREMIER", "INTRUDER", "PRIMO",
            "STANIER", "FUGITIVE", "SURGE"
        };

        protected abstract string Message { get; }
        protected abstract string Advisory { get; }
        protected abstract string SceneName { get; }
        protected virtual Color RouteColor => Color.Yellow;
        protected virtual float SceneRadius => 45f;

        public override bool OnBeforeCalloutDisplayed()
        {
            var loc = SelectLocation();
            SpawnPoint = loc.position;
            SpawnHeading = loc.heading;

            CalloutPosition = SpawnPoint;
            CalloutMessage = Message;
            CalloutAdvisory = Advisory;

            ShowCalloutAreaBlipBeforeAccepting(SpawnPoint, SceneRadius);
            AddMinimumDistanceCheck(125f, SpawnPoint);

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            Game.DisplayNotification($"~b~Dispatch:~w~ {Advisory}");

            SceneBlip = new Blip(SpawnPoint, SceneRadius)
            {
                Color = RouteColor,
                Name = SceneName
            };
            SceneBlip.EnableRoute(RouteColor);

            SetupIncident();

            return base.OnCalloutAccepted();
        }

        public override void Process()
        {
            if (CalloutEnded) return;

            Ped player = Game.LocalPlayer.Character;
            if (!player.Exists() || player.IsDead)
            {
                End();
                return;
            }

            if (SceneBlip != null && SceneBlip.Exists() && player.Position.DistanceTo(SpawnPoint) < 25f)
            {
                SceneBlip.DisableRoute();
            }

            OnIncidentProcess(player);

            base.Process();
        }

        protected abstract void SetupIncident();

        protected virtual (Vector3 position, float heading) SelectLocation()
        {
            return LocationChooser.GetRandomLocation(250f, 1800f);
        }

        protected (Vector3 position, float heading) ChooseLocation((Vector3 pos, float heading)[] locations)
        {
            Vector3 playerPos = Game.LocalPlayer.Character.Position;
            var valid = new List<(Vector3 pos, float heading)>();

            foreach (var location in locations)
            {
                float distance = location.pos.DistanceTo(playerPos);
                if (distance >= 200f && distance <= 2500f)
                {
                    valid.Add(location);
                }
            }

            if (valid.Count > 0)
            {
                var selected = valid[Rnd.Next(valid.Count)];
                return (selected.pos, selected.heading);
            }

            var fallback = locations[Rnd.Next(locations.Length)];
            return (fallback.pos, fallback.heading);
        }

        protected virtual void OnIncidentProcess(Ped player)
        {
        }

        protected Ped SpawnPed(Vector3 position, float heading, bool invincible = true)
        {
            Ped ped = new Ped(CivilianPeds[Rnd.Next(CivilianPeds.Length)], position, heading)
            {
                IsPersistent = true,
                IsInvincible = invincible,
                BlockPermanentEvents = true
            };

            if (ped.Exists())
            {
                ped.Tasks.Clear();
                ped.Tasks.StandStill(-1);
                _peds.Add(ped);
            }

            return ped;
        }

        protected Vehicle SpawnVehicle(Vector3 position, float heading, bool engineOn = false)
        {
            Vehicle vehicle = new Vehicle(CivilianVehicles[Rnd.Next(CivilianVehicles.Length)], position, heading)
            {
                IsPersistent = true,
                IsEngineOn = engineOn
            };

            if (vehicle.Exists())
            {
                _vehicles.Add(vehicle);
            }

            return vehicle;
        }

        protected Blip AddEntityBlip(Entity entity, Color color, string name, float scale = 0.75f)
        {
            if (entity == null || !entity.Exists()) return null;

            Blip blip = entity.AttachBlip();
            blip.Color = color;
            blip.Name = name;
            blip.Scale = scale;
            _blips.Add(blip);
            return blip;
        }

        protected Vector3 Offset(float right, float forward)
        {
            double radians = SpawnHeading * Math.PI / 180.0;
            Vector3 rightDir = new Vector3((float)Math.Cos(radians), -(float)Math.Sin(radians), 0f);
            Vector3 forwardDir = new Vector3((float)Math.Sin(radians), (float)Math.Cos(radians), 0f);
            return SpawnPoint + rightDir * right + forwardDir * forward;
        }

        protected void StartVehiclePursuit(Ped driver, Vehicle vehicle, string title)
        {
            try
            {
                Pursuit = Functions.CreatePursuit();
                Functions.AddPedToPursuit(Pursuit, driver);
                Functions.SetPursuitIsActiveForPlayer(Pursuit, true);
                Functions.RequestBackup(vehicle.Position, LSPD_First_Response.EBackupResponseType.Pursuit, LSPD_First_Response.EBackupUnitType.LocalUnit);
                Game.DisplayNotification("web_lossantospolicedept", "web_lossantospolicedept", "~b~Dispatch", "", title);
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[1803 Standard Callouts] Failed to create pursuit: {ex.Message}");
                driver.Tasks.DriveToPosition(Offset(0f, 900f), 30f, VehicleDrivingFlags.Emergency);
            }
        }

        public override void End()
        {
            try
            {
                if (CalloutEnded) return;
                CalloutEnded = true;

                if (Pursuit != null)
                {
                    try
                    {
                        Functions.ForceEndPursuit(Pursuit);
                    }
                    catch { }
                }

                if (SceneBlip != null && SceneBlip.Exists()) SceneBlip.Delete();

                foreach (Blip blip in _blips)
                {
                    if (blip != null && blip.Exists()) blip.Delete();
                }

                foreach (Ped ped in _peds)
                {
                    if (ped != null && ped.Exists()) ped.Dismiss();
                }

                foreach (Vehicle vehicle in _vehicles)
                {
                    if (vehicle != null && vehicle.Exists()) vehicle.Dismiss();
                }

                Game.DisplayNotification($"~b~Dispatch:~w~ {SceneName} call cleared.");
            }
            catch { }

            base.End();
        }

        public override void OnCalloutNotAccepted()
        {
            End();
            base.OnCalloutNotAccepted();
        }
    }

    [CalloutInfo("Welfare Check", CalloutProbability.Medium)]
    public class WelfareCheck : CommonIncidentCallout
    {
        private bool _arrivalHandled;

        protected override string Message => "Welfare Check";
        protected override string Advisory => "Caller requested a welfare check. Respond and make contact.";
        protected override string SceneName => "Welfare Check";
        protected override Color RouteColor => Color.LightBlue;

        protected override void SetupIncident()
        {
            Ped subject = SpawnPed(Offset(2f, 4f), SpawnHeading + 180f);
            AddEntityBlip(subject, Color.LightBlue, "Subject");
            Game.DisplayHelp("Locate the subject and determine whether medical or additional units are needed.");
        }

        protected override void OnIncidentProcess(Ped player)
        {
            if (!_arrivalHandled && player.Position.DistanceTo(SpawnPoint) < 18f)
            {
                _arrivalHandled = true;
                Game.DisplaySubtitle("Subject: ~b~I'm okay, officer. I just haven't answered my phone today.");
            }
        }
    }

    [CalloutInfo("Suspicious Person", CalloutProbability.Medium)]
    public class SuspiciousPerson : CommonIncidentCallout
    {
        private bool _arrivalHandled;

        protected override string Message => "Suspicious Person";
        protected override string Advisory => "Suspicious person reported in the area. Investigate.";
        protected override string SceneName => "Suspicious Person";
        protected override Color RouteColor => Color.Orange;

        protected override void SetupIncident()
        {
            Ped subject = SpawnPed(Offset(3f, 3f), SpawnHeading + 90f, false);
            AddEntityBlip(subject, Color.Orange, "Suspicious Person");
            Game.DisplayHelp("Approach the subject and investigate the complaint.");
        }

        protected override void OnIncidentProcess(Ped player)
        {
            if (!_arrivalHandled && player.Position.DistanceTo(SpawnPoint) < 20f)
            {
                _arrivalHandled = true;
                Game.DisplaySubtitle("Subject: ~b~I'm not doing anything wrong. Why are you stopping me?");
            }
        }
    }

    [CalloutInfo("Reckless Driver", CalloutProbability.Medium)]
    public class RecklessDriver : CommonIncidentCallout
    {
        private Vehicle _vehicle;
        private Blip _vehicleBlip;

        protected override string Message => "Reckless Driver";
        protected override string Advisory => "Multiple callers report a reckless driver. Locate and stop the vehicle.";
        protected override string SceneName => "Reckless Driver";
        protected override Color RouteColor => Color.Red;

        protected override void SetupIncident()
        {
            _vehicle = SpawnVehicle(Offset(0f, 220f), SpawnHeading, true);
            if (_vehicle == null || !_vehicle.Exists()) return;

            Ped driver = SpawnPed(_vehicle.Position, SpawnHeading, false);
            if (driver.Exists())
            {
                driver.WarpIntoVehicle(_vehicle, -1);
                StartVehiclePursuit(driver, _vehicle, "~r~Reckless Driver");
            }

            _vehicleBlip = AddEntityBlip(_vehicle, Color.Red, "Reckless Driver", 0.85f);
            if (_vehicleBlip != null) _vehicleBlip.IsFriendly = false;
            Game.DisplayHelp("Stop the reckless driver and secure the scene.");
        }

        protected override void OnIncidentProcess(Ped player)
        {
            if (_vehicleBlip != null && _vehicleBlip.Exists() && _vehicle != null && _vehicle.Exists())
            {
                _vehicleBlip.Position = _vehicle.Position;
            }
        }
    }

    [CalloutInfo("Burglary Alarm", CalloutProbability.Medium)]
    public class BurglaryAlarm : CommonIncidentCallout
    {
        private bool _arrivalHandled;

        private static readonly (Vector3 pos, float heading)[] AlarmLocations =
        {
            (new Vector3(127.94f, -1298.09f, 29.23f), 119.0f),
            (new Vector3(-560.65f, 286.77f, 82.18f), 266.0f),
            (new Vector3(371.35f, 328.64f, 103.57f), 255.0f),
            (new Vector3(-706.08f, -913.65f, 19.22f), 90.0f),
            (new Vector3(-1221.97f, -908.32f, 12.33f), 35.0f),
            (new Vector3(1137.83f, -981.75f, 46.42f), 280.0f),
            (new Vector3(1960.79f, 3741.37f, 32.34f), 300.0f),
            (new Vector3(1698.23f, 4924.01f, 42.06f), 320.0f),
            (new Vector3(-315.61f, 6154.02f, 31.49f), 44.0f),
            (new Vector3(-1095.82f, 2708.52f, 19.11f), 220.0f)
        };

        protected override string Message => "Burglary Alarm";
        protected override string Advisory => "Silent burglary alarm triggered. Respond and check the property.";
        protected override string SceneName => "Burglary Alarm";
        protected override Color RouteColor => Color.Purple;

        protected override (Vector3 position, float heading) SelectLocation()
        {
            return ChooseLocation(AlarmLocations);
        }

        protected override void SetupIncident()
        {
            Ped witness = SpawnPed(Offset(-3f, 4f), SpawnHeading + 180f);
            Ped suspect = SpawnPed(Offset(5f, -5f), SpawnHeading + 90f, false);
            Vehicle vehicle = SpawnVehicle(Offset(8f, -8f), SpawnHeading + 20f, false);

            AddEntityBlip(witness, Color.LightBlue, "Caller");
            AddEntityBlip(suspect, Color.Purple, "Possible Suspect");
            AddEntityBlip(vehicle, Color.Gray, "Suspicious Vehicle", 0.7f);
            Game.DisplayHelp("Check the alarm location and speak with any witnesses.");
        }

        protected override void OnIncidentProcess(Ped player)
        {
            if (!_arrivalHandled && player.Position.DistanceTo(SpawnPoint) < 22f)
            {
                _arrivalHandled = true;
                Game.DisplaySubtitle("Caller: ~b~I heard glass break, then saw someone by the back door.");
            }
        }
    }

    [CalloutInfo("Shoplifting", CalloutProbability.Medium)]
    public class Shoplifting : CommonIncidentCallout
    {
        private bool _arrivalHandled;

        private static readonly (Vector3 pos, float heading)[] StoreLocations =
        {
            (new Vector3(25.72f, -1346.78f, 29.50f), 270.0f),
            (new Vector3(-47.34f, -1758.63f, 29.42f), 50.0f),
            (new Vector3(374.13f, 326.47f, 103.57f), 170.0f),
            (new Vector3(-706.08f, -913.65f, 19.22f), 90.0f),
            (new Vector3(1164.82f, -323.66f, 69.21f), 100.0f),
            (new Vector3(1137.83f, -981.75f, 46.42f), 280.0f),
            (new Vector3(-1221.97f, -908.32f, 12.33f), 35.0f),
            (new Vector3(-1487.46f, -379.02f, 40.16f), 135.0f),
            (new Vector3(1960.79f, 3741.37f, 32.34f), 300.0f),
            (new Vector3(1698.23f, 4924.01f, 42.06f), 320.0f),
            (new Vector3(1729.11f, 6414.06f, 35.04f), 245.0f)
        };

        protected override string Message => "Shoplifting";
        protected override string Advisory => "Store employee reports a shoplifting suspect detained nearby.";
        protected override string SceneName => "Shoplifting";
        protected override Color RouteColor => Color.Gold;

        protected override (Vector3 position, float heading) SelectLocation()
        {
            return ChooseLocation(StoreLocations);
        }

        protected override void SetupIncident()
        {
            Ped employee = SpawnPed(Offset(-2f, 3f), SpawnHeading + 180f);
            Ped suspect = SpawnPed(Offset(3f, 2f), SpawnHeading + 90f, false);

            AddEntityBlip(employee, Color.LightBlue, "Store Employee");
            AddEntityBlip(suspect, Color.Gold, "Shoplifting Suspect");
            Game.DisplayHelp("Speak with the employee and handle the detained shoplifting suspect.");
        }

        protected override void OnIncidentProcess(Ped player)
        {
            if (!_arrivalHandled && player.Position.DistanceTo(SpawnPoint) < 18f)
            {
                _arrivalHandled = true;
                Game.DisplaySubtitle("Employee: ~b~They put merchandise in their bag and tried to walk out.");
            }
        }
    }
}
