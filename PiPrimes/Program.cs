using Obermuhlner.Math.Big;
using System.Globalization;
using System.Text.RegularExpressions;
namespace PiPrimes;

internal partial class Program
{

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
        lower = lower.Divide(upper);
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

        upper = upper.Divide(lower);

        return double.TryParse(upper.ToString(), out var v) ? v : Math.PI;
    }
    static void Main(string[] args)
    {
        var roots = RiemannZetaZeros.FindRoots();


        var zeros = Utils.Read("zeta_zeros.txt");

        using var writer = new StreamWriter("compares.txt", false);
        //真值平方根大，计算出来的小
        //真值的1/Pi小，计算出来的大
        double sqrt2 = Math.Sqrt(2.0);
        for (var m = 1; m < zeros.Count; m++)
        {
            var zero = zeros[m - 1].value;

            var sqrt_z = Math.Pow(zero, 0.5) / Math.PI;
            var sqrt_k = Math.E * (Math.Pow(2.0 * m + 1.0, 1.0 / Math.PI));

            var out_line = $"m={m}, sqrt(k)={sqrt_k},sqrt(z)={sqrt_z},r={sqrt_z / sqrt_k}";

            //var c = 1 / Math.PI + 2 * Math.E - Math.Log(m) + Math.E * Math.Pow(2.0 * m + 1.0, 1.0 / Math.PI);
            //var k = Math.Pow(c - 0.5, (Math.PI + sqrt2) / 2.0);

            //out_line = $"m={m}, sqrt(k)={k},sqrt(z)={zero},r={k - zero}";

            Console.WriteLine(out_line);
            writer.WriteLine(out_line);
        }

    }
}
