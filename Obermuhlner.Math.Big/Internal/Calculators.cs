namespace Obermuhlner.Math.Big.Internal;

/// <summary>Calculates exp using the Maclaurin series.</summary>
internal class ExpCalculator : SeriesCalculator
{
    public static readonly ExpCalculator Instance = new();

    private int _n;
    private BigRational _oneOverFactorialOfN = BigRational.ONE;

    private ExpCalculator()
    {
    }

    protected override BigRational GetCurrentFactor() => _oneOverFactorialOfN;

    protected override void CalculateNextFactor()
    {
        _n++;
        _oneOverFactorialOfN = _oneOverFactorialOfN.Divide(_n);
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerNIterator(x, mathContext);
}

/// <summary>Calculates sinus using the Maclaurin series.</summary>
internal class SinCalculator : SeriesCalculator
{
    public static readonly SinCalculator Instance = new();

    private int _n;
    private bool _negative;
    private BigRational _factorial2nPlus1 = BigRational.ONE;

    private SinCalculator() : base(true)
    {
    }

    protected override BigRational GetCurrentFactor()
    {
        var factor = _factorial2nPlus1.Reciprocal();
        return _negative ? factor.Negate() : factor;
    }

    protected override void CalculateNextFactor()
    {
        _n++;
        _factorial2nPlus1 = _factorial2nPlus1.Multiply(2 * _n);
        _factorial2nPlus1 = _factorial2nPlus1.Multiply(2 * _n + 1);
        _negative = !_negative;
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNPlusOneIterator(x, mathContext);
}

/// <summary>Calculates cosinus using the Maclaurin series.</summary>
internal class CosCalculator : SeriesCalculator
{
    public static readonly CosCalculator Instance = new();

    private int _n;
    private bool _negative;
    private BigRational _factorial2n = BigRational.ONE;

    private CosCalculator() : base(true)
    {
    }

    protected override BigRational GetCurrentFactor()
    {
        BigRational factor = _factorial2n.Reciprocal();
        return _negative ? factor.Negate() : factor;
    }

    protected override void CalculateNextFactor()
    {
        _n++;
        _factorial2n = _factorial2n.Multiply(2 * _n - 1).Multiply(2 * _n);
        _negative = !_negative;
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNIterator(x, mathContext);
}

/// <summary>Calculates arc sinus using the Maclaurin series.</summary>
internal class AsinCalculator : SeriesCalculator
{
    public static readonly AsinCalculator Instance = new();

    private int _n;
    private BigRational _factorial2n = BigRational.ONE;
    private BigRational _factorialN = BigRational.ONE;
    private BigRational _fourPowerN = BigRational.ONE;

    private AsinCalculator()
    {
    }

    protected override BigRational GetCurrentFactor()
        => _factorial2n.Divide(_fourPowerN.Multiply(_factorialN).Multiply(_factorialN).Multiply(2 * _n + 1));

    protected override void CalculateNextFactor()
    {
        _n++;
        _factorial2n = _factorial2n.Multiply(2 * _n - 1).Multiply(2 * _n);
        _factorialN = _factorialN.Multiply(_n);
        _fourPowerN = _fourPowerN.Multiply(4);
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNPlusOneIterator(x, mathContext);
}

/// <summary>Calculates arc tangens hyperbolicus using the Taylor series.</summary>
internal class AtanhCalculator : SeriesCalculator
{
    public static readonly AtanhCalculator Instance = new();

    private int _n;

    private AtanhCalculator() : base(true)
    {
    }

    protected override BigRational GetCurrentFactor() => BigRational.ValueOf(1, 2 * _n + 1);

    protected override void CalculateNextFactor() => _n++;

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNPlusOneIterator(x, mathContext);
}

/// <summary>Calculates sinus hyperbolicus using the Taylor series.</summary>
internal class SinhCalculator : SeriesCalculator
{
    public static readonly SinhCalculator Instance = new();

    private int _n;
    private BigRational _factorial2nPlus1 = BigRational.ONE;

    private SinhCalculator() : base(true)
    {
    }

    protected override BigRational GetCurrentFactor() => _factorial2nPlus1.Reciprocal();

    protected override void CalculateNextFactor()
    {
        _n++;
        _factorial2nPlus1 = _factorial2nPlus1.Multiply(2 * _n);
        _factorial2nPlus1 = _factorial2nPlus1.Multiply(2 * _n + 1);
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNPlusOneIterator(x, mathContext);
}

/// <summary>Calculates cosinus hyperbolicus using the Taylor series.</summary>
internal class CoshCalculator : SeriesCalculator
{
    public static readonly CoshCalculator Instance = new();

    private int _n;
    private BigRational _factorial2n = BigRational.ONE;

    private CoshCalculator() : base(true)
    {
    }

    protected override BigRational GetCurrentFactor() => _factorial2n.Reciprocal();

    protected override void CalculateNextFactor()
    {
        _n++;
        _factorial2n = _factorial2n.Multiply(2 * _n - 1).Multiply(2 * _n);
    }

    protected override IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext)
        => new PowerTwoNIterator(x, mathContext);
}
