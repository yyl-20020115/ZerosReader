using System.Globalization;
using ZerosReader;

try
{
    var argsMap = ParseArgs(args);

    if (argsMap.TryGetValue("help", out _) || argsMap.TryGetValue("h", out _))
    {
        PrintUsage();
        return 0;
    }

    if (argsMap.TryGetValue("info", out _))
    {
        if (!RequireValue(argsMap, "dir", out var dir))
        {
            PrintUsage();
            return 1;
        }

        var db = new ZerosDatabase(dir);
        foreach (var file in db.Files)
        {
            var blocks = ZerosDatabase.ReadBlocks(file.Path);
            Console.WriteLine($"文件: {Path.GetFileName(file.Path)}");
            foreach (var block in blocks)
                Console.WriteLine($"  {block}");
        }

        return 0;
    }

    if (!RequireValue(argsMap, "from", out var fromText) ||
        !RequireValue(argsMap, "to", out var toText))
    {
        PrintUsage();
        return 1;
    }

    if (!double.TryParse(fromText, NumberStyles.Float, CultureInfo.InvariantCulture, out var from) ||
        !double.TryParse(toText, NumberStyles.Float, CultureInfo.InvariantCulture, out var to))
    {
        Console.Error.WriteLine("错误：--from 和 --to 必须是有效数值。");
        return 1;
    }

    if (to < from)
    {
        Console.Error.WriteLine($"错误：区间非法：from({from}) > to({to})");
        return 1;
    }

    var decimals = GetIntOption(argsMap, "decimals", 30, 0);
    var limit = GetIntOption(argsMap, "limit", 20, 0);
    var quiet = argsMap.ContainsKey("quiet");

    if (!quiet)
        Console.WriteLine($"# 区间  : [{fromText}, {toText}]，小数位 {decimals}");

    ZerosDatabase dbInstance;
    string sourceDescription;

    if (argsMap.TryGetValue("dir", out var dirValue))
    {
        dbInstance = new ZerosDatabase(dirValue!);
        sourceDescription = Path.GetFullPath(dirValue!);
    }
    else if (argsMap.TryGetValue("file", out var fileValue))
    {
        if (!File.Exists(fileValue))
            throw new FileNotFoundException("文件不存在", fileValue);

        dbInstance = null!;
        sourceDescription = Path.GetFullPath(fileValue);
    }
    else
    {
        Console.Error.WriteLine("错误：必须指定 --dir 或 --file。");
        PrintUsage();
        return 1;
    }

    if (!quiet)
        Console.WriteLine($"# 数据源: {sourceDescription}");

    if (argsMap.TryGetValue("count", out _))
    {
        var count = argsMap.TryGetValue("dir", out _)
            ? dbInstance.Count(from, to)
            : CountSingleFile(file: argsMap["file"]!, from, to);

        Console.WriteLine($"区间内共 {count} 个零点");
        return 0;
    }

    IEnumerable<ZeroRecord> records;

    if (argsMap.TryGetValue("dir", out _))
    {
        records = dbInstance.Query(from, to,
            limit == 0 ? int.MaxValue : limit);
    }
    else
    {
        records = ZerosDatabase.QuerySingleFile(
            argsMap["file"]!, from, to).Take(limit == 0 ? int.MaxValue : limit);
    }

    StreamWriter? csv = null;
    if (argsMap.TryGetValue("csv", out var csvPath))
    {
        csv = new StreamWriter(csvPath!, false, System.Text.Encoding.UTF8);
        csv.WriteLine("index,t");
    }

    var emitted = 0;
    try
    {
        foreach (var z in records)
        {
            var value = z.ToDecimal(decimals);
            Console.WriteLine($"{z.Index,10}  {value}");
            csv?.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{z.Index},{value}"));
            emitted++;
        }
    }
    finally
    {
        csv?.Dispose();
    }

    if (!quiet)
        Console.WriteLine($"# 区间内共 {emitted} 个零点");

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"错误：{ex.Message}");
    return 1;
}

static Dictionary<string, string?> ParseArgs(string[] args)
{
    var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];

        if (arg is "--help" or "-h")
        {
            result["help"] = null;
            continue;
        }

        if (!arg.StartsWith("--", StringComparison.Ordinal))
        {
            result[arg] = null;
            continue;
        }

        var name = arg[2..];

        if (name is "count" or "info" or "quiet")
        {
            result[name] = null;
        }
        else
        {
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"选项 --{name} 缺少值");

            result[name] = args[++i];
        }
    }

    return result;
}

static bool RequireValue(
    Dictionary<string, string?> args,
    string name,
    out string value)
{
    if (args.TryGetValue(name, out var text) && !string.IsNullOrWhiteSpace(text))
    {
        value = text;
        return true;
    }

    value = "";
    return false;
}

static int GetIntOption(
    Dictionary<string, string?> args,
    string name,
    int defaultValue,
    int minimum)
{
    if (!args.TryGetValue(name, out var text) || string.IsNullOrWhiteSpace(text))
        return defaultValue;

    if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ||
        value < minimum)
        throw new ArgumentException($"--{name} 必须是大于等于 {minimum} 的整数");

    return value;
}

static long CountSingleFile(string file, double from, double to)
{
    var count = 0L;
    foreach (var _ in ZerosDatabase.QuerySingleFile(file, from, to))
        count++;

    return count;
}

static void PrintUsage()
{
    Console.WriteLine("""
        用法:
          ZerosReader --dir <数据库目录> --from <t1> --to <t2> [选项]
          ZerosReader --file <zeros_xxx.dat> --from <t1> --to <t2> [选项]

        选项:
          --dir <目录>      零点数据库目录（含 zeros_<t>.dat）
          --file <文件>     仅读取单个文件
          --from <值>       区间下界（含）
          --to <值>         区间上界（含）
          --decimals <n>    小数位数，默认 30
          --limit <n>       最多输出 n 条，默认 20，0 = 不限
          --csv <路径>      同时导出 CSV（index,t）
          --count           只输出区间内零点个数
          --info            列出数据库每个文件的覆盖范围
          --quiet           不打印 # 注释行
          --help, -h        显示帮助
        """);
}
