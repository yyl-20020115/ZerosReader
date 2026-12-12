using System.Globalization;

namespace Obermuhlner.Math.Big;

/// <summary>
/// Immutable context for arbitrary-precision decimal arithmetic, compatible with java.math.MathContext.
/// </summary>
public sealed class MathContext : IEquatable<MathContext>
{
    /// <summary>Context with unlimited precision (precision = 0, HALF_UP).</summary>
    public static readonly MathContext Unlimited = new(0, RoundingMode.HalfUp);

    /// <summary>Context with 7 digit precision and HALF_EVEN rounding (IEEE 754 single).</summary>
    public static readonly MathContext Decimal32 = new(7, RoundingMode.HalfEven);

    /// <summary>Context with 16 digit precision and HALF_EVEN rounding (IEEE 754 double).</summary>
    public static readonly MathContext Decimal64 = new(16, RoundingMode.HalfEven);

    /// <summary>Context with 34 digit precision and HALF_EVEN rounding (IEEE 754 quadruple).</summary>
    public static readonly MathContext Decimal128 = new(34, RoundingMode.HalfEven);
    public static readonly MathContext Default = Decimal128;

    /// <summary>The number of digits to be used for an operation.</summary>
    public int Precision { get; }

    /// <summary>The rounding mode to be used for an operation.</summary>
    public RoundingMode RoundingMode { get; }

    public static MathContext Create(int precision, RoundingMode roundingMode) => new(precision, roundingMode);

    /// <summary>Creates a MathContext with the specified precision and HALF_UP rounding.</summary>
    public MathContext(int precision = 0) : this(precision, RoundingMode.HalfUp) { }

    /// <summary>Creates a MathContext with the specified precision and rounding mode.</summary>
    public MathContext(int precision = 0, RoundingMode roundingMode = RoundingMode.HalfUp)
    {
        if (precision < 0)
            throw new ArgumentOutOfRangeException(nameof(precision), "precision must be non-negative");
        if (roundingMode == RoundingMode.Unnecessary && precision != 0)
            throw new ArgumentException("The rounding mode UNNECESSARY is not permitted with non-zero precision", nameof(roundingMode));

        Precision = precision;
        RoundingMode = roundingMode;
    }

    /// <summary>Creates a MathContext from a string of the form "precision=... roundingMode=...".</summary>
    public MathContext(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        int precision = -1;
        RoundingMode? roundingMode = null;
        foreach (var part in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=');
            if (kv.Length != 2)
                throw new FormatException($"Invalid MathContext string: {value}");
            switch (kv[0])
            {
                case "precision":
                    precision = int.Parse(kv[1], CultureInfo.InvariantCulture);
                    break;
                case "roundingMode":
                    roundingMode = Enum.Parse<RoundingMode>(kv[1]);
                    break;
                default:
                    throw new FormatException($"Invalid MathContext string: {value}");
            }
        }

        if (precision < 0)
            throw new FormatException($"Missing precision in MathContext string: {value}");

        Precision = precision;
        RoundingMode = roundingMode ?? RoundingMode.HalfUp;
    }

    /// <inheritdoc/>
    public bool Equals(MathContext? other) => other is not null && Precision == other.Precision && RoundingMode == other.RoundingMode;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as MathContext);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Precision, RoundingMode);

    /// <inheritdoc/>
    public override string ToString() => Precision == 0
            ? "precision=0"
            : $"precision={Precision} roundingMode={RoundingMode}";
}
