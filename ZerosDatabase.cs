using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace ZerosReader;

/// <summary>
/// 与 README 中的"Zeros"记录对应的一个零点。
/// 数据库中存放的不是零点虚部的绝对值，而是"相对块起点 t0、且相对前一个零点的差"，
/// 因此这里保留块内累计值 Sum（104 位整数语义），需要时再还原成精确十进制。
/// </summary>
public readonly struct ZeroRecord
{
    /// <summary>全局序号：第 Index 个零点（即 N(t) 中的编号，从 1 开始）。</summary>
    public long Index { get; init; }

    /// <summary>虚部的 double 近似值（只有 53 位精度，仅用于排序 / 粗筛 / 显示）。</summary>
    public double T { get; init; }

    /// <summary>本块内从第一个零点累加到当前零点的 104 位整数和。</summary>
    public BigInteger Sum { get; init; }

    /// <summary>所在数据块的起点 t0（整数）。</summary>
    public BigInteger T0 { get; init; }

    /// <summary>还原成精确的十进制字符串，decimals 为小数位数（默认 30 位）。</summary>
    public string ToDecimal(int decimals = 30) => ZerosFormat.ToDecimal(Sum, T0, decimals);

    public override string ToString() => ToDecimal();
}

/// <summary>
/// 把 (t0 + Sum × 2^-101) 精确地转成十进制。
/// 关键点：Sum 是 104 位整数，double 只有 53 位有效位，直接转 double 会丢掉
/// 低 50 多位，所以整段计算必须用 BigInteger 完成。
/// </summary>
public static class ZerosFormat
{
    /// <summary>2^101，即 README 中的定标因子。</summary>
    public static readonly BigInteger TwoPow101 = BigInteger.One << 101;

    /// <summary>输出 t0 + sum × 2^-101 的十进制表示（四舍五入到 decimals 位小数）。</summary>
    public static string ToDecimal(BigInteger sum, BigInteger t0Integer, int decimals = 30)
    {
        if (decimals < 0) throw new ArgumentOutOfRangeException(nameof(decimals), "小数位数不能为负");

        var q = BigInteger.DivRem(sum, TwoPow101, out var r);   // sum = q·2^101 + r
        var intPart = t0Integer + q;

        if (decimals == 0) return intPart.ToString(CultureInfo.InvariantCulture);

        var scale = BigInteger.Pow(10, decimals);
        // r/2^101 舍入到 decimals 位小数：floor((r·10^d + 2^100) / 2^101)
        var frac = (r * scale + (TwoPow101 >> 1)) / TwoPow101;
        if (frac >= scale)            // 进位到整数部分
        {
            intPart += BigInteger.One;
            frac -= scale;
        }

        return intPart.ToString(CultureInfo.InvariantCulture)
             + "."
             + frac.ToString(CultureInfo.InvariantCulture).PadLeft(decimals, '0');
    }

    /// <summary>
    /// 精确比较 (t0 + sum × 2^-101) 与 bound：返回 -1 / 0 / 1。
    /// 用于区间端点判定，避免 double 精度导致的边界误判。
    /// </summary>
    public static int Compare(BigInteger sum, BigInteger t0Integer, double bound)
    {
        if (double.IsNaN(bound)) throw new ArgumentException("bound 不能是 NaN", nameof(bound));

        var floorBound = Math.Floor(bound);
        var boundInt = new BigInteger(floorBound);
        var boundFrac = bound - floorBound;          // [0, 1)

        var q = BigInteger.DivRem(sum, TwoPow101, out var r);
        var diff = t0Integer + q - boundInt;

        if (diff > BigInteger.Zero) return 1;
        if (diff < BigInteger.Zero) return -1;

        // 整数部分相同，比较小数部分；r/2^101 用 double 的误差 < 1e-16，远小于零点间距
        var frac = (double)r * Pow2Neg101;
        return frac.CompareTo(boundFrac);
    }

    /// <summary>2^-101</summary>
    private static readonly double Pow2Neg101 = Math.Pow(2.0, -101);
}

/// <summary>
/// 零点数据库（README 中描述的那 5,316 个 zeros_&lt;t&gt;.dat 文件）。
/// 目录内文件名形如 zeros_&lt;t&gt;.dat，&lt;t&gt; 是该文件覆盖区间的起点。
/// </summary>
public sealed class ZerosDatabase
{
    private static readonly Regex FileNamePattern =
        new(@"^zeros_(?<t>\d+)\.dat$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private const int RecordSize = 13;          // 64 位 + 32 位 + 8 位 = 13 字节
    private const int MaxRecordCountPerFile = 1 << 26;

    private readonly List<(long Start, string Path)> _files = [];

    public string RootDirectory { get; }

    public IReadOnlyList<(long Start, string Path)> Files => _files;

    public ZerosDatabase(string directory)
    {
        RootDirectory = Path.GetFullPath(directory);
        if (!Directory.Exists(RootDirectory))
            throw new DirectoryNotFoundException($"目录不存在：{RootDirectory}");

        foreach (var path in Directory.EnumerateFiles(RootDirectory, "zeros_*.dat"))
        {
            var m = FileNamePattern.Match(Path.GetFileName(path));
            if (!m.Success) continue;
            var start = long.Parse(m.Groups["t"].Value, CultureInfo.InvariantCulture);
            _files.Add((start, path));
        }

        _files.Sort(static (a, b) => a.Start.CompareTo(b.Start));

        if (_files.Count == 0)
            throw new InvalidOperationException($"目录中没有任何 zeros_<t>.dat 文件：{RootDirectory}");
    }

    /// <summary>
    /// 枚举虚部落在 [from, to] 内的全部零点（按虚部递增）。
    /// 只读取必要的文件与数据块；块内必须从头累加（因为文件中存的是差分），
    /// 但块之前的零点可以用 seek 直接跳过。
    /// </summary>
    public IEnumerable<ZeroRecord> Query(double from, double to, int maxCount = int.MaxValue)
    {
        if (double.IsNaN(from) || double.IsNaN(to))
            throw new ArgumentException("区间端点不能是 NaN");
        if (to < from)
            throw new ArgumentException($"区间非法：from({from}) > to({to})");
        if (maxCount <= 0) yield break;

        var emitted = 0;
        foreach ((var start, var path) in _files)
        {
            // 文件名中的 t 是该文件覆盖的下界，所以 start > to 时后续文件都不用看了
            if (start > to) break;

            foreach (var z in QueryFile(path, from, to))
            {
                yield return z;
                if (++emitted >= maxCount) yield break;
            }
        }
    }

    /// <summary>
    /// 统计 [from, to] 内的零点个数。
    /// 整块落在区间内时直接用块头的 N(t0)/N(t1) 相减，不需要解析任何零点数据。
    /// </summary>
    public long Count(double from, double to)
    {
        if (double.IsNaN(from) || double.IsNaN(to))
            throw new ArgumentException("区间端点不能是 NaN");
        if (to < from)
            throw new ArgumentException($"区间非法：from({from}) > to({to})");

        var total = 0L;

        foreach ((var start, var path) in _files)
        {
            if (start > to) break;

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                                          1 << 16, FileOptions.SequentialScan);
            var blocks = checked((long)ReadUInt64(fs));

            for (var b = 0; b < blocks; b++)
            {
                var t0 = ReadDouble(fs);
                var t1 = ReadDouble(fs);
                var n0 = checked((long)ReadUInt64(fs));
                var n1 = checked((long)ReadUInt64(fs));

                var count = n1 - n0;
                if (count < 0)
                    throw new InvalidDataException($"{path}: 第 {b} 块 N(t1) < N(t0)");

                if (t1 < from)
                {
                    fs.Seek(count * RecordSize, SeekOrigin.Current);
                    continue;
                }
                if (t0 > to) break;

                if (t0 >= from && t1 <= to)
                {
                    total += count;                     // 整块落在区间内，直接计数
                    fs.Seek(count * RecordSize, SeekOrigin.Current);
                    continue;
                }

                foreach (var _ in ReadZeros(fs, t0, n0, count, from, to)) total++;
            }
        }

        return total;
    }

    /// <summary>只读单个 .dat 文件（用于调试或已知文件名时）。</summary>
    public static IEnumerable<ZeroRecord> QuerySingleFile(string path, double from, double to) 
        => !File.Exists(path) ? throw new FileNotFoundException("文件不存在", path) : QueryFile(path, from, to);

    /// <summary>读取单个文件的块头信息（不读零点数据），用于生成目录索引。</summary>
    public static List<BlockInfo> ReadBlocks(string path)
    {
        var result = new List<BlockInfo>();

        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                                      1 << 16, FileOptions.SequentialScan);

        var blocks = checked((long)ReadUInt64(fs));
        if (blocks < 0 || blocks > MaxRecordCountPerFile)
            throw new InvalidDataException($"{path}: 块数量异常（{blocks}），可能不是本格式的文件");

        for (var b = 0; b < blocks; b++)
        {
            var t0 = ReadDouble(fs);
            var t1 = ReadDouble(fs);
            var n0 = checked((long)ReadUInt64(fs));
            var n1 = checked((long)ReadUInt64(fs));

            var count = n1 - n0;
            if (count < 0)
                throw new InvalidDataException($"{path}: 第 {b} 块 N(t1) < N(t0)");

            result.Add(new ()
            {
                Index = b,
                T0 = t0,
                T1 = t1,
                N0 = n0,
                N1 = n1,
                DataOffset = fs.Position
            });

            fs.Seek(count * RecordSize, SeekOrigin.Current);
        }

        return result;
    }

    private static IEnumerable<ZeroRecord> QueryFile(string path, double from, double to)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                                      1 << 16, FileOptions.SequentialScan);

        var blocks = checked((long)ReadUInt64(fs));

        for (var b = 0; b < blocks; b++)
        {
            var t0 = ReadDouble(fs);
            var t1 = ReadDouble(fs);
            var n0 = checked((long)ReadUInt64(fs));
            var n1 = checked((long)ReadUInt64(fs));

            var count = n1 - n0;
            if (count < 0)
                throw new InvalidDataException($"{path}: 第 {b} 块 N(t1) < N(t0)");

            // 整块都在区间下方：跳过 13×count 字节即可，不需要解析
            if (t1 < from)
            {
                fs.Seek(count * RecordSize, SeekOrigin.Current);
                continue;
            }

            // 整块都在区间上方：本文件后面的块更高，直接结束
            if (t0 > to) yield break;

            foreach (var z in ReadZeros(fs, t0, n0, count, from, to))
                yield return z;
        }
    }

    /// <summary>
    /// 顺序读取一个块内的全部零点：每读一条就把 13 字节的 z 累加到 sum，
    /// 于是 ρ = t0 + sum × 2^-101。累加必须从块内第一条开始，不能跳过。
    /// </summary>
    private static IEnumerable<ZeroRecord> ReadZeros(
        FileStream fs, double t0, long n0, long count, double from, double to)
    {
        const int BatchRecords = 4096;

        var buffer = new byte[BatchRecords * RecordSize];
        var t0Int = ToIntegerT0(t0, fs);
        var sum = BigInteger.Zero;
        var done = 0L;

        // double 粗筛余量：t ≈ 1.1e10 时 double 的绝对误差约 1e-6，1e-4 足够安全
        var margin = 1e-4 + Math.Abs(to) * 1e-12;

        while (done < count)
        {
            var n = (int)Math.Min(BatchRecords, count - done);
            ReadExactly(fs, buffer.AsSpan(0, n * RecordSize));

            for (var i = 0; i < n; i++)
            {
                var o = i * RecordSize;

                // ── 13 字节 → 104 位无符号整数：低 64 位 | 中 32 位 | 高 8 位 ──
                var low = BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(o, 8));
                var mid = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(o + 8, 4));
                var high = buffer[o + 12];

                var z = ((BigInteger)high << 96) | ((BigInteger)mid << 64) | low;
                sum += z;

                var approx = t0 + (double)sum * Pow2Neg101;

                if (approx > to + margin)
                {
                    // 后续零点只会更大：本批已整批读入，剩余记录数 = count - done - n
                    var remaining = (count - done - n) * RecordSize;
                    if (remaining > 0) fs.Seek(remaining, SeekOrigin.Current);
                    yield break;
                }

                if (approx < from - margin) continue;                                  // 粗筛
                if (ZerosFormat.Compare(sum, t0Int, from) < 0) continue;               // 精筛下界
                if (ZerosFormat.Compare(sum, t0Int, to) > 0) continue;                 // 精筛上界

                yield return new ()
                {
                    Index = n0 + done + i + 1,   // 全局序号 = 块起始的 N(t0) + 块内偏移
                    T = approx,
                    Sum = sum,
                    T0 = t0Int
                };
            }

            done += n;
        }
    }

    private static readonly double Pow2Neg101 = Math.Pow(2.0, -101);

    private static BigInteger ToIntegerT0(double t0, FileStream fs) 
        => t0 != Math.Floor(t0) || double.IsInfinity(t0)
            ? throw new InvalidDataException(
                $"文件 {Path.GetFileName(fs.Name)} 中存在非整数块起点 t0 = {t0:R}；" +
                "本实现假定数据库的 t0/t1 均为整数值")
            : new (t0);

    private static ulong ReadUInt64(Stream s)
    {
        Span<byte> buffer = stackalloc byte[8];
        ReadExactly(s, buffer);
        return BinaryPrimitives.ReadUInt64LittleEndian(buffer);
    }

    private static double ReadDouble(Stream s)
    {
        Span<byte> buffer = stackalloc byte[8];
        ReadExactly(s, buffer);
        return BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(buffer));
    }

    private static void ReadExactly(Stream s, byte[] buffer, int count) =>
        ReadExactly(s, buffer.AsSpan(0, count));

    private static void ReadExactly(Stream s, Span<byte> buffer)
    {
        while (!buffer.IsEmpty)
        {
            var n = s.Read(buffer);
            if (n <= 0)
                throw new EndOfStreamException("文件意外结束（可能未下载完整，请用 md5sum -c md5sum.log 校验）");
            buffer = buffer[n..];
        }
    }
}

/// <summary>一个数据块的头部信息。</summary>
public sealed class BlockInfo
{
    public int Index { get; init; }
    public double T0 { get; init; }
    public double T1 { get; init; }
    /// <summary>虚部在 [0, T0] 内的零点个数（即本块第一个零点的全局序号 - 1）。</summary>
    public long N0 { get; init; }
    /// <summary>虚部在 [0, T1] 内的零点个数。</summary>
    public long N1 { get; init; }
    public long Count => N1 - N0;
    public long DataOffset { get; init; }

    public override string ToString() =>
        $"块 {Index}: t ∈ [{T0}, {T1}]，零点 {Count} 个（N: {N0} → {N1}）";
}
