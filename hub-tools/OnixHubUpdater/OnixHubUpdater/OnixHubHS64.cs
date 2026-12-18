namespace OnixHubUpdater
{
    [HubID(2, "Headstage 64")]
    internal class OnixHubHS64(OnixPort port) : OnixHub(port)
    {
        protected override async Task<double?> PowerHub()
        {
            // NB: Follows ConfigureHeadstage64 in bonsai-onix1
            const double ChargeVoltage = 10.0;
            const double MinVoltage = 3.3;
            const double MaxVoltage = 6.5;
            const double VoltageIncrement = 0.2;

            SetVoltage(0.0);
            await Timing.Delay(1000);

            // Start with brief high voltage to charge caps
            SetVoltage(ChargeVoltage);
            // NB: Blocks, rather than awaits, because the pulse must be brief and an
            // await can resume later than asked
            Timing.Sleep(10);

            // Ramp voltage down to find the highest voltage at which the link
            // is lost. If the link holds down to MinVoltage, use one step
            // below MinVoltage.
            double lostAt = MaxVoltage;
            bool lockLost = false;
            foreach (var searchVoltage in SearchVoltages(MaxVoltage, MinVoltage, -VoltageIncrement))
            {
                lostAt = searchVoltage;
                SetVoltage(lostAt);
                await Timing.Delay(200);
                if (!CheckLinkState())
                {
                    if (lostAt == MaxVoltage)
                    {
                        return null;
                    }

                    lockLost = true;
                    break;
                }
            }

            if (!lockLost)
            {
                lostAt = Math.Round(MinVoltage - VoltageIncrement, 1);
            }

            SetVoltage(MinVoltage);
            await Timing.Delay(100);
            SetVoltage(0);
            // NB: Headstage 64 must stay unpowered this long before the operating
            // voltage is applied, because of a flaw in its hardware design. 1 s,
            // as bonsai-onix1 uses, is not enough. Do not shorten this without
            // testing on hardware.
            await Timing.Delay(5000);

            // NB: Empirical from tethers of different lengths. Targets 5.0 V
            // to 5.3 V at the headstage, which gives full operation while
            // staying below the 5.5 V absolute maximum rating of its
            // components. Rounded to the voltage the port applies.
            double voltage = Math.Round(lostAt + 0.4 * lostAt + 2.0, 1, MidpointRounding.AwayFromZero);
            if (voltage > MaxPortVoltage)
            {
                throw new IOException($"The headstage lost its link at {lostAt:0.0} V, so it needs a port " +
                    $"voltage of {voltage:0.0} V, more than the {MaxPortVoltage:0} V limit. " +
                    "Check the tether and its connections.");
            }
            SetVoltage(voltage);
            await Timing.Delay(200);
            return CheckLinkState() ? voltage : null;
        }
    }
}
