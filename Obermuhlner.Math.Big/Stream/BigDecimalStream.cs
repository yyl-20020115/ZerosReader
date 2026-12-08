namespace Obermuhlner.Math.Big.Stream;

/// <summary>
/// Provides factory methods for sequences (<see cref="IEnumerable{T}"/>) of <see cref="BigDecimal"/> values.
/// C# equivalent of the Java BigDecimalStream class; Java Streams map to LINQ-friendly enumerables.
/// </summary>
public static class BigDecimalStream
{
    /// <summary>Values from <paramref name="startInclusive"/> (inclusive) to <paramref name="endExclusive"/> (exclusive) by <paramref name="step"/>.</summary>
    public static IEnumerable<BigDecimal> Range(BigDecimal startInclusive, BigDecimal endExclusive, BigDecimal step, MathContext mathContext)
    {
        if (step.Sign == 0)
            throw new ArgumentException("invalid step: 0", nameof(step));
        if (endExclusive.Subtract(startInclusive).Sign != step.Sign)
            yield break;

        var value = startInclusive;
        int sign = step.Sign;
        while (sign > 0 ? value.CompareTo(endExclusive) < 0 : value.CompareTo(endExclusive) > 0)
        {
            yield return value;
            value = value.Add(step, mathContext);
        }
    }

    /// <summary>long overload (converted with BigDecimal.ValueOf).</summary>
    public static IEnumerable<BigDecimal> Range(long startInclusive, long endExclusive, long step, MathContext mathContext)
        => Range(BigDecimal.ValueOf(startInclusive), BigDecimal.ValueOf(endExclusive), BigDecimal.ValueOf(step), mathContext);

    /// <summary>double overload (converted with BigDecimal.ValueOf).</summary>
    public static IEnumerable<BigDecimal> Range(double startInclusive, double endExclusive, double step, MathContext mathContext)
        => Range(BigDecimal.ValueOf(startInclusive), BigDecimal.ValueOf(endExclusive), BigDecimal.ValueOf(step), mathContext);

    /// <summary>Values from <paramref name="startInclusive"/> to <paramref name="endInclusive"/> (both inclusive) by <paramref name="step"/>.</summary>
    public static IEnumerable<BigDecimal> RangeClosed(BigDecimal startInclusive, BigDecimal endInclusive, BigDecimal step, MathContext mathContext)
    {
        if (step.Sign == 0)
            throw new ArgumentException("invalid step: 0", nameof(step));
        if (endInclusive.Subtract(startInclusive).Sign != step.Sign &&
            endInclusive.CompareTo(startInclusive) != 0)
            yield break;

        var value = startInclusive;
        int sign = step.Sign;
        while (sign > 0 ? value.CompareTo(endInclusive) <= 0 : value.CompareTo(endInclusive) >= 0)
        {
            yield return value;
            value = value.Add(step, mathContext);
        }
    }

    /// <summary>long overload of RangeClosed.</summary>
    public static IEnumerable<BigDecimal> RangeClosed(long startInclusive, long endInclusive, long step, MathContext mathContext)
        => RangeClosed(BigDecimal.ValueOf(startInclusive), BigDecimal.ValueOf(endInclusive), BigDecimal.ValueOf(step), mathContext);

    /// <summary>double overload of RangeClosed.</summary>
    public static IEnumerable<BigDecimal> RangeClosed(double startInclusive, double endInclusive, double step, MathContext mathContext)
        => RangeClosed(BigDecimal.ValueOf(startInclusive), BigDecimal.ValueOf(endInclusive), BigDecimal.ValueOf(step), mathContext);
}
