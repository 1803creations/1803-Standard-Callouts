using _1803StandardCallouts;
using LSPD_First_Response.Mod.API;
using Rage;

namespace _1803StandardCallouts
{
    public class Main : Plugin
    {
        public override void Initialize()
        {
            Game.LogTrivial("[1803 Standard Callouts] Initializing...");

            // Load settings from INI file
            Settings.LoadSettings();

            Functions.OnOnDutyStateChanged += OnDutyChanged;
        }

        private void OnDutyChanged(bool onDuty)
        {
            if (onDuty)
            {
                // Only register callouts that are enabled in settings
                if (Settings.EnableClownPursuit)
                    Functions.RegisterCallout(typeof(ClownPursuit));

                if (Settings.EnableTrafficStopBackupSVPD)
                    Functions.RegisterCallout(typeof(TrafficStopBackupSVPD));

                if (Settings.EnableTrafficStopBackupSAHP)
                    Functions.RegisterCallout(typeof(TrafficStopBackupSAHP));

                if (Settings.EnableTrafficStopBackupBCSO)
                    Functions.RegisterCallout(typeof(TrafficStopBackupBCSO));

                if (Settings.EnableTrafficStopBackupBCRP)
                    Functions.RegisterCallout(typeof(TrafficStopBackupBCRP));

                if (Settings.EnablePedestrianStruck)
                    Functions.RegisterCallout(typeof(PedestrianStruck));

                if (Settings.EnableLargeAnimalStruck)
                    Functions.RegisterCallout(typeof(LargeAnimalStruck));

                if (Settings.EnableSuspiciousVehicle)
                    Functions.RegisterCallout(typeof(SuspiciousVehicle));

                if (Settings.EnableTrafficStopBackupLSPD)
                    Functions.RegisterCallout(typeof(TrafficStopBackupLSPD));

                if (Settings.EnableTrafficStopBackupLSIA)
                    Functions.RegisterCallout(typeof(TrafficStopBackupLSIA));

                if (Settings.EnableTrafficStopBackupLSSD)
                    Functions.RegisterCallout(typeof(TrafficStopBackupLSSD));

                if (Settings.EnableWelfareCheck)
                    Functions.RegisterCallout(typeof(WelfareCheck));

                if (Settings.EnableSuspiciousPerson)
                    Functions.RegisterCallout(typeof(SuspiciousPerson));

                if (Settings.EnableRecklessDriver)
                    Functions.RegisterCallout(typeof(RecklessDriver));

                if (Settings.EnableBurglaryAlarm)
                    Functions.RegisterCallout(typeof(BurglaryAlarm));

                if (Settings.EnableShoplifting)
                    Functions.RegisterCallout(typeof(Shoplifting));

                Game.LogTrivial("[1803 Standard Callouts] All enabled callouts registered.");
            }
        }

        public override void Finally()
        {
            Game.LogTrivial("[1803 Standard Callouts] Plugin terminated.");
        }
    }
}
