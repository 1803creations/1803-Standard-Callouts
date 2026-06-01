using System.Drawing;
using LSPD_First_Response.Mod.Callouts;

namespace _1803StandardCallouts
{
    [CalloutInfo("LSIA Traffic Stop Backup Required", CalloutProbability.Medium)]
    public class TrafficStopBackupLSIA : TrafficStopBackupLSPD
    {
        protected override string AgencyCode => "LSIA";
        protected override string AgencyDisplayName => "LSIA";
        protected override string AgencyLogName => "TrafficStopBackupLSIA";
        protected override string VehicleIniSection => "LSIA";
        protected override Color RouteColor => Color.SkyBlue;
    }
}
