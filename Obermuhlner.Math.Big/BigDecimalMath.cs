using Obermuhlner.Math.Big.Internal;

namespace Obermuhlner.Math.Big;

/// <summary>
/// Provides advanced functions operating on <see cref="BigDecimal"/> values.
/// </summary>
public static class BigDecimalMath
{
    private static readonly BigDecimal Two = BigDecimal.ValueOf(2);
    private static readonly BigDecimal Three = BigDecimal.ValueOf(3);
    private static readonly BigDecimal MinusOne = BigDecimal.ValueOf(-1);
    private static readonly BigDecimal OneHalf = BigDecimal.ValueOf(0.5);
    private static readonly BigDecimal OneHundredEighty = BigDecimal.ValueOf(180);
    private static readonly BigDecimal DoubleMaxValue = BigDecimal.ValueOf(double.MaxValue);

    private const int ExpectedInitialPrecision = 15;

    private static BigDecimal? _log2Cache;
    private static readonly Lock Log2CacheLock = new();
    private static BigDecimal? _log3Cache;
    private static readonly Lock Log3CacheLock = new();
    private static BigDecimal? _log10Cache;
    private static readonly Lock Log10CacheLock = new();
    private static BigDecimal? _piCache;
    private static readonly Lock PiCacheLock = new();
    private static BigDecimal? _eCache;
    private static readonly Lock ECacheLock = new();

    private static readonly BigDecimal RoughlyTwoPi = new BigDecimal("3.141592653589793").Multiply(Two);

    private static readonly BigDecimal[] FactorialCache = new BigDecimal[100];

    static BigDecimalMath()
    {
        var result = BigDecimal.One;
        FactorialCache[0] = result;
        for (int i = 1; i < FactorialCache.Length; i++)
        {
            result = result.Multiply(BigDecimal.ValueOf(i));
            FactorialCache[i] = result;
        }
    }

    private static readonly Dictionary<int, List<BigDecimal>> SpougeFactorialConstantsCache = new();
    private static readonly Lock SpougeFactorialConstantsCacheLock = new();

    /// <summary>Creates a BigDecimal from a string, optimized for large strings.</summary>
    public static BigDecimal ToBigDecimal(this string value) => ToBigDecimal(value, MathContext.Unlimited);

    /// <summary>Creates a BigDecimal from a string with a MathContext, optimized for large strings.</summary>
    public static BigDecimal ToBigDecimal(this string value, MathContext mathContext)
    {
        int len = value.Length;
        if (len < 600)
            return new BigDecimal(value, mathContext);
        int splitLength = len / (len >= 10000 ? 8 : 5);
        return ToBigDecimal(value, mathContext, splitLength);
    }

    internal static BigDecimal ToBigDecimal(this string value, MathContext mathContext, int splitLength)
    {
        var len = value.Length;
        if (len < splitLength)
            return new BigDecimal(value, mathContext);

        var numberHasSign = false;
        var negative = false;
        var numberIndex = 0;
        var dotIndex = -1;
        var expIndex = -1;
        var expHasSign = false;
        var scale = 0;

        for (var i = 0; i < len; i++)
        {
            var c = value[i];
            switch (c)
            {
                case '+':
                    if (expIndex >= 0)
                    {
                        if (expHasSign) throw new FormatException("Multiple signs in exponent");
                        expHasSign = true;
                    }
                    else
                    {
                        if (numberHasSign) throw new FormatException("Multiple signs in number");
                        numberHasSign = true;
                        numberIndex = i + 1;
                    }
                    break;
                case '-':
                    if (expIndex >= 0)
                    {
                        if (expHasSign) throw new FormatException("Multiple signs in exponent");
                        expHasSign = true;
                    }
                    else
                    {
                        if (numberHasSign) throw new FormatException("Multiple signs in number");
                        numberHasSign = true;
                        negative = true;
                        numberIndex = i + 1;
                    }
                    break;
                case 'e':
                case 'E':
                    if (expIndex >= 0) throw new FormatException("Multiple exponent markers");
                    expIndex = i;
                    break;
                case '.':
                    if (dotIndex >= 0) throw new FormatException("Multiple decimal points");
                    dotIndex = i;
                    break;
                default:
                    if (dotIndex >= 0 && expIndex == -1)
                        scale++;
                    break;
            }
        }

        int numberEndIndex;
        var exp = 0;
        if (expIndex >= 0)
        {
            numberEndIndex = expIndex;
            var expString = value.Substring(expIndex + 1, len - expIndex - 1);
            if (!int.TryParse(expString, out exp))
                throw new FormatException($"Invalid exponent: {expString}");
            scale = AdjustScale(scale, exp);
        }
        else
        {
            numberEndIndex = len;
        }

        BigDecimal result;
        if (dotIndex >= 0)
        {
            var leftLength = dotIndex - numberIndex;
            var bigDecimalLeft = ToBigDecimalRecursive(value, numberIndex, leftLength, exp, splitLength);
            var rightLength = numberEndIndex - dotIndex - 1;
            var bigDecimalRight = ToBigDecimalRecursive(value, dotIndex + 1, rightLength, exp - rightLength, splitLength);
            result = bigDecimalLeft.Add(bigDecimalRight);
        }
        else
        {
            result = ToBigDecimalRecursive(value, numberIndex, numberEndIndex - numberIndex, exp, splitLength);
        }

        if (scale != 0)
            result = result.SetScale(scale);
        if (negative)
            result = result.Negate();
        if (mathContext.Precision != 0)
            result = result.Round(mathContext);

        return result;
    }

    private static int AdjustScale(int scale, long exp)
    {
        var adjustedScale = scale - exp;
        return adjustedScale > int.MaxValue || adjustedScale < int.MinValue
            ? throw new FormatException($"Scale out of range: {adjustedScale} while adjusting scale {scale} to exponent {exp}")
            : (int)adjustedScale;
    }

    private static BigDecimal ToBigDecimalRecursive(string chars, int offset, int length, int scale, int splitLength)
    {
        if (length > splitLength)
        {
            var mid = length / 2;
            var left = ToBigDecimalRecursive(chars, offset, mid, scale + length - mid, splitLength);
            var right = ToBigDecimalRecursive(chars, offset + mid, length - mid, scale, splitLength);
            return left.Add(right);
        }
        if (length == 0)
            return BigDecimal.Zero;
        return new BigDecimal(chars.Substring(offset, length)).MovePointRight(scale);
    }

    /// <summary>Returns whether the specified value can be represented as an int.</summary>
    public static bool IsIntValue(this BigDecimal value)
    {
        try { value.ToInt32Exact(); return true; }
        catch (ArithmeticException) { return false; }
    }

    /// <summary>Returns whether the specified value can be represented as a long.</summary>
    public static bool IsLongValue(this BigDecimal value)
    {
        try { value.ToInt64Exact(); return true; }
        catch (ArithmeticException) { return false; }
    }

    /// <summary>Returns whether the specified value can be represented as a double (without overflow).</summary>
    public static bool IsDoubleValue(this BigDecimal value)
    {
        if (value.CompareTo(DoubleMaxValue) > 0) return false;
        if (value.CompareTo(DoubleMaxValue.Negate()) < 0) return false;
        return true;
    }

    /// <summary>Returns the mantissa of the specified value written as mantissa * 10^exponent.</summary>
    public static BigDecimal Mantissa(this BigDecimal value)
    {
        var exponent = Exponent(value);
        return exponent == 0 ? value : value.MovePointLeft(exponent);
    }

    /// <summary>Returns the exponent of the specified value written as mantissa * 10^exponent.</summary>
    public static int Exponent(this BigDecimal value) => value.Precision - value.Scale - 1;

    /// <summary>Returns the number of significant digits of the specified value.</summary>
    public static int SignificantDigits(this BigDecimal value)
    {
        var stripped = value.StripTrailingZeros();
        return stripped.Scale >= 0 ? stripped.Precision : stripped.Precision - stripped.Scale;
    }

    /// <summary>Returns the integral part (left of the decimal point).</summary>
    public static BigDecimal IntegralPart(this BigDecimal value) => value.SetScale(0, RoundingMode.Down);

    /// <summary>Returns the fractional part (right of the decimal point).</summary>
    public static BigDecimal FractionalPart(this BigDecimal value) => value.Subtract(IntegralPart(value));

    /// <summary>Rounds the specified value to the precision of the MathContext.</summary>
    public static BigDecimal Round(this BigDecimal value, MathContext mathContext) => value.Round(mathContext);

    /// <summary>Rounds the specified value including trailing zeroes.</summary>
    public static BigDecimal RoundWithTrailingZeroes(this BigDecimal value, MathContext mathContext)
    {
        if (value.Precision == mathContext.Precision) return value;
        if (value.Sign == 0)
            return BigDecimal.Zero.SetScale(mathContext.Precision - 1);

        try
        {
            var stripped = value.StripTrailingZeros();
            var exponentStripped = Exponent(stripped);
            var zero = exponentStripped < -1
                ? BigDecimal.Zero.SetScale(mathContext.Precision - exponentStripped)
                : BigDecimal.Zero.SetScale(mathContext.Precision + exponentStripped + 1);
            return stripped.Add(zero, mathContext);
        }
        catch (ArithmeticException)
        {
            return value.Round(mathContext);
        }
    }

    /// <summary>Returns the reciprocal 1/x.</summary>
    public static BigDecimal Reciprocal(this BigDecimal x, MathContext mathContext) => BigDecimal.One.Divide(x, mathContext);

    /// <summary>Calculates the factorial of an int.</summary>
    public static BigDecimal Factorial(this int n)
    {
        if (n < 0) throw new ArithmeticException("Illegal factorial(n) for n < 0: n = " + n);
        if (n < FactorialCache.Length) return FactorialCache[n];
        var result = FactorialCache[^1];
        return result.Multiply(FactorialRecursion(FactorialCache.Length, n));
    }

    private static BigDecimal FactorialLoop(int n1, int n2)
    {
        var limit = long.MaxValue / n2;
        var accu = 1L;
        var result = BigDecimal.One;
        while (n1 <= n2)
        {
            if (accu <= limit) accu *= n1;
            else { result = result.Multiply(BigDecimal.ValueOf(accu)); accu = n1; }
            n1++;
        }
        return result.Multiply(BigDecimal.ValueOf(accu));
    }

    private static BigDecimal FactorialRecursion(int n1, int n2)
    {
        var threshold = n1 > 200 ? 80 : 150;
        if (n2 - n1 < threshold) return FactorialLoop(n1, n2);
        var mid = (n1 + n2) >> 1;
        return FactorialRecursion(mid + 1, n2).Multiply(FactorialRecursion(n1, mid));
    }

    /// <summary>Calculates the factorial of a BigDecimal using Spouge's approximation.</summary>
    public static BigDecimal Factorial(this BigDecimal x, MathContext mathContext)
    {
        if (IsIntValue(x))
            return Round(Factorial(x.ToInt32Exact()), mathContext);

        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision << 1, mathContext.RoundingMode);
        var a = mathContext.Precision * 13 / 10;
        var constants = GetSpougeFactorialConstants(a);
        var bigA = BigDecimal.ValueOf(a);

        var factor = constants[0];
        for (int k = 1; k < a; k++)
        {
            var bigK = BigDecimal.ValueOf(k);
            factor = factor.Add(constants[k].Divide(x.Add(bigK), mc));
        }

        var result = Pow(x.Add(bigA), x.Add(BigDecimal.ValueOf(0.5)), mc);
        result = result.Multiply(Exp(x.Negate().Subtract(bigA), mc));
        result = result.Multiply(factor);
        return Round(result, mathContext);
    }

    internal static List<BigDecimal> GetSpougeFactorialConstants(int a)
    {
        lock (SpougeFactorialConstantsCacheLock)
        {
            if (!SpougeFactorialConstantsCache.TryGetValue(a, out var constants))
            {
                constants = [with(a)];
                MathContext mc = new(a * 15 / 10);
                var c0 = Sqrt(Pi(mc).Multiply(Two, mc), mc);
                constants.Add(c0);
                bool negative = false;
                for (int k = 1; k < a; k++)
                {
                    var bigK = BigDecimal.ValueOf(k);
                    long deltaAK = (long)a - k;
                    var ck = Pow(BigDecimal.ValueOf(deltaAK), bigK.Subtract(OneHalf), mc);
                    ck = ck.Multiply(Exp(BigDecimal.ValueOf(deltaAK), mc), mc);
                    ck = ck.Divide(Factorial(k - 1), mc);
                    if (negative) ck = ck.Negate();
                    constants.Add(ck);
                    negative = !negative;
                }
                SpougeFactorialConstantsCache[a] = constants;
            }
            return constants;
        }
    }

    /// <summary>Calculates the gamma function Gamma(x) = factorial(x - 1).</summary>
    public static BigDecimal Gamma(this BigDecimal x, MathContext mathContext)
        => Factorial(x.Subtract(BigDecimal.One), mathContext);

    /// <summary>Calculates the Bernoulli number for the specified index.</summary>
    public static BigDecimal Bernoulli(this int n, MathContext mathContext)
    {
        if (n < 0) throw new ArithmeticException("Illegal bernoulli(n) for n < 0: n = " + n);
        return BigRational.Bernoulli(n).ToBigDecimal(mathContext);
    }

    /// <summary>Calculates x to the power of y (x^y).</summary>
    public static BigDecimal Pow(this BigDecimal x, BigDecimal y, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.Sign == 0)
        {
            switch (y.Sign)
            {
                case 0: return Round(BigDecimal.One, mathContext);
                case 1: return Round(BigDecimal.Zero, mathContext);
            }
        }

        try
        {
            long longValue = y.ToInt64Exact();
            return Pow(x, longValue, mathContext);
        }
        catch (ArithmeticException) { }

        if (FractionalPart(y).Sign == 0)
            return PowInteger(x, y, mathContext);

        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Exp(y.Multiply(Log(x, mc), mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates x to the power of a long y using exponentiation by squaring.</summary>
    public static BigDecimal Pow(this BigDecimal x, long y, MathContext mathContext)
    {
        MathContext mc = mathContext.Precision == 0 ? mathContext : new MathContext(mathContext.Precision + 10, mathContext.RoundingMode);
        if (y < 0)
        {
            var value = Reciprocal(Pow(x, -y, mc), mc);
            return Round(value, mathContext);
        }

        var result = BigDecimal.One;
        while (y > 0)
        {
            if ((y & 1) == 1) { result = result.Multiply(x, mc); y -= 1; }
            if (y > 0) x = x.Multiply(x, mc);
            y >>= 1;
        }
        return Round(result, mathContext);
    }

    private static BigDecimal PowInteger(this BigDecimal x, BigDecimal integerY, MathContext mathContext)
    {
        if (FractionalPart(integerY).Sign != 0)
            throw new ArgumentException("Not integer value: " + integerY);
        if (integerY.Sign < 0)
            return BigDecimal.One.Divide(PowInteger(x, integerY.Negate(), mathContext), mathContext);

        MathContext mc = new(System.Math.Max(mathContext.Precision, -integerY.Scale) + 30, mathContext.RoundingMode);
        var result = BigDecimal.One;
        while (integerY.Sign > 0)
        {
            var halfY = integerY.Divide(Two, mc);
            if (FractionalPart(halfY).Sign != 0)
            {
                result = result.Multiply(x, mc);
                integerY = integerY.Subtract(BigDecimal.One);
                halfY = integerY.Divide(Two, mc);
            }
            if (halfY.Sign > 0) x = x.Multiply(x, mc);
            integerY = halfY;
        }
        return Round(result, mathContext);
    }

    /// <summary>Calculates the square root of x.</summary>
    public static BigDecimal Sqrt(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        switch (x.Sign)
        {
            case 0: return BigDecimal.Zero;
            case -1: throw new ArithmeticException("Illegal sqrt(x) for x < 0: x = " + x);
        }

        var maxPrecision = mathContext.Precision + 6;
        var acceptableError = BigDecimal.One.MovePointLeft(mathContext.Precision + 1);

        BigDecimal result;
        int adaptivePrecision;
        if (IsDoubleValue(x))
        {
            result = BigDecimal.ValueOf(System.Math.Sqrt(x.ToDouble()));
            adaptivePrecision = ExpectedInitialPrecision;
        }
        else
        {
            result = x.Multiply(OneHalf, mathContext);
            adaptivePrecision = 1;
        }

        if (adaptivePrecision < maxPrecision)
        {
            if (result.Multiply(result).CompareTo(x) == 0)
                return Round(result, mathContext);

            BigDecimal last;
            do
            {
                last = result;
                adaptivePrecision <<= 1;
                if (adaptivePrecision > maxPrecision) adaptivePrecision = maxPrecision;
                MathContext mc = new(adaptivePrecision, mathContext.RoundingMode);
                result = x.Divide(result, mc).Add(last).Multiply(OneHalf, mc);
            }
            while (adaptivePrecision < maxPrecision || result.Subtract(last).Abs().CompareTo(acceptableError) > 0);
        }

        return Round(result, mathContext);
    }

    /// <summary>Calculates the n'th root of x.</summary>
    public static BigDecimal Root(this BigDecimal x, BigDecimal n, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (n.Sign <= 0) throw new ArithmeticException("Illegal root(x, n) for n <= 0: n = " + n);
        if (x.Sign == 0) return BigDecimal.Zero;
        if (x.Sign < 0) throw new ArithmeticException("Illegal root(x, n) for x < 0: x = " + x);

        if (IsDoubleValue(x) && IsDoubleValue(n))
        {
            double initialResult = System.Math.Pow(x.ToDouble(), 1.0 / n.ToDouble());
            if (double.IsFinite(initialResult))
                return RootUsingNewtonRaphson(x, n, BigDecimal.ValueOf(initialResult), mathContext);
        }

        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        return Pow(x, BigDecimal.One.Divide(n, mc), mathContext);
    }

    private static BigDecimal RootUsingNewtonRaphson(BigDecimal x, BigDecimal n, BigDecimal initialResult, MathContext mathContext)
    {
        if (n.CompareTo(BigDecimal.One) <= 0)
        {
            MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
            return Pow(x, BigDecimal.One.Divide(n, mc), mathContext);
        }

        var maxPrecision = mathContext.Precision * 2;
        var acceptableError = BigDecimal.One.MovePointLeft(mathContext.Precision + 1);
        var nMinus1 = n.Subtract(BigDecimal.One);
        var result = initialResult;
        var adaptivePrecision = 12;

        if (adaptivePrecision < maxPrecision)
        {
            BigDecimal step;
            do
            {
                adaptivePrecision *= 3;
                if (adaptivePrecision > maxPrecision) adaptivePrecision = maxPrecision;
                MathContext mc = new(adaptivePrecision, mathContext.RoundingMode);
                step = x.Divide(Pow(result, nMinus1, mc), mc).Subtract(result).Divide(n, mc);
                result = result.Add(step);
            }
            while (adaptivePrecision < maxPrecision || step.Abs().CompareTo(acceptableError) > 0);
        }

        return Round(result, mathContext);
    }

    /// <summary>Calculates the natural logarithm of x.</summary>
    public static BigDecimal Log(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.Sign <= 0) throw new ArithmeticException("Illegal log(x) for x <= 0: x = " + x);
        if (x.CompareTo(BigDecimal.One) == 0) return BigDecimal.Zero;

        var result = x.CompareTo(BigDecimal.Ten) switch
        {
            0 => LogTen(mathContext),
            1 => LogUsingExponent(x, mathContext),
            _ => LogUsingTwoThree(x, mathContext)
        };
        return Round(result, mathContext);
    }

    /// <summary>Calculates the logarithm base 2 of x.</summary>
    public static BigDecimal Log2(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = Log(x, mc).Divide(LogTwo(mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the logarithm base 10 of x.</summary>
    public static BigDecimal Log10(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 2, mathContext.RoundingMode);
        var result = Log(x, mc).Divide(LogTen(mc), mc);
        return Round(result, mathContext);
    }

    private static BigDecimal LogUsingNewton(BigDecimal x, MathContext mathContext)
    {
        int maxPrecision = mathContext.Precision + 20;
        var acceptableError = BigDecimal.One.MovePointLeft(mathContext.Precision + 1);

        BigDecimal result;
        int adaptivePrecision;
        var doubleX = x.ToDouble();
        if (doubleX > 0.0 && IsDoubleValue(x))
        {
            result = BigDecimal.ValueOf(System.Math.Log(doubleX));
            adaptivePrecision = ExpectedInitialPrecision;
        }
        else
        {
            result = x.Divide(Two, mathContext);
            adaptivePrecision = 1;
        }

        BigDecimal step;
        do
        {
            adaptivePrecision *= 3;
            if (adaptivePrecision > maxPrecision) adaptivePrecision = maxPrecision;
            MathContext mc = new(adaptivePrecision, mathContext.RoundingMode);
            var expY = Exp(result, mc);
            step = Two.Multiply(x.Subtract(expY)).Divide(x.Add(expY), mc);
            result = result.Add(step);
        }
        while (adaptivePrecision < maxPrecision || step.Abs().CompareTo(acceptableError) > 0);

        return result;
    }

    private static BigDecimal LogUsingExponent(BigDecimal x, MathContext mathContext)
    {
        MathContext mcDouble = new(mathContext.Precision << 1, mathContext.RoundingMode);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        int exponent = Exponent(x);
        var mantissa = Mantissa(x);
        var result = LogUsingTwoThree(mantissa, mc);
        if (exponent != 0)
            result = result.Add(BigDecimal.ValueOf(exponent).Multiply(LogTen(mcDouble), mc));
        return result;
    }

    private static BigDecimal LogUsingTwoThree(BigDecimal x, MathContext mathContext)
    {
        MathContext mcDouble = new(mathContext.Precision << 1, mathContext.RoundingMode);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        var factorOfTwo = 0;
        var powerOfTwo = 1;
        var factorOfThree = 0;
        var powerOfThree = 1;

        var value = x.ToDouble();
        if (value < 0.01)
        {
            // do nothing
        }
        else if (value < 0.1)
        {
            while (value < 0.6) { value *= 2; factorOfTwo--; powerOfTwo <<= 1; }
        }
        else if (value < 0.115) { factorOfThree = -2; powerOfThree = 9; }
        else if (value < 0.14) { factorOfTwo = -3; powerOfTwo = 8; }
        else if (value < 0.2) { factorOfTwo = -1; powerOfTwo = 2; factorOfThree = -1; powerOfThree = 3; }
        else if (value < 0.3) { factorOfTwo = -2; powerOfTwo = 4; }
        else if (value < 0.42) { factorOfThree = -1; powerOfThree = 3; }
        else if (value < 0.7) { factorOfTwo = -1; powerOfTwo = 2; }
        else if (value < 1.4) { }
        else if (value < 2.5) { factorOfTwo = 1; powerOfTwo = 2; }
        else if (value < 3.5) { factorOfThree = 1; powerOfThree = 3; }
        else if (value < 5.0) { factorOfTwo = 2; powerOfTwo = 4; }
        else if (value < 7.0) { factorOfThree = 1; powerOfThree = 3; factorOfTwo = 1; powerOfTwo = 2; }
        else if (value < 8.5) { factorOfTwo = 3; powerOfTwo = 8; }
        else if (value < 10.0) { factorOfThree = 2; powerOfThree = 9; }
        else
        {
            while (value > 1.4) { value /= 2; factorOfTwo++; powerOfTwo <<= 1; }
        }

        var correctedX = x;
        var result = BigDecimal.Zero;

        if (factorOfTwo > 0)
        {
            correctedX = correctedX.Divide(BigDecimal.ValueOf(powerOfTwo), mc);
            result = result.Add(LogTwo(mcDouble).Multiply(BigDecimal.ValueOf(factorOfTwo), mc));
        }
        else if (factorOfTwo < 0)
        {
            correctedX = correctedX.Multiply(BigDecimal.ValueOf(powerOfTwo), mc);
            result = result.Subtract(LogTwo(mcDouble).Multiply(BigDecimal.ValueOf(-factorOfTwo), mc));
        }

        if (factorOfThree > 0)
        {
            correctedX = correctedX.Divide(BigDecimal.ValueOf(powerOfThree), mc);
            result = result.Add(LogThree(mcDouble).Multiply(BigDecimal.ValueOf(factorOfThree), mc));
        }
        else if (factorOfThree < 0)
        {
            correctedX = correctedX.Multiply(BigDecimal.ValueOf(powerOfThree), mc);
            result = result.Subtract(LogThree(mcDouble).Multiply(BigDecimal.ValueOf(-factorOfThree), mc));
        }

        if (x.Equals(correctedX))
            return LogUsingNewton(x, mathContext);

        result = result.Add(LogUsingNewton(correctedX, mc), mc);
        return result;
    }

    /// <summary>Returns the number pi with the precision specified by the MathContext.</summary>
    public static BigDecimal Pi(this MathContext mathContext)
    {
        CheckMathContext(mathContext);
        BigDecimal result;
        lock (PiCacheLock)
        {
            if (_piCache != null && mathContext.Precision <= _piCache.Value.Precision)
                result = _piCache.Value;
            else
            {
                _piCache = PiChudnovski(mathContext);
                return _piCache.Value;
            }
        }
        return Round(result, mathContext);
    }

    private static BigDecimal PiChudnovski(MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 10, mathContext.RoundingMode);
        var value24 = BigDecimal.ValueOf(24);
        var value640320 = BigDecimal.ValueOf(640320);
        var value13591409 = BigDecimal.ValueOf(13591409);
        var value545140134 = BigDecimal.ValueOf(545140134);
        var valueDivisor = value640320.Pow(3).Divide(value24, mc);

        var sumA = BigDecimal.One;
        var sumB = BigDecimal.Zero;
        var a = BigDecimal.One;
        long dividendTerm1 = 5;
        long dividendTerm2 = -1;
        long dividendTerm3 = -1;

        long iterationCount = (mc.Precision + 13) / 14;
        for (long k = 1; k <= iterationCount; k++)
        {
            var valueK = BigDecimal.ValueOf(k);
            dividendTerm1 += -6;
            dividendTerm2 += 2;
            dividendTerm3 += 6;
            var dividend = BigDecimal.ValueOf(dividendTerm1).Multiply(BigDecimal.ValueOf(dividendTerm2)).Multiply(BigDecimal.ValueOf(dividendTerm3));
            var kPower3 = BigDecimal.ValueOf(k).Pow(3);
            var divisor = kPower3.Multiply(valueDivisor, mc);
            a = a.Multiply(dividend).Divide(divisor, mc);
            var b = valueK.Multiply(a, mc);
            sumA = sumA.Add(a);
            sumB = sumB.Add(b);
        }

        var value426880 = BigDecimal.ValueOf(426880);
        var value10005 = BigDecimal.ValueOf(10005);
        var factor = value426880.Multiply(Sqrt(value10005, mc));
        var pi = factor.Divide(value13591409.Multiply(sumA, mc).Add(value545140134.Multiply(sumB, mc)), mc);
        return Round(pi, mathContext);
    }

    /// <summary>Returns the number e with the precision specified by the MathContext.</summary>
    public static BigDecimal E(this MathContext mathContext)
    {
        CheckMathContext(mathContext);
        BigDecimal result;
        lock (ECacheLock)
        {
            if (_eCache != null && mathContext.Precision <= _eCache.Value.Precision)
                result = _eCache.Value;
            else
            {
                _eCache = Exp(BigDecimal.One, mathContext);
                return _eCache.Value;
            }
        }
        return Round(result, mathContext);
    }

    private static BigDecimal LogTen(MathContext mathContext)
    {
        BigDecimal result;
        lock (Log10CacheLock)
        {
            if (_log10Cache != null && mathContext.Precision <= _log10Cache.Value.Precision)
                result = _log10Cache.Value;
            else
            {
                _log10Cache = LogUsingNewton(BigDecimal.Ten, mathContext);
                return _log10Cache.Value;
            }
        }
        return Round(result, mathContext);
    }

    private static BigDecimal LogTwo(MathContext mathContext)
    {
        BigDecimal result;
        lock (Log2CacheLock)
        {
            if (_log2Cache != null && mathContext.Precision <= _log2Cache.Value.Precision)
                result = _log2Cache.Value;
            else
            {
                _log2Cache = LogUsingNewton(Two, mathContext);
                return _log2Cache.Value;
            }
        }
        return Round(result, mathContext);
    }

    private static BigDecimal LogThree(MathContext mathContext)
    {
        BigDecimal result;
        lock (Log3CacheLock)
        {
            if (_log3Cache != null && mathContext.Precision <= _log3Cache.Value.Precision)
                result = _log3Cache.Value;
            else
            {
                return (_log3Cache = LogUsingNewton(Three, mathContext)).Value;
            }
        }
        return Round(result, mathContext);
    }

    /// <summary>Calculates e^x.</summary>
    public static BigDecimal Exp(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.Sign == 0) return BigDecimal.One;
        return ExpIntegralFractional(x, mathContext);
    }

    private static BigDecimal ExpIntegralFractional(BigDecimal x, MathContext mathContext)
    {
        var integralPart = IntegralPart(x);
        if (integralPart.Sign == 0) return ExpTaylor(x, mathContext);

        var fractionalPart = x.Subtract(integralPart);
        MathContext mc = new(mathContext.Precision + 10, mathContext.RoundingMode);
        var z = BigDecimal.One.Add(fractionalPart.Divide(integralPart, mc));
        var t = ExpTaylor(z, mc);
        var result = Pow(t, (long)integralPart.ToInt32Exact(), mc);
        return Round(result, mathContext);
    }

    private static BigDecimal ExpTaylor(BigDecimal x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        x = x.Divide(BigDecimal.ValueOf(256), mc);
        var result = ExpCalculator.Instance.Calculate(x, mc);
        result = Pow(result, (long)256, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the sine of x.</summary>
    public static BigDecimal Sin(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        if (x.Abs().CompareTo(RoughlyTwoPi) > 0)
        {
            MathContext mc2 = new(mc.Precision + 4, mathContext.RoundingMode);
            var twoPi = Two.Multiply(Pi(mc2));
            x = x.Remainder(twoPi);
        }
        var result = SinCalculator.Instance.Calculate(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the arc sine of x.</summary>
    public static BigDecimal Asin(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.CompareTo(BigDecimal.One) > 0) throw new ArithmeticException("Illegal asin(x) for x > 1: x = " + x);
        if (x.CompareTo(MinusOne) < 0) throw new ArithmeticException("Illegal asin(x) for x < -1: x = " + x);
        if (x.Sign == -1) return Asin(x.Negate(), mathContext).Negate();

        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        if (x.CompareTo(BigDecimal.ValueOf(0.707107)) >= 0)
        {
            var xTransformed = Sqrt(BigDecimal.One.Subtract(x.Multiply(x)), mc);
            return Acos(xTransformed, mathContext);
        }
        var result = AsinCalculator.Instance.Calculate(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the cosine of x.</summary>
    public static BigDecimal Cos(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        if (x.Abs().CompareTo(RoughlyTwoPi) > 0)
        {
            MathContext mc2 = new(mc.Precision + 4, mathContext.RoundingMode);
            var twoPi = Two.Multiply(Pi(mc2), mc2);
            x = x.Remainder(twoPi);
        }
        var result = CosCalculator.Instance.Calculate(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the arc cosine of x.</summary>
    public static BigDecimal Acos(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.CompareTo(BigDecimal.One) > 0) throw new ArithmeticException("Illegal acos(x) for x > 1: x = " + x);
        if (x.CompareTo(MinusOne) < 0) throw new ArithmeticException("Illegal acos(x) for x < -1: x = " + x);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Pi(mc).Divide(Two, mc).Subtract(Asin(x, mc));
        return Round(result, mathContext);
    }

    /// <summary>Calculates the tangent of x.</summary>
    public static BigDecimal Tan(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.Sign == 0) return BigDecimal.Zero;
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = Sin(x, mc).Divide(Cos(x, mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the arc tangent of x.</summary>
    public static BigDecimal Atan(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        x = x.Divide(Sqrt(BigDecimal.One.Add(x.Multiply(x, mc)), mc), mc);
        var result = Asin(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the arc tangent of y/x in the range -pi to pi.</summary>
    public static BigDecimal Atan2(this BigDecimal y, BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 3, mathContext.RoundingMode);
        if (x.Sign > 0)
            return Atan(y.Divide(x, mc), mathContext);
        if (x.Sign < 0)
        {
            if (y.Sign > 0) return Atan(y.Divide(x, mc), mc).Add(Pi(mc), mathContext);
            if (y.Sign < 0) return Atan(y.Divide(x, mc), mc).Subtract(Pi(mc), mathContext);
            return Pi(mathContext);
        }
        if (y.Sign > 0) return Pi(mc).Divide(Two, mathContext);
        if (y.Sign < 0) return Pi(mc).Divide(Two, mathContext).Negate();
        throw new ArithmeticException("Illegal atan2(y, x) for x = 0; y = 0");
    }

    /// <summary>Calculates the cotangent of x.</summary>
    public static BigDecimal Cot(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        if (x.Sign == 0) throw new ArithmeticException("Illegal cot(x) for x = 0");
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = Cos(x, mc).Divide(Sin(x, mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the inverse cotangent of x.</summary>
    public static BigDecimal Acot(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = Pi(mc).Divide(Two, mc).Subtract(Atan(x, mc));
        return Round(result, mathContext);
    }

    /// <summary>Calculates the hyperbolic sine of x.</summary>
    public static BigDecimal Sinh(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = SinhCalculator.Instance.Calculate(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the hyperbolic cosine of x.</summary>
    public static BigDecimal Cosh(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);
        var result = CoshCalculator.Instance.Calculate(x, mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the hyperbolic tangent of x.</summary>
    public static BigDecimal Tanh(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Sinh(x, mc).Divide(Cosh(x, mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the hyperbolic cotangent of x.</summary>
    public static BigDecimal Coth(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Cosh(x, mc).Divide(Sinh(x, mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the inverse hyperbolic sine of x.</summary>
    public static BigDecimal Asinh(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 10, mathContext.RoundingMode);
        var result = Log(x.Add(Sqrt(x.Multiply(x, mc).Add(BigDecimal.One, mc), mc)), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the inverse hyperbolic cosine of x.</summary>
    public static BigDecimal Acosh(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Log(x.Add(Sqrt(x.Multiply(x).Subtract(BigDecimal.One), mc)), mc);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the inverse hyperbolic tangent of x.</summary>
    public static BigDecimal Atanh(this BigDecimal x, MathContext mathContext)
    {
        if (x.CompareTo(BigDecimal.One) >= 0) throw new ArithmeticException("Illegal atanh(x) for x >= 1: x = " + x);
        if (x.CompareTo(MinusOne) <= 0) throw new ArithmeticException("Illegal atanh(x) for x <= -1: x = " + x);
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Log(BigDecimal.One.Add(x).Divide(BigDecimal.One.Subtract(x), mc), mc).Multiply(OneHalf);
        return Round(result, mathContext);
    }

    /// <summary>Calculates the inverse hyperbolic cotangent of x.</summary>
    public static BigDecimal Acoth(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = Log(x.Add(BigDecimal.One).Divide(x.Subtract(BigDecimal.One), mc), mc).Multiply(OneHalf);
        return Round(result, mathContext);
    }

    /// <summary>Converts an angle in radians to degrees.</summary>
    public static BigDecimal ToDegrees(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = x.Multiply(OneHundredEighty.Divide(Pi(mc), mc), mc);
        return Round(result, mathContext);
    }

    /// <summary>Converts an angle in degrees to radians.</summary>
    public static BigDecimal ToRadians(this BigDecimal x, MathContext mathContext)
    {
        CheckMathContext(mathContext);
        MathContext mc = new(mathContext.Precision + 6, mathContext.RoundingMode);
        var result = x.Multiply(Pi(mc).Divide(OneHundredEighty, mc), mc);
        return Round(result, mathContext);
    }

    private static void CheckMathContext(MathContext mathContext)
    {
        if (mathContext.Precision == 0)
            throw new NotSupportedException("Unlimited MathContext not supported");
    }
}
