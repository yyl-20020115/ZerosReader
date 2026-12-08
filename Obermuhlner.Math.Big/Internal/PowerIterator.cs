namespace Obermuhlner.Math.Big.Internal;

/// <summary>
/// Iterator over the powers of a value x. Allows efficient calculation of powers in a Taylor series.
/// </summary>
internal interface IPowerIterator
{
    /// <summary>Returns the current power.</summary>
    BigDecimal GetCurrentPower();

    /// <summary>Calculates the next power.</summary>
    void CalculateNextPower();
}
