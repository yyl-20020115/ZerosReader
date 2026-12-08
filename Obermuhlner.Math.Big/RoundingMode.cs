namespace Obermuhlner.Math.Big;

/// <summary>
/// Rounding behavior enumeration, compatible with java.math.RoundingMode.
/// </summary>
public enum RoundingMode : int
{
    /// <summary>Rounds away from zero.</summary>
    Up,

    /// <summary>Rounds towards zero.</summary>
    Down,

    /// <summary>Rounds towards positive infinity.</summary>
    Ceiling,

    /// <summary>Rounds towards negative infinity.</summary>
    Floor,

    /// <summary>Rounds towards the nearest neighbor; ties round away from zero.</summary>
    HalfUp,

    /// <summary>Rounds towards the nearest neighbor; ties round towards zero.</summary>
    HalfDown,

    /// <summary>Rounds towards the nearest neighbor; ties round to the even neighbor.</summary>
    HalfEven,

    /// <summary>Requires an exact result; throws ArithmeticException otherwise.</summary>
    Unnecessary
}
