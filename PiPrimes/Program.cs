using Obermuhlner.Math.Big;

namespace PiPrimes;

internal partial class Program
{
    static void Main(string[] args)
    {
        //var data = Utils.ReadPrimes("primes-binary.dat");
        //var roots = RiemannZetaZeros.FindRoots(10000,14.1,14.2,1e-14,1,MathContext.Create(74,RoundingMode.HalfEven));
        var zeros = Utils.ReadRiemannZetaZeroImaginaryParts("zeta_zeros.txt");

        using var writer = new StreamWriter("compares.txt", false); 
        //真值平方根大，计算出来的小
        //真值的1/Pi小，计算出来的大
        double sqrt2 = Math.Sqrt(2.0);
        for (var i = 0; i < zeros.Count; i++)
        {
            var index = zeros[i].index;
            var zero = zeros[i].value;

            var sqrt_z = Math.Pow(zero, 0.5) / Math.PI;
            var sqrt_k = Math.E * (Math.Pow(2.0 * index + 1.0, 1.0 / Math.PI));

            var out_line = $"m={index}, sqrt(k)={sqrt_k},sqrt(z)={sqrt_z},r={sqrt_z / sqrt_k}";

            //var c = 1 / Math.PI + 2 * Math.E - Math.Log(m) + Math.E * Math.Pow(2.0 * m + 1.0, 1.0 / Math.PI);
            //var k = Math.Pow(c - 0.5, (Math.PI + sqrt2) / 2.0);

            //out_line = $"m={m}, sqrt(k)={k},sqrt(z)={zero},r={k - zero}";

            Console.WriteLine(out_line);
            writer.WriteLine(out_line);
        }

    }
}
