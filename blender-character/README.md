# Blender Character · 角色建模技能

给 Codex 一张参考图、一个角色名，或一份需要修改的 `.blend` 工程。Codex 会比对造型、编写角色专属建模脚本，再调用本机 Blender 生成**可编辑的模型、多角度渲染图和参考记录**。

[安装技能](#安装技能) · [使用示例](#使用示例) · [运行雪狐示例](#运行雪狐示例) · [建模接口](references/blender.md)

## 同一造型，两种风格

| 动漫版 · Anime | 精雕版 · Sculpt |
| :---: | :---: |
| ![雪狐动漫版，眼睛与围巾采用分层阴影](../examples/snow-fox/anime.png) | ![雪狐精雕版，围巾带有经纬织纹和金色针脚](../examples/snow-fox/sculpt.png) |
| 用清晰的明暗分区突出眼神和轮廓 | 用连续的曲面、织纹与缝线表现材质 |

上图来自随仓库提供的[原创雪狐示例](../examples/snow-fox/build.py)。两张图使用相同的主体尺寸和相机，便于直接比较围巾和面部的处理。

| 模式 | 适用需求 | 建模重点 |
| --- | --- | --- |
| `auto` | 让 Codex 选择 | 动漫角色默认动漫版。真人、写实角色或明确要求精细刻画时选精雕版 |
| `anime` | 动画、漫画、游戏角色 | 脸型、眼神、发束剪影、服装色块和标志性配饰 |
| `sculpt` | 写实人物、手办特写、动漫角色精修 | 肌肉起伏、关节褶皱、皮肤微纹、衣片厚度与织物反光 |
| `both` | 比较两种风格 | 共用关键比例和姿态，分别生成工程与预览图 |

## 安装技能

准备能加载本地技能的 Codex 和本机 Blender。随附脚本已在 **Windows、Blender 5.3.1** 上测试。建模通过 Blender 后台进程和 Python 接口 `bpy` 执行，无需启动网络服务。联网查找参考需要 Codex 能使用搜索工具。

在 Codex 中发送这条指令即可从 GitHub 安装。

```text
使用 $skill-installer 安装 https://github.com/kjn9jckmsb-web/-/tree/main/blender-character 中的 blender-character 技能。
```

也可以下载并解压仓库，在仓库根目录（含 `blender-character` 目录）打开 PowerShell，执行以下命令。安装时只复制 `blender-character` 文件夹。若已有同名技能，命令会停止以保留原版本。

```powershell
$ErrorActionPreference = 'Stop'
$codexHome = if ($env:CODEX_HOME) { $env:CODEX_HOME } else { Join-Path $HOME '.codex' }
$skills = Join-Path $codexHome 'skills'
$target = Join-Path $skills 'blender-character'
if (Test-Path -LiteralPath $target) { throw "技能目录已存在，请先核对版本 $target" }
New-Item -ItemType Directory -Force -Path $skills | Out-Null
Copy-Item -LiteralPath './blender-character' -Destination $target -Recurse
Test-Path -LiteralPath (Join-Path $target 'SKILL.md')
```

最后一行返回 `True` 后，在 Codex 新会话输入 `$blender-character` 即可调用。若 Blender 安装在自定义位置，可以直接在提示词里给出可执行文件路径，或配置 `BLENDER_EXE`。

## 使用示例

**按参考图建模**

> $blender-character 根据我上传的正面和侧面图制作这个角色的动漫版。保留不对称刘海和左肩徽章，查找同款服装的背面参考。交付直立全身模型和面部特写。

**精修现有工程**

> $blender-character 基于我提供的 .blend 另存一份精雕版。保持动漫脸型，修正手腕接缝、握拳时的指节褶皱和外套袖口。给我同机位的修改前后对比。

**只使用自己的图片**

> $blender-character 只用我上传的图片，不联网。用同一站姿制作动漫版和精雕版，把图片没有展示的部分列为推断。

## 参考图怎样筛选

1. **先看用户图。** 确认角色形态、服装版本、脸部比例、左右朝向和目标姿势。
2. **再找互补视角。** 默认由 Codex 搜索官方设定、公开图片、三维模型展示和转台视频。用公开名称或造型描述搜索，避免向外部搜索服务上传用户图片和本地工程。
3. **分开比较热度。** [排序脚本](scripts/rank.py) 在同一平台、同一作品类型内分别比较点赞、收藏、播放或浏览量，保留并列和缺失值。热度只代表本次查到的可比候选。看不到原图的条目不会当成已核实的视觉参考。
4. **记录建模取舍。** 用户指定的形象优先。较热门的展示图可补足侧后方结构，但有冲突的发型、服饰或身材比例会单独标注。技能根据可见信息自行搭建网格，不导入网上的成品模型。

联网受限或指定离线时，Codex 会说明缺失的参考。详见[检索和热度比较规则](references/sources.md)。

## 运行雪狐示例

这个离线示例可单独验证 Blender 接入和两种风格。用 Python 3.10 以上版本或 Blender 附带的 Python 启动。在仓库根目录（与 `examples` 和 `blender-character` 同级）执行以下 PowerShell 命令，按本机安装位置修改前两行。

```powershell
$blender = 'D:/blender/blender.exe'
$python = 'D:/blender/5.3/python/bin/python.exe'
& $python -B -X utf8 ./blender-character/scripts/launch.py ./examples/snow-fox/brief.json ./examples/snow-fox/build.py --blender $blender --out ./out-fox --preview
```

打开 `out-fox/动漫版/雪狐-动漫版.blend` 或 `out-fox/精雕版/雪狐-精雕版.blend`，按 **F12** 查看渲染。去掉 `--preview` 并将输出目录改为新的路径，例如 `./out-fox-final`，即可正式渲染。重复执行时请使用未占用的输出目录。

命令行运行的是指定的本地建模脚本。制作新角色时，由 Codex 根据参考资料另写 `build.py` 和 `brief.json`。仅修改雪狐示例的角色名不会改变几何造型。请只运行可信的本地脚本。

## 交付与检查

- **可编辑工程**　每种风格独立保存 `.blend`。修改已有项目时，`--base` 读取保存在磁盘上的版本，未保存的窗口修改需要先保存。
- **多视角预览**　默认输出主视图、正面、侧面和背面。项目可增加眼部、手部、服饰等局部相机。
- **检查记录**　脚本重新打开工程，检查网格坐标和主相机，将网格、材质、骨架数量及外部依赖写入 `检查.json`。Codex 再看渲染图，核对造型和穿插问题。
- **参考记录**　`参考与取舍.txt` 汇总来源、可见热度和设计判断，也会写入 Blender 文本数据块。分享工程前请检查里面是否包含私人备注。

单张照片无法确定被遮挡的背面结构。若需要特定拓扑、动画绑定、表情控制或打印尺寸，请在建模前说明，便于按用途安排网格和验收。

[技能入口](SKILL.md) · [动漫版细节](references/anime.md) · [精雕版细节](references/sculpt.md) · [Blender 脚本接口](references/blender.md)
