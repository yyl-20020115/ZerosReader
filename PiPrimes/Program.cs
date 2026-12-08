using Obermuhlner.Math.Big;
using System.Globalization;
using System.Text.RegularExpressions;
namespace PiPrimes;

internal partial class Program
{
    static List<double> LoadKs(string filePath, List<double> ks)
    {
        // Captures k in z(m) = (0.5+kj), z(m) = (0.5-kj),
        // or z(m) = (0.5+14.134j).
        var pattern = new Regex(
            @"^\s*z\s*\(\s*\w+\s*\)\s*=\s*\(\s*0\.5\s*" +
            @"([+-]?\s*(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)\s*j\s*\)\s*$",
            RegexOptions.IgnoreCase);

        foreach (var line in File.ReadLines(filePath))
        {
            var match = pattern.Match(line);

            if (!match.Success)
            {
                if (line.TrimStart().StartsWith("z(", StringComparison.OrdinalIgnoreCase))
                    throw new FormatException($"Invalid format: {line}");

                continue;
            }

            // Remove whitespace before parsing.
            var kText = Regex.Replace(match.Groups[1].Value, @"\s+", "");

            if (!double.TryParse(
                    kText,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double k))
            {
                throw new FormatException($"Invalid k value in line: {line}");
            }

            ks.Add(k);
        }
        return ks;
    }
    static List<double> LoadRHZKs(string filePath, List<double> ks)
    {
        var pattern = new Regex("^\\s*m\\s*=\\s*(\\d+)\\s*,\\s*k\\s*=\\s*([+-]?\\d+(?:\\.\\d+)?)\\s*$", RegexOptions.IgnoreCase);

        foreach (var line in File.ReadLines(filePath))
        {
            var match = pattern.Match(line);

            if (!match.Success)
            {
                if (line.TrimStart().StartsWith("z(", StringComparison.OrdinalIgnoreCase))
                    throw new FormatException($"Invalid format: {line}");

                continue;
            }

            // Remove whitespace before parsing.
            var kText = Regex.Replace(match.Groups[2].Value, @"\s+", "");

            if (!double.TryParse(
                    kText,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double k))
            {
                throw new FormatException($"Invalid k value in line: {line}");
            }

            ks.Add(k);
        }
        return ks;
    }

    //计算圆周率的沃里斯乘积算法
    //分子和分母分别计算
    //最后彼此相除
    //可以得到极高精度的计算结果
    //Pi/2 = Sum(n!/(2n+1)!!,n>=0)
    //Pi/2 = 0!/1! + 1!/3! + 2!/5!+...
    static double GetInversePi(long n, int scale = 256)
    {
        var upper = new BigDecimal(n, scale);
        var lower = new BigDecimal((n << 1) + 1, scale);
        upper += lower;
        for (--n; n >= 1; --n)
        {
            upper *= n;
            upper += (lower *= ((n << 1) + 1));
        }
        upper *= 2;
        lower = lower.Divide(upper, scale);
        return double.TryParse(lower.ToString(), out var v) ? v : double.NaN;
    }
    static double GetPi(long n, int scale = 256)
    {
        var upper = new BigDecimal(n);
        var lower = new BigDecimal((n << 1) + 1);
        upper += lower;
        for (--n; n >= 1; --n)
        {
            upper *= n;
            upper += (lower *= ((n << 1) + 1));
        }
        upper *= 2;

        upper = upper.Divide(lower, scale);

        return double.TryParse(upper.ToString(), out var v) ? v : Math.PI;
    }
    static void Main(string[] args)
    {
        for (var m = 1L; m <= 100; m++)
        {
            var p = GetPi(m, 256);
            Console.WriteLine($"m={m},Pi={p}");
        }
        var RiemannZetaZeros = LoadRHZKs("rhz.txt", [0]);
        using var writer = new StreamWriter("rhzcmp.txt", false);
        //真值平方根大，计算出来的小
        //真值的1/Pi小，计算出来的大
        double sqrt2 = Math.Sqrt(2.0);
        for (var m = 1L; m <= RiemannZetaZeros.Count - 1; m++)
        {
            var zero = RiemannZetaZeros[(int)m];
            //var sqrt_z = (1.0 / 2.0 + Math.Pow(zero, 2.0 / (sqrt2 + Math.PI)));
            //var sqrt_k = Math.PI / 4.0 - 0.5 + 0.5 * Math.Pow(m, 1.0 / (3.0 * 3.0 * 2.0)) * (1.0 / Math.PI + 2.0 * Math.E - Math.Log(m) + Math.E * Math.Pow(2.0 * m + 1.0, 1.0 / Math.PI));


            var sqrt_z = Math.Pow(zero, 0.5)/ Math.PI;
            var sqrt_k = Math.E * (Math.Pow(2.0 * m + 1.0, 1.0 /Math.PI));

            var out_line = $"m={m}, sqrt(k)={sqrt_k},sqrt(z)={sqrt_z},r={sqrt_z / sqrt_k}";

            //var c = 1 / Math.PI + 2 * Math.E - Math.Log(m) + Math.E * Math.Pow(2.0 * m + 1.0, 1.0 / Math.PI);
            //var k = Math.Pow(c - 0.5, (Math.PI + sqrt2) / 2.0);

            //out_line = $"m={m}, sqrt(k)={k},sqrt(z)={zero},r={k - zero}";

            Console.WriteLine(out_line);
            writer.WriteLine(out_line);
        }

    }
}
