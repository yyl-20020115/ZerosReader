namespace Obermuhlner.Math.Big;

/**
 * Represents a complex number consisting of a real and an imaginary {@link BigDecimal} part in the form {@code a + bi}.
 *
 * <p>It generally follows the design of {@link BigDecimal} with some convenience improvements like overloaded operator methods.</p>
 *
 * <p>The biggest difference to {@link BigDecimal} is that {@link BigComplex#equals(object) BigComplex.Equals(object)} implements the <strong>mathematical</strong> equality
 * and <strong>not</strong> the strict technical equality.
 * This was a difficult decision because it means that {@code BigComplex} behaves slightly different than {@link BigDecimal}
 * but considering that the strange equality of {@link BigDecimal} is a major source of bugs we
 * decided it was worth the slight inconsistency.
 * If you need the strict equality use {@link BigComplex#strictEquals(object)}`.</p>
 *
 * <p>This class is immutable and therefore inherently thread safe.</p>
 */
public struct BigComplex(BigDecimal real, BigDecimal imaginary)
{

    /**
	 * Zero represented as complex number.
	 */
    public static readonly BigComplex Zero = new(BigDecimal.Zero, BigDecimal.Zero);

    /**
	 * Real 1 represented as complex number.
	 */
    public static readonly BigComplex One = new(BigDecimal.One, BigDecimal.Zero);
    public static readonly BigComplex Half = new(BigDecimal.Half, BigDecimal.Zero);
    public static readonly BigComplex Two = new(BigDecimal.Two, BigDecimal.Zero);

    /**
	 * Imaginary 1 represented as complex number.
	 */
    public static readonly BigComplex I = new(BigDecimal.Zero, BigDecimal.One);

    /**
	 * The real {@link BigDecimal} part of this complex number.
	 */
    public readonly BigDecimal real = real;

    /**
	 * The imaginary {@link BigDecimal} part of this complex number.
	 */
    public readonly BigDecimal imaginary = imaginary;
    public BigComplex(double real = 0.0, double imaginary = 0.0)
        : this(BigDecimal.ValueOf(real), BigDecimal.ValueOf(imaginary))
    {
    }

    /**
	 * Calculates the addition of the given complex value to this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to add
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Add(BigComplex value) => ValueOf(
                real.Add(value.real),
                imaginary.Add(value.imaginary));

    /**
	 * Calculates the addition of the given complex value to this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to add
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Add(BigComplex value, MathContext mathContext) => ValueOf(
                real.Add(value.real, mathContext),
                imaginary.Add(value.imaginary, mathContext));

    /**
	 * Calculates the addition of the given real {@link BigDecimal} value to this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to add
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Add(BigDecimal value, MathContext mathContext) => ValueOf(
                real.Add(value, mathContext),
                imaginary);

    /**
	 * Calculates the addition of the given real {@link BigDecimal} value to this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to add
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Add(BigDecimal value) => ValueOf(
                real.Add(value),
                imaginary);

    /**
	 * Calculates the addition of the given real {@code double} value to this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@code double} value to add
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Add(double value) => Add(BigDecimal.ValueOf(value));

    /**
	 * Calculates the subtraction of the given complex value from this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to subtract
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Subtract(BigComplex value) => ValueOf(
                real.Subtract(value.real),
                imaginary.Subtract(value.imaginary));

    /**
	 * Calculates the subtraction of the given complex value from this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to subtract
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Subtract(BigComplex value, MathContext mathContext) => ValueOf(
                real.Subtract(value.real, mathContext),
                imaginary.Subtract(value.imaginary, mathContext));

    /**
	 * Calculates the subtraction of the given real {@link BigDecimal} value from this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to add
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Subtract(BigDecimal value, MathContext mathContext) => ValueOf(
                real.Subtract(value, mathContext),
                imaginary);

    /**
	 * Calculates the subtraction of the given real {@link BigDecimal} value from this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to subtract
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Subtract(BigDecimal value) => ValueOf(
                real.Subtract(value),
                imaginary);

    /**
	 * Calculates the subtraction of the given real {@code double} value from this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@code double} value to subtract
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Subtract(double value) => Subtract(BigDecimal.ValueOf(value));

    /**
	 * Calculates the multiplication of the given complex value to this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to multiply
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Multiply(BigComplex value) => ValueOf(
                real.Multiply(value.real).Subtract(imaginary.Multiply(value.imaginary)),
                real.Multiply(value.imaginary).Add(imaginary.Multiply(value.real)));

    /**
	 * Calculates the multiplication of the given complex value with this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to multiply
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Multiply(BigComplex value, MathContext mathContext) => ValueOf(
                real.Multiply(value.real, mathContext).Subtract(imaginary.Multiply(value.imaginary, mathContext), mathContext),
                real.Multiply(value.imaginary, mathContext).Add(imaginary.Multiply(value.real, mathContext), mathContext));

    /**
	 * Calculates the multiplication of the given real {@link BigDecimal} value with this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to multiply
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Multiply(BigDecimal value, MathContext mathContext) => ValueOf(
                real.Multiply(value, mathContext),
                imaginary.Multiply(value, mathContext));

    /**
	 * Calculates the multiplication of the given real {@link BigDecimal} value with this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@link BigDecimal} value to multiply
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Multiply(BigDecimal value) => ValueOf(
                real.Multiply(value),
                imaginary.Multiply(value));

    /**
	 * Calculates the multiplication of the given real {@code double} value with this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the real {@code double} value to multiply
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Multiply(double value) => Multiply(BigDecimal.ValueOf(value));

    /**
	 * Calculates this complex number divided by the given complex value using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigComplex} value to divide by
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Divide(BigComplex value, MathContext mathContext) => Multiply(value.Reciprocal(mathContext), mathContext);

    /**
	 * Calculates this complex number divided by the given real {@link BigDecimal} value using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@link BigDecimal} value to divide by
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Divide(BigDecimal value, MathContext mathContext) => ValueOf(
                real.Divide(value, mathContext),
                imaginary.Divide(value, mathContext));

    /**
	 * Calculates this complex number divided by the given real {@code double} value using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param value the {@code double} value to divide by
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Divide(double value, MathContext mathContext) => Divide(BigDecimal.ValueOf(value), mathContext);

    /**
	 * Calculates the reciprocal of this complex number using the specified {@link MathContext}.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public BigComplex Reciprocal(MathContext mathContext)
    {
        var scale = AbsSquare(mathContext);
        return ValueOf(
                real.Divide(scale, mathContext),
                imaginary.Negate().Divide(scale, mathContext));
    }

    /**
	 * Calculates the conjugate {@code a - bi} of this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Conjugate() => ValueOf(real, imaginary.Negate());

    /**
	 * Calculates the negation {@code -a - bi} of this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigComplex Negate() => ValueOf(real.Negate(), imaginary.Negate());

    /**
	 * Calculates the absolute value (also known as magnitude, length or radius) of this complex number.
	 *
	 * <p>This method is slower than {@link #AbsSquare(MathContext)} since it needs to calculate the {@link BigDecimalMath#sqrt(BigDecimal, MathContext)}.</p>
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 * @see #AbsSquare(MathContext)
	 */
    public readonly BigDecimal Abs(MathContext mathContext) => BigDecimalMath.Sqrt(AbsSquare(mathContext), mathContext);
	public readonly BigDecimal Magnitude => Abs(MathContext.Unlimited);
    /**
	 * Calculates the angle in radians (also known as argument) of this complex number.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 */
    public readonly BigDecimal Angle(MathContext mathContext) => BigDecimalMath.Atan2(imaginary, real, mathContext);

    /**
	 * Calculates the square of the absolute value of this complex number.
	 *
	 * <p>This method is faster than {@link #Abs(MathContext)} since it does not need to calculate the {@link BigDecimalMath#sqrt(BigDecimal, MathContext)}.</p>
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the calculated {@link BigComplex} result
	 * @see #Abs(MathContext)
	 */
    public readonly BigDecimal AbsSquare(MathContext mathContext) => real.Multiply(real, mathContext).Add(imaginary.Multiply(imaginary, mathContext), mathContext);

    /**
	 * Returns whether this complex number only has a real part (the imaginary part is 0).
	 *
	 * @return {@code true} if this complex number only has a real part, {@code false} if the imaginary part is not 0
	 */
    public readonly bool IsReal => imaginary.Sign == 0;

    /**
	 * Returns the real part of this complex number as {@link BigComplex} number.
	 *
	 * @return the real part as as {@link BigComplex} number
	 */
    public readonly BigComplex Real => ValueOf(real, BigDecimal.Zero);

    /**
	 * Returns the imaginary part of this complex number as {@link BigComplex} number.
	 *
	 * @return the imaginary part as as {@link BigComplex} number
	 */
    public readonly BigComplex Imaginary => ValueOf(BigDecimal.Zero, imaginary);

    /**
	 * Returns this complex nuber rounded to the specified precision.
	 *
	 * <p>This methods <strong>does not</strong> modify this instance.</p>
	 *
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the rounded {@link BigComplex} result
	 */
    public readonly BigComplex Round(MathContext mathContext) => ValueOf(real.Round(mathContext), imaginary.Round(mathContext));

    public override readonly int GetHashCode() => HashCode.Combine(real, imaginary);

    /**
	 * {@inheritDoc}
	 *
	 * <p>Contrary to {@link BigDecimal#equals(object)} this method implements <strong>mathematical</strong> equality
	 * (by calling {@link BigDecimal#compareTo(BigDecimal)} on the real and imaginary parts)
	 * instead of strict equality.</p>
	 *
	 * @see #strictEquals(object)
	 */
    public override readonly bool Equals(object? obj)
        => (obj != null && GetType() == obj.GetType() && obj is BigComplex other && real.CompareTo(other.real) == 0 && imaginary.CompareTo(other.imaginary) == 0);

    /**
	 * Returns whether the real and imaginary parts of this complex number are strictly equal.
	 *
	 * <p>This method uses the strict equality as defined by {@link BigDecimal#equals(object)} on the real and imaginary parts.</p>
	 * <p>Please note that {@link #equals(object) BigComplex.Equals(object)} implements <strong>mathematical</strong> equality instead
	 * (by calling {@link BigDecimal#compareTo(BigDecimal) on the real and imaginary parts}).</p>
	 *
	 * @param obj the object to compare for strict equality
	 * @return {@code true} if the specified object is strictly equal to this complex number
	 * @see #equals(object)
	 */
    public readonly bool StrictEquals(object obj)
        =>  (obj != null && GetType() == obj.GetType() && obj is BigComplex other && real.Equals(other.real) && imaginary.Equals(other.imaginary));

    public override readonly string ToString() => imaginary.Sign >= 0 ? "(" + real + " + " + imaginary + " i)" : "(" + real + " - " + imaginary.Negate() + " i)";

    /**
	 * Returns a complex number with the specified real {@link BigDecimal} part.
	 *
	 * @param real the real {@link BigDecimal} part
	 * @return the complex number
	 */
    public static BigComplex ValueOf(BigDecimal real) => ValueOf(real, BigDecimal.Zero);

    /**
	 * Returns a complex number with the specified real {@code double} part.
	 *
	 * @param real the real {@code double} part
	 * @return the complex number
	 */
    public static BigComplex ValueOf(double real) => ValueOf(BigDecimal.ValueOf(real), BigDecimal.Zero);

    /**
	 * Returns a complex number with the specified real and imaginary {@code double} parts.
	 *
	 * @param real the real {@code double} part
	 * @param imaginary the imaginary {@code double} part
	 * @return the complex number
	 */
    public static BigComplex ValueOf(double real, double imaginary) => ValueOf(BigDecimal.ValueOf(real), BigDecimal.ValueOf(imaginary));

    /**
	 * Returns a complex number with the specified real and imaginary {@link BigDecimal} parts.
	 *
	 * @param real the real {@link BigDecimal} part
	 * @param imaginary the imaginary {@link BigDecimal} part
	 * @return the complex number
	 */
    public static BigComplex ValueOf(BigDecimal real, BigDecimal imaginary)
    {
        if (real.Sign == 0)
        {
            switch (imaginary.Sign)
            {
                case 0:
                    return Zero;
                default:
                    if (imaginary.CompareTo(BigDecimal.One) == 0) return I;
                    break;
            }
        }
        return imaginary.Sign == 0 && real.CompareTo(BigDecimal.One) == 0 ? One : new BigComplex(real, imaginary);
    }

    /**
	 * Returns a complex number with the specified polar {@link BigDecimal} radius and angle using the specified {@link MathContext}.
	 *
	 * @param radius the {@link BigDecimal} radius of the polar representation
	 * @param angle the {@link BigDecimal} angle in radians of the polar representation
	 * @param mathContext the {@link MathContext} used to calculate the result
	 * @return the complex number
	 */
    public static BigComplex ValueOfPolar(BigDecimal radius, BigDecimal angle, MathContext mathContext) => radius.Sign == 0
            ? Zero
            : ValueOf(
                radius.Multiply(BigDecimalMath.Cos(angle, mathContext), mathContext),
                radius.Multiply(BigDecimalMath.Sin(angle, mathContext), mathContext));

    public static BigComplex ValueOfPolar(double radius, double angle, MathContext mathContext) => ValueOfPolar(BigDecimal.ValueOf(radius), BigDecimal.ValueOf(angle), mathContext);

    public static BigComplex operator +(BigComplex big, BigComplex other) => big.Add(other);
    public static BigComplex operator -(BigComplex big, BigComplex other) => big.Subtract(other);
    public static BigComplex operator *(BigComplex big, BigComplex other) => big.Multiply(other);
    public static BigComplex operator /(BigComplex big, BigComplex other) => big.Divide(other, MathContext.Unlimited);

    public static BigComplex operator +(BigComplex big, int other) => big.Add(new BigComplex(other));
    public static BigComplex operator -(BigComplex big, int other) => big.Subtract(new BigComplex(other));
    public static BigComplex operator *(BigComplex big, int other) => big.Multiply(new BigComplex(other));
    public static BigComplex operator /(BigComplex big, int other) => big.Divide(new BigComplex(other), MathContext.Unlimited);

    public static BigComplex operator +(BigComplex big, long other) => big.Add(new BigComplex(other));
    public static BigComplex operator -(BigComplex big, long other) => big.Subtract(new BigComplex(other));
    public static BigComplex operator *(BigComplex big, long other) => big.Multiply(new BigComplex(other));
    public static BigComplex operator /(BigComplex big, long other) => big.Divide(new BigComplex(other), MathContext.Unlimited);

    public static BigComplex operator +(BigComplex big, float other) => big.Add(new BigComplex(other));
    public static BigComplex operator -(BigComplex big, float other) => big.Subtract(new BigComplex(other));
    public static BigComplex operator *(BigComplex big, float other) => big.Multiply(new BigComplex(other));
    public static BigComplex operator /(BigComplex big, float other) => big.Divide(new BigComplex(other), MathContext.Unlimited);
    public static BigComplex operator +(BigComplex big, double other) => big.Add(new BigComplex(other));
    public static BigComplex operator -(BigComplex big, double other) => big.Subtract(new BigComplex(other));
    public static BigComplex operator *(BigComplex big, double other) => big.Multiply(new BigComplex(other));
    public static BigComplex operator /(BigComplex big, double other) => big.Divide(new BigComplex(other), MathContext.Unlimited);
    public static BigComplex operator -(BigComplex big) => big.Negate();

    public static bool operator ==(BigComplex left, BigComplex right) => left.Equals(right);

    public static bool operator !=(BigComplex left, BigComplex right) => !(left == right);
}

