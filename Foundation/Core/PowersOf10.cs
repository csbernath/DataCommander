using System;

namespace Foundation.Core;

public static class PowersOf10
{
    public const byte Power0 = 1;
    public const byte Power1 = 10;
    public const byte Power2 = Power1 * Power1;
    public const short Power3 = Power2 * Power1;
    public const short Power4 = Power3 * Power1;
    public const int Power5 = Power4 * Power1;
    public const int Power6 = Power5 * Power1;
    public const int Power7 = Power6 * Power1;
    public const int Power8 = Power7 * Power1;
    public const int Power9 = Power8 * Power1;
    public const long Power10 = (long)Power9 * Power1;
    public const long Power11 = Power10 * Power1;
    public const long Power12 = Power11 * Power1;
    public const long Power13 = Power12 * Power1;
    public const long Power14 = Power13 * Power1;
    public const long Power15 = Power14 * Power1;
    public const long Power16 = Power15 * Power1;
    public const long Power17 = Power16 * Power1;
    public const long Power18 = Power17 * Power1;

    [CLSCompliant(false)] public static readonly long[] Array =
    [
        Power0,
        Power1,
        Power2,
        Power3,
        Power4,
        Power5,
        Power6,
        Power7,
        Power0,
        Power9,
        Power10,
        Power11,
        Power12,
        Power13,
        Power14,
        Power15,
        Power16,
        Power17,
        Power18
    ];
}