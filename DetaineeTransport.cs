using System;
using System.Drawing;
using Rage;
using LSPD_First_Response.Mod.API;
using LSPD_First_Response.Mod.Callouts;

namespace _1803StandardCallouts
{
    [CalloutInfo("Transport Detainee", CalloutProbability.Medium)]
    public class TransportDetainee : Callout
    {
        private Vector3 _spawnPoint;
        private Vehicle _copVehicle;
        private Ped _cop;
        private Ped _suspect;
        private Blip _blip;
        private Blip _jailBlip;

        private bool _transferInProgress;
        private bool _custodyTransferred;
        private readonly Random _random = new Random();

        private readonly Vector3 _jailLocation = new Vector3(1845.5f, 2605.3f, 45.7f);
        private DateTime _lastVehiclePrompt = DateTime.MinValue;

        private const int RearLeftSeat = 1;
        private const int RearRightSeat = 2;

        public override bool OnBeforeCalloutDisplayed()
        {
            _spawnPoint = World.GetNextPositionOnStreet(Game.LocalPlayer.Character.Position.Around(300f));

            ShowCalloutAreaBlipBeforeAccepting(_spawnPoint, 30f);
            CalloutMessage = "Transport Detainee Requested";
            CalloutPosition = _spawnPoint;

            Functions.PlayScannerAudioUsingPosition(
                "WE_HAVE CRIME_TRANSPORT_REQUIRED IN_OR_ON_POSITION",
                _spawnPoint
            );

            return base.OnBeforeCalloutDisplayed();
        }

        public override bool OnCalloutAccepted()
        {
            try
            {
                string vehicleModel = _random.Next(2) == 0 ? "oshp1" : "ohsp1";
                _copVehicle = new Vehicle(vehicleModel, _spawnPoint)
                {
                    IsPersistent = true
                };

                _cop = new Ped("S_M_Y_HWAYCOP_01", _spawnPoint, 0f)
                {
                    IsPersistent = true,
                    BlockPermanentEvents = true
                };
                _cop.WarpIntoVehicle(_copVehicle, -1);

                _suspect = new Ped(_spawnPoint, 0f)
                {
                    IsPersistent = true,
                    BlockPermanentEvents = true
                };
                _suspect.WarpIntoVehicle(_copVehicle, RearRightSeat);
                Functions.SetPedAsArrested(_suspect, true);

                _blip = _copVehicle.AttachBlip();
                _blip.Color = Color.Blue;
                _blip.EnableRoute(Color.Yellow);

                Game.DisplayNotification("~b~Dispatch:~w~ Respond to the officer and take custody of the detainee.");

                return base.OnCalloutAccepted();
            }
            catch (Exception e)
            {
                Game.LogTrivial($"[TransportDetainee] ERROR: {e}");
                return false;
            }
        }

        public override void Process()
        {
            base.Process();

            if (_suspect == null || !_suspect.Exists() || _copVehicle == null || !_copVehicle.Exists())
                return;

            if (!_custodyTransferred && !_transferInProgress && Game.LocalPlayer.Character.DistanceTo(_copVehicle) < 14f)
            {
                TryStartTransfer();
            }

            if (_custodyTransferred && Game.LocalPlayer.Character.CurrentVehicle != null)
            {
                float distanceToJail = Game.LocalPlayer.Character.CurrentVehicle.DistanceTo(_jailLocation);
                if (distanceToJail < 10f)
                {
                    Game.DisplayNotification("~g~Detainee delivered to jail.");
                    End();
                }
            }
        }

        private void TryStartTransfer()
        {
            Vehicle playerVehicle = Game.LocalPlayer.Character.CurrentVehicle;
            if (playerVehicle == null)
            {
                if ((DateTime.Now - _lastVehiclePrompt).TotalSeconds > 4)
                {
                    Game.DisplaySubtitle("~b~Officer:~w~ Pull up in a patrol vehicle so I can transfer custody.", 3500);
                    _lastVehiclePrompt = DateTime.Now;
                }
                return;
            }

            int rearSeat = GetAvailableRearSeat(playerVehicle);
            if (rearSeat == int.MinValue)
            {
                if ((DateTime.Now - _lastVehiclePrompt).TotalSeconds > 4)
                {
                    Game.DisplayNotification("~r~No rear passenger seat is available. Free up a back seat first.");
                    _lastVehiclePrompt = DateTime.Now;
                }
                return;
            }

            TransferCustody(playerVehicle, rearSeat);
        }

        private void TransferCustody(Vehicle playerVehicle, int rearSeat)
        {
            _transferInProgress = true;

            if (_blip != null && _blip.Exists())
            {
                _blip.DisableRoute();
                _blip.Delete();
            }

            Game.DisplaySubtitle("~b~Officer:~w~ I need you to transport this individual for me.", 4000);

            GameFiber.StartNew(() =>
            {
                GameFiber.Sleep(1500);

                if (_suspect == null || !_suspect.Exists() || _copVehicle == null || !_copVehicle.Exists())
                {
                    End();
                    return;
                }

                if (_suspect.IsInAnyVehicle(false))
                {
                    _suspect.Tasks.LeaveVehicle(_copVehicle, LeaveVehicleFlags.LeaveDoorOpen);

                    int leaveTimeout = 0;
                    while (_suspect.Exists() && _suspect.IsInAnyVehicle(false) && leaveTimeout < 80)
                    {
                        GameFiber.Wait(100);
                        leaveTimeout++;
                    }
                }

                if (!_suspect.Exists())
                {
                    End();
                    return;
                }

                Functions.SetPedAsArrested(_suspect, false);

                Vector3 nearRearDoor = playerVehicle.GetOffsetPosition(new Vector3(-1.0f, -2.5f, 0.0f));
                _suspect.Tasks.FollowNavigationMeshToPosition(nearRearDoor, 1.2f, 2.0f);

                int walkTimeout = 0;
                while (_suspect.Exists() && _suspect.DistanceTo(nearRearDoor) > 3.2f && walkTimeout < 120)
                {
                    GameFiber.Wait(100);
                    walkTimeout++;
                }

                if (!_suspect.Exists())
                {
                    End();
                    return;
                }

                _suspect.Tasks.EnterVehicle(playerVehicle, rearSeat);

                int enterTimeout = 0;
                while (_suspect.Exists() && !_suspect.IsInVehicle(playerVehicle, false) && enterTimeout < 100)
                {
                    GameFiber.Wait(100);
                    enterTimeout++;
                }

                if (_suspect.Exists() && !_suspect.IsInVehicle(playerVehicle, false))
                {
                    _suspect.WarpIntoVehicle(playerVehicle, rearSeat);
                }

                if (!_suspect.Exists())
                {
                    End();
                    return;
                }

                Functions.SetPedAsArrested(_suspect, true);
                _custodyTransferred = true;
                _transferInProgress = false;

                _jailBlip = new Blip(_jailLocation);
                _jailBlip.Color = Color.Yellow;
                _jailBlip.EnableRoute(Color.Yellow);

                Game.DisplayNotification("~g~Detainee secured. Drive to jail to complete transport.");
            });
        }

        private int GetAvailableRearSeat(Vehicle vehicle)
        {
            if (!vehicle.Exists())
                return int.MinValue;

            if (vehicle.IsSeatFree(RearRightSeat))
                return RearRightSeat;

            if (vehicle.IsSeatFree(RearLeftSeat))
                return RearLeftSeat;

            return int.MinValue;
        }

        public override void End()
        {
            base.End();

            if (_blip != null && _blip.Exists()) _blip.Delete();
            if (_jailBlip != null && _jailBlip.Exists()) _jailBlip.Delete();
            if (_cop != null && _cop.Exists()) _cop.Dismiss();
            if (_copVehicle != null && _copVehicle.Exists()) _copVehicle.Dismiss();
        }
    }
}
