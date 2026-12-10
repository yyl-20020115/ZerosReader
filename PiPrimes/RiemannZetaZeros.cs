using Obermuhlner.Math.Big;

namespace PiPrimes;

public static class RiemannZetaZeros
{
    // 在 0 到 T 之间以固定步长扫描，并使用二分法精化零点。

    public static List<double> FindRoots(double end = 50, double step = 0.005)
    {
        List<double> roots = [0];

        var lastT = 0.0;
        var lastZ = HardyZ(lastT);

        for (var thisT = step; thisT <= end; thisT += step)
        {
            var thisZ = HardyZ(thisT);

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

    static bool IsAnyRootNear(List<double> roots, double candidate, double eps = 1e-8)
    {
        foreach (var root in roots)
        {
            if (Math.Abs(root - candidate) < eps)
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
                left = middle;
                leftValue = middleValue;
            }
        }

        return (left + right) / 2.0;
    }

    // 临界线上的 Riemann-Siegel Z 函数。
    static double HardyZ(double t)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(t);

        var theta = Theta(t);
        var zeta = ZetaCriticalLine(t);

        return (BigComplex.ValueOf(0, theta)
            .Exp(MathContext.Unlimited) * zeta).real;
    }

    // θ(t) = arg Γ(1/4 + it/2) - t/2 log π
    static double Theta(double t)
    {
        var s = BigComplex.ValueOf(0.25, t / 2.0);
        var logGamma = LogGamma(s);
        return logGamma.imaginary - 0.5 * t * Math.Log(Math.PI);
    }

    // ζ(1/2 + it)，使用反函数方程和 Dirichlet 求和。
    // 对较小的 t 效果较好。
    static BigComplex ZetaCriticalLine(double t) => ZetaByEta(t);

    static BigComplex ZetaByEta(double t)
    {
        var s = new BigComplex(0.5, t);

        // η(s) = Σ (-1)^(n+1) n^(-s)
        // ζ(s) = η(s)/(1 - 2^(1-s))

        const int terms = 100000;

        var eta = BigComplex.Zero;

        for (int n = 1; n <= terms; n++)
        {
            var sign = (n & 1) == 1 ? 1.0 : -1.0;
            var npow = BigComplex.ValueOf((double)n).Pow(-s, MathContext.Unlimited);
            eta += BigComplex.ValueOf(sign) * npow;
        }

        var denominator =
            BigComplex.ValueOf(1.0) - BigComplex.ValueOf(2.0).Pow(BigComplex.ValueOf(1.0) - s, MathContext.Unlimited);

        return denominator.Magnitude < 1e-14
            ? BigComplex.Zero
            : eta / denominator
            ;
    }
    static readonly BigComplex Pi = new(Math.PI, 0);
    // 近似计算复数 log Γ。
    static BigComplex LogGamma(BigComplex z)
    {
        // Lanczos 近似系数
        double[] coefficients =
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

        if (z.real < 0.5)
        {
            var reflected = Pi
                - (Pi * z).Sin(MathContext.Unlimited).Log(MathContext.Unlimited)
                - LogGamma(BigComplex.ValueOf(1.0) - z);

            return reflected;
        }

        z -= 1.0;
        var x = new BigComplex(0.99999999999980993);

        for (int i = 0; i < coefficients.Length; i++)
            x +=  BigComplex.ValueOf(coefficients[i]) / (z + i + 1);

        var t = z + coefficients.Length - 0.5;

        return
            new BigComplex(BigDecimal.ValueOf(0.5) * BigDecimal.Pi.Multiply(BigDecimal.ValueOf(2.0)).Log(MathContext.Unlimited), BigDecimal.Zero)
            + (z + 0.5) * t.Log(MathContext.Unlimited)
            - t
            + x.Log(MathContext.Unlimited)
            ;

    }
}
