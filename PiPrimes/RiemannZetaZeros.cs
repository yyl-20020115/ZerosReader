using Obermuhlner.Math.Big;
using System.Collections.Concurrent;

namespace PiPrimes;

public static class RiemannZetaZeros
{
    static readonly BigComplex Pi = new(BigDecimal.Pi);
    static readonly BigComplex NearOne = new(0.99999999999980993);

    // 在 0 到 T 之间以固定步长扫描，并使用二分法精化零点。
    public static IList<BigDecimal> FindRoots(
        int terms = 10000, double start = 0.0,
        double end = 50, double eps = 1e-14,
        int threads = -1,
        MathContext? mathContext = null)
    {
        mathContext ??= MathContext.Default;
        ConcurrentBag<BigDecimal> roots = [];
        threads = threads <= 0 ? Environment.ProcessorCount : threads == 0 ? 1 : threads;

        var segments = new List<(BigDecimal start, BigDecimal end)>();
        var full = end - start;
        var seg = full / threads;
        var step = seg / terms; // Fixed step size
        for (int i = 0; i < threads; i++)
        {
            var seg_start = start + i * seg;
            var seg_end = (i == threads - 1) ? end : seg_start + seg;
            segments.Add((seg_start, seg_end));
        }

        if (segments.Count == 1)
        {
            Process(segments[0]);
        }
        else
        {
            segments.AsParallel().ForAll(segment =>
                Process(segment)
            );
        }

        return [.. roots];

        void Process((BigDecimal start, BigDecimal end) segment)
        {
            var count = 0;
            var lastT = BigDecimal.Zero;
            var lastZ = BigDecimal.Zero;
            for (BigDecimal thisT = segment.start; thisT <= segment.end; thisT += step)
            {
                var thisZ = HardyZ(terms, thisT, eps, mathContext);
                if (count == 0)
                {
                    //skip the first point
                }
                if (count > 0 && lastT.IsZero)
                {
                    if (roots.IsEmpty || !IsAnyRootNear([.. roots], lastT, eps))
                        roots.Add(lastT);
                }
                else if (lastZ.Sign * thisZ.Sign < 0) //Sign Changed
                {
                    var root = BisectRoot(
                        terms, lastT, thisT, eps, eps / 10.0, mathContext,
                        threads * 100);
                    if (roots.IsEmpty || !IsAnyRootNear([.. roots], root, eps))
                        roots.Add(root);
                }

                lastT = thisT;
                lastZ = thisZ;
                count++;
            }
        }
    }

    static bool IsAnyRootNear(BigDecimal[] roots, BigDecimal candidate, BigDecimal eps)
        => roots.Any(r => (r - candidate).Abs() < eps);

    static BigDecimal BisectRoot(
        int terms,
        BigDecimal left,
        BigDecimal right,
        BigDecimal eps,
        BigDecimal abseps,
        MathContext mathContext,
        int maxIterations)
    {
        var leftValue = HardyZ(terms, left, eps, mathContext);

        for (int i = 0; i < maxIterations; i++)
        {
            var middle = BigDecimal.OneHalf * (left + right);
            var middleValue = HardyZ(terms, middle, eps, mathContext);

            if (middleValue.Abs() < abseps
                || right - left < eps)
                return middle;

            if (leftValue.Sign * middleValue.Sign < 0)
            {
                right = middle;
            }
            else
            {
                (left, leftValue) = (middle, middleValue);
            }
        }

        return BigDecimal.OneHalf * (left + right);
    }

    // 临界线上的 Riemann-Siegel Z 函数。
    static BigDecimal HardyZ(int terms, BigDecimal t, BigDecimal eps, MathContext mathContext)
    {
        var theta = Theta(t, mathContext);
        var zeta = ZetaCriticalLineByEta(terms, t, eps, mathContext);

        return (BigDecimal)((~theta).Exp(mathContext) * zeta);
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
    // 近似计算复数 log(Γ(z))。
    static BigComplex LogGamma(BigComplex z, MathContext mathContext)
    {
        // Lanczos 近似系数
        if ((double)z.Real < 0.5)
            return Pi - (Pi * z).Sin(mathContext).Log(mathContext)
                - LogGamma(BigComplex.One - z, mathContext);

        z -= BigComplex.One;
        var x = NearOne;

        for (int i = 0; i < Coefficients.Length; i++)
            x += Coefficients[i] / (z + i + BigComplex.One);

        var t = z + Coefficients.Length - BigDecimal.OneHalf;
        return BigDecimal.OneHalf
                * BigDecimal._2Pi.Log(mathContext)
                + (z + BigDecimal.OneHalf)
                * t.Log(mathContext)
                - t + x.Log(mathContext)
                ;
    }
    // θ(t) = arg(Γ(1/4 + it/2)) - t/2*(log(π))
    static BigDecimal Theta(BigDecimal t, MathContext mathContext)
    {
        var s = (BigDecimal.OneQuarter, BigDecimal.OneHalf * t);
        var lg = LogGamma(s, mathContext);
        return lg.Imaginary
            - BigDecimal.OneHalf * t * BigDecimal.Pi.Log(mathContext);
    }

    // ζ(1/2 + it)，使用反函数方程和 Dirichlet 求和。
    // 对较小的 t 效果较好。
    static BigComplex ZetaCriticalLineByEta(
        int terms,
        BigDecimal t,
        BigDecimal eps,
        MathContext mathContext)
    {
        BigComplex s = (BigDecimal.OneHalf, t);
        // η(s) = Σ (-1)^(n+1) n^(-s)
        // ζ(s) = η(s)/(1 - 2^(1-s))
        var eta = BigComplex.Zero;
        for (int n = 1; n <= terms; n++)
        {
            var sign = (n & 1) != 0
                ? BigComplex.One
                : BigComplex.MinusOne
                ;
            var npow = ((BigComplex)n).Pow(-s, mathContext);
            eta += npow * sign;
        }
        var denominator =
            BigComplex.One - BigComplex.Two.Pow(
                BigComplex.One - s, mathContext)
            ;
        return denominator.Abs(mathContext) < eps
            ? BigComplex.Zero
            : eta / denominator
            ;
    }
}
