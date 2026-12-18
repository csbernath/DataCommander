using Foundation.Core;

namespace Foundation.Diagnostics.Measurement;

public static class PowersOf1000
{
    public const short Power1 = PowersOf10.Power3;
    public const int Power2 = Power1 * Power1;
    public const int Power3 = Power2 * Power1;
    public const long Power4 = (long)Power3 * Power1;
    public const long Power5 = Power4 * Power1;
    public const long Power6 = Power5 * Power1;
}