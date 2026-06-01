using System;
using System.IO;
using Rage;

namespace _1803StandardCallouts
{
    public static class Settings
    {
        private static readonly InitializationFile ini = new InitializationFile("plugins/LSPDFR/1803 Standard Callouts.ini");

        // Callout Toggles Only
        public static bool EnableClownPursuit { get; private set; } = true;
        public static bool EnableTrafficStopBackupSVPD { get; private set; } = true;
        public static bool EnableTrafficStopBackupSAHP { get; private set; } = true;
        public static bool EnableTrafficStopBackupBCSO { get; private set; } = true;
        public static bool EnableTrafficStopBackupBCRP { get; private set; } = true;
        public static bool EnablePedestrianStruck { get; private set; } = true;
        public static bool EnableLargeAnimalStruck { get; private set; } = true;
        public static bool EnableSuspiciousVehicle { get; private set; } = true;
        public static bool EnableTrafficStopBackupLSPD { get; private set; } = true;
        public static bool EnableTrafficStopBackupLSIA { get; private set; } = true;
        public static bool EnableTrafficStopBackupLSSD { get; private set; } = true;
        public static bool EnableWelfareCheck { get; private set; } = true;
        public static bool EnableSuspiciousPerson { get; private set; } = true;
        public static bool EnableRecklessDriver { get; private set; } = true;
        public static bool EnableBurglaryAlarm { get; private set; } = true;
        public static bool EnableShoplifting { get; private set; } = true;
        // General Settings
        public static bool EnableCalloutNotifications { get; private set; } = true;
        public static bool EnableScannerAudio { get; private set; } = true;

        public static void LoadSettings()
        {
            try
            {
                // Create default INI if it doesn't exist
                if (!File.Exists(ini.FileName))
                {
                    CreateDefaultINI();
                    return;
                }

                // Read callout toggle settings - with fallbacks
                EnableClownPursuit = ReadBooleanWithFallback("CalloutToggles", "EnableClownPursuit", true);
                EnableTrafficStopBackupSVPD = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupSVPD", true);
                EnableTrafficStopBackupSAHP = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupSAHP", true);
                EnableTrafficStopBackupBCSO = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupBCSO", true);
                EnableTrafficStopBackupBCRP = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupBCRP", true);
                EnablePedestrianStruck = ReadBooleanWithFallback("CalloutToggles", "EnablePedestrianStruck", true);
                EnableLargeAnimalStruck = ReadBooleanWithFallback("CalloutToggles", "EnableLargeAnimalStruck", true);
                EnableSuspiciousVehicle = ReadBooleanWithFallback("CalloutToggles", "EnableSuspiciousVehicle", true);
                EnableTrafficStopBackupLSPD = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupLSPD", true);
                EnableTrafficStopBackupLSIA = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupLSIA", true);
                EnableTrafficStopBackupLSSD = ReadBooleanWithFallback("CalloutToggles", "EnableTrafficStopBackupLSSD", true);
                EnableWelfareCheck = ReadBooleanWithFallback("CalloutToggles", "EnableWelfareCheck", true);
                EnableSuspiciousPerson = ReadBooleanWithFallback("CalloutToggles", "EnableSuspiciousPerson", true);
                EnableRecklessDriver = ReadBooleanWithFallback("CalloutToggles", "EnableRecklessDriver", true);
                EnableBurglaryAlarm = ReadBooleanWithFallback("CalloutToggles", "EnableBurglaryAlarm", true);
                EnableShoplifting = ReadBooleanWithFallback("CalloutToggles", "EnableShoplifting", true);
                // Read general settings
                EnableCalloutNotifications = ReadBooleanWithFallback("GeneralSettings", "EnableCalloutNotifications", true);
                EnableScannerAudio = ReadBooleanWithFallback("GeneralSettings", "EnableScannerAudio", true);

                LogSettings();
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[1803 Standard Callouts] Error loading settings: {ex.Message}");
                Game.LogTrivial($"[1803 Standard Callouts] Stack trace: {ex.StackTrace}");
            }
        }

        // Helper method to read boolean with section creation
        private static bool ReadBooleanWithFallback(string section, string key, bool defaultValue)
        {
            try
            {
                if (!ini.DoesSectionExist(section))
                {
                    // Create the section with default value
                    ini.Write(section, key, defaultValue);
                    return defaultValue;
                }

                return ini.ReadBoolean(section, key, defaultValue);
            }
            catch
            {
                return defaultValue;
            }
        }

        private static void CreateDefaultINI()
        {
            try
            {
                ini.Create();

                // Write callout toggle defaults
                ini.Write("CalloutToggles", "EnableClownPursuit", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupSVPD", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupSAHP", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupBCSO", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupBCRP", true);
                ini.Write("CalloutToggles", "EnablePedestrianStruck", true);
                ini.Write("CalloutToggles", "EnableLargeAnimalStruck", true);
                ini.Write("CalloutToggles", "EnableSuspiciousVehicle", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupLSPD", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupLSIA", true);
                ini.Write("CalloutToggles", "EnableTrafficStopBackupLSSD", true);
                ini.Write("CalloutToggles", "EnableWelfareCheck", true);
                ini.Write("CalloutToggles", "EnableSuspiciousPerson", true);
                ini.Write("CalloutToggles", "EnableRecklessDriver", true);
                ini.Write("CalloutToggles", "EnableBurglaryAlarm", true);
                ini.Write("CalloutToggles", "EnableShoplifting", true);
                // Write general settings defaults
                ini.Write("GeneralSettings", "EnableCalloutNotifications", true);
                ini.Write("GeneralSettings", "EnableScannerAudio", true);

                // Write legacy vehicle sections (for backward compatibility)
                ini.Write("BCRP", "Vehicles", "police,police2");
                ini.Write("BCSO", "Vehicles", "sheriff,sheriff2");
                ini.Write("SAHP", "Vehicles", "policeb");
                ini.Write("SVPD", "Vehicles", "police,police2");
                ini.Write("LSSD", "Vehicles", "SHERIFF,SHERIFF2");
                ini.Write("LSPD", "Vehicles", "POLICE,POLICE2,POLICE3");
                ini.Write("LSIA", "Vehicles", "POLICE,POLICE2,POLICE3");

                Game.LogTrivial($"[1803 Standard Callouts] Created default INI file at {ini.FileName}");
            }
            catch (Exception ex)
            {
                Game.LogTrivial($"[1803 Standard Callouts] Error creating default INI: {ex.Message}");
            }
        }

        private static void LogSettings()
        {
            Game.LogTrivial($"[1803 Standard Callouts] === Settings Loaded ===");
            Game.LogTrivial($"[1803 Standard Callouts] ClownPursuit: {EnableClownPursuit}");
            Game.LogTrivial($"[1803 Standard Callouts] SVPD Traffic Stop: {EnableTrafficStopBackupSVPD}");
            Game.LogTrivial($"[1803 Standard Callouts] SAHP Traffic Stop: {EnableTrafficStopBackupSAHP}");
            Game.LogTrivial($"[1803 Standard Callouts] BCSO Traffic Stop: {EnableTrafficStopBackupBCSO}");
            Game.LogTrivial($"[1803 Standard Callouts] BCRP Traffic Stop: {EnableTrafficStopBackupBCRP}");
            Game.LogTrivial($"[1803 Standard Callouts] Pedestrian Struck: {EnablePedestrianStruck}");
            Game.LogTrivial($"[1803 Standard Callouts] Large Animal Struck: {EnableLargeAnimalStruck}");
            Game.LogTrivial($"[1803 Standard Callouts] Suspicious Vehicle: {EnableSuspiciousVehicle}");
            Game.LogTrivial($"[1803 Standard Callouts] LSPD Traffic Stop: {EnableTrafficStopBackupLSPD}");
            Game.LogTrivial($"[1803 Standard Callouts] LSIA Traffic Stop: {EnableTrafficStopBackupLSIA}");
            Game.LogTrivial($"[1803 Standard Callouts] LSSD Traffic Stop: {EnableTrafficStopBackupLSSD}");
            Game.LogTrivial($"[1803 Standard Callouts] Welfare Check: {EnableWelfareCheck}");
            Game.LogTrivial($"[1803 Standard Callouts] Suspicious Person: {EnableSuspiciousPerson}");
            Game.LogTrivial($"[1803 Standard Callouts] Reckless Driver: {EnableRecklessDriver}");
            Game.LogTrivial($"[1803 Standard Callouts] Burglary Alarm: {EnableBurglaryAlarm}");
            Game.LogTrivial($"[1803 Standard Callouts] Shoplifting: {EnableShoplifting}");
            Game.LogTrivial($"[1803 Standard Callouts] ===========================");
        }
    }
}
