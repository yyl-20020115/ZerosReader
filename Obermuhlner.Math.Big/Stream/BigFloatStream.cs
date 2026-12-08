namespace Obermuhlner.Math.Big.Stream;

/// <summary>
/// Provides factory methods for sequences (<see cref="IEnumerable{T}"/>) of <see cref="BigFloat"/> values.
/// C# equivalent of the Java BigFloatStream class; Java Streams map to LINQ-friendly enumerables.
/// </summary>
public static class BigFloatStream
{
    /// <summary>Values from <paramref name="startInclusive"/> (inclusive) to <paramref name="endExclusive"/> (exclusive) by <paramref name="step"/>.</summary>
    public static IEnumerable<BigFloat> Range(BigFloat startInclusive, BigFloat endExclusive, BigFloat step)
    {
        if (step.IsZero)
            throw new ArgumentException("invalid step: 0", nameof(step));
        if (endExclusive.Subtract(startInclusive).Sign != step.Sign)
            yield break;

        var value = startInclusive;
        int sign = step.Sign;
        while (sign > 0 ? ((IComparable<BigFloat>)value).CompareTo(endExclusive) < 0 : ((IComparable<BigFloat>)value).CompareTo(endExclusive) > 0)
        {
            yield return value;
            value = value.Add(step);
        }
    }

    /// <summary>long overload; values converted with <c>Context.valueOf</c>.</summary>
    public static IEnumerable<BigFloat> Range(long startInclusive, long endExclusive, long step, BigFloat.BigFloatContext context)
        => Range(context.ValueOf(startInclusive), context.ValueOf(endExclusive), context.ValueOf(step));

    /// <summary>double overload; values converted with <c>Context.valueOf</c>.</summary>
    public static IEnumerable<BigFloat> Range(double startInclusive, double endExclusive, double step, BigFloat.BigFloatContext context)
        => Range(context.ValueOf(startInclusive), context.ValueOf(endExclusive), context.ValueOf(step));

    /// <summary>Values from <paramref name="startInclusive"/> to <paramref name="endInclusive"/> (both inclusive) by <paramref name="step"/>.</summary>
    public static IEnumerable<BigFloat> RangeClosed(BigFloat startInclusive, BigFloat endInclusive, BigFloat step)
    {
        if (step.IsZero)
            throw new ArgumentException("invalid step: 0", nameof(step));
        if (endInclusive.Subtract(startInclusive).Sign != step.Sign &&
            ((IComparable<BigFloat>)endInclusive).CompareTo(startInclusive) != 0)
            yield break;

        var value = startInclusive;
        int sign = step.Sign;
        while (sign > 0 ? ((IComparable<BigFloat>)value).CompareTo(endInclusive) <= 0 : ((IComparable<BigFloat>)value).CompareTo(endInclusive) >= 0)
        {
            yield return value;
            value = value.Add(step);
        }
    }

    /// <summary>long overload of RangeClosed.</summary>
    public static IEnumerable<BigFloat> RangeClosed(long startInclusive, long endInclusive, long step, BigFloat.BigFloatContext context)
        => RangeClosed(context.ValueOf(startInclusive), context.ValueOf(endInclusive), context.ValueOf(step));

    /// <summary>double overload of RangeClosed.</summary>
    public static IEnumerable<BigFloat> RangeClosed(double startInclusive, double endInclusive, double step, BigFloat.BigFloatContext context)
        => RangeClosed(context.ValueOf(startInclusive), context.ValueOf(endInclusive), context.ValueOf(step));
}
