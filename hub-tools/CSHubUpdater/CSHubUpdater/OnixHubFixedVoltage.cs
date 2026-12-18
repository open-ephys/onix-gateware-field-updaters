using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CSHubUpdater
{
    internal class OnixHubFixedVoltage(OnixPort port, double voltage) : OnixHub(port)
    {
        protected override async Task<double?> PowerHub()
        {
            SetVoltage(voltage); 
            await Timing.Delay(500);
            return CheckLinkState() ? voltage : null;
        }
    }
}
