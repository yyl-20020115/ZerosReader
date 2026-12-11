using Obermuhlner.Math.Big;

namespace PiPrimes;

public static class RiemannZetaZeros
{
    static readonly BigDecimal LogPi = BigDecimal.Pi.Log(MathContext.Default);
    static readonly BigComplex Pi = new(BigDecimal.Pi, BigDecimal.Zero);
    static readonly BigComplex NearOne = BigComplex.AsReal(0.99999999999980993);

    // 在 0 到 T 之间以固定步长扫描，并使用二分法精化零点。
    public static List<BigDecimal> FindRoots(double end = 50, double step = 0.005, int terms=1000)
    {
        List<BigDecimal> roots = [0];

        var lastT = 0.0;
        var lastZ = HardyZ(lastT, terms);

        for (var thisT = step; thisT <= end; thisT += step)
        {
            var thisZ = HardyZ(thisT, terms);

            if (lastZ == 0.0)
            {
                if (!IsAnyRootNear(roots, lastT))
                    roots.Add(lastT);
            }
            else if (lastZ * thisZ < 0.0) //Sign Changed
            {
                var root = BisectRoot(lastT, thisT);
                if (!IsAnyRootNear(roots, root))
                    roots.Add(root);
            }

            lastT = thisT;
            lastZ = thisZ;
        }

        return roots;
    }

    static bool IsAnyRootNear(List<BigDecimal> roots, BigDecimal candidate, double eps = 1e-8)
    {
        foreach (var root in roots)
        {
            if ((root - candidate).Abs() < eps)
                return true;
        }
        return false;
    }

    static double BisectRoot(
        double left,
        double right,
        double tolerance = 1e-12,
        int maxIterations = 100)
    {
        var leftValue = HardyZ(left);
        var absTolerance = tolerance / 10.0;

        for (int i = 0; i < maxIterations; i++)
        {
            var middle = (left + right) / 2.0;
            var middleValue = HardyZ(middle);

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
    static BigDecimal HardyZ(BigDecimal t,int terms = 10000)
    {
        var theta = Theta(t);
        var zeta = ZetaCriticalLineByEta(t, terms);

        return (BigComplex.AsImaginary(theta)
            .Exp(MathContext.Default) * zeta).Real;
    }
    // θ(t) = arg Γ(1/4 + it/2) - t/2 log π
    static BigDecimal Theta(BigDecimal t)
    {
        var s = BigComplex.Of(BigDecimal.Of(0.25), t / 2.0);
        var logGamma = LogGamma(s);
        return logGamma.Imaginary - 0.5 * t * LogPi;
    }

    // ζ(1/2 + it)，使用反函数方程和 Dirichlet 求和。
    // 对较小的 t 效果较好。
    static BigComplex ZetaCriticalLineByEta(BigDecimal t, int terms = 100000, double eps= 1e-14)
    {
        var s = new BigComplex(BigDecimal.Of(0.5), t);

        // η(s) = Σ (-1)^(n+1) n^(-s)
        // ζ(s) = η(s)/(1 - 2^(1-s))
        var eta = BigComplex.Zero;

        for (int n = 1; n <= terms; n++)
        {
            var sign = (n & 1) == 1 ? 1.0 : -1.0;
            var npow = BigComplex.AsReal(n).Pow(-s, MathContext.Default);
            eta += BigComplex.AsReal(sign) * npow;
        }

        var denominator =
            BigComplex.One - BigComplex.Two.Pow(BigComplex.One - s,
                MathContext.Default);

        return denominator.Magnitude < eps
            ? BigComplex.Zero
            : eta / denominator
            ;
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

    static BigComplex LogGamma(BigComplex z)
    {
        // Lanczos 近似系数
        if (z.Real < 0.5)
        {
            var reflected = Pi
                - (Pi * z).Sin(MathContext.Default).Log(MathContext.Default)
                - LogGamma(BigComplex.One - z);

            return reflected;
        }

        z -= 1.0;
        var x = NearOne;

        for (int i = 0; i < Coefficients.Length; i++)
            x += BigComplex.AsReal(Coefficients[i]) / (z + i + 1);

        var t = z + Coefficients.Length - 0.5;
        return BigComplex.AsReal(0.5 * BigDecimal._2Pi.Log(MathContext.Default))
                + (z + 0.5) * t.Log(MathContext.Default) 
                - t + x.Log(MathContext.Default)
                ;
    }
}
