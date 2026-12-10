namespace Obermuhlner.Math.Big;

/**
 * A wrapper around {@link BigDecimalMath} that passes a current {@link MathContext} to the
 * functions that need a {@link MathContext} argument.
 *
 * <p>The initial default {@link MathContext} is equivalent to {@link MathContext#DECIMAL128}
 * but this can be overridden by setting the following system properties:</p>
 * <ul>
 *     <li><code>ch.obermuhlner.math.big.default.precision</code> to a positive integer precision (default=34)</li>
 *     <li><code>ch.obermuhlner.math.big.default.rounding</code> to a {@link RoundingMode} name (default=HALF_UP) </li>
 * </ul>
 *
 * <p>It is also possible to programmatically set the default {@link MathContext} using {@link #setDefaultMathContext(MathContext)}.
 * It is recommended to set the desired precision in the {@link MathContext} very early in the startup of the application and to not change it afterwards.</p>
 *
 * <p>Important: Avoid the pitfall of setting the precision temporarily using {@link #setDefaultMathContext(MathContext)} for a calculation.
 * This can lead to race conditions and calculations with the wrong precision
 * if other threads in your application do the same thing.</p>
 *
 * <p>To set a temporary {@link MathContext} you have to choice to use either:
 * <ul>
 *      <li><code>DefaultBigDecimalMath.createLocalMathContext()</code> in a try-with-resources statement</li>
 *      <li><code>DefaultBigDecimalMath.withLocalMathContext()</code> with a lambda function</li>
 * </ul>
 *
 * Example code using <code>DefaultBigDecimalMath.createLocalMathContext()</code>:
 * <pre>
Console.WriteLine("Pi[default]: " + DefaultBigDecimalMath.Pi());
using (DefaultBigDecimalMath.LocalMathContext context = DefaultBigDecimalMath.createLocalMathContext(5)) {
    Console.WriteLine("Pi[5]: " + DefaultBigDecimalMath.Pi());
    using (DefaultBigDecimalMath.LocalMathContext context2 = DefaultBigDecimalMath.createLocalMathContext(10)) {
        Console.WriteLine("Pi[10]: " + DefaultBigDecimalMath.Pi());
    }
    Console.WriteLine("Pi[5]: " + DefaultBigDecimalMath.Pi());
}
Console.WriteLine("Pi[default]: " + DefaultBigDecimalMath.Pi());
 </pre>
 *
 * Example code using <code>DefaultBigDecimalMath.withLocalMathContext()</code>:
 * <pre>
Console.WriteLine("Pi[default]: " + DefaultBigDecimalMath.Pi());
DefaultBigDecimalMath.WithPrecision(5, () -&gt; {
    Console.WriteLine("Pi[5]: " + DefaultBigDecimalMath.Pi());
    DefaultBigDecimalMath.WithPrecision(10, () -&gt; {
        Console.WriteLine("Pi[10]: " + DefaultBigDecimalMath.Pi());
    });
    Console.WriteLine("Pi[5]: " + DefaultBigDecimalMath.Pi());
});
Console.WriteLine("Pi[default]: " + DefaultBigDecimalMath.Pi());
</pre>
 *
 * Both snippets with give the following ouput:
 * <pre>
Pi[default]: 3.141592653589793238462643383279503
Pi[5]: 3.1416
Pi[10]: 3.141592654
Pi[5]: 3.1416
Pi[default]: 3.141592653589793238462643383279503
</pre>
 * <p>The temporary {@link MathContext} are stored in {@link ThreadLocal} variables
 * and will therefore not conflict with each other when used in multi-threaded use case.</p>
 *
 * <p>Important: Due to the {@link ThreadLocal} variables the local {@link MathContext} will
 * <strong>not</strong> be available in other threads.
 * This includes streams using <code>parallel()</code>, thread pools and manually started threads.
 * If you need temporary {@link MathContext} for calculations then you <strong>must</strong>
 * set the local {@link MathContext} inside <strong>every</strong> separate thread.</p>
 *
 * <pre>
using (DefaultBigDecimalMath.LocalMathContext context = DefaultBigDecimalMath.createLocalMathContext(5)) {
    BigDecimalStream.range(0.0, 1.0, 0.01, DefaultBigDecimalMath.currentMathContext())
        .map(b -&gt; DefaultBigDecimalMath.Cos(b))
        .map(b -&gt; "sequential " + Thread.currentThread().getName() + " [5]: " + b)
        .forEach(System.out::println);

    BigDecimalStream.range(0.0, 1.0, 0.01, DefaultBigDecimalMath.currentMathContext())
        .AsParallel()
        .map(b -&gt; {
            using (DefaultBigDecimalMath.LocalMathContext context2 = DefaultBigDecimalMath.createLocalMathContext(5)) {
                return DefaultBigDecimalMath.Cos(b);
            }
        })
        .map(b -&gt; "parallel " + Thread.currentThread().getName() + " [5]: " + b)
        .forEach(System.out::println);
}
</pre>
 */
public static class DefaultBigDecimalMath
{
    private static MathContext defaultMathContext = CreateDefaultMathContext();
    private static readonly ThreadLocal<Stack<MathContext>> mathContextStack = new();

    private static MathContext CreateDefaultMathContext()
    {
        var precision = GetIntSystemProperty("ch.obermuhlner.math.big.default.precision", MathContext.Decimal128.Precision);
        var rounding = GetRoundingModeSystemProperty("ch.obermuhlner.math.big.default.rounding", MathContext.Decimal128.RoundingMode);

        return new MathContext(precision, rounding);
    }

    private static void PushMathContext(MathContext mathContext)
    {
        var mathContexts = mathContextStack.Value;
        if (mathContexts == null)
        {
            mathContexts = new ();
            mathContextStack.Value = mathContexts;
        }
        mathContexts.Push(mathContext);
    }

    private static MathContext PopMathContext()
    {
        var mathContexts = mathContextStack.Value;
        var poppedMathContext = mathContexts?.Pop();
        if (mathContexts?.Count == 0)
        {
            mathContextStack?.Value = new();
        }
        return poppedMathContext;
    }

    private static int GetIntSystemProperty(string propertyKey, int defaultValue)
    {
        var propertyValue = (Environment.GetEnvironmentVariable(propertyKey) ?? defaultValue.ToString());
        try
        {
            return int.Parse(propertyValue);
        }
        catch (FormatException _)
        {
            return PropertyException(propertyKey, propertyValue, defaultValue);
        }
    }

    private static RoundingMode GetRoundingModeSystemProperty(string propertyKey, RoundingMode defaultValue)
    {
        var propertyValue = (Environment.GetEnvironmentVariable(propertyKey) ?? defaultValue.ToString());
        try
        {
            return Enum.Parse<RoundingMode>(propertyValue, true);
        }
        catch (ArgumentException _)
        {
            return PropertyException(propertyKey, propertyValue, defaultValue);
        }
    }

    private static T PropertyException<T>(string propertyKey, string propertyValue, T defaultValue)
    {
        Console.Error.WriteLine("Property '" + propertyKey + "' is not valid: " + propertyValue + " (using " + defaultValue + " instead)");
        return defaultValue;
    }

    /**
     * Returns the default {@link MathContext} used for all mathematical functions in this class.
     *
     * @return the default {@link MathContext}
     */
    /**
     * Sets the default {@link MathContext} used if no other {@link MathContext} is defined using {@link #withLocalMathContext(MathContext, Action)}.
     *
     * @param defaultMathContext the default {@link MathContext}
     * @see #currentMathContext()
     * @see #withLocalMathContext(int, Action)
     * @see #withLocalMathContext(int, RoundingMode, Action)
     * @see #withLocalMathContext(MathContext, Action)
     */
    public static MathContext DefaultMathContext
    {
        get => defaultMathContext; 
        set => ArgumentNullException.ThrowIfNull(defaultMathContext = value);
    }

    /**
     * Executes the given {@link Action} using the specified precision.
     *
     * @param precision the precision to use for calculations in the <code>runnable</code>
     * @param runnable the {@link Action} to execute
     */
    public static void WithLocalMathContext(int precision, Action runnable) 
        => WithLocalMathContext(new MathContext(precision), runnable);

    /**
     * Executes the given {@link Action} using the specified precision and {@link RoundingMode}.
     *
     * @param precision the precision to use for calculations in the <code>runnable</code>
     * @param roundingMode the {@link RoundingMode} to use for calculations in the <code>runnable</code>
     * @param runnable the {@link Action} to execute
     */
    public static void WithLocalMathContext(int precision, RoundingMode roundingMode, Action runnable) 
        => WithLocalMathContext(new MathContext(precision, roundingMode), runnable);

    /**
     * Executes the given {@link Action} using the specified {@link MathContext}.
     *
     * @param mathContext the {@link MathContext} to use for calculations in the <code>runnable</code>
     * @param runnable the {@link Action} to execute
     */
    public static void WithLocalMathContext(MathContext mathContext, Action runnable)
    {
        using var context = CreateLocalMathContext(mathContext);
        runnable.Invoke();
    }

    /**
     * Executes the given {@link Action} using the specified precision.
     *
     * @param precision the precision to use for calculations
     * @return the created {@link LocalMathContext} to be used in a try-with-resources statement
     */
    public static LocalMathContext CreateLocalMathContext(int precision) 
        => CreateLocalMathContext(new MathContext(precision));

    /**
     * Executes the given {@link Action} using the specified precision and {@link RoundingMode}.
     *
     * @param precision the precision to use for calculations
     * @param roundingMode the {@link RoundingMode} to use for calculations in the <code>runnable</code>
     * @return the created {@link LocalMathContext} to be used in a try-with-resources statement
     */
    public static LocalMathContext CreateLocalMathContext(int precision, RoundingMode roundingMode) 
        => CreateLocalMathContext(new MathContext(precision, roundingMode));

    /**
     * Executes the given {@link Action} using the specified {@link MathContext}.
     *
     * @param mathContext the {@link MathContext} to use for calculations
     * @return the created {@link LocalMathContext} to be used in a try-with-resources statement
     */
    public static LocalMathContext CreateLocalMathContext(MathContext mathContext) => new(mathContext);

    /**
     * Returns the current {@link MathContext} used for all mathematical functions in this class.
     *
     * <p>The current {@link MathContext} is the last {@link MathContext} specified
     * using {@link #withLocalMathContext(MathContext, Action)}
     * or the default {@link MathContext} if none was specified.</p>
     *
     * @return the current {@link MathContext}
     * @see #currentMathContext()
     * @see #withLocalMathContext(int, Action)
     * @see #withLocalMathContext(int, RoundingMode, Action)
     * @see #withLocalMathContext(MathContext, Action)
     */
    public static MathContext GetCurrentMathContext()
    {
        var mathContexts = mathContextStack.Value;
        return mathContexts == null || mathContexts.Count == 0 ? defaultMathContext : mathContexts.Peek();
    }

    /**
     * Rounds the specified {@link BigDecimal} to the precision of the current {@link MathContext}.
     *
     * @param value the {@link BigDecimal} to round
     * @return the rounded {@link BigDecimal} value
     * @see #currentMathContext()
     * @see BigDecimalMath#round(BigDecimal, MathContext)
     */
    public static BigDecimal Round(this BigDecimal value) 
        => BigDecimalMath.Round(value, defaultMathContext);

    /**
     * Rounds the specified {@link BigDecimal} to the precision of the current {@link MathContext} including trailing zeroes.
     *
     * @param value the {@link BigDecimal} to round
     * @return the rounded {@link BigDecimal} value including trailing zeroes
     * @see #currentMathContext()
     * @see BigDecimalMath#roundWithTrailingZeroes(BigDecimal, MathContext)
     */
    public static BigDecimal RoundWithTrailingZeroes(this BigDecimal value) 
        => BigDecimalMath.RoundWithTrailingZeroes(value, GetCurrentMathContext());

    /**
     * Returns the {@link BigDecimal} that is <code>x + y</code> using the current {@link MathContext}.
     *
     * @param x the x value
     * @param y the y value to add
     * @return the resulting {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimal#add(BigDecimal, MathContext)
     */
    public static BigDecimal Add(this BigDecimal x, BigDecimal y) 
        => x.Add(y, GetCurrentMathContext());

    /**
     * Returns the {@link BigDecimal} that is <code>x - y</code> using the current {@link MathContext}.
     *
     * @param x the x value
     * @param y the y value to subtract
     * @return the resulting {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimal#subtract(BigDecimal, MathContext)
     */
    public static BigDecimal Subtract(this BigDecimal x, BigDecimal y) 
        => x.Subtract(y, GetCurrentMathContext());

    /**
     * Returns the {@link BigDecimal} that is <code>x * y</code> using the current {@link MathContext}.
     *
     * @param x the x value
     * @param y the y value to multiply
     * @return the resulting {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimal#multiply(BigDecimal, MathContext)
     */
    public static BigDecimal Multiply(this BigDecimal x, BigDecimal y) 
        => x.Multiply(y, GetCurrentMathContext());

    /**
     * Returns the {@link BigDecimal} that is <code>x / y</code> using the current {@link MathContext}.
     *
     * @param x the x value
     * @param y the y value to divide
     * @return the resulting {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimal#divide(BigDecimal, MathContext)
     */
    public static BigDecimal Divide(this BigDecimal x, BigDecimal y) 
        => x.Divide(y, GetCurrentMathContext());

    /**
     * Returns the {@link BigDecimal} that is <code>x % y</code> using the current {@link MathContext}.
     *
     * @param x the x value
     * @param y the y value to divide
     * @return the resulting {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimal#remainder(BigDecimal, MathContext)
     */
    public static BigDecimal Remainder(this BigDecimal x, BigDecimal y) 
        => x.Remainder(y, GetCurrentMathContext());

    /**
     * Calculates the reciprocal of the specified {@link BigDecimal} using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal}
     * @return the reciprocal {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#reciprocal(BigDecimal, MathContext)
     */
    public static BigDecimal Reciprocal(this BigDecimal x) 
        => BigDecimalMath.Reciprocal(x, GetCurrentMathContext());

    /**
     * Calculates the factorial of the specified {@link BigDecimal} using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal}
     * @return the factorial {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#factorial(BigDecimal, MathContext)
     */
    public static BigDecimal Factorial(this BigDecimal x)
        => BigDecimalMath.Factorial(x, GetCurrentMathContext());

    /**
     * Calculates the gamma function of the specified {@link BigDecimal} using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal}
     * @return the gamma {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#gamma(BigDecimal, MathContext)
     */
    public static BigDecimal Gamma(this BigDecimal x) 
        => BigDecimalMath.Gamma(x, GetCurrentMathContext());

    /**
     * Calculates the Bernoulli number for the specified index using the current {@link MathContext}.
     *
     * @param n the index of the Bernoulli number to be calculated (starting at 0)
     * @return the Bernoulli number for the specified index with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#bernoulli(int, MathContext)
     */
    public static BigDecimal Bernoulli(this int n) 
        => BigDecimalMath.Bernoulli(n, GetCurrentMathContext());

    /**
     * Calculates {@link BigDecimal} x to the power of {@link BigDecimal} y (x<sup>y</sup>) using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} value to take to the power
     * @param y the {@link BigDecimal} value to serve as exponent
     * @return the calculated x to the power of y with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
     */
    public static BigDecimal Pow(this BigDecimal x, BigDecimal y) 
        => BigDecimalMath.Pow(x, y, GetCurrentMathContext());

    /**
     * Calculates {@link BigDecimal} x to the power of <code>long</code> y (x<sup>y</sup>) using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} value to take to the power
     * @param y the <code>long</code> value to serve as exponent
     * @return the calculated x to the power of y with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#pow(BigDecimal, long, MathContext)
     */
    public static BigDecimal Pow(this BigDecimal x, long y) 
        => BigDecimalMath.Pow(x, y, GetCurrentMathContext());

    /**
     * Calculates the square root of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} value to calculate the square root
     * @return the calculated square root of x with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#sqrt(BigDecimal, MathContext)
     */
    public static BigDecimal Sqrt(this BigDecimal x)
        => BigDecimalMath.Sqrt(x, GetCurrentMathContext());

    /**
     * Calculates the n'th root of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} value to calculate the n'th root
     * @param n the {@link BigDecimal} defining the root
     *
     * @return the calculated n'th root of x with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
     */
    public static BigDecimal Root(this BigDecimal x, BigDecimal n) 
        => BigDecimalMath.Root(x, n, GetCurrentMathContext());

    /**
     * Calculates the natural logarithm of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the natural logarithm for
     * @return the calculated natural logarithm {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#log(BigDecimal, MathContext)
     */
    public static BigDecimal Log(this BigDecimal x)
        => BigDecimalMath.Log(x, GetCurrentMathContext());

    /**
     * Calculates the logarithm of {@link BigDecimal} x to the base 2 using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the logarithm base 2 for
     * @return the calculated natural logarithm {@link BigDecimal} to the base 2 with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#log2(BigDecimal, MathContext)
     */
    public static BigDecimal Log2(this BigDecimal x) 
        => BigDecimalMath.Log2(x, GetCurrentMathContext());

    /**
     * Calculates the logarithm of {@link BigDecimal} x to the base 10 using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the logarithm base 10 for
     * @return the calculated natural logarithm {@link BigDecimal} to the base 10 with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#log10(BigDecimal, MathContext)
     */
    public static BigDecimal Log10(this BigDecimal x)
        => BigDecimalMath.Log10(x, GetCurrentMathContext());

    /**
     * Returns the number pi using the current {@link MathContext}.
     *
     * @return the number pi with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#pi(MathContext)
     */
    public static BigDecimal Pi() 
        => BigDecimalMath.Pi(GetCurrentMathContext());

    /**
     * Returns the number e using the current {@link MathContext}.
     *
     * @return the number e with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#e(MathContext)
     */
    public static BigDecimal E() 
        => BigDecimalMath.E(GetCurrentMathContext());

    /**
     * Calculates the natural exponent of {@link BigDecimal} x (e<sup>x</sup>) using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the exponent for
     * @return the calculated exponent {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#exp(BigDecimal, MathContext)
     */
    public static BigDecimal Exp(this BigDecimal x)
        => BigDecimalMath.Exp(x, GetCurrentMathContext());

    /**
     * Calculates the sine (sinus) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the sine for
     * @return the calculated sine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#sin(BigDecimal, MathContext)
     */
    public static BigDecimal Sin(this BigDecimal x)
        => BigDecimalMath.Sin(x, GetCurrentMathContext());

    /**
     * Calculates the arc sine (inverted sine) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc sine for
     * @return the calculated arc sine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#asin(BigDecimal, MathContext)
     */
    public static BigDecimal Asin(this BigDecimal x)
        => BigDecimalMath.Asin(x, GetCurrentMathContext());

    /**
     * Calculates the cosine (cosinus) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the cosine for
     * @return the calculated cosine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     */
    public static BigDecimal Cos(this BigDecimal x) 
        => BigDecimalMath.Cos(x, GetCurrentMathContext());

    /**
     * Calculates the arc cosine (inverted cosine) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc cosine for
     * @return the calculated arc sine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#acos(BigDecimal, MathContext)
     */
    public static BigDecimal Acos(this BigDecimal x)
        => BigDecimalMath.Acos(x, GetCurrentMathContext());

    /**
     * Calculates the tangens of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the tangens for
     * @return the calculated tangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#tan(BigDecimal, MathContext)
     */
    public static BigDecimal Tan(this BigDecimal x) 
        => BigDecimalMath.Tan(x, GetCurrentMathContext());

    /**
     * Calculates the arc tangens (inverted tangens) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc tangens for
     * @return the calculated arc tangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#atan(BigDecimal, MathContext)
     */
    public static BigDecimal Atan(this BigDecimal x)
        => BigDecimalMath.Atan(x, GetCurrentMathContext());

    /**
     * Calculates the arc tangens (inverted tangens) of {@link BigDecimal} y / x in the range -<i>pi</i> to <i>pi</i> using the current {@link MathContext}.
     *
     * @param y the {@link BigDecimal}
     * @param x the {@link BigDecimal}
     * @return the calculated arc tangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see #atan2(BigDecimal, BigDecimal)
     */
    public static BigDecimal Atan2(this BigDecimal y, BigDecimal x) 
        => BigDecimalMath.Atan2(y, x, GetCurrentMathContext());

    /**
     * Calculates the cotangens of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the cotangens for
     * @return the calculated cotanges {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#cot(BigDecimal, MathContext)
     */
    public static BigDecimal Cot(this BigDecimal x)
        => BigDecimalMath.Cot(x, GetCurrentMathContext());

    /**
     * Calculates the inverse cotangens (arc cotangens) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc cotangens for
     * @return the calculated arc cotangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#acot(BigDecimal, MathContext)
     */
    public static BigDecimal Acot(this BigDecimal x) 
        => BigDecimalMath.Acot(x, GetCurrentMathContext());

    /**
     * Calculates the hyperbolic sine of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the hyperbolic sine for
     * @return the calculated hyperbolic sine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#sinh(BigDecimal, MathContext)
     */
    public static BigDecimal Sinh(this BigDecimal x) 
        => BigDecimalMath.Sinh(x, GetCurrentMathContext());

    /**
     * Calculates the hyperbolic cosine of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the hyperbolic cosine for
     * @return the calculated hyperbolic cosine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#cosh(BigDecimal, MathContext)
     */
    public static BigDecimal Cosh(this BigDecimal x)
        => BigDecimalMath.Cosh(x, GetCurrentMathContext());

    /**
     * Calculates the hyperbolic tangens of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the hyperbolic tangens for
     * @return the calculated hyperbolic tangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#tanh(BigDecimal, MathContext)
     */
    public static BigDecimal Tanh(this BigDecimal x) 
        => BigDecimalMath.Tanh(x, GetCurrentMathContext());

    /**
     * Calculates the hyperbolic cotangens of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the hyperbolic cotangens for
     * @return the calculated hyperbolic cotangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#coth(BigDecimal, MathContext)
     */
    public static BigDecimal Coth(this BigDecimal x)
        => BigDecimalMath.Coth(x, GetCurrentMathContext());

    /**
     * Calculates the arc hyperbolic sine (inverse hyperbolic sine) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc hyperbolic sine for
     * @return the calculated arc hyperbolic sine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#asinh(BigDecimal, MathContext)
     */
    public static BigDecimal Asinh(this BigDecimal x) 
        => BigDecimalMath.Asinh(x, GetCurrentMathContext());

    /**
     * Calculates the arc hyperbolic cosine (inverse hyperbolic cosine) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc hyperbolic cosine for
     * @return the calculated arc hyperbolic cosine {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#acosh(BigDecimal, MathContext)
     */
    public static BigDecimal Acosh(this BigDecimal x) 
        => BigDecimalMath.Acosh(x, GetCurrentMathContext());

    /**
     * Calculates the arc hyperbolic tangens (inverse hyperbolic tangens) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc hyperbolic tangens for
     * @return the calculated arc hyperbolic tangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#atanh(BigDecimal, MathContext)
     */
    public static BigDecimal Atanh(this BigDecimal x) 
        => BigDecimalMath.Atanh(x, GetCurrentMathContext());

    /**
     * Calculates the arc hyperbolic cotangens (inverse hyperbolic cotangens) of {@link BigDecimal} x using the current {@link MathContext}.
     *
     * @param x the {@link BigDecimal} to calculate the arc hyperbolic cotangens for
     * @return the calculated arc hyperbolic cotangens {@link BigDecimal} with the precision specified in the current {@link MathContext}
     * @see #currentMathContext()
     * @see BigDecimalMath#acoth(BigDecimal, MathContext)
     */
    public static BigDecimal Acoth(this BigDecimal x) 
        => BigDecimalMath.Acoth(x, GetCurrentMathContext());

    /**
     * The local context used to push and pop a {@link MathContext} on the stack.
     *
     * <p>The recommended way to use this class is to use the try-with-resources.</p>
     */
    public class LocalMathContext : IDisposable
    {
        public MathContext mathContext;

        public LocalMathContext(MathContext mathContext)
        {
            PushMathContext(this.mathContext = mathContext);
        }

        public void Dispose() => PopMathContext();
    }
}

