# ZerosReader — 按高度区间读取 ζ 零点数据库（C# / .NET 8）

依据 README 中描述的二进制格式，读取 `zeros_<t>.dat` 文件，取出**任意高度区间 [from, to] 内的零点虚部**，
并输出到 30+ 位小数（不受 `double` 53 位精度限制）。

## 目录结构

```
ZerosReader/
├── ZerosReader.csproj     # net8.0 控制台项目，无第三方依赖
├── ZerosDatabase.cs       # 核心库：文件索引 / 块解析 / 104 位差分累加 / 精确十进制
├── Program.cs             # 命令行入口
└── README.md              # 本文件
```

`ZerosDatabase.cs` 不依赖 `Program.cs`，可直接复制到别的项目里当类库用。

## 编译与运行

```bash
dotnet build -c Release
dotnet run -c Release -- --dir /path/to/zeros --from 14 --to 30
```

或直接运行编译产物：

```bash
dotnet ZerosReader.dll --dir /path/to/zeros --from 14 --to 30
```

## 命令行用法

```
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
```

### 输出示例

```
$ ZerosReader --dir ./zeros --from 14 --to 30 --limit 0
# 数据源: /home/u/zeros
# 区间  : [14, 30]，小数位 30
         1  14.134725141734693790457251983562
         2  21.022039638771554992628479593897
         3  25.010857580145688763213790992563
# 区间内共 3 个零点
```

序号与 README 中 `N(t)` 的含义一致：第 n 个零点即 `N(t)` 编号为 n 的那个零点。

### 典型场景

```bash
# 只问"14 到 1e6 之间有多少个零点"（整块直接用 N(t0)/N(t1) 相减，极快）
ZerosReader --dir ./zeros --from 14 --to 1e6 --count

# 导出 1e10 附近一小段区间的全部零点到 CSV，40 位小数
ZerosReader --dir ./zeros --from 1e10 --to 1.0000001e10 --limit 0 --decimals 40 --csv seg.csv

# 看每个 .dat 覆盖的 t 范围与零点数（只读块头，不解析数据）
ZerosReader --dir ./zeros --info
```

## 作为类库调用

```csharp
using ZerosReader;

var db = new ZerosDatabase("/path/to/zeros");

// 1) 枚举区间内的零点
foreach (ZeroRecord z in db.Query(14.0, 100.0))
{
    Console.WriteLine($"{z.Index,10}  {z.ToDecimal(30)}");   // 30 位小数
    // z.Sum 是块内累计的 104 位整数，可自行做精确运算
}

// 2) 只计数
long n = db.Count(14.0, 1.0e6);

// 3) 只读单个文件
foreach (ZeroRecord z in ZerosDatabase.QuerySingleFile("zeros_14.dat", 100.0, 200.0))
    Console.WriteLine(z.ToDecimal(50));

// 4) 读块头（做索引 / 校验 / 粗估密度）
foreach (BlockInfo b in ZerosDatabase.ReadBlocks("zeros_14.dat"))
    Console.WriteLine(b);   // 块 0: t ∈ [14, 5000]，零点 4520 个（N: 0 → 4520）
```

## 代码与 README 格式的对应关系

| README 中的描述 | 代码位置 |
|---|---|
| 文件 = `B`（64 位无符号整数，块数） | `QueryFile` / `ReadBlocks` 开头的 `ReadUInt64` |
| 每块头 = `t0`(double) `t1`(double) `N(t0)`(u64) `N(t1)`(u64) | 块头 32 字节，顺序读取 |
| 每个零点 13 字节 = 低 64 位 + 中 32 位 + 高 8 位（共 104 位） | `ReadZeros` 中的 `low / mid / high` 拼装 |
| `z_n = ⌊[ρ_n − t0 − (Σ_{m<n} z_m)·2⁻¹⁰¹]·2¹⁰¹ + 0.5⌋` | 文件里存的正是 `z_n`；代码逐条 `sum += z` 还原 `Σ_{m≤n}` |
| `ρ_n = t0 + (Σ_{m≤n} z_m)·2⁻¹⁰¹`，误差 ±2⁻¹⁰² | `ZerosFormat.ToDecimal` 用 `BigInteger` 精确换算 |
| 文件内编号从 1 递增；`N(t0)` 是块首零点的全局序号 − 1 | `Index = N(t0) + 块内偏移 + 1` |

### 为什么要用 BigInteger

`Sum` 是 104 位整数，`double` 只有 53 位有效位。直接 `(double)sum * 2^-101` 会丢掉约 50 位，
正好落在 README 反复强调的"53 位精度不够"的坑里。因此：

- 累加用 `BigInteger`（精确）；
- 十进制输出用 `intPart = t0 + (sum >> 101)`、`frac = (sum & (2¹⁰¹−1)) / 2¹⁰¹` 精确计算并四舍五入到指定位数；
- 区间端点判定用 `ZerosFormat.Compare` 精确比较，避免 `double` 在 t ≈ 1.1×10¹⁰ 时约 1e-6 的误差造成边界误判。

## 读取策略（为什么很快）

1. **文件级**：文件名 `zeros_<t>.dat` 中的 `<t>` 就是该文件覆盖区间的下界，按数字排序后二分/顺序即可跳过无关文件；`start > to` 立即停止。
2. **块级**：块头里已有 `t0 / t1`。整块在区间下方 → 直接 `Seek(13 × N)` 跳过；整块在区间上方 → 整个文件结束。
3. **块内**：因为存的是**差分**，必须从块首逐条累加，但可以批量读（4096 条 / 次），且一旦某条已超过上界，剩余部分直接 `Seek` 跳过。
4. **计数**：整块落在区间内时直接用 `N(t1) − N(t0)`，完全不用解析零点数据。

实测（本地小样本）：查询某区间前几十个零点为毫秒级；千万级零点的宽区间主要耗时在 `BigInteger` 累加。

## 假定与注意事项

- **字节序**：按小端（x86/x64）解析，与官方在 x86 机器上生成的 `.dat` 一致。若在大端平台上使用需改 `BinaryPrimitives` 的 `…LittleEndian` 调用。
- **`t0`/`t1` 必须是整数**：README 中所有块起点均为整数（14、5000、…、11,153,546,000）。代码检测到非整数会抛出 `InvalidDataException`，避免静默算错。
- **数据完整性**：先用 `md5sum -c md5sum.log` 校验；文件被截断时程序抛 `EndOfStreamException` 并提示。
- **性能调优**（可选）：若只在 .NET 7+ 上跑且区间极宽（≥10⁷ 个零点），可把累加的 `BigInteger` 换成 `UInt128`（104 位差分累加不会溢出：单块零点数 ≪ 2²³），速度可提升数倍；输出时再转 `BigInteger`/字符串。
- **并行**：不同 `.dat` 文件互不依赖，可按文件切分后用 `Parallel.ForEach` 并行处理，`Query` 的每个文件也各自独立打开流。

## 已验证

用按本格式构造的测试数据（前 5 个零点取真实值，其余为合成值）实测：

- 解码出的 `z₁ = 341568813571635725508154851546`、`z₂ = 17461416712258725981254736554359`，与 README 示例**完全一致**；
- `ρ₁ = 14.134725141734693790457251983562`、`ρ₂ = 21.022039638771554992628479593897`，与独立的高精度（120 位 Decimal）计算结果逐位一致；
- 跨文件/跨块的全局序号连续（4521…4528），边界 `t = 5000` 归属正确，`--count` 与逐条枚举结果吻合。
