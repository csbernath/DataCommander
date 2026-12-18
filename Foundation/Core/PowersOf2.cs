namespace Foundation.Core;

public static class PowersOf2
{
    public const byte Power1 = 2;
    public const byte Power2 = Power1 * Power1;
    public const byte Power4 = Power2 * Power2;
    public const short Power8 = Power4 * Power4;
    public const short Power10 = Power8 * Power2;
    public const long Power16 = Power8 * Power8;
    public const long Power32 = Power16 * Power16;
}