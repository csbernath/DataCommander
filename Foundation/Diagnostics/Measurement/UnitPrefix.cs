namespace Foundation.Diagnostics.Measurement;

/// <summary>
/// https://en.wikipedia.org/wiki/Unit_prefix
/// </summary>
public class UnitPrefix(string name, string symbol, long @base)
{
    public readonly string Name = name;    
    public readonly string Symbol = symbol;
    public readonly long Base = @base;    
}