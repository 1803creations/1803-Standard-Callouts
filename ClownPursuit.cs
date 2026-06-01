using System;
using Rage;
using Rage.Native;
using LSPD_First_Response.Mod.Callouts;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Engine.Scripting.Entities;

namespace _1803StandardCallouts
{
    [CalloutInfo("ClownPursuit", CalloutProbability.Low)]
    public class ClownPursuit : Callout
    {
        private static readonly Random rng = new Random();

        private LHandle pursuit;
        private Vector3 spawnPoint;
        private float spawnHeading;

        private Blip suspectBlip;
        private Blip waypointBlip;

        private Ped suspectDriver;
        private Ped suspectPassenger;
        private Vehicle suspectVehicle;

        private bool pursuitStarted = false;

        public override bool OnBeforeCalloutDisplayed()
        {
            // Get a location that's not too close, not too far (300-2000m away)
            var location = LocationChooser.GetRandomLocation(300f, 2000f);
            spawnPoint = location.position;
            spawnHeading = location.heading;

            if (spawnPoint == Vector3.Zero)
            {
                Game.LogTrivial("[ClownPursuit] Failed to get spawn point from LocationChooser");
                return false;
            }

            Game.LogTrivial($"[ClownPursuit] Using location at X={spawnPoint.X:F1}, Y={spawnPoint.Y:F1}, Z={spawnPoint.Z:F1}, Heading={spawnHeading:F1}");

            // Spawn PURPLE INFERNUS at the location chooser's position and heading
            suspectVehicle = new Vehicle("INFERNUS", spawnPoint, spawnHeading);
            if (!suspectVehicle.Exists())
            {
                Game.LogTrivial("[ClownPursuit] Failed to spawn vehicle");
                return false;
            }

            // Set purple color
            NativeFunction.CallByName<uint>(
                "SET_VEHICLE_CUSTOM_PRIMARY_COLOUR",
                suspectVehicle, 128, 0, 128
            );
            NativeFunction.CallByName<uint>(
                "SET_VEHICLE_CUSTOM_SECONDARY_COLOUR",
                suspectVehicle, 128, 0, 128
            );

            suspectVehicle.IsPersistent = true;

            // Spawn CLOWN DRIVER
            suspectDriver = new Ped("S_M_Y_Clown_01", spawnPoint, spawnHeading);
            if (!suspectDriver.Exists())
            {
                Game.LogTrivial("[ClownPursuit] Failed to spawn driver");
                suspectVehicle.Delete();
                return false;
            }

            suspectDriver.WarpIntoVehicle(suspectVehicle, -1);
            suspectDriver.IsPersistent = true;
            suspectDriver.BlockPermanentEvents = true;
            suspectDriver.Accuracy = 70;
            suspectDriver.Inventory.GiveNewWeapon("WEAPON_SMG", 500, true);

            // Spawn CLOWN PASSENGER
            suspectPassenger = new Ped("S_M_Y_Clown_01", spawnPoint, spawnHeading);
            if (!suspectPassenger.Exists())
            {
                Game.LogTrivial("[ClownPursuit] Failed to spawn passenger");
                suspectDriver.Delete();
                suspectVehicle.Delete();
                return false;
            }

            suspectPassenger.WarpIntoVehicle(suspectVehicle, 0);
            suspectPassenger.IsPersistent = true;
            suspectPassenger.BlockPermanentEvents = true;
            suspectPassenger.Accuracy = 70;
            suspectPassenger.Inventory.GiveNewWeapon("WEAPON_PISTOL", 500, true);

            // Show callout area blip
            ShowCalloutAreaBlipBeforeAccepting(spawnPoint, 15f);
            AddMinimumDistanceCheck(5f, spawnPoint);

            CalloutMessage = "ARMED CLOWN PURSUIT IN PROGRESS";
            CalloutPosition = spawnPoint;

            Functions.PlayScannerAudioUsingPosition(
                "OFFICERS_REPORT CRIME_RESIST_ARREST IN_OR_ON_POSITION",
                spawnPoint
            );

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            if (suspectDriver && suspectDriver.Exists())
            {
                suspectBlip = suspectDriver.AttachBlip();
                suspectBlip.Color = System.Drawing.Color.Purple;
                suspectBlip.Scale = 0.8f;
            }

            // Waypoint to scene
            waypointBlip = new Blip(spawnPoint)
            {
                IsRouteEnabled = true,
                Scale = 1.2f,
                Color = System.Drawing.Color.Yellow
            };

            Game.DisplaySubtitle(
                "Respond to the ~y~armed clown pursuit~w~.",
                7500
            );

            return base.OnCalloutAccepted();
        }

        public override void OnCalloutNotAccepted()
        {
            Cleanup();
            base.OnCalloutNotAccepted();
        }

        public override void Process()
        {
            base.Process();

            // Start pursuit when player gets close
            if (!pursuitStarted &&
                Game.LocalPlayer.Character.Position.DistanceTo(spawnPoint) <= 100f)
            {
                pursuitStarted = true;
                Game.LogTrivial("[ClownPursuit] Starting pursuit...");

                if (waypointBlip && waypointBlip.Exists())
                    waypointBlip.Delete();

                // Create pursuit
                pursuit = Functions.CreatePursuit();
                Functions.AddPedToPursuit(pursuit, suspectDriver);
                Functions.AddPedToPursuit(pursuit, suspectPassenger);
                Functions.SetPursuitIsActiveForPlayer(pursuit, true);

                // Request backup
                Functions.RequestBackup(
                    Game.LocalPlayer.Character.Position,
                    LSPD_First_Response.EBackupResponseType.Pursuit,
                    LSPD_First_Response.EBackupUnitType.AirUnit
                );

                Functions.RequestBackup(
                    Game.LocalPlayer.Character.Position,
                    LSPD_First_Response.EBackupResponseType.Pursuit,
                    LSPD_First_Response.EBackupUnitType.LocalUnit
                );

                // Driver flees aggressively
                suspectDriver.Tasks.CruiseWithVehicle(
                    suspectVehicle,
                    80f,
                    VehicleDrivingFlags.Emergency | VehicleDrivingFlags.DriveAroundVehicles | VehicleDrivingFlags.DriveAroundObjects
                );

                GameFiber.Wait(700);

                // Start drive-by shooting at player
                if (suspectDriver.Exists() && !suspectDriver.IsDead)
                {
                    NativeFunction.CallByName<uint>(
                        "TASK_DRIVE_BY",
                        suspectDriver,
                        Game.LocalPlayer.Character,
                        0, 0f, 0f, 0f,
                        100f,
                        1,
                        true
                    );
                }

                if (suspectPassenger.Exists() && !suspectPassenger.IsDead)
                {
                    NativeFunction.CallByName<uint>(
                        "TASK_DRIVE_BY",
                        suspectPassenger,
                        Game.LocalPlayer.Character,
                        0, 0f, 0f, 0f,
                        100f,
                        1,
                        true
                    );
                }

                Game.DisplaySubtitle("~r~Clowns are shooting! Take cover!", 5000);
            }

            // End conditions
            if (pursuitStarted)
            {
                bool shouldEnd = false;

                if (suspectDriver == null || !suspectDriver.Exists() || suspectDriver.IsDead)
                {
                    Game.LogTrivial("[ClownPursuit] Driver down/arrested");
                    shouldEnd = true;
                }
                else if (Functions.IsPedArrested(suspectDriver))
                {
                    Game.LogTrivial("[ClownPursuit] Driver arrested");
                    shouldEnd = true;
                }

                if (shouldEnd)
                {
                    End();
                }
            }

            if (Game.LocalPlayer.Character.IsDead)
            {
                Game.LogTrivial("[ClownPursuit] Player died");
                End();
            }
        }

        public override void End()
        {
            if (pursuitStarted)
            {
                if (suspectDriver.Exists() && !suspectDriver.IsDead)
                {
                    if (Functions.IsPedArrested(suspectDriver))
                    {
                        Game.DisplayNotification("~g~Clown pursuit successfully resolved!");
                    }
                    else
                    {
                        Game.DisplayNotification("~y~Clown pursuit ended.");
                    }
                }
            }

            Cleanup();
            base.End();
        }

        private void Cleanup()
        {
            try
            {
                if (suspectDriver && suspectDriver.Exists()) suspectDriver.Dismiss();
                if (suspectPassenger && suspectPassenger.Exists()) suspectPassenger.Dismiss();
                if (suspectVehicle && suspectVehicle.Exists()) suspectVehicle.Dismiss();
                if (suspectBlip && suspectBlip.Exists()) suspectBlip.Delete();
                if (waypointBlip && waypointBlip.Exists()) waypointBlip.Delete();

                if (pursuit != null)
                {
                    Functions.ForceEndPursuit(pursuit);
                }
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[ClownPursuit] Error during cleanup: {ex.Message}");
            }
        }
    }
}