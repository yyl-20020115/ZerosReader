namespace Obermuhlner.Math.Big.Internal;

/// <summary>
/// Utility class to calculate Taylor series efficiently until the maximum error
/// (as defined by the precision in the MathContext) is reached.
/// Stores the factors of the Taylor series terms so that future calculations are faster.
/// </summary>
internal abstract class SeriesCalculator(bool calculateInPairs)
{
    private readonly bool _calculateInPairs = calculateInPairs;
    private readonly List<BigRational> _factors = [];

    protected SeriesCalculator() : this(false)
    {
    }

    public BigDecimal Calculate(BigDecimal x, MathContext mathContext)
    {
        var acceptableError = BigDecimal.One.MovePointLeft(mathContext.Precision + 1);
        var powerIterator = CreatePowerIterator(x, mathContext);

        var sum = BigDecimal.Zero;
        BigDecimal step;
        int i = 0;
        do
        {
            var factor = GetFactor(i);
            var xToThePower = powerIterator.GetCurrentPower();
            powerIterator.CalculateNextPower();
            step = factor.Numerator.Multiply(xToThePower).Divide(factor.Denominator, mathContext);
            i++;

            if (_calculateInPairs)
            {
                factor = GetFactor(i);
                xToThePower = powerIterator.GetCurrentPower();
                powerIterator.CalculateNextPower();
                var step2 = factor.Numerator.Multiply(xToThePower).Divide(factor.Denominator, mathContext);
                step = step.Add(step2);
                i++;
            }

            sum = sum.Add(step);
        } while (step.Abs().CompareTo(acceptableError) > 0);

        return sum.Round(mathContext);
    }

    protected abstract IPowerIterator CreatePowerIterator(BigDecimal x, MathContext mathContext);

    /// <summary>
    /// Returns the factor of the term with the specified index.
    /// Thread-safe: all mutable state modification is synchronized.
    /// </summary>
    protected BigRational GetFactor(int index)
    {
        lock (_factors)
        {
            while (_factors.Count <= index)
            {
                var factor = GetCurrentFactor();
                AddFactor(factor);
                CalculateNextFactor();
            }
            return _factors[index];
        }
    }

    private void AddFactor(BigRational factor)
    { 
        _factors.Add(factor ?? throw new ArgumentNullException(nameof(factor), "Factor cannot be null"));
    }

    protected abstract BigRational GetCurrentFactor();

    protected abstract void CalculateNextFactor();
}
