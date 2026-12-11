using Obermuhlner.Math.Big;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PiPrimes;

public static class Utils
{
    public static bool IsPrime(long number)
    {
        if (number <= 1) return false;
        if (number <= 3) return true;
        if (number % 2 == 0 || number % 3 == 0) return false;
        var alt_isprime = true;
        for (long i = 5; i * i <= number; i += 6)
        {
            if (number % i == 0 || number % (i + 2) == 0)
            {
                alt_isprime = false;
                break;
            }
        }

        return alt_isprime;
    }
    public static void BuildPrimesFile(string filePath, long max = int.MaxValue)
    {
        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read);
        //2G Prime Numbers
        var count = 0L;
        //边界必须包含max，否则最后一个max可能是质数，没写入
        for (var i = 2L; i <= max; i = (i == 2 ? 3 : i + 2))
        {
            //把质数按照正数存储，其它按照负数存储
            //正负0都是正数，为节省空间，只存奇数，不存任何偶数
            //但第一个应该是1的地方，是2
            var j = IsPrime(i) ? i : -i;
            var bytes = BitConverter.GetBytes(j);
            if (bytes.Length != sizeof(long))
            {
                throw new Exception($"bytes.Length != {sizeof(long)}");
            }
            //只写入int的前4个字节，节省空间
            stream.Write(bytes, 0, sizeof(int));
            count += sizeof(int);
        }
    }
    public static List<int> ReadPrimes(string filePath)
    {
        var numbers = new List<int>();

        using var stream = File.OpenRead(filePath);

        if (stream.Length % sizeof(int) != 0)
            throw new InvalidDataException("File size is not a multiple of 4 bytes.");

        using var reader = new BinaryReader(stream);

        while (stream.Position < stream.Length)
        {
            var value = reader.ReadInt32(); // Reads a 4-byte little-endian signed integer.
            numbers.Add(value);           // Positive entries are prime numbers.
        }
        return numbers;
    }
    private static readonly Regex LinePattern = new(
        @"^\s*m\s*=\s*(?<m>[+-]?\d+)\s*,\s*k\s*=\s*(?<k>[+-]?(?:\d+(?:\.\d*)?|\.\d+))\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static List<(int m,BigDecimal value)> Read(string filePath)
    {
        var records = new List<(int, BigDecimal)>();
        foreach (var rawLine in File.ReadLines(filePath))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var match = LinePattern.Match(line);
            if (!match.Success)
                throw new FormatException($"Invalid line: {line}");

            var m = int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture);
            var k = match.Groups["k"].Value; // 保留完整精度
            var b = BigDecimal.TryParse(k, out var result);
            if (b) records.Add((m, result));
        }

        return records;
    }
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

    public static readonly double[] DefaultRiemannZetaZeros = [
        0,
        14.134725141734693790,
        21.022039638771554993,
        25.010857580145688763,
        30.424876125859513210,
        32.935061587739189691,
        37.586178158825671258,
        40.918719012147495187,
        43.327073280914999519,
        48.005150881167159728,
        49.773832477672302182,
        52.970321477714460644,
        56.446247697063394805,
        59.347044002602353081,
        60.831778524609809843,
        65.112544048081606661,
        67.079810529494173715,
        69.546401711173979251,
        72.067157674481907582,
        75.704690699083933178,
        77.144840068874805373,
        79.337375020249369625,
        82.910380854086029998,
        84.735492980517050105,
        87.425274613125229406,
        88.809111207634465424,
        92.491899270558484296,
        94.651344040519886968,
        95.870634228245309758,
        98.831194218193692233,
        101.317851005731391228,
        103.725538040478339476,
        105.446623052326094699,
        107.168611184276407519,
        111.029535543169674525,
        111.874659325696494920,
        114.320220915452712765,
        116.226680320857554383,
        118.790782865976217322,
        121.370125002420645919,
        122.946829293552588201,
        124.256818554345767185,
        127.516683879596495124,
        129.578704199956050986,
        131.087688530932656722,
        133.497737202997586450,
        134.756509753373871331,
        138.116042054533443201,
        139.736208952121388825,
        141.123707404021123762,
        143.111845807620632739,
        146.000982486765184439,
        147.422765342569737605,
        150.053520420784080001,
        150.925257612230287604,
        153.024693811199009013,
        156.112909294237867567,
        157.597591817594069830,
        158.849988171420498572,
        161.188966175637629266,
        163.030709687181980532,
        165.537069187900418801,
        167.184439978174151344,
        169.094515415569831159,
        169.911976479411698906,
        173.411536519591552919,
        174.754191522382275064,
        176.441434297710418889,
        178.377407776099977286,
        179.916220391453804553,
        182.207078484366461914,
        184.874467848456369644,
        185.598963981161560101,
        187.228922000399817753,
        189.416229815350088018,
        192.026681131785162001,
        193.079726602016196249,
        195.265395673800700366,
        196.876481094989386361,
        198.015684338196040001,
        201.264751943706685991,
        202.493096020865916695,
        204.189671803119872229,
    ];
}