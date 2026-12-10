namespace Obermuhlner.Math.Big;

/**
 * Provides advanced functions operating on {@link BigComplex}s.
 */
public static class BigComplexMath
{
    private static readonly BigDecimal TWO = BigDecimal.ValueOf(2);

    /**
	 * Calculates the reciprocal of the given complex number using the specified {@link MathContext}.
	 *
	 * @param x the complex number to calculate the reciprocal
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 * @see BigComplex#reciprocal(MathContext)
	 */
    public static BigComplex Reciprocal(this BigComplex x, MathContext mathContext) => x.Reciprocal(mathContext);

    /**
	 * Calculates the conjugate of the given complex number using the specified {@link MathContext}.
	 *
	 * @param x the complex number to calculate the conjugate
	 * @return the calculated {@link BigComplex} result
	 * @see BigComplex#conjugate()
	 */
    public static BigComplex Conjugate(this BigComplex x) => x.Conjugate();

    /**
	 * Calculates the absolute value (also known as magnitude, length or radius) of the given complex number using the specified {@link MathContext}.
	 *
	 * @param x the complex number to calculate the absolute value
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 * @see BigComplex#abs(MathContext)
	 */
    public static BigDecimal Abs(this BigComplex x, MathContext mathContext) => x.Abs(mathContext);

    /**
	 * Calculates the square of the absolute value (also known as magnitude, length or radius) of the given complex number using the specified {@link MathContext}.
	 *
	 * @param x the complex number to calculate the square of the absolute value
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 * @see BigComplex#absSquare(MathContext)
	 */
    public static BigDecimal AbsSquare(this BigComplex x, MathContext mathContext) => x.AbsSquare(mathContext);

    /**
	 * Calculates the angle in radians of the given complex number using the specified {@link MathContext}.
	 *
	 * @param x the complex number to calculate the angle
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} angle in radians
	 * @see BigComplex#angle(MathContext)
	 */
    public static BigDecimal Angle(this BigComplex x, MathContext mathContext) => x.Angle(mathContext);

    /**
	 * Calculates the factorial of the specified {@link BigComplex}.
	 *
	 * <p>This implementation uses
	 * <a href="https://en.wikipedia.org/wiki/Spouge%27s_approximation">Spouge's approximation</a>
	 * to calculate the factorial for non-integer values.</p>
	 *
	 * <p>This involves calculating a series of constants that depend on the desired precision.
	 * Since this constant calculation is quite expensive (especially for higher precisions),
	 * the constants for a specific precision will be cached
	 * and subsequent calls to this method with the same precision will be much faster.</p>
	 *
	 * <p>It is therefore recommended to do one call to this method with the standard precision of your application during the startup phase
	 * and to avoid calling it with many different precisions.</p>
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Factorial#Extension_of_factorial_to_non-integer_values_of_argument">Wikipedia: Factorial - Extension of factorial to non-integer values of argument</a></p>
	 *
	 * @param x the {@link BigComplex}
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the factorial {@link BigComplex}
	 * @throws ArithmeticException if x is a negative integer value (-1, -2, -3, ...)
	 * @see BigDecimalMath#factorial(BigDecimal, MathContext)
	 * @see #gamma(BigComplex, MathContext)
	 */
    public static BigComplex Factorial(this BigComplex x, MathContext mathContext)
    {
        if (x.IsReal && BigDecimalMath.IsIntValue(x.Real) && x.Real.ToInt32Exact() > 0)
        {
            return BigComplex.ValueOf(BigDecimalMath.Factorial(x.Real.ToInt32Exact()).Round(mathContext));
        }

        // https://en.wikipedia.org/wiki/Spouge%27s_approximation
        MathContext mc = new(mathContext.Precision * 2, mathContext.RoundingMode);

        int a = mathContext.Precision * 13 / 10;
        var constants = BigDecimalMath.GetSpougeFactorialConstants(a);

        var bigA = BigDecimal.ValueOf(a);

        var negative = false;
        var factor = BigComplex.ValueOf(constants[0]);
        for (int k = 1; k < a; k++)
        {
            var bigK = BigDecimal.ValueOf(k);
            factor = factor.Add(BigComplex.ValueOf(constants[k]).Divide(x.Add(bigK), mc), mc);
            negative = !negative;
        }

        var result = Pow(x.Add(bigA, mc), x.Add(BigDecimal.ValueOf(0.5), mc), mc);
        result = result.Multiply(Exp(x.Negate().Subtract(bigA, mc), mc), mc);
        result = result.Multiply(factor, mc);

        return result.Round(mathContext);
    }

    /**
	 * Calculates the gamma function of the specified {@link BigComplex}.
	 *
	 * <p>This implementation uses {@link #factorial(BigComplex, MathContext)} internally,
	 * therefore the performance implications described there apply also for this method.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Gamma_function">Wikipedia: Gamma function</a></p>
	 *
	 * @param x the {@link BigComplex}
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the gamma {@link BigComplex}
	 * @throws ArithmeticException if x-1 is a negative integer value (-1, -2, -3, ...)
	 * @see BigDecimalMath#gamma(BigDecimal, MathContext)
	 * @see #factorial(BigComplex, MathContext)
	 */
    public static BigComplex Gamma(this BigComplex x, MathContext mathContext) => Factorial(x.Subtract(BigComplex.One), mathContext);


    /**
	 * Calculates the natural exponent of {@link BigComplex} x (e<sup>x</sup>) in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Exponential_function#Complex_plane">Wikipedia: Exponent (Complex plane)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the exponent for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated exponent {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Exp(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        var expRe = BigDecimalMath.Exp(x.Real, mc);
        return BigComplex.ValueOf(
                expRe.Multiply(BigDecimalMath.Cos(x.Imaginary, mc), mc).Round(mathContext),
                expRe.Multiply(BigDecimalMath.Sin(x.Imaginary, mc), mc)).Round(mathContext);
    }

    /**
	 * Calculates the sine (sinus) of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Sine#Sine_with_a_complex_argument">Wikipedia: Sine (Sine with a complex argument)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the sine for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated sine {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Sin(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return BigComplex.ValueOf(
                BigDecimalMath.Sin(x.Real, mc).Multiply(BigDecimalMath.Cosh(x.Imaginary, mc), mc).Round(mathContext),
                BigDecimalMath.Cos(x.Real, mc).Multiply(BigDecimalMath.Sinh(x.Imaginary, mc), mc).Round(mathContext));
    }

    /**
	 * Calculates the cosine (cosinus) of {@link BigComplex} x in the complex domain.
	 *
	 * @param x the {@link BigComplex} to calculate the cosine for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated cosine {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Cos(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return BigComplex.ValueOf(
                BigDecimalMath.Cos(x.Real, mc).Multiply(BigDecimalMath.Cosh(x.Imaginary, mc), mc).Round(mathContext),
                BigDecimalMath.Sin(x.Real, mc).Multiply(BigDecimalMath.Sinh(x.Imaginary, mc), mc).Negate().Round(mathContext));
    }

    // 
    // http://scipp.ucsc.edu/~haber/archives/physics116A10/arc_10.pdf

    /**
	 * Calculates the tangens of {@link BigComplex} x in the complex domain.
	 *
	 * @param x the {@link BigComplex} to calculate the tangens for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated tangens {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Tan(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Sin(x, mc).Divide(Cos(x, mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the arc tangens (inverted tangens) of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Inverse_trigonometric_functions#Extension_to_complex_plane">Wikipedia: Inverse trigonometric functions (Extension to complex plane)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the arc tangens for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated arc tangens {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Atan(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Log(BigComplex.I.Subtract(x, mc).Divide(BigComplex.I.Add(x, mc), mc), mc).Divide(BigComplex.I, mc).Divide(TWO, mc).Round(mathContext);
    }

    /**
	 * Calculates the arc cotangens (inverted cotangens) of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Inverse_trigonometric_functions#Extension_to_complex_plane">Wikipedia: Inverse trigonometric functions (Extension to complex plane)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the arc cotangens for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated arc cotangens {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Acot(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Log(x.Add(BigComplex.I, mc).Divide(x.Subtract(BigComplex.I, mc), mc), mc).Divide(BigComplex.I, mc).Divide(TWO, mc).Round(mathContext);
    }

    /**
	 * Calculates the arc sine (inverted sine) of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Inverse_trigonometric_functions#Extension_to_complex_plane">Wikipedia: Inverse trigonometric functions (Extension to complex plane)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the arc sine for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated arc sine {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Asin(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return BigComplex.I.Negate().Multiply(Log(BigComplex.I.Multiply(x, mc).Add(Sqrt(BigComplex.One.Subtract(x.Multiply(x, mc), mc), mc), mc), mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the arc cosine (inverted cosine) of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Inverse_trigonometric_functions#Extension_to_complex_plane">Wikipedia: Inverse trigonometric functions (Extension to complex plane)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the arc cosine for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated arc cosine {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Acos(this BigComplex x, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return BigComplex.I.Negate().Multiply(Log(x.Add(Sqrt(x.Multiply(x, mc).Subtract(BigComplex.One, mc), mc), mc), mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the square root of {@link BigComplex} x in the complex domain (√x).
	 *
	 * <p>See <a href="https://en.wikipedia.org/wiki/Square_root#Square_root_of_an_imaginary_number">Wikipedia: Square root (Square root of an imaginary number)</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the square root for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated square root {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Sqrt(this BigComplex x, MathContext mathContext)
    {
        // https://math.stackexchange.com/questions/44406/how-do-i-get-the-square-root-of-a-complex-number
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        var magnitude = x.Abs(mc);

        var a = x.Add(magnitude, mc);
        return a.Divide(a.Abs(mc), mc).Multiply(BigDecimalMath.Sqrt(magnitude, mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the natural logarithm of {@link BigComplex} x in the complex domain.
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Complex_logarithm">Wikipedia: Complex logarithm</a></p>
	 *
	 * @param x the {@link BigComplex} to calculate the natural logarithm for
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated natural logarithm {@link BigComplex} with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Log(this BigComplex x, MathContext mathContext)
    {
        // https://en.wikipedia.org/wiki/Complex_logarithm
        MathContext mc1 = new(mathContext.Precision + 20, mathContext.RoundingMode);
        MathContext mc2 = new(mathContext.Precision + 5, mathContext.RoundingMode);

        return BigComplex.ValueOf(
                BigDecimalMath.Log(x.Abs(mc1), mc1).Round(mathContext),
                x.Angle(mc2)).Round(mathContext);
    }

    /**
	 * Calculates {@link BigComplex} x to the power of <code>long</code> y (x<sup>y</sup>).
	 *
	 * <p>The implementation tries to minimize the number of multiplications of {@link BigComplex x} (using squares whenever possible).</p>
	 *
	 * <p>See: <a href="https://en.wikipedia.org/wiki/Exponentiation#Efficient_computation_with_integer_exponents">Wikipedia: Exponentiation - efficient computation</a></p>
	 *
	 * @param x the {@link BigComplex} value to take to the power
	 * @param y the <code>long</code> value to serve as exponent
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated x to the power of y with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Pow(this BigComplex x, long y, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 10, mathContext.RoundingMode);

        if (y < 0)
        {
            return BigComplex.One.Divide(Pow(x, -y, mc), mc).Round(mathContext);
        }

        var result = BigComplex.One;
        while (y > 0)
        {
            if ((y & 1) == 1)
            {
                // odd exponent -> multiply result with x
                result = result.Multiply(x, mc);
                y -= 1;
            }

            if (y > 0)
            {
                // even exponent -> square x
                x = x.Multiply(x, mc);
            }

            y >>= 1;
        }

        return result.Round(mathContext);
    }

    /**
	 * Calculates {@link BigComplex} x to the power of {@link BigDecimal} y (x<sup>y</sup>).
	 *
	 * @param x the {@link BigComplex} value to take to the power
	 * @param y the {@link BigDecimal} value to serve as exponent
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated x to the power of y with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Pow(this BigComplex x, BigDecimal y, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        var angleTimesN = x.Angle(mc).Multiply(y, mc);
        return BigComplex.ValueOf(
                BigDecimalMath.Cos(angleTimesN, mc),
                BigDecimalMath.Sin(angleTimesN, mc)).Multiply(BigDecimalMath.Pow(x.Abs(mc), y, mc), mc).Round(mathContext);
    }

    /**
	 * Calculates {@link BigComplex} x to the power of {@link BigComplex} y (x<sup>y</sup>).
	 *
	 * @param x the {@link BigComplex} value to take to the power
	 * @param y the {@link BigComplex} value to serve as exponent
	 * @param mathContext the {@link MathContext} used for the result
	 * @return the calculated x to the power of y with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Pow(this BigComplex x, BigComplex y, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Exp(y.Multiply(Log(x, mc), mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the {@link BigDecimal} n'th root of {@link BigComplex} x (<sup>n</sup>√x).
	 *
	 * <p>See <a href="http://en.wikipedia.org/wiki/Square_root">Wikipedia: Square root</a></p>
	 * @param x the {@link BigComplex} value to calculate the n'th root
	 * @param n the {@link BigDecimal} defining the root
	 * @param mathContext the {@link MathContext} used for the result
	 *
	 * @return the calculated n'th root of x with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Root(this BigComplex x, BigDecimal n, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Pow(x, BigDecimal.One.Divide(n, mc), mc).Round(mathContext);
    }

    /**
	 * Calculates the {@link BigComplex} n'th root of {@link BigComplex} x (<sup>n</sup>√x).
	 *
	 * <p>See <a href="http://en.wikipedia.org/wiki/Square_root">Wikipedia: Square root</a></p>
	 * @param x the {@link BigComplex} value to calculate the n'th root
	 * @param n the {@link BigComplex} defining the root
	 * @param mathContext the {@link MathContext} used for the result
	 *
	 * @return the calculated n'th root of x with the precision specified in the <code>mathContext</code>
	 */
    public static BigComplex Root(this BigComplex x, BigComplex n, MathContext mathContext)
    {
        MathContext mc = new(mathContext.Precision + 4, mathContext.RoundingMode);

        return Pow(x, BigComplex.One.Divide(n, mc), mc).Round(mathContext);
    }

    // TODO add Root() for the k'th root - https://math.stackexchange.com/questions/322481/principal-nth-root-of-a-complex-number 
}

