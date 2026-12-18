using oni;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CSHubUpdater
{
    [HubID(4)]
    internal class OnixHubRHS2116(OnixPort port) : OnixHub(port)
    {
        // NB: Confirmed on hardware: after an interrupted write, a power cycle
        // starts the backup image
        public override bool HasBackupImage => true;

        protected override async Task<double?> PowerHub()
        {
            const double MinVoltage = 3.6;
            const double MaxVoltage = 4.8;
            const double VoltageOffset = 2.0;
            const double VoltageIncrement = 0.2;

            foreach (var searchVoltage in SearchVoltages(MinVoltage, MaxVoltage, VoltageIncrement))
            {
                await SetPortVoltage(searchVoltage);
                if (CheckLinkState())
                {
                    double voltage = Math.Round(searchVoltage + VoltageOffset, 1);
                    await SetPortVoltage(voltage);
                    return CheckLinkState() ? voltage : null;
                }
            }
            return null;
        }

        async Task SetPortVoltage(double voltage)
        {
            SetVoltage(0.0);
            await Timing.Delay(500);
            SetVoltage(voltage);
            await Timing.Delay(500);
        }
    }
}
