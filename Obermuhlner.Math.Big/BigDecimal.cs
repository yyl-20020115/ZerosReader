using System.Globalization;
using System.Numerics;
using System.Text;

namespace Obermuhlner.Math.Big;

/// <summary>
/// Immutable arbitrary-precision signed decimal number, compatible with java.math.BigDecimal.
/// A BigDecimal consists of an arbitrary precision integer unscaled value and a 32-bit integer scale.
/// If zero or positive, the scale is the number of digits to the right of the decimal point.
/// If negative, the unscaled value of the number is multiplied by ten to the power of the negation of the scale.
/// </summary>
public struct BigDecimal : IComparable<BigDecimal>, IEquatable<BigDecimal>
{
    public static readonly BigDecimal Pi =
        new("3.141592653589793238462643383279502884197169399375105820974944592307816406286208998628034825342117067982148086513282306647093844609550582231725359408128481117450284102701938521105559644622948954930381964428810975665933446128475648233786783165271201909145648566923460348610454326648213393607260249141273724587006606315588174881520920962829254091715364367892590360011330530548820466521384146951941511609433057270365759591953092186117381932611793105118548074462379962749567351885752724891227938183011949128831426076900422421902267105562632111110937054421750694165896040807198403850962455444362981230987879927244284909188845801561660979191338754992005240636899125607176060588611646710940507754100225698315520005593572972571636269561882670428252483600823257530420752963450");

    public static readonly BigDecimal _2Pi = Pi * 2;
    public static readonly BigDecimal Pi_2 = Pi / 2;
    private static readonly BigInteger BigTen = new(10);
    private static readonly Dictionary<int, BigInteger> PowersOfTen = [];

    /// <summary>Zero with scale 0.</summary>
    public static readonly BigDecimal Zero = new(BigInteger.Zero, 0);

    /// <summary>One with scale 0.</summary>
    public static readonly BigDecimal One = new(BigInteger.One, 0);
    public static readonly BigDecimal Two = new(2, 0);

    /// <summary>Ten with scale 0.</summary>
    public static readonly BigDecimal Ten = new(BigTen, 0);
    public static readonly BigDecimal Three = new(3);
    public static readonly BigDecimal MinusOne = new(-1);
    public static readonly BigDecimal OneHalf = new(0.5);
    public static readonly BigDecimal OneQuarter = new(0.25);
    public static readonly BigDecimal OneHundredEighty = new(180);
    public static readonly BigDecimal DoubleMaxValue = new(double.MaxValue);
    public static readonly BigDecimal RoughlyTwoPi = new BigDecimal("3.141592653589793") * 2;

    private BigInteger _unscaledValue;
    private int _scale;
    private int _precision; // -1 means not yet computed

    /// <summary>The unscaled value of this BigDecimal.</summary>
    public readonly BigInteger UnscaledValue => _unscaledValue;

    /// <summary>The scale of this BigDecimal.</summary>
    public readonly int Scale => _scale;

    /// <summary>The precision (number of digits in the unscaled value) of this BigDecimal.</summary>
    public int Precision
    {
        get
        {
            if (_precision < 0)
                _precision = ComputePrecision(_unscaledValue);
            return _precision;
        }
    }

    /// <summary>Creates a BigDecimal from an unscaled value and a scale.</summary>
    public BigDecimal(BigInteger unscaledValue, int scale)
    {
        _unscaledValue = unscaledValue;
        _scale = scale;
        _precision = -1;
    }

    /// <summary>Creates a BigDecimal from an unscaled value, scale and MathContext.</summary>
    public BigDecimal(BigInteger unscaledValue, int scale, MathContext context)
        : this(unscaledValue, scale)
    {
        RoundInPlace(context);
    }

    /// <summary>Creates a BigDecimal from a string representation.</summary>
    public BigDecimal(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!TryParse(value, out _unscaledValue, out _scale))
            throw new ArgumentException("Invalid string representation", nameof(value));
        _precision = -1;
    }

    /// <summary>Creates a BigDecimal from a string representation, applying a MathContext.</summary>
    public BigDecimal(string value, MathContext context)
        : this(value)
    {
        RoundInPlace(context);
    }

    /// <summary>Creates a BigDecimal from a char array representation.</summary>
    public BigDecimal(char[] value) : this(new string(value))
    {
    }

    /// <summary>Creates a BigDecimal from a char array representation, applying a MathContext.</summary>
    public BigDecimal(char[] value, MathContext context) : this(new string(value), context)
    {
    }

    /// <summary>Creates a BigDecimal from a long.</summary>
    public BigDecimal(long value)
    {
        _unscaledValue = new(value);
        _scale = 0;
        _precision = -1;
    }

    /// <summary>Creates a BigDecimal from a long, applying a MathContext.</summary>
    public BigDecimal(long value, MathContext context) : this(value)
    {
        RoundInPlace(context);
    }

    /// <summary>Creates a BigDecimal from an int.</summary>
    public BigDecimal(int value) : this((long)value)
    {
    }

    /// <summary>Creates a BigDecimal from a BigInteger.</summary>
    public BigDecimal(BigInteger value)
    {
        _unscaledValue = value;
        _scale = 0;
        _precision = -1;
    }

    /// <summary>Creates a BigDecimal from a BigInteger, applying a MathContext.</summary>
    public BigDecimal(BigInteger value, MathContext context) : this(value)
    {
        RoundInPlace(context);
    }

    /// <summary>Creates a BigDecimal from a double using its canonical decimal representation.</summary>
    public BigDecimal(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException($"Invalid double value: {value}", nameof(value));
        if (!TryParse(value.ToString("R", CultureInfo.InvariantCulture), out _unscaledValue, out _scale))
            throw new ArgumentException("Invalid double representation", nameof(value));
        _precision = -1;
    }

    /// <summary>Creates a BigDecimal from a double, applying a MathContext.</summary>
    public BigDecimal(double value, MathContext context) : this(value)
    {
        RoundInPlace(context);
    }

    /// <summary>Creates a BigDecimal from a decimal.</summary>
    public BigDecimal(decimal value)
    {
        var bits = decimal.GetBits(value);
        var unscaled = new BigInteger((uint)bits[2]) << 64 | new BigInteger((uint)bits[1]) << 32 | new BigInteger((uint)bits[0]);
        int scale = (bits[3] >> 16) & 0x7F;
        if ((bits[3] & unchecked((int)0x80000000)) != 0)
            unscaled = -unscaled;
        _unscaledValue = unscaled;
        _scale = scale;
        _precision = -1;
    }

    /// <summary>Returns a BigDecimal whose value is (long val), with a scale of zero.</summary>
    public static BigDecimal Of(long value) => new(value);

    /// <summary>Returns a BigDecimal whose value is (int val), with a scale of zero.</summary>
    public static BigDecimal Of(int value) => new(value);

    /// <summary>Returns a BigDecimal whose value is (double val), using the canonical string representation.</summary>
    public static BigDecimal Of(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException($"Invalid double value: {value}", nameof(value));
        var s = value.ToString("R", CultureInfo.InvariantCulture);
        // Java's Double.toString() always keeps a fractional digit for finite
        // whole numbers ("10.0"), which determines BigDecimal's scale.
        // .NET's "R" format drops it ("10"), so append ".0" to match Java.
        if (s.IndexOf('.') < 0 && s.IndexOf('E') < 0 && s.IndexOf('e') < 0)
            s += ".0";
        return new(s);
    }

    /// <summary>Returns a BigDecimal whose value is (BigInteger val), with a scale of zero.</summary>
    public static BigDecimal Of(BigInteger value) => new(value);

    public static bool TryParse(string str, out BigDecimal big)
    {
        if (!TryParse(str, out var unscaled, out var scale))
        {
            big = default;
            return false;
        }
        big = new BigDecimal(unscaled, scale);
        return true;
    }
    private static bool TryParse(string str, out BigInteger unscaled, out int scale)
    {
        unscaled = default;
        scale = default;
        var s = str.Trim();
        if (s.Length == 0)
            return false;

        var negative = false;
        if (s[0] == '-')
        {
            negative = true;
            s = s[1..];
        }
        else if (s[0] == '+')
        {
            s = s[1..];
        }

        if (s.Length == 0)
            return false;

        var exponent = 0;
        var eIndex = s.IndexOfAny(['e', 'E']);
        if (eIndex >= 0)
        {
            var expStr = s[(eIndex + 1)..];
            if (!int.TryParse(expStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out exponent))
                throw new FormatException($"Invalid exponent: {expStr}");
            s = s[..eIndex];
        }

        var dotIndex = s.IndexOf('.');
        if (dotIndex >= 0)
        {
            if (s.IndexOf('.', dotIndex + 1) >= 0)
                throw new FormatException("Multiple decimal points");
            scale = s.Length - dotIndex - 1;
            s = s.Remove(dotIndex, 1);
        }
        else
        {
            scale = 0;
        }

        if (s.Length == 0)
            return false;

        foreach (char c in s)
        {
            if (c < '0' || c > '9')
                return false;
        }

        if (!BigInteger.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out unscaled))
            return false;

        if (negative)
            unscaled = -unscaled;

        scale -= exponent;
        return true;
    }

    private static int ComputePrecision(BigInteger value)
    {
        var abs = BigInteger.Abs(value);
        // BigInteger.ToString().Length gives decimal digit count
        return abs.IsZero ? 1 : abs.ToString(CultureInfo.InvariantCulture).Length;
    }

    private static BigInteger Pow10(int n)
    {
        if (n <= 0)
            return BigInteger.One;
        lock (PowersOfTen)
        {
            if (PowersOfTen.TryGetValue(n, out var cached))
                return cached;
            var result = BigInteger.Pow(BigTen, n);
            PowersOfTen[n] = result;
            return result;
        }
    }

    /// <summary>Returns the signum function of this BigDecimal.</summary>
    public readonly int Sign => _unscaledValue.Sign;
    public readonly bool IsPositive => this.Sign > 0;
    public readonly bool IsNegative => this.Sign < 0;
    public readonly bool IsZero => this._unscaledValue.IsZero;

    /// <summary>Compares this BigDecimal numerically with another.</summary>
    public readonly int CompareTo(BigDecimal other)
    {
        if (_scale == other._scale)
            return _unscaledValue.CompareTo(other._unscaledValue);

        // Align scales and compare unscaled values directly. This is exactly
        // Java's BigDecimal.compareTo semantics for all cases (including zero
        // and mixed signs) and avoids the invalid adjusted-exponent shortcut.
        var maxScale = System.Math.Max(_scale, other._scale);
        var a = _unscaledValue * Pow10(maxScale - _scale);
        var b = other._unscaledValue * Pow10(maxScale - other._scale);
        return a.CompareTo(b);
    }

    /// <summary>Compares this BigDecimal with another object for equality.</summary>
    public readonly bool Equals(BigDecimal other) => _scale == other._scale && _unscaledValue.Equals(other._unscaledValue);

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => Equals(obj is BigDecimal d ? d : default);

    /// <inheritdoc/>
    public override readonly int GetHashCode() => HashCode.Combine(_unscaledValue, _scale);

    /// <summary>Returns a BigDecimal whose value is (this + augend).</summary>
    public readonly BigDecimal Add(BigDecimal augend)
    {
        if (_scale == augend._scale)
            return new BigDecimal(_unscaledValue + augend._unscaledValue, _scale);

        var maxScale = System.Math.Max(_scale, augend._scale);
        var a = _unscaledValue * Pow10(maxScale - _scale);
        var b = augend._unscaledValue * Pow10(maxScale - augend._scale);
        return new(a + b, maxScale);
    }

    /// <summary>Returns a BigDecimal whose value is (this + augend), with rounding per MathContext.</summary>
    public readonly BigDecimal Add(BigDecimal augend, MathContext context)
        => Add(augend).Round(context);

    /// <summary>Returns a BigDecimal whose value is (this - subtrahend).</summary>
    public readonly BigDecimal Subtract(BigDecimal subtrahend)
    {
        if (_scale == subtrahend._scale)
            return new(_unscaledValue - subtrahend._unscaledValue, _scale);

        var maxScale = System.Math.Max(_scale, subtrahend._scale);
        var a = _unscaledValue * Pow10(maxScale - _scale);
        var b = subtrahend._unscaledValue * Pow10(maxScale - subtrahend._scale);
        return new(a - b, maxScale);
    }

    /// <summary>Returns a BigDecimal whose value is (this - subtrahend), with rounding per MathContext.</summary>
    public readonly BigDecimal Subtract(BigDecimal subtrahend, MathContext context)
        => Subtract(subtrahend).Round(context);

    /// <summary>Returns a BigDecimal whose value is (this * multiplicand).</summary>
    public readonly BigDecimal Multiply(BigDecimal multiplicand)
        => new(_unscaledValue * multiplicand._unscaledValue, _scale + multiplicand._scale);

    /// <summary>Returns a BigDecimal whose value is (this * multiplicand), with rounding per MathContext.</summary>
    public readonly BigDecimal Multiply(BigDecimal multiplicand, MathContext context)
        => Multiply(multiplicand).Round(context);

    /// <summary>Returns a BigDecimal whose value is (this / divisor), with exact division.</summary>
    public readonly BigDecimal Divide(BigDecimal divisor)
    {
        if (divisor._unscaledValue.IsZero)
            throw new DivideByZeroException("Division by zero");

        if (_unscaledValue.IsZero)
            return new BigDecimal(BigInteger.Zero, System.Math.Max(0, _scale - divisor._scale));

        var sign = Sign * divisor.Sign;
        var num = BigInteger.Abs(_unscaledValue);
        var den = BigInteger.Abs(divisor._unscaledValue);
        var preferredScale = _scale - divisor._scale;

        // Try division with increasing scale until exact
        var scale = preferredScale;
        var scaledNum = num;
        for (int i = 0; i < 1000; i++)
        {
            var quotient = BigInteger.DivRem(scaledNum, den, out var remainder);
            if (remainder.IsZero)
            {
                // Strip trailing zeros down to preferred scale
                while (scale > preferredScale && quotient % BigTen == 0)
                {
                    quotient /= BigTen;
                    scale--;
                }
                return new(sign < 0 ? -quotient : quotient, scale);
            }
            scaledNum *= BigTen;
            scale++;
        }
        throw new ArithmeticException("Division does not terminate");
    }

    /// <summary>Returns a BigDecimal whose value is (this / divisor), with rounding per MathContext.</summary>
    public readonly BigDecimal Divide(BigDecimal divisor, MathContext context)
    {
        if (divisor._unscaledValue.IsZero)
            throw new DivideByZeroException("Division by zero");

        if (context.Precision == 0)
            return Divide(divisor);

        if (_unscaledValue.IsZero)
            return new(BigInteger.Zero, 0);

        var sign = Sign * divisor.Sign;
        var num = BigInteger.Abs(_unscaledValue);
        var den = BigInteger.Abs(divisor._unscaledValue);
        var preferredScale = _scale - divisor._scale;

        // Compute enough digits for the requested precision plus guard digits
        var numDigits = GetDigitCount(num);
        var denDigits = GetDigitCount(den);
        var guard = 10;
        var extra = context.Precision + guard + denDigits - numDigits;
        if (extra < 0)
            extra = 0;

        var scaledNum = num * Pow10(extra);
        var quotient = BigInteger.DivRem(scaledNum, den, out var remainder);
        var resultScale = preferredScale + extra;

        if (remainder.IsZero)
        {
            // Strip trailing zeros down to preferred scale
            while (resultScale > preferredScale && quotient % BigTen == 0)
            {
                quotient /= BigTen;
                resultScale--;
            }
        }

        var result = new BigDecimal(sign < 0 ? -quotient : quotient, resultScale);
        return result.Round(context);
    }

    /// <summary>Returns a BigDecimal whose value is (this / divisor) with the specified rounding mode.</summary>
    public BigDecimal Divide(BigDecimal divisor, RoundingMode roundingMode)
        => Divide(divisor, new MathContext(Precision, roundingMode));

    /// <summary>Returns a BigDecimal whose value is (this / divisor) with the specified scale and rounding mode.</summary>
    public BigDecimal Divide(BigDecimal divisor, int scale, RoundingMode roundingMode)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(scale);
        var result = Divide(divisor, new MathContext(scale + Precision + 20, roundingMode));
        return result.SetScale(scale, roundingMode);
    }

    /// <summary>Returns a BigDecimal whose value is (this % divisor).</summary>
    public readonly BigDecimal Remainder(BigDecimal divisor)
    {
        if (divisor._unscaledValue.IsZero)
            throw new DivideByZeroException("Division by zero");

        if (_unscaledValue.IsZero)
            return this;

        var maxScale = System.Math.Max(_scale, divisor._scale);
        var a = _unscaledValue * Pow10(maxScale - _scale);
        var b = divisor._unscaledValue * Pow10(maxScale - divisor._scale);
        var remainder = a % b;
        return new(remainder, maxScale);
    }

    /// <summary>Returns (this % divisor), rounded with the specified MathContext (Java remainder(BigDecimal, MathContext)).</summary>
    public readonly BigDecimal Remainder(BigDecimal divisor, MathContext context)
    {
        var result = Remainder(divisor);
        return context.Precision == 0 ? result : result.Round(context);
    }

    /// <summary>Returns a two-element array containing (this / divisor) and (this % divisor).</summary>
    public readonly BigDecimal[] DivideAndRemainder(BigDecimal divisor)
    {
        if (divisor._unscaledValue.IsZero)
            throw new DivideByZeroException("Division by zero");
        var quotient = Divide(divisor);
        var remainder = Remainder(divisor);
        return [quotient, remainder];
    }

    /// <summary>Returns the integral part of (this / divisor).</summary>
    public readonly BigDecimal DivideToIntegralValue(BigDecimal divisor)
    {
        if (divisor._unscaledValue.IsZero)
            throw new DivideByZeroException("Division by zero");
        var result = Divide(divisor);
        return result.SetScale(System.Math.Max(0, result._scale - result.Precision), RoundingMode.Down);
    }

    /// <summary>Returns a BigDecimal whose value is the absolute value of this BigDecimal.</summary>
    public readonly BigDecimal Abs() => _unscaledValue.Sign >= 0 ? this : new(BigInteger.Abs(_unscaledValue), _scale);

    /// <summary>Returns a BigDecimal whose value is (-this).</summary>
    public readonly BigDecimal Negate() => new(-_unscaledValue, _scale);

    /// <summary>Returns a BigDecimal whose value is (-this), with rounding per MathContext.</summary>
    public readonly BigDecimal Negate(MathContext context) => Negate().Round(context);

    /// <summary>Returns the smaller of this and val.</summary>
    public readonly BigDecimal Min(BigDecimal val) => CompareTo(val) <= 0 ? this : val;

    /// <summary>Returns the larger of this and val.</summary>
    public readonly BigDecimal Max(BigDecimal val) => CompareTo(val) >= 0 ? this : val;

    /// <summary>Returns a BigDecimal whose value is (this ^ n).</summary>
    public readonly BigDecimal Pow(int n)
    {
        if (n < 0)
            throw new ArithmeticException("Negative exponent");
        if (n == 0)
            return One;
        if (n == 1)
            return this;

        var result = One;
        var baseValue = this;
        var exponent = n;
        while (exponent > 0)
        {
            if ((exponent & 1) != 0)
                result = result.Multiply(baseValue);
            exponent >>= 1;
            if (exponent > 0)
                baseValue = baseValue.Multiply(baseValue);
        }
        return result;
    }

    /// <summary>Returns a BigDecimal whose value is (this ^ n), with rounding per MathContext.</summary>
    public readonly BigDecimal Pow(int n, MathContext context)
    {
        if (n < 0)
            throw new ArithmeticException("Negative exponent");
        if (context.Precision == 0)
            return Pow(n);
        if (n == 0)
            return One;

        var result = One;
        var baseValue = this;
        var exponent = n;
        while (exponent > 0)
        {
            if ((exponent & 1) != 0)
                result = result.Multiply(baseValue, context);
            exponent >>= 1;
            if (exponent > 0)
                baseValue = baseValue.Multiply(baseValue, context);
        }
        return result;
    }

    /// <summary>Returns the square root of this BigDecimal with the precision specified by the MathContext.</summary>
    public readonly BigDecimal Sqrt(MathContext context)
    {
        if (context.Precision == 0)
            throw new ArithmeticException("Sqrt requires a MathContext with precision > 0");
        if (_unscaledValue.Sign < 0)
            throw new ArithmeticException("Negative argument to Sqrt");
        if (_unscaledValue.IsZero)
            return new BigDecimal(BigInteger.Zero, 0);

        var precision = context.Precision;
        var workContext = new MathContext(precision + 10, RoundingMode.HalfEven);
        var two = new BigDecimal(2);

        // Initial guess using integer square root
        var u = BigInteger.Abs(_unscaledValue);
        var guessScale = _scale;
        if ((guessScale & 1) != 0)
        {
            u *= BigTen;
            guessScale++;
        }
        var intSqrt = IntegerSqrt(u);
        BigDecimal x = new(intSqrt, guessScale / 2);
        if (x.Sign == 0)
            x = One;

        // Newton iteration
        BigDecimal previous;
        int maxIterations = precision * 2 + 50;
        for (int i = 0; i < maxIterations; i++)
        {
            var next = x.Add(Divide(x, workContext), workContext).Divide(two, workContext);
            previous = x;
            x = next;
            if (next.Equals(previous))
                break;
        }

        return x.Round(context);
    }

    private static BigInteger IntegerSqrt(BigInteger n)
    {
        if (n <= BigInteger.One)
            return n;
        var x = n;
        var y = (x + BigInteger.One) >> 1;
        while (y < x)
        {
            x = y;
            y = (x + n / x) >> 1;
        }
        return x;
    }

    private static int GetDigitCount(BigInteger value) => value.IsZero ? 1 : BigInteger.Abs(value).ToString(CultureInfo.InvariantCulture).Length;

    /// <summary>Returns a BigDecimal rounded according to the specified MathContext. Mutates internal fields for constructors.</summary>
    public BigDecimal Round(MathContext context)
    {
        if (context.Precision == 0 || _unscaledValue.IsZero)
            return this;

        var drop = Precision - context.Precision;
        if (drop <= 0)
            return this;

        var divisor = Pow10(drop);
        var absValue = BigInteger.Abs(_unscaledValue);
        var quotient = BigInteger.DivRem(absValue, divisor, out var remainder);
        var newScale = _scale - drop;
        var negative = _unscaledValue.Sign < 0;

        var roundUp = false;
        if (!remainder.IsZero)
        {
            switch (context.RoundingMode)
            {
                case RoundingMode.Up:
                    roundUp = true;
                    break;
                case RoundingMode.Down:
                    break;
                case RoundingMode.Ceiling:
                    roundUp = !negative;
                    break;
                case RoundingMode.Floor:
                    roundUp = negative;
                    break;
                case RoundingMode.HalfUp:
                    roundUp = remainder * 2 >= divisor;
                    break;
                case RoundingMode.HalfDown:
                    roundUp = remainder * 2 > divisor;
                    break;
                case RoundingMode.HalfEven:
                    int cmp = (remainder * 2).CompareTo(divisor);
                    roundUp = cmp > 0 || (cmp == 0 && !quotient.IsEven);
                    break;
                case RoundingMode.Unnecessary:
                    throw new ArithmeticException("Rounding necessary");
                default:
                    throw new ArgumentOutOfRangeException(nameof(context));
            }
        }

        if (roundUp)
            quotient += BigInteger.One;

        if (negative)
            quotient = -quotient;

        return new(quotient, newScale);
    }

    private void RoundInPlace(MathContext context)
    {
        if (context.Precision == 0 || _unscaledValue.IsZero)
            return;
        var drop = Precision - context.Precision;
        if (drop <= 0)
            return;

        var divisor = Pow10(drop);
        var absValue = BigInteger.Abs(_unscaledValue);
        var quotient = BigInteger.DivRem(absValue, divisor, out var remainder);
        var negative = _unscaledValue.Sign < 0;

        var roundUp = false;
        if (!remainder.IsZero)
        {
            switch (context.RoundingMode)
            {
                case RoundingMode.Up: roundUp = true; break;
                case RoundingMode.Down: break;
                case RoundingMode.Ceiling: roundUp = !negative; break;
                case RoundingMode.Floor: roundUp = negative; break;
                case RoundingMode.HalfUp: roundUp = remainder * 2 >= divisor; break;
                case RoundingMode.HalfDown: roundUp = remainder * 2 > divisor; break;
                case RoundingMode.HalfEven:
                    int cmp = (remainder * 2).CompareTo(divisor);
                    roundUp = cmp > 0 || (cmp == 0 && !quotient.IsEven);
                    break;
                case RoundingMode.Unnecessary: throw new ArithmeticException("Rounding necessary");
                default: throw new ArgumentOutOfRangeException(nameof(context));
            }
        }
        if (roundUp)
            quotient += BigInteger.One;
        if (negative)
            quotient = -quotient;

        _unscaledValue = quotient;
        _scale -= drop;
        _precision = -1;
    }

    /// <summary>Returns a BigDecimal with the specified scale.</summary>
    public readonly BigDecimal SetScale(int newScale)
    {
        if (newScale == _scale)
            return this;
        var diff = _scale - newScale;
        return diff > 0
            ? new(_unscaledValue / Pow10(diff), newScale)
            : new(_unscaledValue * Pow10(-diff), newScale);
    }

    /// <summary>Returns a BigDecimal with the specified scale, applying rounding if necessary.</summary>
    public readonly BigDecimal SetScale(int newScale, RoundingMode roundingMode)
    {
        if (newScale == _scale)
            return this;
        var diff = _scale - newScale;
        if (diff < 0)
            return new(_unscaledValue * Pow10(-diff), newScale);

        var divisor = Pow10(diff);
        var absValue = BigInteger.Abs(_unscaledValue);
        var quotient = BigInteger.DivRem(absValue, divisor, out var remainder);
        var negative = _unscaledValue.Sign < 0;
        var roundUp = false;
        if (!remainder.IsZero)
        {
            switch (roundingMode)
            {
                case RoundingMode.Up: roundUp = true; break;
                case RoundingMode.Down: break;
                case RoundingMode.Ceiling: roundUp = !negative; break;
                case RoundingMode.Floor: roundUp = negative; break;
                case RoundingMode.HalfUp: roundUp = remainder * 2 >= divisor; break;
                case RoundingMode.HalfDown: roundUp = remainder * 2 > divisor; break;
                case RoundingMode.HalfEven:
                    int cmp = (remainder * 2).CompareTo(divisor);
                    roundUp = cmp > 0 || (cmp == 0 && !quotient.IsEven);
                    break;
                case RoundingMode.Unnecessary: throw new ArithmeticException("Rounding necessary");
                default: throw new ArgumentOutOfRangeException(nameof(roundingMode));
            }
        }
        if (roundUp)
            quotient += BigInteger.One;
        if (negative)
            quotient = -quotient;
        return new(quotient, newScale);
    }

    /// <summary>Returns a BigDecimal with the specified scale, applying rounding per MathContext.</summary>
    public readonly BigDecimal SetScale(int newScale, MathContext context)
        => SetScale(newScale, context.RoundingMode);

    /// <summary>Returns a BigDecimal which is this with the decimal point moved n places to the left.</summary>
    public readonly BigDecimal MovePointLeft(int n)
        => n < 0 ? MovePointRight(-n) : new(_unscaledValue, _scale + n);

    /// <summary>Returns a BigDecimal which is this with the decimal point moved n places to the right.</summary>
    public readonly BigDecimal MovePointRight(int n)
        => n < 0 ? MovePointLeft(-n) : new(_unscaledValue, _scale - n);

    /// <summary>Returns a BigDecimal which is this multiplied by 10^n.</summary>
    public readonly BigDecimal ScaleByPowerOfTen(int n) => new(_unscaledValue, _scale - n);

    /// <summary>Returns a BigDecimal with all trailing zeros removed.</summary>
    public readonly BigDecimal StripTrailingZeros()
    {
        if (_unscaledValue.IsZero)
            return Zero;

        var value = _unscaledValue;
        var scale = _scale;
        while (value % BigTen == 0)
        {
            value /= BigTen;
            scale--;
        }
        return new(value, scale);
    }

    /// <summary>Returns the unit in the last place of this BigDecimal.</summary>
    public readonly BigDecimal Ulp()
        => new(BigInteger.One, _scale);

    /// <summary>Converts this BigDecimal to a BigInteger, discarding any fractional part.</summary>
    public readonly BigInteger ToBigInteger()
        => _scale == 0 ? _unscaledValue : _scale < 0 ? _unscaledValue * Pow10(-_scale) : _unscaledValue / Pow10(_scale);

    /// <summary>Converts this BigDecimal to a BigInteger, throwing if any information would be lost.</summary>
    public readonly BigInteger ToBigIntegerExact()
    {
        if (_scale <= 0)
            return ToBigInteger();
        var divisor = Pow10(_scale);
        var quotient = BigInteger.DivRem(_unscaledValue, divisor, out var remainder);
        return !remainder.IsZero ? throw new ArithmeticException("Rounding necessary") : quotient;
    }

    /// <summary>Converts this BigDecimal to an int.</summary>
    public readonly int ToInt32() => (int)ToBigInteger();

    /// <summary>Converts this BigDecimal to an int, throwing if any information would be lost.</summary>
    public readonly int ToInt32Exact()
    {
        var value = ToBigIntegerExact();
        return value < int.MinValue || value > int.MaxValue ? throw new OverflowException("Overflow") : (int)value;
    }

    /// <summary>Converts this BigDecimal to a long.</summary>
    public readonly long ToInt64() => (long)ToBigInteger();

    /// <summary>Converts this BigDecimal to a long, throwing if  any information would be lost.</summary>
    public readonly long ToInt64Exact()
    {
        var value = ToBigIntegerExact();
        return value < long.MinValue || value > long.MaxValue ? throw new OverflowException("Overflow") : (long)value;
    }

    /// <summary>Converts this BigDecimal to a double.</summary>
    public double ToDouble() => double.Parse(ToString(), CultureInfo.InvariantCulture);

    /// <summary>Converts this BigDecimal to a float.</summary>
    public float ToSingle() => float.Parse(ToString(), CultureInfo.InvariantCulture);

    /// <summary>Converts this BigDecimal to a decimal.</summary>
    public decimal ToDecimal() => decimal.Parse(ToString(), CultureInfo.InvariantCulture);

    /// <summary>Returns the string representation of this BigDecimal, using scientific notation when appropriate.</summary>
    public override string ToString()
    {
        if (_scale == 0)
            return _unscaledValue.ToString(CultureInfo.InvariantCulture);

        var adjustedExponent = Precision - _scale - 1;
        return _scale > 0 && adjustedExponent >= -6 ? ToPlainString() : ToScientificString();
    }

    /// <summary>Returns a string representation of this BigDecimal without an exponent field.</summary>
    public readonly string ToPlainString()
    {
        var sign = _unscaledValue.Sign < 0 ? "-" : "";
        var digits = BigInteger.Abs(_unscaledValue).ToString(CultureInfo.InvariantCulture);

        if (_scale == 0)
            return sign + digits;

        if (_scale < 0)
            return sign + digits + new string('0', -_scale);

        if (digits.Length <= _scale)
            return sign + "0." + new string('0', _scale - digits.Length) + digits;

        var point = digits.Length - _scale;
        return string.Concat(sign, digits.AsSpan(0, point), ".", digits.AsSpan(point));
    }

    /// <summary>Returns a string representation of this BigDecimal using engineering notation.</summary>
    public string ToEngineeringString()
    {
        if (_scale == 0 || (_scale > 0 && Precision - _scale - 1 >= -6))
            return ToPlainString();

        var adjustedExponent = Precision - _scale - 1;
        var exponent = (adjustedExponent / 3) * 3;
        var sign = _unscaledValue.Sign < 0 ? "-" : "";
        var digits = BigInteger.Abs(_unscaledValue).ToString(CultureInfo.InvariantCulture);
        var decimalPoint = digits.Length - _scale - exponent;

        var builder = new StringBuilder();
        builder.Append(sign);
        if (decimalPoint <= 0)
        {
            builder.Append('0');
            if (decimalPoint < 0)
            {
                builder.Append('.');
                builder.Append('0', -decimalPoint);
            }
            builder.Append(digits);
        }
        else if (decimalPoint >= digits.Length)
        {
            builder.Append(digits);
            builder.Append('0', decimalPoint - digits.Length);
        }
        else
        {
            builder.Append(digits, 0, decimalPoint);
            builder.Append('.');
            builder.Append(digits, decimalPoint, digits.Length - decimalPoint);
        }
        builder.Append('E');
        if (exponent >= 0)
            builder.Append('+');
        builder.Append(exponent.ToString(CultureInfo.InvariantCulture));
        return builder.ToString();
    }

    private string ToScientificString()
    {
        var adjustedExponent = Precision - _scale - 1;
        var sign = _unscaledValue.Sign < 0 ? "-" : "";
        var digits = BigInteger.Abs(_unscaledValue).ToString(CultureInfo.InvariantCulture);

        var builder = new StringBuilder();
        builder.Append(sign);
        builder.Append(digits[0]);
        if (digits.Length > 1)
        {
            builder.Append('.');
            builder.Append(digits, 1, digits.Length - 1);
        }
        builder.Append('E');
        if (adjustedExponent >= 0)
            builder.Append('+');
        builder.Append(adjustedExponent.ToString(CultureInfo.InvariantCulture));
        return builder.ToString();
    }

    public static BigDecimal operator +(BigDecimal big, BigDecimal other) => big.Add(other);
    public static BigDecimal operator -(BigDecimal big, BigDecimal other) => big.Subtract(other);
    public static BigDecimal operator *(BigDecimal big, BigDecimal other) => big.Multiply(other);
    public static BigDecimal operator /(BigDecimal big, BigDecimal other) => big.Divide(other);

    public static BigDecimal operator +(BigDecimal big, int other) => big.Add(new BigDecimal(other));
    public static BigDecimal operator -(BigDecimal big, int other) => big.Subtract(new BigDecimal(other));
    public static BigDecimal operator *(BigDecimal big, int other) => big.Multiply(new BigDecimal(other));
    public static BigDecimal operator /(BigDecimal big, int other) => big.Divide(new BigDecimal(other));

    public static BigDecimal operator +(BigDecimal big, long other) => big.Add(new BigDecimal(other));
    public static BigDecimal operator -(BigDecimal big, long other) => big.Subtract(new BigDecimal(other));
    public static BigDecimal operator *(BigDecimal big, long other) => big.Multiply(new BigDecimal(other));
    public static BigDecimal operator /(BigDecimal big, long other) => big.Divide(new BigDecimal(other));

    public static BigDecimal operator +(BigDecimal big, float other) => big.Add(new BigDecimal(other));
    public static BigDecimal operator -(BigDecimal big, float other) => big.Subtract(new BigDecimal(other));
    public static BigDecimal operator *(BigDecimal big, float other) => big.Multiply(new BigDecimal(other));
    public static BigDecimal operator /(BigDecimal big, float other) => big.Divide(new BigDecimal(other));
    public static BigDecimal operator +(BigDecimal big, double other) => big.Add(new BigDecimal(other));
    public static BigDecimal operator -(BigDecimal big, double other) => big.Subtract(new BigDecimal(other));
    public static BigDecimal operator *(BigDecimal big, double other) => big.Multiply(new BigDecimal(other));
    public static BigDecimal operator /(BigDecimal big, double other) => big.Divide(new BigDecimal(other));
    public static BigDecimal operator -(BigDecimal big) => big.Negate();

    public static bool operator ==(BigDecimal left, BigDecimal right) => left.Equals(right);

    public static bool operator !=(BigDecimal left, BigDecimal right) => !(left == right);

    public static bool operator <(BigDecimal left, BigDecimal right) => left.CompareTo(right) < 0;

    public static bool operator <=(BigDecimal left, BigDecimal right) => left.CompareTo(right) <= 0;

    public static bool operator >(BigDecimal left, BigDecimal right) => left.CompareTo(right) > 0;

    public static bool operator >=(BigDecimal left, BigDecimal right) => left.CompareTo(right) >= 0;


    public static implicit operator double(BigDecimal value) => value.ToDouble();
    public static implicit operator int(BigDecimal value) => value.ToInt32();
    public static implicit operator long(BigDecimal value) => value.ToInt64();
    public static implicit operator float(BigDecimal value) => value.ToSingle();
    public static implicit operator decimal(BigDecimal value) => value.ToDecimal();
    public static implicit operator BigDecimal(int value) => new(value);
    public static implicit operator BigDecimal(long value) => new(value);
    public static implicit operator BigDecimal(float value) => new(value);
    public static implicit operator BigDecimal(double value) => new(value);
    public static implicit operator BigDecimal(decimal value) => new(value);

    public static BigComplex operator ~(BigDecimal value) => BigComplex.AsImaginary(value);

}
