namespace Obermuhlner.Math.Big;

/**
 * A wrapper around {@link BigDecimal} which simplifies the consistent usage of the {@link MathContext}
 * and provides a simpler API for calculations.
 *
 * <h2>Overview</h2>
 *
 * <p>Every {@link BigFloat} instance has a reference to a {@link Context} that specifies the {@link MathContext} to be used for all calculations and values.</p>
 *
 * <p>The API for calculations is simplified and more consistent with the typical mathematical usage.</p>
 * <ul>
 * <li>Factory methods for values:
 * <ul>
 * <li><code>valueOf(BigFloat)</code></li>
 * <li><code>valueOf(BigDecimal)</code></li>
 * <li><code>valueOf(int)</code></li>
 * <li><code>valueOf(long)</code></li>
 * <li><code>valueOf(double)</code></li>
 * <li><code>valueOf(string)</code></li>
 * <li><code>pi()</code></li>
 * <li><code>e()</code></li>
 * </ul>
 * </li>
 * <li>All standard operators:
 * <ul>
 * <li><code>add(x)</code></li>
 * <li><code>subtract(x)</code></li>
 * <li><code>multiply(x)</code></li>
 * <li><code>remainder(x)</code></li>
 * <li><code>pow(y)</code></li>
 * <li><code>root(y)</code></li>
 * </ul>
 * </li>
 * <li>Calculation methods are overloaded for different value types:
 * <ul>
 * <li><code>add(BigFloat)</code></li>
 * <li><code>add(BigDecimal)</code></li>
 * <li><code>add(int)</code></li>
 * <li><code>add(long)</code></li>
 * <li><code>add(double)</code></li>
 * <li>...</li>
 * </ul>
 * </li>
 * <li>Mathematical functions are written as they are traditionally are written:
 * <ul>
 * <li><code>abs(x)</code></li>
 * <li><code>log(x)</code></li>
 * <li><code>sin(x)</code></li>
 * <li><code>min(x1, x2, ...)</code></li>
 * <li><code>max(x1, x2, ...)</code></li>
 * <li>...</li>
 * </ul>
 * </li>
 * <li>Support for advanced mathematical functions:
 * <ul>
 * <li><code>sqrt(x)</code></li>
 * <li><code>log(x)</code></li>
 * <li><code>exp(x)</code></li>
 * <li><code>sin(x)</code></li>
 * <li><code>cos(x)</code></li>
 * <li><code>tan(x)</code></li>
 * <li>...</li>
 * </ul>
 * </li>
 * <li>Methods to access parts of a value:
 * <ul>
 * <li><code>getMantissa()</code></li>
 * <li><code>getExponent()</code></li>
 * <li><code>getIntegralPart()</code></li>
 * <li><code>getFractionalPart()</code></li>
 * </ul>
 * </li>
 * <li>Equals and Hashcode methods:
 * <ul>
 * <li><code>equals(object)</code> that returns whether two <code>BigFloat</code> values are mathematically the same</li>
 * <li><code>hashCode()</code> consistent with <code>equals(object)</code></li>
 * </ul>
 * </li>
 * <li>Comparison methods:
 * <ul>
 * <li><code>isEqual(BigFloat)</code></li>
 * <li><code>isLessThan(BigFloat)</code></li>
 * <li><code>isLessThanOrEqual(BigFloat)</code></li>
 * <li><code>isGreaterThan(BigFloat)</code></li>
 * <li><code>isGreaterThanOrEqual(BigFloat)</code></li>
 * </ul>
 * </li>
 * </ul>
 *
 * <h3>Usage</h3>
 *
 * <p>Before doing any calculations you need to create a <code>Context</code> specifying the precision used for all calculations.</p>
 * <pre>
 * Context context = BigFloat.context(100); // precision of 100 digits
 * Context anotherContext = BigFloat.context(new MathContext(10, RoundingMode.HalfUp); // precision of 10 digits, rounding half up
 * </pre>
 *
 * <p>The <code>Context</code> can then be used to create the first value of the calculation:</p>
 * <pre>
 * BigFloat value1 = _context.valueOf(640320);
 * </pre>
 *
 * <p>The <code>BigFloat</code> instance holds a reference to the <code>Context</code>. This context is then passed from calculation to calculation.</p>
 * <pre>
 * BigFloat value2 = _context.valueOf(640320).Pow(3).Divide(24);
 * BigFloat value3 = BigFloat.Sin(value2);
 * </pre>
 *
 * <p>The <code>BigFloat</code> result can be converted to other numerical types:</p>
 * <pre>
 * BigDecimal bigDecimalValue = value3.ToBigDecimal();
 * double doubleValue = value3.ToDouble();
 * long longValue = value3.ToLong();
 * int intValue = value3.ToInt();
 * </pre>
 */
public class BigFloat(BigDecimal value, BigFloat.BigFloatContext context) : IComparable<BigFloat>
{
    //private static long serialVersionUID = -7323679117445486894L;
    /**
	 * Represents a value that is not a number.
	 * @see Double#NaN
	 */
    public static readonly BigFloat NaN = new SpecialBigFloat(SpecialBigFloat.Type.NaN);

    /**
	 * Represents the positive infinity.
	 * @see Double#POSITIVE_INFINITY
	 */
    public static readonly BigFloat POSITIVE_INFINITY = new SpecialBigFloat(SpecialBigFloat.Type.POSITIVE_INFINITY);

    /**
	 * Represents the positive infinity.
	 * @see Double#NEGATIVE_INFINITY
	 */
    public static readonly BigFloat NEGATIVE_INFINITY = new SpecialBigFloat(SpecialBigFloat.Type.NEGATIVE_INFINITY);
	public static readonly BigFloat ZERO = new (BigDecimal.Zero, new BigFloatContext(MathContext.Unlimited));
    private readonly BigDecimal value = value;
    private readonly BigFloatContext _context = context;

    /**
	 * Creates a {@link Context} with the specified precision and {@link RoundingMode#HALF_UP} rounding.
	 *
	 * @param precision the precision
	 *
	 * @return the {@link Context}
	 */
    public static BigFloatContext CreateContext(int precision) => new(new MathContext(precision));

    /**
	 * Creates a {@link Context} with the specified {@link MathContext}.
	 *
	 * @param mathContext the {@link MathContext}
	 *
	 * @return the {@link Context}
	 */
    public static BigFloatContext CreateContext(MathContext mathContext) => new(mathContext);

    /**
	 * Returns the {@link BigFloat} that is <code>this + x</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the value to add
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#add(BigDecimal, MathContext)
	 */
    public virtual BigFloat Add(BigFloat x)
    {
        if (x.IsSpecial)
            return x.Add(this);
        var c = Max(_context, x._context);
        return c.ValueOf(value.Add(x.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>this + x</code>.
	 *
	 * @param x the value to add
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#add(BigDecimal, MathContext)
	 */
    public virtual BigFloat Add(BigDecimal x) => Add(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this + x</code>.
	 *
	 * @param x the value to add
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#add(BigDecimal, MathContext)
	 */
    public virtual BigFloat Add(int x) => Add(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this + x</code>.
	 *
	 * @param x the value to add
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#add(BigDecimal, MathContext)
	 */
    public virtual BigFloat Add(long x) => Add(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this + x</code>.
	 *
	 * @param x the value to add
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#add(BigDecimal, MathContext)
	 */
    public virtual BigFloat Add(double x) => Add(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this - x</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the value to subtract
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#subtract(BigDecimal, MathContext)
	 */
    public virtual BigFloat Subtract(BigFloat x)
    {
        if (x.IsSpecial)
            return Negate(x).Add(this);
        var c = Max(_context, x._context);
        return c.ValueOf(value.Subtract(x.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>this - x</code>.
	 *
	 * @param x the value to subtract
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#subtract(BigDecimal, MathContext)
	 */
    public virtual BigFloat Subtract(BigDecimal x) => Subtract(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this - x</code>.
	 *
	 * @param x the value to subtract
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#subtract(BigDecimal, MathContext)
	 */
    public virtual BigFloat Subtract(int x) => Subtract(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this - x</code>.
	 *
	 * @param x the value to subtract
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#subtract(BigDecimal, MathContext)
	 */
    public virtual BigFloat Subtract(long x) => Subtract(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this - x</code>.
	 *
	 * @param x the value to subtract
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#subtract(BigDecimal, MathContext)
	 */
    public virtual BigFloat Subtract(double x) => Subtract(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this * x</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the value to multiply
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#multiply(BigDecimal, MathContext)
	 */
    public virtual BigFloat Multiply(BigFloat x)
    {
        if (x.IsSpecial)
            return x.Multiply(this);
        var c = Max(_context, x._context);
        return c.ValueOf(value.Multiply(x.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>this * x</code>.
	 *
	 * @param x the value to multiply
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#multiply(BigDecimal, MathContext)
	 */
    public virtual BigFloat Multiply(BigDecimal x) => Multiply(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this * x</code>.
	 *
	 * @param x the value to multiply
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#multiply(BigDecimal, MathContext)
	 */
    public virtual BigFloat Multiply(int x) => Multiply(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this * x</code>.
	 *
	 * @param x the value to multiply
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#multiply(BigDecimal, MathContext)
	 */
    public virtual BigFloat Multiply(long x) => Multiply(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this * x</code>.
	 *
	 * @param x the value to multiply
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#multiply(BigDecimal, MathContext)
	 */
    public virtual BigFloat Multiply(double x) => Multiply(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this / x</code>.
	 *
	 * <p>If the two values do not have the same {@link Context},
	 * the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#divide(BigDecimal, MathContext)
	 */
    public virtual BigFloat Divide(BigFloat x)
    {
        if (x.IsSpecial)
        {
            return x == NaN ? NaN : _context.ValueOf(0);
        }
        else if (this.IsZero && !x.IsZero)
        {
            return _context.ValueOf(0);
        }
        else if (x.IsZero)
        {
            return this.IsZero ? NaN : (this.IsNegative ? NEGATIVE_INFINITY : POSITIVE_INFINITY);
        }

        var c = Max(_context, x._context);
        return c.ValueOf(value.Divide(x.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>this / x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#divide(BigDecimal, MathContext)
	 */
    public virtual BigFloat Divide(BigDecimal x) => Divide(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this / x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#divide(BigDecimal, MathContext)
	 */
    public virtual BigFloat Divide(int x) => Divide(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this / x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#divide(BigDecimal, MathContext)
	 */
    public virtual BigFloat Divide(long x) => Divide(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this / x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#divide(BigDecimal, MathContext)
	 */
    public virtual BigFloat Divide(double x) => Divide(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is the remainder when dividing <code>this</code> by <code>x</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#remainder(BigDecimal, MathContext)
	 */
    public virtual BigFloat Remainder(BigFloat x)
    {
        if (x.IsSpecial)
        {
            return x == NaN ? NaN : this;
        }
        else if (this.IsZero && !x.IsZero)
        {
            return _context.ValueOf(0);
        }
        else if (x.IsZero)
        {
            return NaN;
        }

        var c = Max(_context, x._context);
        return c.ValueOf(value.Remainder(x.value));
    }

    /**
	 * Returns the {@link BigFloat} that is the remainder when dividing <code>this</code> by <code>x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#remainder(BigDecimal, MathContext)
	 */
    public virtual BigFloat Remainder(BigDecimal x) => Remainder(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is the remainder when dividing <code>this</code> by <code>x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#remainder(BigDecimal, MathContext)
	 */
    public virtual BigFloat Remainder(int x) => Remainder(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is the remainder when dividing <code>this</code> by <code>x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#remainder(BigDecimal, MathContext)
	 */
    public virtual BigFloat Remainder(long x) => Remainder(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is the remainder when dividing <code>this</code> by <code>x</code>.
	 *
	 * @param x the value to divide with
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#remainder(BigDecimal, MathContext)
	 */
    public virtual BigFloat Remainder(double x) => Remainder(_context.ValueOf(x));

    /**
	 * Returns the {@link BigFloat} that is <code>this</code> to the power of <code>y</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param y the value of the power
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Pow(BigFloat y)
    {
        if (y.IsSpecial)
        {
            if (this.IsZero)
            {
                if (y == POSITIVE_INFINITY)
                {
                    return this;
                }
                else if (y == NEGATIVE_INFINITY)
                {
                    return POSITIVE_INFINITY;
                }
            }
			else
			{
                return y == NEGATIVE_INFINITY ? _context.ZERO : y;
            }
        }
        if (this.IsZero && y.IsNegative) return POSITIVE_INFINITY;

        var c = Max(_context, y._context);
        return c.ValueOf(BigDecimalMath.Pow(this.value, y.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>this</code> to the power of <code>y</code>.
	 *
	 * @param y the value of the power
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Pow(BigDecimal y) => Pow(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is <code>this</code> to the power of <code>y</code>.
	 *
	 * @param y the value of the power
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Pow(int y) => Pow(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is <code>this</code> to the power of <code>y</code>.
	 *
	 * @param y the value of the power
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Pow(long y) => Pow(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is <code>this</code> to the power of <code>y</code>.
	 *
	 * @param y the value of the power
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Pow(double y) => Pow(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is the <code>y</code>th root of <code>this</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param y the value of the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Root(BigFloat y)
    {
        if (y.IsSpecial)
            return y;
        var c = Max(_context, y._context);
        return c.ValueOf(BigDecimalMath.Root(this.value, y.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is the <code>y</code>th root of <code>this</code>.
	 *
	 * @param y the value of the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Root(BigDecimal y) => Root(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is the <code>y</code>th root of <code>this</code>.
	 *
	 * @param y the value of the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Root(int y) => Root(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is the <code>y</code>th root of <code>this</code>.
	 *
	 * @param y the value of the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Root(long y) => Root(_context.ValueOf(y));

    /**
	 * Returns the {@link BigFloat} that is the <code>y</code>th root of <code>this</code>.
	 *
	 * @param y the value of the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#root(BigDecimal, BigDecimal, MathContext)
	 */
    public virtual BigFloat Root(double y) => Root(_context.ValueOf(y));

    public override int GetHashCode() => value.StripTrailingZeros().GetHashCode();

    public override bool Equals(object? obj) => this == obj || (obj != null && GetType() == obj.GetType() && obj is BigFloat other && value.CompareTo(other.value) == 0);//return Objects.Equals(value, other.value) && Objects.Equals(_context, other._context);

    /**
	 * Returns the Signum function of this {@link BigFloat}.
	 *
	 * @return -1, 0, or 1 as the value of this {@link BigDecimal} is negative, zero, or positive.
	 */
    public virtual int Sign => value.Sign;

    /**
	 * Returns whether this {@link BigFloat} is negative.
	 *
	 * @return <code>true</code> if negative, <code>false</code> if 0 or positive
	 */
    public virtual bool IsNegative => value.Sign < 0;

    /**
	 * Returns whether this {@link BigFloat} is 0.
	 *
	 * @return <code>true</code> if 0, <code>false</code> if negative or positive
	 */
    public virtual bool IsZero => value.Sign == 0;

    /**
	 * Returns whether this {@link BigFloat} is positive.
	 *
	 * @return <code>true</code> if positive, <code>false</code> if 0 or negative
	 */
    public virtual bool IsPositive => value.Sign > 0;

    int IComparable<BigFloat>.CompareTo(BigFloat? other) => CompareTo(other);

    public virtual int CompareTo(BigFloat? other) => (other?.IsSpecial) == true ? -((IComparable<BigFloat>)other).CompareTo(this) : value.CompareTo(other.value);

    /**
	 * Returns whether <code>this</code> value is mathematically equal to the <code>other</code> value.
	 *
	 * @param other the other {@link BigFloat} to compare with
	 *
	 * @return <code>true</code> if both values are mathematically equal (equivalent to <code>this.CompareTo(other) == 0</code>
	 *
	 * @see #compareTo(BigFloat)
	 */
    public virtual bool IsEqual(BigFloat other) => this != NaN && other != NaN && CompareTo(other) == 0;

    /**
	 * Returns whether <code>this</code> value is mathematically less than to the <code>other</code> value.
	 *
	 * @param other the other {@link BigFloat} to compare with
	 *
	 * @return <code>true</code> <code>this</code> value is mathematically less than to the <code>other</code> value (equivalent to <code>this.CompareTo(other) &lt; 0</code>
	 *
	 * @see #compareTo(BigFloat)
	 */
    public virtual bool IsLessThan(BigFloat other) => this != NaN && other != NaN && CompareTo(other) < 0;

    /**
	 * Returns whether <code>this</code> value is mathematically greater than to the <code>other</code> value.
	 *
	 * @param other the other {@link BigFloat} to compare with
	 *
	 * @return <code>true</code> <code>this</code> value is mathematically greater than to the <code>other</code> value (equivalent to <code>this.CompareTo(other) &gt; 0</code>
	 *
	 * @see #compareTo(BigFloat)
	 */
    public virtual bool IsGreaterThan(BigFloat other) => this != NaN && other != NaN && CompareTo(other) > 0;

    /**
	 * Returns whether <code>this</code> value is mathematically less than or equal to the <code>other</code> value.
	 *
	 * @param other the other {@link BigFloat} to compare with
	 *
	 * @return <code>true</code> <code>this</code> value is mathematically less than or equal to the <code>other</code> value (equivalent to <code>this.CompareTo(other) &lt;= 0</code>
	 *
	 * @see #compareTo(BigFloat)
	 * @see #isLessThan(BigFloat)
	 * @see #isEqual(BigFloat)
	 */
    public virtual bool IsLessThanOrEqual(BigFloat other) => this != NaN && other != NaN && CompareTo(other) <= 0;

    /**
	 * Returns whether <code>this</code> value is mathematically greater than or equal to the <code>other</code> value.
	 *
	 * @param other the other {@link BigFloat} to compare with
	 *
	 * @return <code>true</code> <code>this</code> value is mathematically greater than or equal to the <code>other</code> value (equivalent to <code>this.CompareTo(other) &gt;= 0</code>
	 *
	 * @see #compareTo(BigFloat)
	 * @see #isGreaterThan(BigFloat)
	 * @see #isEqual(BigFloat)
	 */
    public virtual bool IsGreaterThanOrEqual(BigFloat other) => this != NaN && other != NaN && CompareTo(other) >= 0;

    /**
	 * Returns whether <code>this</code> value can be represented as <code>int</code>.
	 *
	 * @return <code>true</code> if the value can be represented as <code>int</code> value
	 *
	 * @see BigDecimalMath#isIntValue(BigDecimal)
	 */
    public virtual bool IsIntValue => BigDecimalMath.IsIntValue(value);

    /**
	 * Returns whether <code>this</code> specified {@link BigDecimal} value can be represented as <code>double</code>.
	 *
	 * @return <code>true</code> if the value can be represented as <code>double</code> value
	 *
	 * @see BigDecimalMath#isDoubleValue(BigDecimal)
	 */
    public virtual bool IsDoubleValue => BigDecimalMath.IsDoubleValue(value);

    /**
	 * Returns the mantissa of <code>this</code> value written as <em>mantissa * 10<sup>exponent</sup></em>.
	 *
	 * <p>The mantissa is defined as having exactly 1 digit before the decimal point.</p>
	 *
	 * @return the mantissa
	 *
	 * @see #getExponent()
	 * @see BigDecimalMath#mantissa(BigDecimal)
	 */
    public virtual BigFloat Mantissa => _context.ValueOf(BigDecimalMath.Mantissa(value));

    /**
	 * Returns the exponent of <code>this</code> value written as <em>mantissa * 10<sup>exponent</sup></em>.
	 *
	 * <p>The mantissa is defined as having exactly 1 digit before the decimal point.</p>
	 *
	 * @return the exponent
	 *
	 * @see #getMantissa()
	 * @see BigDecimalMath#exponent(BigDecimal)
	 */
    public virtual BigFloat Exponent => _context.ValueOf(BigDecimalMath.Exponent(value));

    /**
	 * Returns the integral part of <code>this</code> value (left of the decimal point).
	 *
	 * @return the integral part
	 *
	 * @see #getFractionalPart()
	 * @see BigDecimalMath#fractionalPart(BigDecimal)
	 */
    public virtual BigFloat IntegralPart => _context.ValueOf(BigDecimalMath.IntegralPart(value));

    /**
	 * Returns the fractional part of <code>this</code> value (right of the decimal point).
	 *
	 * @return the fractional part
	 *
	 * @see #getIntegralPart()
	 * @see BigDecimalMath#fractionalPart(BigDecimal)
	 */
    public virtual BigFloat FractionalPart => _context.ValueOf(BigDecimalMath.FractionalPart(value));

    /**
	 * Returns the {@link Context} of <code>this</code> value.
	 *
	 * @return the {@link Context}
	 */
    public virtual BigFloatContext Context => _context;

    /**
	 * Returns <code>this</code> value as a {@link BigDecimal} value.
	 *
	 * @return the {@link BigDecimal} value
	 */
    public virtual BigDecimal ToBigDecimal() => value;

    /**
	 * Returns <code>this</code> value as a <code>double</code> value.
	 *
	 * @return the <code>double</code> value
	 *
	 * @see BigDecimal#doubleValue()
	 */
    public virtual double ToDouble() => value.ToDouble();

    /**
	 * Returns <code>this</code> value as a <code>long</code> value.
	 *
	 * @return the <code>long</code> value
	 *
	 * @see BigDecimal#longValue()
	 */
    public virtual long ToLong() => value.ToInt64();

    /**
	 * Returns <code>this</code> value as a <code>int</code> value.
	 *
	 * @return the <code>int</code> value
	 *
	 * @see BigDecimal#intValue()
	 */
    public virtual int ToInt() => value.ToInt32();

    public override string ToString() => value.ToString();

    public virtual bool IsSpecial => false;

    /**
	 * return special type of a value
	 * @return {@link SpecialBigFloat.Type}
	 */
    public virtual SpecialBigFloat.Type SpecialType => SpecialBigFloat.Type.NORMAL;

    public virtual bool IsNaN => this == NaN;

    public virtual bool IsInfinity => this == POSITIVE_INFINITY || this == NEGATIVE_INFINITY;

    /**
	 * this class handle unrepresentable value in floating-point arithmetic
	 *
	 * @author Wireless4024
	 */
    public sealed class SpecialBigFloat(SpecialBigFloat.Type type)
        : BigFloat(BigDecimal.Zero, DUMMY_CONTEXT)
    {
        private static readonly BigFloatContext DUMMY_CONTEXT = BigFloat.CreateContext(MathContext.Decimal32);

        private readonly Type _type = type;

        public override bool IsSpecial => true;

        public override Type SpecialType => _type;

        public override BigFloat Add(BigFloat x) => !x.IsSpecial
                ? this
                : this == POSITIVE_INFINITY && x == POSITIVE_INFINITY
                    ? POSITIVE_INFINITY
                    : this == NEGATIVE_INFINITY && x == NEGATIVE_INFINITY ? NEGATIVE_INFINITY : NaN;

        public override BigFloat Subtract(BigFloat x) => !x.IsSpecial
                ? this
                : this == POSITIVE_INFINITY && x == NEGATIVE_INFINITY
                    ? POSITIVE_INFINITY
                    : this == NEGATIVE_INFINITY && x == POSITIVE_INFINITY ? NEGATIVE_INFINITY : NaN;

        public override BigFloat Subtract(BigDecimal x) => this;

        public override BigFloat Multiply(BigFloat x) => x.IsZero || x == NaN ? NaN : x.IsNegative ? Negate(this) : this;

        public override BigFloat Divide(BigFloat x) => x == NaN || (this.IsInfinity && x.IsInfinity) ? NaN : x.IsNegative ? Negate(this) : this;

        public override BigFloat Remainder(BigFloat x) => NaN;

        public override BigFloat Pow(BigFloat y) => y.IsZero
                ? y._context.ONE
                : y == NaN
                    ? NaN
                    : this.IsInfinity && y.IsNegative ? y._context.ZERO : this == NEGATIVE_INFINITY && y.IsPositive ? POSITIVE_INFINITY : this;

        public override BigFloat Root(BigFloat y) => this;

        public override int GetHashCode() => _type.GetHashCode();

        public override bool Equals(object? obj) => this == obj || (obj is BigFloat @float && @float.IsSpecial && ((SpecialBigFloat)obj).SpecialType == this._type);

        public override int Sign => _type == Type.POSITIVE_INFINITY ? 1 : -1;

        public override bool IsNegative => Sign < 0;

        public override bool IsZero => false;

        public override bool IsPositive => Sign > 0;

        public override int CompareTo(BigFloat? other) => Type.Compare(_type, other?.SpecialType ?? Type.NORMAL);

        public override bool IsIntValue => false;

        public override bool IsDoubleValue => false;

        public override BigFloat Mantissa => this;

        public override BigFloat Exponent => this;

        public override BigFloat IntegralPart => this;

        public override BigFloat FractionalPart => this;

        public override BigFloatContext Context => throw new NotSupportedException(_type + " has no context");

        public override BigDecimal ToBigDecimal() => throw new NotSupportedException(_type + " has no corresponding BigDecimal representation");

        public override double ToDouble() => _type.ToDouble();

        public override long ToLong() => (long)ToDouble();

        public override int ToInt() => (int)ToDouble();

        public override string ToString() => _type.ToString();

        //optional static
        public sealed class Type
        {
            public static readonly Type NaN = new(double.NaN);
            public static readonly Type POSITIVE_INFINITY = new(double.PositiveInfinity);
            public static readonly Type NORMAL = new(0);
            public static readonly Type NEGATIVE_INFINITY = new(double.NegativeInfinity);

            private readonly double _value;
            private Type(double value) => _value = value;

            public static int Compare(Type a, Type b) =>
                //we can use double to compare
                //if (a == NaN && b == NaN)
                //	return 0;//cuz NaN equals nothing even itself
                a.ToDouble().CompareTo(b.ToDouble());

            /**
			 * convert type to double
			 * @return double value that equivalent to {@link Type}
			 */
            public double ToDouble() => _value;
            public override string ToString() => _value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /**
	 * Manages the {@link MathContext} and provides factory methods for {@link BigFloat} values.
	 */
    public sealed class BigFloatContext
    {
		public static readonly BigFloatContext DEFAULT = new(MathContext.Unlimited);

        //private static long serialVersionUID = -5787473786808803161L;
        public readonly BigFloat NEGATIVE_ONE;
        public readonly BigFloat ZERO;
        public readonly BigFloat ONE;

        public readonly MathContext mathContext;

        public BigFloatContext(MathContext mathContext)
        {
            this.mathContext = mathContext;
            NEGATIVE_ONE = this.ValueOf(-1);
            ZERO = this.ValueOf(0);
            ONE = this.ValueOf(1);
        }

        /**
		 * Returns the {@link MathContext} of this context.
		 *
		 * @return the {@link MathContext}
		 */
        public MathContext MathContext => mathContext;

        /**
		 * Returns the precision of this context.
		 * <p>
		 * This is equivalent to calling <code>getMathContext().Precision()</code>.
		 *
		 * @return the precision
		 */
        public int Precision => mathContext.Precision;

        /**
		 * Returns the {@link RoundingMode} of this context.
		 * <p>
		 * This is equivalent to calling <code>getMathContext().RoundingMode()</code>.
		 *
		 * @return the {@link RoundingMode}
		 */
        public RoundingMode GetRoundingMode() => mathContext.RoundingMode;

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source {@link BigFloat} value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(BigFloat value) => value.IsSpecial ? value : new BigFloat(value.value.Round(mathContext), this);//they are final

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source {@link BigDecimal} value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(BigDecimal value) => new(value.Round(mathContext), this);

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source int value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(int value) => new(new BigDecimal(value, mathContext), this);

        /**
		 * parse unsigned value with this logic <pre><code>value &amp; 4294967295</code></pre>
		 * @param value an int value
		 * @param unsigned if true value will parse as unsigned integer
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(int value, bool unsigned) => !unsigned
                ? new BigFloat(new BigDecimal(value, mathContext), this)
                : value > -1
                    ? ValueOf(value, false)
                    : new BigFloat(new BigDecimal(int.MaxValue)
                        .Add(new BigDecimal(value & int.MaxValue))
                        .Add(BigDecimal.One), this);

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source long value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(long value) => new (new BigDecimal(value, mathContext), this);

        /**
		 * parse unsigned value with this logic <pre><code>value &amp; 18446744073709551615</code></pre>
		 * @param value an int value
		 * @param unsigned if true value will parse as unsigned integer
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(long value, bool unsigned) => !unsigned
                ? new (new BigDecimal(value, mathContext), this)
                : value > -1
                    ? ValueOf(value, false)
                    : new (new BigDecimal(long.MaxValue)
                        .Add(new BigDecimal(value & long.MaxValue))
                        .Add(BigDecimal.One), this);

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source double value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 */
        public BigFloat ValueOf(double value) => double.IsInfinity(value)
                ? value == double.PositiveInfinity ? POSITIVE_INFINITY : NEGATIVE_INFINITY
                : double.IsNaN(value)
                ? NaN
                : new (new BigDecimal(value.ToString(System.Globalization.CultureInfo.InvariantCulture), mathContext), this);

        /**
		 * Creates a {@link BigFloat} value with this context.
		 *
		 * @param value the source string value
		 *
		 * @return the {@link BigFloat} value with this context (rounded to the precision of this context)
		 *
		 * @throws NumberFormatException if the value is not a valid number.
		 */
        public BigFloat ValueOf(string value) => new BigFloat(new BigDecimal(value, mathContext), this);

        /**
		 * Returns the constant pi with this context.
		 *
		 * @return pi with this context (rounded to the precision of this context)
		 *
		 * @see BigDecimalMath#pi(MathContext)
		 */
        public BigFloat Pi() => ValueOf(BigDecimalMath.Pi(mathContext));

        /**
		 * Returns the constant e with this context.
		 *
		 * @return e with this context (rounded to the precision of this context)
		 *
		 * @see BigDecimalMath#e(MathContext)
		 */
        public BigFloat E() => ValueOf(BigDecimalMath.E(mathContext));

        /**
		 * Returns the factorial of n with this context.
		 *
		 * @param n the value to calculate
		 *
		 * @return the factorial of n with this context (rounded to the precision of this context)
		 *
		 * @see BigDecimalMath#factorial(int)
		 */
        public BigFloat Factorial(int n) => ValueOf(BigDecimalMath.Factorial(n));

        public override int GetHashCode() => mathContext.GetHashCode();

        public override bool Equals(object? obj) 
			=> this == obj || (obj != null && (GetType() == obj.GetType() && obj is BigFloatContext other && mathContext.Equals(other.mathContext)));

        public override string ToString() => mathContext.ToString();

    }
    /**
	 * Returns the {@link BigFloat} that is <code>- this</code>.
	 *
	 * @param x the value to negate
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#negate(MathContext)
	 */
    public static BigFloat Negate(BigFloat x) => x.IsSpecial
            ? x.IsInfinity ? x == POSITIVE_INFINITY ? NEGATIVE_INFINITY : POSITIVE_INFINITY : NaN
            : x._context.ValueOf(x.value.Negate());

    /**
	 * Returns the {@link BigFloat} that is the <code>abs(this)</code> (absolute value).
	 *
	 * @param x the value to make absolute
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimal#abs(MathContext)
	 */
    public static BigFloat Abs(BigFloat x) => x.IsSpecial ? x.IsInfinity ? POSITIVE_INFINITY : NaN : x._context.ValueOf(x.value.Abs());

    /**
	 * Returns the the maximum of two {@link BigFloat} values.
	 *
	 * @param value1 the first {@link BigFloat} value to compare
	 * @param value2 the second {@link BigFloat} value to compare
	 *
	 * @return the maximum {@link BigFloat} value
	 */
    public static BigFloat Max(BigFloat value1, BigFloat value2) => ((IComparable<BigFloat>)value1).CompareTo(value2) >= 0 ? value1 : value2;

    /**
	 * Returns the the maximum of n {@link BigFloat} values.
	 *
	 * @param value1 the first {@link BigFloat} value to compare
	 * @param values the other {@link BigFloat}s value to compare
	 *
	 * @return the maximum {@link BigFloat} value
	 */
    public static BigFloat Max(BigFloat value1, params BigFloat[] values)
    {
        var result = value1;
        foreach (var other in values)
        {
            result = Max(result, other);
        }

        return result;
    }

    /**
	 * Returns the the minimum of two {@link BigFloat} values.
	 *
	 * @param value1 the first {@link BigFloat} value to compare
	 * @param value2 the second {@link BigFloat} value to compare
	 *
	 * @return the minimum {@link BigFloat} value
	 */
    public static BigFloat Min(BigFloat value1, BigFloat value2) => ((IComparable<BigFloat>)value1).CompareTo(value2) < 0 ? value1 : value2;

    /**
	 * Returns the the minimum of n {@link BigFloat} values.
	 *
	 * @param value1 the first {@link BigFloat} value to compare
	 * @param values the other {@link BigFloat}s value to compare
	 *
	 * @return the minimum {@link BigFloat} value
	 */
    public static BigFloat Min(BigFloat value1, params BigFloat[] values)
    {
        var result = value1;
        foreach (BigFloat other in values)
        {
            result = Min(result, other);
        }

        return result;
    }

    private static BigFloat LogSpecial(BigFloat val) => val.IsNaN || val.IsNegative ? NaN : val == POSITIVE_INFINITY ? POSITIVE_INFINITY : val.IsZero ? NEGATIVE_INFINITY : NaN;

    /**
	 * Returns the {@link BigFloat} that is <code>log(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#log(BigDecimal, MathContext)
	 */
    public static BigFloat Log(BigFloat x)
    {
        var t = LogSpecial(x);
        return t ?? x._context.ValueOf(BigDecimalMath.Log(x.value, x._context.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>log2(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#log2(BigDecimal, MathContext)
	 */
    public static BigFloat Log2(BigFloat x)
    {
        var t = LogSpecial(x);
        return t ?? x._context.ValueOf(BigDecimalMath.Log2(x.value, x._context.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>log10(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#log10(BigDecimal, MathContext)
	 */
    public static BigFloat Log10(BigFloat x)
    {
        var t = LogSpecial(x);
        return t ?? x._context.ValueOf(BigDecimalMath.Log10(x.value, x._context.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>exp(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#exp(BigDecimal, MathContext)
	 */
    public static BigFloat Exp(BigFloat x) => x.IsSpecial
            ? x != NEGATIVE_INFINITY ? x : x._context.ZERO
            : x._context.ValueOf(BigDecimalMath.Exp(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>sqrt(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#sqrt(BigDecimal, MathContext)
	 */
    public static BigFloat Sqrt(BigFloat x) => x.IsNaN || x.IsNegative
            ? NaN
            : x.IsZero || x.IsInfinity ? x : x._context.ValueOf(BigDecimalMath.Sqrt(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>pow(x, y)</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the {@link BigFloat} value to take to the power
	 * @param y the {@link BigFloat} value to serve as exponent
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public static BigFloat Pow(BigFloat x, BigFloat y)
    {
        var c = Max(x._context, y._context);
        return c.ValueOf(BigDecimalMath.Pow(x.value, y.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>root(x, y)</code>.
	 *
	 * <p>If the two values do not have the same {@link Context}, the result will contain the {@link Context} with the larger precision.</p>
	 *
	 * @param x the {@link BigFloat} value to calculate the n'th root
	 * @param y the {@link BigFloat} defining the root
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#pow(BigDecimal, BigDecimal, MathContext)
	 */
    public static BigFloat Root(BigFloat x, BigFloat y)
    {
        var c = Max(x._context, y._context);
        return c.ValueOf(BigDecimalMath.Root(x.value, y.value, c.mathContext));
    }

    /**
	 * Returns the {@link BigFloat} that is <code>sin(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#sin(BigDecimal, MathContext)
	 */
    public static BigFloat Sin(BigFloat x) => x.IsSpecial ? NaN : x.IsZero ? x : x._context.ValueOf(BigDecimalMath.Sin(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>cos(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#cos(BigDecimal, MathContext)
	 */
    public static BigFloat Cos(BigFloat x) => x.IsSpecial ? NaN : x._context.ValueOf(BigDecimalMath.Cos(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>tan(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#tan(BigDecimal, MathContext)
	 */
    public static BigFloat Tan(BigFloat x) => x.IsSpecial ? NaN : x.IsZero ? x : x._context.ValueOf(BigDecimalMath.Tan(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>cot(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#cot(BigDecimal, MathContext)
	 */
    public static BigFloat Cot(BigFloat x) => x.IsSpecial ? x : x.IsZero ? POSITIVE_INFINITY : x._context.ValueOf(BigDecimalMath.Cot(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>asin(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#asin(BigDecimal, MathContext)
	 */
    public static BigFloat Asin(BigFloat x) => x.IsZero
            ? x
            : x.IsNaN || (!IsRangeAbs1(x)) ? NaN :
                x._context.ValueOf(BigDecimalMath.Asin(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>acos(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#acos(BigDecimal, MathContext)
	 */
    public static BigFloat Acos(BigFloat x) => x.IsNaN || (!IsRangeAbs1(x)) ? NaN :
                x._context.ValueOf(BigDecimalMath.Acos(x.value, x._context.mathContext));

    /**
	 * @param x a bigfloat
	 * @return if abs(x) <= 1
	 */
    private static bool IsRangeAbs1(BigFloat x) => IsBetween(x._context.NEGATIVE_ONE, x._context.ONE, x);

    /**
	 * Returns the {@link BigFloat} that is <code>atan(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#atan(BigDecimal, MathContext)
	 */
    public static BigFloat Atan(BigFloat x) => x.IsSpecial || x.IsZero ? x : x._context.ValueOf(BigDecimalMath.Atan(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>acot(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#acot(BigDecimal, MathContext)
	 */
    public static BigFloat Acot(BigFloat x) => x.IsSpecial ? x : x._context.ValueOf(BigDecimalMath.Acot(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>sinh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#sinh(BigDecimal, MathContext)
	 */
    public static BigFloat Sinh(BigFloat x) => x.IsSpecial || x.IsZero ? x : x._context.ValueOf(BigDecimalMath.Sinh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>cosh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#cosh(BigDecimal, MathContext)
	 */
    public static BigFloat Cosh(BigFloat x) => x.IsNaN
            ? NaN
            : x.IsInfinity
            ? POSITIVE_INFINITY
            : x.IsZero ? x._context.ONE : x._context.ValueOf(BigDecimalMath.Cosh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>tanh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#tanh(BigDecimal, MathContext)
	 */
    public static BigFloat Tanh(BigFloat x) => x.IsNaN || x.IsZero
            ? x
            : x.IsInfinity
            ? x == POSITIVE_INFINITY ? x._context.ONE : x._context.NEGATIVE_ONE
            : x._context.ValueOf(BigDecimalMath.Tanh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>coth(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#coth(BigDecimal, MathContext)
	 */
    public static BigFloat Coth(BigFloat x) => x.IsSpecial ? x : x._context.ValueOf(BigDecimalMath.Coth(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>asinh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#asinh(BigDecimal, MathContext)
	 */
    public static BigFloat Asinh(BigFloat x) => x.IsSpecial ? x : x._context.ValueOf(BigDecimalMath.Asinh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>acosh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#acosh(BigDecimal, MathContext)
	 */
    public static BigFloat Acosh(BigFloat x) => x._context.ValueOf(BigDecimalMath.Acosh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>atanh(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#atanh(BigDecimal, MathContext)
	 */
    public static BigFloat Atanh(BigFloat x) => x.IsSpecial ? x : x._context.ValueOf(BigDecimalMath.Atanh(x.value, x._context.mathContext));

    /**
	 * Returns the {@link BigFloat} that is <code>acoth(x)</code>.
	 *
	 * @param x the value
	 *
	 * @return the resulting {@link BigFloat}
	 *
	 * @see BigDecimalMath#acoth(BigDecimal, MathContext)
	 */
    public static BigFloat Acoth(BigFloat x) => x.IsSpecial ? x : x._context.ValueOf(BigDecimalMath.Acoth(x.value, x._context.mathContext));

    public static bool IsBetween(BigFloat min, BigFloat max, BigFloat value) => ((IComparable<BigFloat>)value).CompareTo(min) >= 0 && ((IComparable<BigFloat>)value).CompareTo(max) <= 0;

    private static BigFloatContext Max(BigFloatContext left, BigFloatContext right) => left.mathContext.Precision > right.mathContext.Precision ? left : right;
    
	public static BigFloat operator +(BigFloat big, BigFloat other) => big.Add(other);
    public static BigFloat operator -(BigFloat big, BigFloat other) => big.Subtract(other);
    public static BigFloat operator *(BigFloat big, BigFloat other) => big.Multiply(other);
    public static BigFloat operator /(BigFloat big, BigFloat other) => big.Divide(other);

    public static BigFloat operator +(BigFloat big, int other) => big.Add(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator -(BigFloat big, int other) => big.Subtract(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator *(BigFloat big, int other) => big.Multiply(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator /(BigFloat big, int other) => big.Divide(new BigFloat(new BigDecimal(other), big._context));

    public static BigFloat operator +(BigFloat big, long other) => big.Add(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator -(BigFloat big, long other) => big.Subtract(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator *(BigFloat big, long other) => big.Multiply(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator /(BigFloat big, long other) => big.Divide(new BigFloat(new BigDecimal(other), big._context));

    public static BigFloat operator +(BigFloat big, float other) => big.Add(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator -(BigFloat big, float other) => big.Subtract(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator *(BigFloat big, float other) => big.Multiply(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator /(BigFloat big, float other) => big.Divide(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator +(BigFloat big, double other) => big.Add(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator -(BigFloat big, double other) => big.Subtract(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator *(BigFloat big, double other) => big.Multiply(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator /(BigFloat big, double other) => big.Divide(new BigFloat(new BigDecimal(other), big._context));
    public static BigFloat operator -(BigFloat big) => ZERO - big;


    public static implicit operator double(BigFloat value) => value.ToDouble();
    public static implicit operator int(BigFloat value) => value.ToInt();
    public static implicit operator long(BigFloat value) => value.ToLong();
    public static implicit operator BigDecimal(BigFloat value) => value.ToBigDecimal();
    public static implicit operator BigFloat(long value) => new(value, BigFloatContext.DEFAULT);
    public static implicit operator BigFloat(float value) => new(value, BigFloatContext.DEFAULT);
    public static implicit operator BigFloat(double value) => new(value, BigFloatContext.DEFAULT);
    public static implicit operator BigFloat(decimal value) => new(value, BigFloatContext.DEFAULT);
    public static implicit operator BigFloat(BigDecimal value) => new(value, BigFloatContext.DEFAULT);
}

