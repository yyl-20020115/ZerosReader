using System.Numerics;

namespace Obermuhlner.Math.Big;

/// <summary>
/// A rational number represented as a quotient of two values.
/// Basic calculations with rational numbers (+ - * /) have no loss of precision.
/// </summary>
public readonly struct BigRational : IComparable<BigRational>, IEquatable<BigRational>
{
    public static readonly BigRational Zero = new(0);
    public static readonly BigRational One = new(1);
    public static readonly BigRational Two = new(2);
    public static readonly BigRational Ten = new(10);

    private readonly BigDecimal numerator;
    private readonly BigDecimal denominator;

    public BigRational(int value)
        : this(BigDecimal.ValueOf(value), BigDecimal.One)
    {
    }
    public BigRational(long value)
        : this(BigDecimal.ValueOf(value), BigDecimal.One)
    {
    }
    public BigRational(BigDecimal num, BigDecimal denom)
    {
        var n = num;
        var d = denom;
        if (d.Sign == 0)
            throw new ArithmeticException("Divide by zero");
        if (d.Sign < 0)
        {
            n = n.Negate();
            d = d.Negate();
        }
        numerator = n;
        denominator = d;
    }

    public BigInteger NumeratorBigInteger => numerator.ToBigInteger();

    public BigDecimal Numerator => numerator;

    public BigInteger DenominatorBigInteger => denominator.ToBigInteger();

    public BigDecimal Denominator => denominator;

    public BigRational Reduce()
    {
        var n = numerator.ToBigInteger();
        var d = denominator.ToBigInteger();
        var gcd = BigInteger.GreatestCommonDivisor(n, d);
        n /= gcd;
        d /= gcd;
        return ValueOf(n, d);
    }

    public BigRational IntegerPart 
        => Of(numerator.Subtract(numerator.Remainder(denominator)), denominator);

    public BigRational FractionPart 
        => Of(numerator.Remainder(denominator), denominator);

    public BigRational Negate() 
        => IsZero ? this : Of(numerator.Negate(), denominator);

    public BigRational Reciprocal() 
        => Of(denominator, numerator);

    public BigRational Abs() 
        => IsPositive ? this : Negate();

    public int Sign => numerator.Sign;

    public BigRational Increment() => Of(numerator.Add(denominator), denominator);

    public BigRational Decrement() => Of(numerator.Subtract(denominator), denominator);

    public BigRational Add(BigRational value)
    {
        if (denominator.CompareTo(value.denominator) == 0)
            return Of(numerator.Add(value.numerator), denominator);
        var n = numerator.Multiply(value.denominator).Add(value.numerator.Multiply(denominator));
        var d = denominator.Multiply(value.denominator);
        return Of(n, d);
    }

    private BigRational Add(BigDecimal value)
        => Of(numerator.Add(value.Multiply(denominator)), denominator);

    public BigRational Add(BigInteger value) 
        => value.IsZero ? this : Add(new BigDecimal(value));

    public BigRational Add(int value) 
        => value == 0 ? this : Add(new BigInteger(value));

    public BigRational Subtract(BigRational value)
    {
        if (denominator.CompareTo(value.denominator) == 0)
            return Of(numerator.Subtract(value.numerator), denominator);
        var n = numerator.Multiply(value.denominator).Subtract(value.numerator.Multiply(denominator));
        var d = denominator.Multiply(value.denominator);
        return Of(n, d);
    }

    private BigRational Subtract(BigDecimal value) 
        => Of(numerator.Subtract(value.Multiply(denominator)), denominator);

    public BigRational Subtract(BigInteger value) 
        => value.IsZero ? this : Subtract(new BigDecimal(value));

    public BigRational Subtract(int value) 
        => value == 0 ? this : Subtract(new BigInteger(value));

    public BigRational Multiply(BigRational value)
    {
        if (IsZero || value.IsZero) return Zero;
        if (Equals(One)) return value;
        if (value.Equals(One)) return this;
        var n = numerator.Multiply(value.numerator);
        var d = denominator.Multiply(value.denominator);
        return Of(n, d);
    }

    private BigRational Multiply(BigDecimal value)
        => Of(numerator.Multiply(value), denominator);

    public BigRational Multiply(BigInteger value)
        => IsZero || value.IsZero ? Zero : Equals(One) ? ValueOf(value) : value.IsOne ? this : Multiply(new BigDecimal(value));

    public BigRational Multiply(int value)
        => Multiply(new BigInteger(value));

    public BigRational Divide(BigRational value)
    {
        if (Equals(One)) return this;
        if (value.IsZero) throw new ArithmeticException("Divide by zero");
        var n = numerator.Multiply(value.denominator);
        var d = denominator.Multiply(value.numerator);
        return Of(n, d);
    }

    private BigRational Divide(BigDecimal value)
        => Of(numerator, denominator.Multiply(value));

    public BigRational Divide(BigInteger value)
        => value.IsOne ? this : Divide(new BigDecimal(value));

    public BigRational Divide(int value)
        => Divide(new BigInteger(value));

    public bool IsZero 
        => numerator.Sign == 0;

    private bool IsPositive 
        => numerator.Sign > 0;

    public bool IsInteger 
        => IsIntegerInternal || Reduce().IsIntegerInternal;

    private bool IsIntegerInternal 
        => denominator.CompareTo(BigDecimal.One) == 0;

    public BigRational Pow(int exponent)
    {
        if (exponent == 0) return One;
        if (exponent == 1) return this;
        var (n, d) = (exponent > 0)
            ? (BigInteger.Pow(numerator.ToBigInteger(), exponent),
               BigInteger.Pow(denominator.ToBigInteger(), exponent))
            : (BigInteger.Pow(denominator.ToBigInteger(), -exponent),
               BigInteger.Pow(numerator.ToBigInteger(), -exponent))
            ;
        return ValueOf(n, d);
    }

    private BigRational Min(BigRational value)
        => CompareTo(value) <= 0 ? this : value;

    private BigRational Max(BigRational value)
        => CompareTo(value) >= 0 ? this : value;

    public BigRational WithPrecision(int precision)
        => ValueOf(ToBigDecimal(new MathContext(precision)));

    public BigRational WithScale(int scale)
        => ValueOf(ToBigDecimal().SetScale(scale, RoundingMode.HalfUp));

    private static int CountDigits(BigInteger number)
    {
        var factor = System.Math.Log(2) / System.Math.Log(10);
        var digitCount = (int)(factor * number.GetBitLength() + 1);
        return BigInteger.Pow(10, digitCount - 1) > number ? digitCount - 1 : digitCount;
    }

    private int Precision 
        => CountDigits(numerator.ToBigInteger()) + CountDigits(denominator.ToBigInteger());

    public double ToDouble() 
        => ToBigDecimal().ToDouble();

    public float ToSingle() 
        => ToBigDecimal().ToSingle();

    public BigDecimal ToBigDecimal()
        => ToBigDecimal(new MathContext(System.Math.Max(Precision, MathContext.Decimal128.Precision)));

    public BigDecimal ToBigDecimal(MathContext mc) 
        => numerator.Divide(denominator, mc);

    public int CompareTo(BigRational other) 
        => this.Equals(other) ? 0
            : numerator.Multiply(other.denominator).CompareTo(denominator.Multiply(other.numerator));

    public override int GetHashCode()
        => IsZero ? 0 : HashCode.Combine(numerator, denominator);

    public readonly bool Equals(BigRational other)
        => numerator.CompareTo(other.numerator) == 0 && denominator.CompareTo(other.denominator) == 0;

    public override readonly bool Equals(object? obj)
        => Equals(obj is BigRational r ? r : default);

    public override string ToString()
        => IsZero ? "0" : IsIntegerInternal ? numerator.ToString() : ToBigDecimal().ToString();

    public string ToPlainString() 
        => IsZero ? "0" : IsIntegerInternal ? numerator.ToPlainString() : ToBigDecimal().ToPlainString();

    public string ToRationalString() 
        => IsZero ? "0" : IsIntegerInternal ? numerator.ToString() : numerator + "/" + denominator;

    public readonly string ToIntegerRationalString()
    {
        var fractionNumerator = numerator.Remainder(denominator);
        var integerNumerator = numerator.Subtract(fractionNumerator);
        var integerPart = integerNumerator.Divide(denominator);

        var result = new System.Text.StringBuilder();
        if (integerPart.Sign != 0)
            result.Append(integerPart);
        if (fractionNumerator.Sign != 0)
        {
            if (result.Length > 0)
            {
                result.Append(' ');
                result.Append(fractionNumerator.Abs());
            }
            else
            {
                result.Append(fractionNumerator);
            }
            result.Append('/');
            result.Append(denominator);
        }
        if (result.Length == 0)
            result.Append('0');
        return result.ToString();
    }

    public static BigRational ValueOf(int value)
        => value == 0 ? Zero : value == 1 ? One : new BigRational(value);

    public static BigRational ValueOf(int numerator, int denominator)
        => Of(BigDecimal.ValueOf(numerator), BigDecimal.ValueOf(denominator));

    public static BigRational ValueOf(int integer, int fractionNumerator, int fractionDenominator)
    {
        if (fractionNumerator < 0 || fractionDenominator < 0)
            throw new ArithmeticException("Negative value");
        var integerPart = ValueOf(integer);
        var fractionPart = ValueOf(fractionNumerator, fractionDenominator);
        return integerPart.IsPositive ? integerPart.Add(fractionPart) : integerPart.Subtract(fractionPart);
    }

    public static BigRational ValueOf(BigInteger numerator, BigInteger denominator)
        => Of(new(numerator), new(denominator));

    public static BigRational ValueOf(BigInteger value)
        => value.IsZero ? Zero : value.IsOne ? One : ValueOf(value, BigInteger.One);

    public static BigRational ValueOf(double value) 
        => value == 0.0
            ? Zero
            : value == 1.0
            ? One
            : double.IsInfinity(value) || double.IsNaN(value)
            ? throw new FormatException(value.ToString())
            : ValueOf(new BigDecimal(value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));

    public static BigRational ValueOf(BigDecimal value)
    {
        if (value.CompareTo(BigDecimal.Zero) == 0) return Zero;
        if (value.CompareTo(BigDecimal.One) == 0) return One;
        var scale = value.Scale;
        if (scale == 0)
            return new BigRational(value, BigDecimal.One);
        if (scale < 0)
        {
            var n = new BigDecimal(value.UnscaledValue).Multiply(BigDecimal.One.MovePointLeft(value.Scale));
            return new BigRational(n, BigDecimal.One);
        }
        var numerator = new BigDecimal(value.UnscaledValue);
        var denominator = BigDecimal.One.MovePointRight(value.Scale);
        return new BigRational(numerator, denominator);
    }

    public static BigRational ValueOf(string value)
    {
        var parts = value.Split('/');
        var result = ValueOfSimple(parts[0]);
        for (int i = 1; i < parts.Length; i++)
            result = result.Divide(ValueOfSimple(parts[i]));
        return result;
    }

    private static BigRational ValueOfSimple(string value)
        => ValueOf(new BigDecimal(value));

    public static BigRational ValueOf(bool positive, string integerPart, string fractionPart, string fractionRepeatPart, string exponentPart)
    {
        var result = Zero;
        if (!string.IsNullOrEmpty(fractionRepeatPart))
        {
            var lotsOfNines = BigInteger.Pow(10, fractionRepeatPart.Length) - BigInteger.One;
            result = ValueOf(BigInteger.Parse(fractionRepeatPart), lotsOfNines);
        }
        if (!string.IsNullOrEmpty(fractionPart))
        {
            result = result.Add(ValueOf(BigInteger.Parse(fractionPart)));
            result = result.Divide(BigInteger.Pow(10, fractionPart.Length));
        }
        if (!string.IsNullOrEmpty(integerPart))
            result = result.Add(BigInteger.Parse(integerPart));
        if (!string.IsNullOrEmpty(exponentPart))
        {
            int exponent = int.Parse(exponentPart);
            var powerOfTen = BigInteger.Pow(10, System.Math.Abs(exponent));
            result = exponent >= 0 ? result.Multiply(powerOfTen) : result.Divide(powerOfTen);
        }
        if (!positive)
            result = result.Negate();
        return result;
    }

    public static BigRational ValueOf(BigDecimal numerator, BigDecimal denominator)
        => ValueOf(numerator).Divide(ValueOf(denominator));

    private static BigRational Of(BigDecimal numerator, BigDecimal denominator) => numerator.Sign == 0 && denominator.Sign != 0
            ? Zero
            : numerator.CompareTo(BigDecimal.One) == 0 && denominator.CompareTo(BigDecimal.One) == 0
            ? One
            : new(numerator, denominator)
        ;

    public static BigRational Min(params BigRational[] values)
    {
        if (values.Length == 0) return Zero;
        var result = values[0];
        for (int i = 1; i < values.Length; i++)
            result = result.Min(values[i]);
        return result;
    }

    public static BigRational Max(params BigRational[] values)
    {
        if (values.Length == 0) return Zero;
        var result = values[0];
        for (int i = 1; i < values.Length; i++)
            result = result.Max(values[i]);
        return result;
    }

    private static readonly List<BigRational> BernoulliCache = [];

    public static BigRational Bernoulli(int n)
    {
        if (n < 0)
            throw new ArithmeticException("Illegal bernoulli(n) for n < 0: n = " + n);
        if (n == 1) return ValueOf(-1, 2);
        if (n % 2 == 1) return Zero;

        lock (BernoulliCache)
        {
            var index = n / 2;
            if (BernoulliCache.Count <= index)
            {
                for (int i = BernoulliCache.Count; i <= index; i++)
                    BernoulliCache.Add(CalculateBernoulli(i * 2));
            }
            return BernoulliCache[index];
        }
    }

    private static BigRational CalculateBernoulli(int n)
    {
        var result = Zero;
        for (int k = 0; k <= n; k++)
        {
            var sum = Zero;
            var bin = One;
            for (int j = 0; j <= k; j++)
            {
                var pow = ValueOf(j).Pow(n);
                sum = j % 2 == 0 ? sum.Add(bin.Multiply(pow)) : sum.Subtract(bin.Multiply(pow));
                bin = bin.Multiply(ValueOf(k - j).Divide(ValueOf(j + 1)));
            }
            result = result.Add(sum.Divide(ValueOf(k + 1)));
        }
        return result;
    }

    public static BigRational operator +(BigRational big, BigRational other) => big.Add(other);
    public static BigRational operator -(BigRational big, BigRational other) => big.Subtract(other);
    public static BigRational operator *(BigRational big, BigRational other) => big.Multiply(other);
    public static BigRational operator /(BigRational big, BigRational other) => big.Divide(other);

    public static BigRational operator +(BigRational big, int other) => big.Add(new BigRational(other));
    public static BigRational operator -(BigRational big, int other) => big.Subtract(new BigRational(other));
    public static BigRational operator *(BigRational big, int other) => big.Multiply(new BigRational(other));
    public static BigRational operator /(BigRational big, int other) => big.Divide(new BigRational(other));

    public static BigRational operator +(BigRational big, long other) => big.Add(new BigRational(other));
    public static BigRational operator -(BigRational big, long other) => big.Subtract(new BigRational(other));
    public static BigRational operator *(BigRational big, long other) => big.Multiply(new BigRational(other));
    public static BigRational operator /(BigRational big, long other) => big.Divide(new BigRational(other));
    public static BigRational operator -(BigRational big) => big.Negate();

    public static implicit operator double(BigRational value) => value.ToDouble();
    public static implicit operator BigDecimal(BigRational value) => value.ToBigDecimal();
    public static implicit operator float(BigRational value) => value.ToSingle();
    public static implicit operator BigRational(int value) => new(value);
    public static implicit operator BigRational(long value) => new(value);
    public static implicit operator BigRational(BigDecimal value) => new(value);

    public static bool operator ==(BigRational left, BigRational right) => left.Equals(right);

    public static bool operator !=(BigRational left, BigRational right) => !(left == right);

    public static bool operator <(BigRational left, BigRational right) => left.CompareTo(right) < 0;

    public static bool operator <=(BigRational left, BigRational right) => left.CompareTo(right) <= 0;

    public static bool operator >(BigRational left, BigRational right) => left.CompareTo(right) > 0;

    public static bool operator >=(BigRational left, BigRational right) => left.CompareTo(right) >= 0;
}
