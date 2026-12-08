namespace Obermuhlner.Math.Big.Internal;

/// <summary>PowerIterator to calculate x^n.</summary>
internal class PowerNIterator(BigDecimal x, MathContext mathContext) : IPowerIterator
{
    private readonly BigDecimal _x = x;
    private readonly MathContext _mathContext = mathContext;
    private BigDecimal _powerOfX = BigDecimal.One;

    public BigDecimal GetCurrentPower() => _powerOfX;

    public void CalculateNextPower() => _powerOfX = _powerOfX.Multiply(_x, _mathContext);
}

/// <summary>PowerIterator to calculate x^(2n).</summary>
internal class PowerTwoNIterator(BigDecimal x, MathContext mathContext) : IPowerIterator
{
    private readonly MathContext _mathContext = mathContext;
    private readonly BigDecimal _xPowerTwo = x.Multiply(x, mathContext);
    private BigDecimal _powerOfX = BigDecimal.One;

    public BigDecimal GetCurrentPower() => _powerOfX;

    public void CalculateNextPower() => _powerOfX = _powerOfX.Multiply(_xPowerTwo, _mathContext);
}

/// <summary>PowerIterator to calculate x^(2n-1).</summary>
internal class PowerTwoNMinusOneIterator(BigDecimal x, MathContext mathContext) : IPowerIterator
{
    private readonly MathContext _mathContext = mathContext;
    private readonly BigDecimal _xPowerTwo = x.Multiply(x, mathContext);
    private BigDecimal _powerOfX = BigDecimalMath.Reciprocal(x, mathContext);

    public BigDecimal GetCurrentPower() => _powerOfX;

    public void CalculateNextPower() => _powerOfX = _powerOfX.Multiply(_xPowerTwo, _mathContext);
}

/// <summary>PowerIterator to calculate x^(2n+1).</summary>
internal class PowerTwoNPlusOneIterator(BigDecimal x, MathContext mathContext) : IPowerIterator
{
    private readonly MathContext _mathContext = mathContext;
    private readonly BigDecimal _xPowerTwo = x.Multiply(x, mathContext);
    private BigDecimal _powerOfX = x;

    public BigDecimal GetCurrentPower() => _powerOfX;

    public void CalculateNextPower() => _powerOfX = _powerOfX.Multiply(_xPowerTwo, _mathContext);
}
