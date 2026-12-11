using Obermuhlner.Math.Big;
using System.Collections.Concurrent;

namespace PiPrimes;

public static class RiemannZetaZeros
{
    static readonly BigDecimal LogPi = BigDecimal.Pi.Log(MathContext.Default);
    static readonly BigComplex Pi = new(BigDecimal.Pi, BigDecimal.Zero);
    static readonly BigComplex NearOne = BigComplex.AsReal(0.99999999999980993);

    // 在 0 到 T 之间以固定步长扫描，并使用二分法精化零点。
    public static IList<BigDecimal> FindRoots(
        int terms = 1000, double start = 0.0, double end = 50, double step = 0.005, MathContext? mathContext = null)
    {
        mathContext ??= MathContext.Default;
        ConcurrentBag<BigDecimal> roots = [];
        var sc = Environment.ProcessorCount;
        sc = sc == 0 ? 1 : sc;
        sc = 1;
        var segments = new List<(double start, double end)>();
        var full = end - start;
        var seg = full / sc;
        step = step > seg / 2 ? seg / 2 : step;
        for (int i = 0; i < sc; i++)
        {
            var seg_start = start + i * seg;
            var seg_end = (i == sc - 1) ? end : seg_start + seg;
            segments.Add((seg_start, seg_end));
        }
        //segments.AsParallel().ForAll(segment =>
        {
            var lastT = double.NaN;
            var lastZ = double.NaN;
            for (var thisT = segments[0].start; thisT <= segments[0].end; thisT += step)
            {
                var thisZ = HardyZ(terms, thisT, mathContext);
                if (double.IsNaN(lastZ))
                {
                    //skip this iteration
                }
                else if (lastZ == 0.0)
                {
                    if (!roots.IsEmpty && !IsAnyRootNear(roots.ToArray(), lastT))
                        roots.Add(lastT);
                }
                else if (lastZ * thisZ < 0.0) //Sign Changed
                {
                    var root = BisectRoot(terms, lastT, thisT, mathContext);
                    if (!roots.IsEmpty && !IsAnyRootNear(roots.ToArray(), root))
                        roots.Add(root);
                }

                lastT = thisT;
                lastZ = thisZ;
            }
        }
        //);

        return [.. roots];
    }

    static bool IsAnyRootNear(IList<BigDecimal> roots, BigDecimal candidate, double eps = 1e-8)
    {
        foreach (var root in roots)
        {
            if ((root - candidate).Abs() < eps)
                return true;
        }
        return false;
    }

    static double BisectRoot(
        int terms,
        double left,
        double right,
        MathContext mathContext,
        double tolerance = 1e-12,
        int maxIterations = 100)
    {
        var leftValue = HardyZ(terms, left, mathContext);
        var absTolerance = tolerance / 10.0;

        for (int i = 0; i < maxIterations; i++)
        {
            var middle = (left + right) / 2.0;
            var middleValue = HardyZ(terms, middle, mathContext);

            if (Math.Abs(middleValue) < absTolerance
                || right - left < tolerance)
                return middle;

            if (leftValue * middleValue < 0.0)
            {
                right = middle;
            }
            else
            {
                (left, leftValue) = (middle, middleValue);
            }
        }

        return (left + right) / 2.0;
    }

    // 临界线上的 Riemann-Siegel Z 函数。
    static BigDecimal HardyZ(int terms, BigDecimal t, MathContext mathContext)
    {
        var theta = Theta(t, mathContext);
        var zeta = ZetaCriticalLineByEta(terms, t, mathContext);

        return (BigComplex.AsImaginary(theta)
            .Exp(MathContext.Default) * zeta).Real;
    }
    static readonly BigDecimal[] Coefficients =
    [
        676.5203681218851,
        -1259.1392167224028,
        771.3234287776531,
        -176.61502916214059,
        12.507343278686905,
        -0.13857109526572012,
        9.9843695780195716e-6,
        1.5056327351493116e-7
    ];
    // 近似计算复数 log Γ。
    static BigComplex LogGamma(BigComplex z, MathContext mathContext)
    {
        // Lanczos 近似系数
        if (z.Real < 0.5)
        {
            return Pi
                - (Pi * z).Sin(mathContext).Log(mathContext)
                - LogGamma(BigComplex.One - z, mathContext);
        }

        z -= 1.0;
        var x = NearOne;

        for (int i = 0; i < Coefficients.Length; i++)
            x += BigComplex.AsReal(Coefficients[i]) / (z + i + 1);

        var t = z + Coefficients.Length - 0.5;
        return BigComplex.AsReal(0.5 * BigDecimal._2Pi.Log(mathContext))
                + (z + 0.5) * t.Log(mathContext)
                - t + x.Log(mathContext)
                ;
    }
    // θ(t) = arg Γ(1/4 + it/2) - t/2 log π
    static BigDecimal Theta(BigDecimal t, MathContext mathContext)
    {
        var s = BigComplex.Of(BigDecimal.Of(0.25), t / 2.0);
        var logGamma = LogGamma(s, mathContext);
        return logGamma.Imaginary - 0.5 * t * LogPi;
    }

    // ζ(1/2 + it)，使用反函数方程和 Dirichlet 求和。
    // 对较小的 t 效果较好。
    static BigComplex ZetaCriticalLineByEta(
        int terms, BigDecimal t, MathContext mathContext, double eps = 1e-14)
    {
        var s = new BigComplex(0.5, t);
        // η(s) = Σ (-1)^(n+1) n^(-s)
        // ζ(s) = η(s)/(1 - 2^(1-s))
        var eta = BigComplex.Zero;

        for (int n = 1; n <= terms; n++)
        {
            var sign = (n & 1) == 1 ? 1.0 : -1.0;
            var npow = BigComplex.AsReal(n).Pow(-s, mathContext);
            eta += BigComplex.AsReal(sign) * npow;
        }

        var denominator =
            BigComplex.One - BigComplex.Two.Pow(BigComplex.One - s, mathContext);

        return denominator.Abs(mathContext) < eps
            ? BigComplex.Zero
            : eta / denominator
            ;
    }
}
