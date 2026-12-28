# Luban 配置表接入说明

本文说明当前项目中 Luban 的目录职责、文件作用、配表约定、导表与 YooAsset 打包流程，以及运行时加载方式。

整体数据流：

```text
策划/程序改表（DataTables/）
        │  dotnet Tools/Luban/Luban.dll
        ▼
生成二进制数据（Assets/RawResources/Config/，运行时加载）
生成 C# 代码（Assets/Scripts/Config/Gen/，独立热更程序集 Config）
        │  Unity 导入 + YooAsset 收集打包
        ▼
YooAsset Bundle（Bundles/<平台>/main/<版本>/）→ 上传 CDN / 模拟加载
        │  运行时下载到沙盒、加载 Manifest
        ▼
Config.ConfigManager.Tables（cfg.Tables，ByteBuf 反序列化）→ 业务代码读取
```

---

## 1. 目录与文件放在哪、为什么

| 路径 | 放什么 | 为什么放这里 |
| --- | --- | --- |
| `Packages/manifest.json` | `com.code-philosophy.luban` 依赖（固定 `gitee ...#v1.2.0`） | UPM 只负责 Unity 包。写成 manifest 依赖后，新项目复用这份 manifest 就会自动拉取 `Luban.Runtime`，不需要把 Runtime 代码复制到 `Assets`。固定 tag 保证所有机器版本一致。 |
| `Tools/Luban/` | Luban 命令行程序（v5.1.0，含 `Luban.dll`、依赖 DLL、代码模板 `Templates/`） | 放在 `Assets` 外，Unity 不会把它当资源导入、也不会参与脚本编译；属于纯工具链，随仓库提交，新项目克隆后直接可用。`Tools/Luban` 不能被 `manifest.json` 安装，因为 UPM 不管理 .NET 命令行工具。 |
| `DataTables/` | 配表工程：入口配置、Schema、源数据、导表脚本 | 放在 `Assets` 外，避免 Excel/CSV/XML 被 Unity 导入，也不会打包进游戏包。它是 Luban 的“源工程”，和运行时资源分离。 |
| `DataTables/luban.conf` | Luban 工程入口：分组、schema 文件、数据目录、导出 target | 所有导表参数的单一配置源，`gen.bat/gen.sh` 都只引用它。 |
| `DataTables/Defines/*.xml` | 表/结构体/枚举定义（Schema） | XML 对 Git diff 友好，适合程序维护的类型定义；后续也可以在同一份 `luban.conf` 中混用 Excel Schema。 |
| `DataTables/Datas/**/*.xlsx` | 表的源数据（Excel 配表） | 路径相对 `luban.conf` 的 `dataDir`，与 Schema 分开。`Datas/demo/` 下可以放多张表（如 `demo1.xlsx`、`demo2.xlsx`），每个 xlsx 注册为一张表并输出到 `Config/Demo/` 下。 |
| `DataTables/gen.bat` / `gen.sh` | 一键导表脚本 | 脚本先切到自身目录再执行，双击或任意目录执行都不依赖当前工作目录。 |
| `Assets/Scripts/Config/Config.asmdef` | 独立热更程序集 `Config` 的定义 | 配置代码与业务 `UI` 程序集解耦：`Config` 只依赖 AOT 的 `Base` 和 `Luban.Runtime`，`UI` 依赖 `Config`，依赖关系单向。已通过 `ProjectSettings/HybridCLRSettings.asset` 的 `hotUpdateAssemblies` 按程序集名 `Config` 注册为热更程序集，`autoReferenced: false` 防止 AOT 代码误引用。 |
| `Assets/Scripts/Config/Gen/` | Luban 生成的 C# 代码（`Tables.cs`、`demo/*.cs`） | 放在热更程序集 `Config` 的独立子目录：① 表结构变化会改变生成的类型/字段，放在热更程序集才能随 `Config.dll` 一起热更，不需要重新打包 AOT；② 独立目录便于 Luban 清理旧生成物，不会误删手写代码。 |
| `Assets/Scripts/Config/ConfigManager.cs` | 运行时加载入口，包装读取文本与构造 `cfg.Tables` | 手写代码，放在 `Gen/` 之外，避免被 Luban 当作旧生成物清理。与 `cfg.Tables` 同属 `Config` 程序集；放在 AOT 的 `Base` 里会导致新增字段时 `Base` 也要重编，失去热更意义。 |
| `Assets/Scripts/Base/ResManager/AssetLoadFacade.cs` | AOT 通用资源入口，新增 `LoadBytesSync(path, packageName)`（保留 `LoadTextSync`） | 只提供稳定、与表结构无关的“同步读取 TextAsset 字节/文本”能力，不感知 `cfg` 类型；热更代码通过它访问 YooAsset，继续遵守统一资源入口，同时不需要把 `YooAsset` 直接暴露给热更程序集。 |
| `Assets/RawResources/Config/` | 导出的二进制数据（如 `Demo/demo.bytes`） | 必须在 `Assets` 内才会被 Unity 导入为 `TextAsset` 并被 YooAsset 收集；按模块分目录（`Config/Demo/`），`PackTopDirectory` 会把每个模块目录打成一个 bundle；放在 `RawResources` 下可复用现有地址规则，地址直接变成 `Config/Demo/demo.bytes`。 |
| `Assets/BundleCollectorSetting.asset` | YooAsset 的 `Config` 收集分组 | YooAsset 打包依据。缺少它，`.bytes` 虽然存在于工程中，但不会进入资源包，运行时按地址加载会失败。 |

相关修改：

- `Assets/Scripts/UI/UI.asmdef` 的 `references` 增加了 `"Config"`（保留 `"Luban.Runtime"`，因为 UI 使用继承自 `Luban.BeanBase` 的生成类型时编译/运行需要该程序集）。`Base` 不引用 `Config`、`UI`，也不引用 Luban 的生成类型。
- `Assets/Scripts/Config/Config.asmdef` 引用 `"Base"`、`"Luban.Runtime"`。
- `ProjectSettings/HybridCLRSettings.asset` 的 `hotUpdateAssemblies` 增加了 `Config`，与 `UI` 一起被识别为热更程序集。
- `Assets/Scripts/Base/GameStarterAgent.cs` 改为按依赖顺序加载热更 DLL：先 `HydClr/Hot/Config.dll.bytes`，再 `HydClr/Hot/UI.dll.bytes`，任一缺失直接报错退出。
- `Assets/Scripts/Base/ResManager/AssetLoadFacade.cs` 新增 `LoadBytesSync`（同时保留 `LoadTextSync`）：AOT 侧只保留通用资源读取能力，配置表的类型和结构完全留在热更侧。

---

## 2. 每个文件的作用

### `Packages/manifest.json`

```json
"com.code-philosophy.luban": "https://gitee.com/focus-creative-games/luban_unity.git#v1.2.0"
```

提供 `Luban.Runtime` 程序集：`Luban.BeanBase`、`Luban.ByteBuf`、`Luban.SimpleJSON` 等运行时类型。第一次用 Unity 打开工程时会联网拉取（需要本机安装 Git）。

### `Tools/Luban/`

- `Luban.dll`：生成器主入口，使用 `dotnet Tools/Luban/Luban.dll ...` 调用。
- `Templates/`：生成代码的模板，`cs-bin` 对应本次使用的 `-c cs-bin`。
- 其他 DLL/JSON/`nlog.xml`：Luban 运行依赖，整体保持官方 Release 原样，不要单独删文件。
- 当前固定 v5.1.0（.NET 8）；Luban v5.2+ 需要 .NET 10 SDK。本机/项目基线是 .NET 8。

### `DataTables/luban.conf`

- `groups`：导出分组 `c`(客户端)、`s`(服务器)、`e`(其他)；`default: true` 表示表未显式写 group 时默认属于该组。
- `schemaFiles`：Schema 来源。当前只有 `Defines` 目录（XML 全部类型）；以后加 Excel Schema 时在这里追加 `Datas/__tables__.xlsx`、`__beans__.xlsx`、`__enums__.xlsx`。
- `dataDir`：数据目录，表的 `input` 相对它解析，当前是 `Datas`。
- `targets`：`client` / `server` / `all` 三个导出目标，`topModule: cfg` 决定生成代码的命名空间 `cfg.*`，`manager: Tables` 决定入口类名 `cfg.Tables`。

### `DataTables/Defines/demo.xml`

XML Schema，一个文件可以同时定义 enum、bean、table：

- `Quality`：枚举，`value` 是导出值，`alias` 是填表用的中文别名。
- `Demo`：行数据结构，字段有 `id`/`name`/`quality`，字段名 `xx_yy_zz` 会在生成 C# 时转成大驼峰 `Id`/`Name`/`Quality`。
- `TbDemo`：表声明，`value="Demo"` 指定行类型，`index="id"` 指定主键，`input="demo/demo.xlsx"` 指向数据文件，`output="Demo/demo"` 指定导出的数据路径（对应 `Assets/RawResources/Config/Demo/demo.bytes`），`group="c,s"` 指定两端都导出。

### `DataTables/Datas/demo/demo.xlsx`

Excel 数据表（替代原来的 CSV）。当前示例 Sheet 的表头约定：

| A | B | C | D |
| --- | --- | --- | --- |
| `##var` | `id` | `name` | `quality` |
| `##type` | `int` | `string` | `Quality` |
| `##group` | （空） | `c,s` | （空） |
| `##` | `编号` | `名称` | `品质` |
| （空） | `1001` | `金币` | `WHITE` |
| （空） | `1002` | `药水` | `GREEN` |

- `##var`：字段名行（也可以写成首格 `##`，推荐显式 `##var`）。
- `##type`：字段类型行，必须与 Schema 中定义一致。
- `##group`：列级导出分组，留空表示所有分组都要。
- 数据行：A 列为空，B 列及之后填数据；A 列以 `##` 开头是注释行，不导出；B 列（字段名）以 `#` 开头是注释列，不导出。
- 表格左上角 A1 不是 `##` 开头的 Sheet 会被忽略，可以放填表说明页。
- 需要多个结构列时，Excel 按列合并单元格并在下一行用 `##var` 标出子字段名，详见 Luban 文档“嵌套结构与容器”。

> 当前 Schema 定义仍放在 `Defines/*.xml`（程序维护，文本可 review）；数据表用 xlsx（策划维护）。如果以后希望表定义也改成 Excel，可在 `luban.conf` 的 `schemaFiles` 中增加 `__tables__.xlsx` / `__beans__.xlsx` / `__enums__.xlsx`，两种方式可以共存。

#### 同目录多张表怎么配

例如 `Datas/demo/` 下以后同时有 `demo1.xlsx`、`demo2.xlsx`：

- **同一张表结构拆成多个文件**（如 `TbDemo` 的数据分散在多个 xlsx）：不用新增表定义，只需把多个文件写进 `input`（逗号分隔，如 `input="demo/demo.xlsx,demo/demo2.xlsx"`），输出仍然是 `Demo/demo.bytes`。
- **不同表结构的独立表**：每张表都要在 `Defines` 里有一条声明（新的 bean 也要定义），并分别设置 `input` 和 `output`，例如：
  ```xml
  <table name="TbDemo2" value="Demo2" index="id" input="demo/demo2.xlsx" output="Demo/demo2" group="c,s"/>
  ```
  生成 `Assets/RawResources/Config/Demo/demo2.bytes`；同一 `Demo` 目录下的所有表由 `PackTopDirectory` 自动打进同一个 bundle。
- **新增一个模块文件夹**（如 `Datas/equip/equip.xlsx`）：在 `Defines` 里加对应 `module/bean/table`，`input="equip/equip.xlsx"`、`output="Equip/equip"`，然后重新导表即可。不需要改 `gen.bat`、`luban.conf`、YooAsset 收集配置或 `ConfigManager`：生成代码会自动多出 `TbEquip`，`Config/Equip/` 会被收集并自动形成新的 `Equip` bundle，运行时 `ConfigManager.Tables` 也会自动包含新表。
- 不想手写表声明的话，可以把表定义迁到 `Datas/__tables__.xlsx` / `__beans__.xlsx` / `__enums__.xlsx`（在 `luban.conf` 的 `schemaFiles` 注册），新表变成在 Excel 里加一行；这是可选项，当前工程仍使用 `Defines/*.xml` 定义结构。
- Luban 也支持 `#Equip.xlsx` 这种文件名自动导入表（无需表声明），但默认输出名是 `equip_tbequip.bytes` 且只支持简单 map 表；如果坚持 `Config/Equip/equip.bytes` 的目录式输出，仍建议用显式表声明。

### `DataTables/gen.bat` / `gen.sh`

同一条生成命令的 Windows/Unix 写法：

```bat
dotnet "..\Tools\Luban\Luban.dll" --conf luban.conf -t client -c cs-bin -d bin ^
  -x cs-bin.outputCodeDir=..\Assets\Scripts\Config\Gen ^
  -x bin.outputDataDir=..\Assets\RawResources\Config
```

参数含义：

| 参数 | 作用 |
| --- | --- |
| `--conf luban.conf` | 读取工程配置 |
| `-t client` | 只导出 `c` 分组的数据 |
| `-c cs-bin` | 生成依赖 `Luban.ByteBuf` 的二进制读取 C# 代码 |
| `-d bin` | 导出二进制数据（`.bytes`），运行时加载的就是它 |
| `-x cs-bin.outputCodeDir=...` | 生成的 C# 输出目录（专用目录） |
| `-x bin.outputDataDir=...` | 运行时二进制数据输出目录（专用目录，位于 `Assets` 内供 YooAsset 收集） |

### `Assets/Scripts/Config/Gen/`（自动生成，不要手改）

- `Tables.cs`：配置总入口 `cfg.Tables`。每个表一个只读属性（如 `TbDemo`），构造函数接收 `Func<string, ByteBuf> loader`，对每张表依次调用 `loader("Demo/demo")`（来自表的 `output` 属性），最后统一 `ResolveRef()` 解析跨表引用。
- `demo/TbDemo.cs`：表对象。内部有 `Dictionary<int, demo.Demo>` 和 `List<demo.Demo>`，提供 `Get(key)`、`GetOrDefault(key)`、索引器 `[key]`、`DataMap`、`DataList`。
- `demo/Demo.cs`：行对象，继承 `Luban.BeanBase`，字段从 `ByteBuf` 按顺序读取（`ReadInt`/`ReadString` 等），每个字段是只读属性，同时带 `Deserialize` 和 `ResolveRef`。
- `demo/Quality.cs`：枚举类型。
- 生成文件的头部标注了 `auto-generated`，重新导表会覆盖/删除该目录里的旧生成文件，**不要在这个目录里手写代码**。

### `Assets/RawResources/Config/Demo/*.bytes`（自动生成）

运行时导出的二进制数据文件。路径由表的 `output` 属性决定，当前 `TbDemo` 输出为 `Demo/demo`，即 `Config/Demo/demo.bytes`。字节结构的读取顺序与 `cs-bin` 生成的代码严格对应。

### `Assets/Scripts/Config/ConfigManager.cs`

运行时的统一入口（属于热更程序集 `Config`，命名空间 `Config`，调用方式 `Config.ConfigManager`）：

- `ConfigManager.Tables`：首次访问时创建 `cfg.Tables`，之后复用。
- `Reload()`：清空缓存，下次访问重新读取（热更或重新下载资源后可用）。
- 内部通过 `Base.AssetLoadFacade.LoadBytesSync("Config/<file>.bytes", packageName)` 从 YooAsset 读取 `TextAsset.bytes`，再交给 `new ByteBuf(bytes)` 由 Luban 生成代码直接反序列化；读取后立即在 facade 内释放 handle。

### `Assets/BundleCollectorSetting.asset` 的 `Config` 分组

- 收集路径：`Assets/RawResources/Config`
- 地址规则 `AddressByRelativeGameRes`：去掉 `Assets/RawResources/` 前缀，得到地址 `Config/Demo/demo.bytes`
- 打包规则 `PackTopDirectory`：收集路径下每个一级目录（如 `Config/Demo/`）打进一个 bundle；`Demo` 目录下以后新增的 table 文件会自动并入同一个 bundle
- 过滤规则 `CollectAll`
- 地址会影响 `ConfigManager` 里的 `ConfigRoot = "Config/"`；如果改收集路径或地址规则，要同步改加载代码。

---

## 3. 配表潜规则与注意事项

1. **表必须先在 Schema 登记**：XML 里要有 `<table .../>`，否则数据文件不会被收集。数据文件路径相对 `dataDir` 解析。
2. **分组要匹配 target**：`gen.bat` 用的是 `-t client`（`c` 组）。表和字段的 `group` 不含 `c` 时会被静默裁掉，看起来像“数据丢了”。当前示例 `TbDemo` 写了 `group="c,s"`，字段 `group` 留空表示两端都要。
3. **字段名用 `xx_yy_zz`**：生成代码会自动转 Pascal 风格（`skill_id` → `SkillId`）。字段改名会导致生成的 C# 属性名变化，所有业务代码都要同步改，频繁改名的字段尽量避免。
4. **类型行必须正确**：`##type` 列与 Schema 中字段类型对应；枚举单元格可以填枚举名（`WHITE`）、中文别名（`白`）或数字（`1`）；`string` 空单元格一般按空串处理；`bool` 支持 `true/false/0/1/是/否`。
5. **注释行/注释列规则**：数据行第一格以 `##` 开头 → 整行注释，不导出；字段名以 `#` 开头或字段名为空 → 注释列，不导出。不要把正式数据写成以 `##` 开头的行。
6. **xlsx 的多列结构**：Excel/CSV 中复杂字段（如 `list`、`bean`）占多列时，Excel 按列合并单元格并在下一行用 `##var` 标出子字段名；CSV 用首列 `[{字段名}`、末列 `{字段名}]` 的写法。简单字段一列即可。
7. **输出目录必须专用**：Luban 会清理 `outputCodeDir` / `outputDataDir` 中的旧生成物（实测会保留 `.meta`，但风险不值得赌）。永远不要把输出目录指向 `Assets/Scripts`、`Assets/RawResources` 等业务根目录。
8. **代码与数据必须一起生成**：改结构后重新导表会同时更新 C# 和 bin 数据；如果只替换 bin 不重新编译代码、或只更新代码不更新资源包，字段/类型不匹配会在创建 `Tables` 或反序列化时出错。
9. **导表后还要走资源包流程**：`gen.bat` 只更新工程内文件；运行时读取的是 YooAsset 打包后的资源，必须让 Unity 刷新并重新构建/上传资源包，否则游戏里还是旧数据。
10. **bin 与代码 target 必须成对**：当前是 `cs-bin + bin`，运行时读取 `Config/<file>.bytes` 并交给 `ByteBuf`。如果切回 JSON，需要同时改 `-c/-d`、导表脚本、`ConfigManager` loader 和地址后缀；不要用 `cs-bin` 的代码去读 JSON 或反之。
11. **XML 与 Excel Schema 可以共存，但不要重复定义同名类型**：如果表用 `readSchemaFromFile="1"` 从 Excel 表头读结构，就不要再在 XML 写同名 bean；新增 Excel Schema 后记得在 `luban.conf` 的 `schemaFiles` 注册文件。
12. **版本与工具链**：`Tools/Luban` 是 v5.1.0（.NET 8），`manifest.json` 里 Runtime 是 v1.2.0；升级时两边一起评估，且 v5.2+ 需要安装 .NET 10。`Tools/Luban` 属于二进制依赖，提交仓库前确认团队允许（当前约 6.2 MB）。
13. **发布前做严格校验**：可在 CI 或发布前运行校验，让数据错误直接失败：
    ```bash
    cd DataTables
    dotnet ../Tools/Luban/Luban.dll --conf luban.conf -t all -f --strict -x outputSaver=null
    ```
14. **不要提交 Luban 生成的临时/缓存文件**：当前生成过程未产生缓存文件；如果以后出现 `.cache.meta` 等中间产物，可加入 `.gitignore`。

---

## 4. 导表、YooAsset 收集打包与沙盒位置

### 4.1 导表

1. 修改 `DataTables/Defines/*.xml` 和/或 `DataTables/Datas/**`。
2. Windows 运行 `DataTables\gen.bat`；Linux/macOS 运行 `sh DataTables/gen.sh`。
3. 看到日志末尾出现 `bye~` 即成功。输出：
   - C#（`cs-bin`）：`Assets/Scripts/Config/Gen/`
   - 二进制数据（`bin`，运行时加载）：`Assets/RawResources/Config/Demo/*.bytes`
4. 回到 Unity 等待脚本编译和资源刷新。
5. 注意：导表不会删除 `Assets/RawResources/Config/` 里旧资源遗留的 `.meta`（例如以前生成过 `demo_tbdemo.json.meta`、`demo_tbdemo.bytes.meta`），路径调整后这类旧 `.meta` 需要手动删除一次。Excel 编辑中的 `~$xxx.xlsx` 是锁文件，不要提交，已加入 `.gitignore`。

脚本内部固定输出目录，执行目录不影响结果；如果改了输出位置，记得同时改 `gen.bat`、`gen.sh` 和 `ConfigManager.ConfigRoot`（如果地址前缀变了）。

### 4.2 YooAsset 收集与打包

1. 打开 `YooAsset/Bundle Collector`，确认存在 `Config` 分组、收集路径为 `Assets/RawResources/Config`，地址规则是“相对收集路径”（`AddressByRelativeGameRes`）。
2. 打开 `YooAsset/Bundle Builder` 构建设备平台资源：
   - `Config` 目录下按一级文件夹（如 `Demo/`）用 `PackTopDirectory` 打包，同一模块目录下的所有表打进同一个 bundle；
   - 产物默认在 `Bundles/<平台>/main/<资源版本>/`，例如 `Bundles/Android/main/2026-12-28-78/`；
   - 产物包含 hash 命名的 `.bundle`、`main.version`、`main_<版本>.bytes`（清单）、`main_<版本>.hash`、`.report`。
3. 将产物上传到 CDN。当前场景 `Assets/Scenes/GameStart.scene` 中的 `AssetManager` 配置是：
   - `PlayMode: HostPlayMode`
   - `packageName: main`
   - `cdnUrl: 192.168.1.4/SandBox`
   - `codeIterationId: 2`
4. 运行时启动流程（`AssetEngineOperation` 的 FSM）：
   - 先请求 `{cdnUrl}/version_map.json`，按 `codeIterationId` 找到 `resourceVersion`；
   - 以 `{cdnUrl}/{resourceVersion}/` 作为远端根地址；
   - 下载/更新 `main` 包清单（Manifest），再比较并下载缺失的 bundle；
   - 完成后才创建热更 `UI.GameStarter`，之后才能读配置。
5. 在 `EditorSimulateMode` 下调试时不需要构建/CDN：运行时会调用 `EditorSimulateBuildInvoker` 生成模拟清单，输出在 `Bundles/<BuildTarget>/main/Simulate/`，资源直接按工程内资源加载。

### 4.3 运行时沙盒路径

YooAsset 3.0.7 的默认缓存根目录是平台相关的（`YooFolderName` 默认 `yoo`，工程未自定义），包名 `main` 会再加一层；下载后的文件都在包目录下的 `ManifestFiles/`、`BundleFiles/`、`TempFiles/`：

| 运行方式 | 资源/缓存位置 |
| --- | --- |
| Editor + `EditorSimulateMode` | 模拟清单在 `Bundles/<BuildTarget>/main/Simulate/`，编辑器缓存/索引在 `Library/yoo/main/SimulateCache/`；直接读工程资源，不走 CDN |
| Editor + `HostPlayMode` | `Library/yoo/main/`（`ManifestFiles/`、`BundleFiles/`、`TempFiles/`） |
| Windows/Linux 独立包 + `HostPlayMode` | `Application.dataPath/yoo/main/`（Windows 即 `<游戏名>_Data/yoo/main/`） |
| macOS / iOS / Android + `HostPlayMode` | `Application.persistentDataPath/yoo/main/` |
| 微信小游戏 + `WebPlayMode` | `{WX.env.USER_DATA_PATH}/__GAME_FILE_CACHE`（工程 `FsmInitializePackage` 指定）；由 `WechatFileSystem` 管理下载与清理 |

补充：

- 当前 `HostPlayMode` 的初始化里 `BuiltinFileSystemParameters = null`，即 **不启用** `StreamingAssets/yoo` 内置文件系统，资源全部来自远端下载到沙盒。
- 沙盒里不会出现散落的 `demo.bytes` 文件：配置数据在构建时已经打进 bundle，`BundleFiles/` 下看到的是清单映射后的 hash 命名 bundle 文件；文件内容通过 YooAsset 的地址 `Config/Demo/demo.bytes` 访问。
- 想确认某个资源实际进了哪个 bundle，可在 `YooAsset/Bundle Reporter` 或构建产物 `.report` 中查看。

---

## 5. 运行时加载方式

### 结论

- **整体是惰性加载**：`Config.ConfigManager.Tables` 第一次被访问时才创建 `cfg.Tables`。
- **但表内是一次性全量加载**：`cfg.Tables` 的构造函数会对每一张表调用 loader，把所有表都读入内存并完成引用解析。**不是“用哪个表才加载哪个表”**。
- 加载完成后缓存在静态字段 `_tables` 中，进程存活期间一直复用；调用 `ConfigManager.Reload()` 才会清空，下次访问重新读。

### 调用时机

必须在 YooAsset `main` 包初始化成功之后访问。当前启动顺序是：

```text
GameStarterAgent.Start()
  → AssetManager.Initialize()          // 初始化 YooAsset、更新/下载清单和资源
  → 加载热更 Config.dll、UI.dll / AOT 元数据
  → AddComponent<UI.GameStarter>()     // 此时 YooAsset 与 Config.dll 已就绪
       → 业务脚本里可安全访问 ConfigManager.Tables
```

如果在 `AssetManager.Initialize` 完成前提前访问 `ConfigManager.Tables`，会因包不存在或清单未就绪而失败。

### 使用示例

```csharp
using Config;
using cfg.demo;

// 首次访问会一次性加载全部表
TbDemo table = ConfigManager.Tables.TbDemo;
Demo row = table.Get(1001);
UnityEngine.Debug.Log($"{row.Id} {row.Name} {row.Quality}");

// 生成代码中的枚举是强类型
if (row.Quality == Quality.WHITE) { /* ... */ }

// 遍历全部记录
foreach (var item in table.DataList) { /* ... */ }
```

### 加载链路

```text
ConfigManager.Tables（Config 热更程序集）
  └─ ConfigManager.Load()
       └─ new cfg.Tables(file => new ByteBuf(AssetLoadFacade.LoadBytesSync(...)))
            ├─ AssetLoadFacade.LoadBytesSync("Config/Demo/demo.bytes", packageName)
            │    ├─ package = YooAssets.GetPackage(packageName)
            │    ├─ package.LoadAssetSync<TextAsset>("Config/Demo/demo.bytes")
            │    ├─ 取 asset.bytes，handle.Release()
            │    └─ new ByteBuf(bytes)
            ├─ new TbDemo(byteBuf)   // 按顺序 ReadInt/ReadString 解析成 Dictionary/List
            └─ ResolveRef(this)       // 解析跨表引用
```

- 加载是**同步**的、发生在主线程；配置量很大时会占用一次启动/首次访问时间，需要关注卡顿。
- `handle.Release()` 只释放自定义句柄引用，bundle 由 YooAsset 统一缓存和卸载；解析后的数据都在 `cfg` 对象和 `Tables` 中，不依赖 `TextAsset` 生命周期。
- 如果以后要“用哪个表加载哪个表”，需要改生成模板或手写懒加载包装，并处理跨表 `ResolveRef` 的依赖顺序；当前生成的标准 `Tables` 不支持按表惰性加载。
- 需要重新读取配置（例如热更/重新拉取资源后）时调用 `ConfigManager.Reload()`，之后再次访问 `Tables` 即可；已有业务代码持有的旧引用不会被替换，需要重新获取 `ConfigManager.Tables`。

---

## 6. 表结构热更流程（为什么配置代码放热更程序集）

`cfg.Tables`、`TbDemo`、`Demo` 这些类型和字段会根据 Schema 变化，所以它们必须位于独立的热更程序集 `Config` 中；否则“给表新增一个字段”会改变 AOT 程序集 `Base`，只能重新发整包。当前边界：

- **热更侧 `Config.dll`**：`cfg.*` 生成代码、`Config.ConfigManager`。
- **热更侧 `UI.dll`**：业务逻辑，显式引用 `Config`。
- **AOT 侧（`Base`）**：只保留通用、与表结构无关的能力，例如 `AssetLoadFacade.LoadBytesSync`（以及 `LoadTextSync`）。`Base` 中**禁止引用 `cfg` 类型或 `Config.ConfigManager`**，否则又会把表结构绑回 AOT。
- **运行时包 `Luban.Runtime`**：属于普通 AOT 包程序集，提供稳定的 `Luban.BeanBase` / `Luban.ByteBuf` API；只要 Luban 大版本 API 不变，改表结构不需要更新它。

### 发布约定：Config 与 UI 始终一起更新

虽然 `Config.dll` 独立成热更程序集，理论上“只加字段/加表且不删改旧公共成员”时可以只更 `Config.dll`，但为避免旧 `UI.dll` 配新 `Config.dll` 时出现 `MissingFieldException`、`MissingMethodException`、`TypeLoadException` 等二进制不兼容问题，项目约定：

> **每次热更发布都把 `Config.dll`、`UI.dll` 和 Config 资源包作为一个代码包一起编译、一起构建、一起上传到同一个 `resourceVersion`。**

- 只改数据不改结构：也走同一条发布流水线，统一产物，避免人工判断“这次能不能只更一个”。
- 资源目录按版本整体上传（先传临时目录再整体替换/切换），不要向已发布的旧版本目录里单独补 DLL。
- `GameStarterAgent` 按 `Config.dll` → `UI.dll` 顺序加载，两者必须同时存在且来自同一版本；加载失败直接报错退出，不做半加载兜底。

### 新增字段的热更步骤

1. 修改 `DataTables/Defines/*.xml` / `Datas/**/*.xlsx`，运行 `DataTables\gen.bat`，生成新的 `Assets/Scripts/Config/Gen/` 代码和 `Assets/RawResources/Config/Demo/*.bytes`。
2. 生成新的热更 DLL 并同步到资源目录：Unity 菜单执行 `HybridCLR/项目/一键生成并同步DLL到资源目录`（如果新增了类型/容器/泛型，必须用这个命令刷新 `AOTGenericReferences`、`link.xml` 和 AOT 元数据；只确认业务字段变化时也可用 `HybridCLR/项目/编译热更DLL并同步到资源目录`）。`HybridClrDllBaker` 会按热更程序集列表把 `Config.dll.bytes`、`UI.dll.bytes` 一起同步到 `Assets/RawResources/HydClr/Hot/`。
3. 用 `YooAsset/Bundle Builder` 重新构建对应平台的资源包，使 `HydClr` 分组（新的 `Config.dll.bytes`、`UI.dll.bytes`）和 `Config` 分组（新 `.bytes` 数据）一起打进同一份产物；整体上传到 CDN 的同一个 `<resourceVersion>` 目录，并更新 `version_map.json` 中 `codeId` 对应的资源版本。
4. 客户端启动时 `AssetManager.Initialize` 下载新清单与 bundle，随后 `GameStarterAgent` 先 `Assembly.Load(Config.dll)` 再 `Assembly.Load(UI.dll)`，新字段/新表即可生效，无需重新安装 App。

### 注意

- 不要让 `Base` 或其他 AOT 程序集引用 `cfg` 类型或 `Config` 程序集；AOT 确实需要读取某份数据时，应通过 `AssetLoadFacade.LoadBytesSync`/`LoadTextSync` 读取原始数据，再由热更层解析或只传基础类型。
- 热更 DLL 只能调用线上 App 里已经存在的 AOT 接口；如果新增了 `Base` 的 AOT 方法，老版本 App 没有该接口，热更 DLL 会绑定失败，必须发新包或提前把 AOT 接口设计稳定。
- 首次引入 `Config` 程序集或新增 Bean/枚举/容器类型后，需要重新执行一次完整的 HybridCLR 生成（`一键生成并同步DLL到资源目录`），确保 `Config` 的新类型和泛型被正确纳入热更/AOT 元数据。
- `ConfigManager.Reload()` 只会重新读取当前 YooAsset 包里的资源；热更下载完成后才加载的新 `Config.dll`/`UI.dll` 已经是最新代码，不需要保留旧 `Tables` 实例。
