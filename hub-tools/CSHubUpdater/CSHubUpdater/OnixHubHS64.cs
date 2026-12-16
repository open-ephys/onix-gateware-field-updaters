using oni;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CSHubUpdater
{
    [HubID(2)]
    internal class OnixHubHS64(OnixPort port) : OnixHub(port)
    {
        protected override async Task<double?> PowerHub()
        {
            // NB: The scan counts in tenths of a volt, the port controller's
            // resolution, so that every step is exact. Accumulating volts in
            // a double drifts below the intended voltages.
            const int ChargeTenths = 100;
            const int MinTenths = 33;
            const int MaxTenths = 65;
            const int StepTenths = 2;

            SetVoltage(0.0);
            Timing.Sleep(1000);

            SetVoltage(ChargeTenths / 10.0);
            Timing.Sleep(10);

            // NB: If the link never drops, scale from the lowest scan voltage
            int droppedAt = MinTenths;
            for (int tenths = MaxTenths; tenths >= MinTenths; tenths -= StepTenths)
            {
                SetVoltage(tenths / 10.0);
                Timing.Sleep(200);
                if (!CheckLinkState())
                {
                    if (tenths == MaxTenths)
                    {
                        return null;
                    }
                    droppedAt = tenths;
                    break;
                }
            }

            SetVoltage(MinTenths / 10.0);
            Timing.Sleep(100);
            SetVoltage(0);
            await Timing.Delay(1000);

            // NB: Empirical from tethers of different lengths in order to get 5.0V to 5.3V at headstage
            double voltage = Math.Round(1.4 * (droppedAt / 10.0) + 2.0, 1, MidpointRounding.AwayFromZero);
            if (voltage > MaxPortVoltage)
            {
                throw new IOException($"The headstage lost its link at {droppedAt / 10.0:0.0} V, so it needs a port " +
                    $"voltage of {voltage:0.0} V, more than the {MaxPortVoltage:0} V limit. " +
                    "Check the tether and its connections.");
            }
            SetVoltage(voltage);
            await Timing.Delay(200);
            return CheckLinkState() ? voltage : null;
        }
    }
}
