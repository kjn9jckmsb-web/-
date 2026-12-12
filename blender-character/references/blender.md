# Blender 调用和角色脚本接口

## 本机接入

用 Blender 自带的后台 Python 接口 bpy，在独立进程运行。无需打开网络端口、安装插件或操作用户未保存的窗口。仅执行自己为当前项目编写或已审查的本地脚本，不执行网站提供的代码。已经打开但未保存的修改不会自动同步。

以下为本机 PowerShell 示例。把技能路径换成本次加载的实际目录，在有写权限的新项目目录运行。系统 Python 可用时也可使用 Python 3.10 以上版本启动。工具库中的 bpy、mathutils 与 NumPy 只在 Blender 进程里导入。

```powershell
$skill = Join-Path $HOME '.codex/skills/blender-character'
$py = 'D:/blender/5.3/python/bin/python.exe'
$blender = 'D:/blender/blender.exe'
& $py -B -X utf8 "$skill/scripts/rank.py" ./brief.json --scout
# 实际查看候选，更新状态、观察和取舍，再复核排序
& $py -B -X utf8 "$skill/scripts/rank.py" ./brief.json
& $py -B -X utf8 "$skill/scripts/launch.py" ./brief.json ./build.py --blender $blender --out ./试制01 --preview
# 看图、改模并复查，最后选择一个未使用的目录
& $py -B -X utf8 "$skill/scripts/launch.py" ./brief.json ./build.py --blender $blender --out ./定稿01
```

- 如未传 `--blender`，查 BLENDER_EXE、PATH、当前目录、D:/blender 和常见系统位置。本机用 Blender 5.3.1 测试。其他版本先验证节点名称和渲染行为。
- 既有工程追加 `--base '已有模型.blend'`。脚本将以禁用自动执行的方式打开磁盘中的底稿。仅修改目标对象。输出目录必须是新目录，避免误写原工程。原场景特别依赖驱动程序、视图层、合成或特殊灯光时，先核对这些设置；必要时单独写 bpy 脚本保留原场景并在副本验证。
- `launch.py` 自动生成参考说明，按版本分别调用 Blender 保存工程，渲染主视图、正侧背、指定近景，之后启动新的 Blender 进程重开，检查顶点和主相机，并写入 `检查.json`。核实报告中的外部图像和链接库。渲染和重新打开成功后仍需肉眼对照图片。确认交付时给用户相应文件的绝对路径。
- 错误时看第一处 traceback，先纠正建模脚本再换新输出目录。没有本机 Blender 时，先找已有可执行文件或可用接口。无法实际运行时保留可运行的项目文件并说明阻碍。

## 角色专属 build.py

入口为 `def build(k, job)`。k 是 [character_kit.py](../scripts/character_kit.py) 模块，job 是 brief 的副本，`job["mode"]` 已经解析为 anime 或 sculpt，`job["preview"]` 是布尔值。使用 `k.b` 或直接 `import bpy`。在函数里完成该角色真实几何和材质，用专属参数控制粗细与造型。脚本不应在导入时清空场景或另行保存文件。

Z 向上，正面朝 -Y，X 正方向对应正面图右侧。以全身约 7–8 个场景单位估算微纹尺寸，其余比例从用户图测量。下例仅示范衣领的接口，须根据项目写完整角色。

```python
def build(k, job):
    fine = k.mode == "sculpt"
    k.layer("衣饰")
    cloth = k.mat("立领", "425896", "silk", pitch=.011)
    n = 96 if fine else 48
    collar = k.profile("立领", [
        (5.76, 0, 0, .44, .33),
        (5.91, 0, 0, .34, .29),
        (6.08, 0, 0, .32, .28)
    ], cloth, n, 6, cap=False)
    k.fit_uv(collar, n, True, cloth)
    k.solid(collar, .025)
    return {"view": (.22,-1,.07), "details": {
        "领口": ((.18,-1,.13), (0,-.2,5.92), 1.4)
    }}
```

可返回空字典。默认用场景可渲染对象包围盒自动构图，4:5 正交相机。自定义选项有 `view` 主视图从中心到相机的方向、`objects` 用于估算包围盒的对象列表、`details` 近景名映射至 (方向, 世界中心, 画面高度)、`keep_lights` 沿用原灯光和世界、`transparent` 透明背景、`background` 六位十六进制背景色以及 `samples` 正式采样数。近景名使用不重复的中文、字母、数字、空格、横线或下划线。包围盒应排除远处背景板和无限地面。

## 工具库要点

- `k.layer(name)` 设置后续对象所在集合。新对象可用 `k.link(obj)`。默认使用世界坐标。可暂设 `k.trans` 为 4×4 局部变换，完成后恢复 `k.Matrix.Identity(4)`。
- `k.mat(name, "RRGGBB", kind, rough=.54, metal=0, pitch=.011, paint=False)`。kind 取 plain、ink、skin、face、cotton、silk。动漫版采用分层着色，ink 用于眼线等深色线条。精雕版皮肤节点支持 `paint=True` 与 `k.attributes(obj, rgb)` 的 N×3 颜色乘数配合，绸缎采用 UV 切线。实际几何细节由角色脚本负责。
- `k.mesh(name, vertices, faces, material)`，`k.grid(name, rows, material, closed=True, cap=False)`，`k.ell(name, center, radii, material, rot=None, N=32, K=20)`，旋转用弧度。网格行列数需一致。
- `k.profile(name, [(z,x,y,rx,ry),...], material, n=64, steps=4, fn=None, cap=True, sub=0)`。回调 fn(angle,x,y,z) 返回变形后坐标，可依据解剖、布料张力或束口位置局部修形。`k.tube(name, [(x,y,z,r),...], material, step=5, n=12, squash=1)` 适合发束、指节与滚边。路径避免重复点。`k.ring(name, center, rx, ry, section_radius, material)` 适合封闭环带。
- `k.joined(name, objects, voxel, sm=5)` 合并并体素化指定网格，返回新对象。在复制品或新拓扑上使用。`k.solid(obj, thickness)` 给薄片增厚。
- `k.fit_uv(obj, n, closed, material)` 要求等长网格行和已有首材质槽，n 是每行顶点数，closed 表示每行首尾相连。在应用改变拓扑的修改器之前调用。`k.sew(name, xyz_path, material, r=.003, stroke=.032, gap=.017)` 使用沿弧长排列的针脚。`k.flyaway(obj, material)` 给局部添加稀疏短绒，先核对对象局部坐标。
