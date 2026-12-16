# 盐中 · 鹿鸣路

**江苏省盐城中学 3D 校园漫游** · [YCZX-Unity-Campus](https://github.com/FrozenLake07/YCZX-Unity-Campus)

从鹿鸣湖畔出发，沿湖走到宣德亭，再回教学楼找找自己的座位。

这个项目用 Blender 建模，在 Unity 中复原江苏省盐城中学鹿鸣路校区。你可以步行穿过连廊，也可以飞到操场上空，看看傍晚的校园。

**[下载 Windows 版 v17.2](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.2/YCZX-Unity-Campus-v17.2-Windows-x64.zip)** · [版本记录](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases) · [反馈问题](https://github.com/FrozenLake07/YCZX-Unity-Campus/issues)

完整解压后，在 64 位 Windows 上双击 `LuMing.exe` 即可漫游。请保留同目录的文件和文件夹，无需安装 Unity 或 Blender。

<!-- 待填写：为什么想复原盐中？最想留住哪个地方、哪一年的校园记忆？ -->

<!-- 展示图：上传截图后，替换下面的路径并去掉这组注释。
![从鹿鸣湖畔望向宣德亭](docs/images/luming-lake.jpg)

| 教学楼里的课间 | 傍晚的田径场 |
| --- | --- |
| ![教室与走廊](docs/images/classroom.jpg) | ![夕阳下的田径场](docs/images/track.jpg) |
-->

## 第一次逛盐中

按 `Tab` 打开校园导览。四页导览里共有 **48 个地点**，按 `F4` 翻页，点击地名即可前往。

- **鹿鸣湖畔** · 留意水面上的黑天鹅。按 `F6` 换个季节，看看同一片湖在雨天和雪天的样子。
- **高一（1）班** · 走到讲台附近，面向黑板按 `G`，试试把两块绿板拉开。抬头看，教室里的电子钟会跟着校园时间走。
- **田径场** · 按 `F` 切换到飞行模式，按住 `E` 升高视角，沿跑道绕一圈。按 `R` 就能回到导览落脚点。

## 常用操作

| 按键 | 操作 |
| --- | --- |
| `W` `A` `S` `D` · `Shift` | 移动，按住 Shift 加速 |
| 鼠标移动 · 滚轮 | 环顾四周，调整视野 |
| `Tab` 或 `Esc` · `F4` | 开关校园导览，翻到下一页 |
| `R` | 回到最近选择的导览点 |
| `F` · `Q` / `E` | 切换步行与飞行，飞行时下降 / 上升 |
| `G` | 推拉教室黑板 |
| `F6` | 调整时间、季节和天气 |
| `F1` / `F2` / `F3` | 切换低、中、高画质 |
| `M` | 静音或恢复声音 |

## Blender 建模文件获取

**[下载 Blender 校园模型 v17.2（约 387 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.2/YCZX-Blender-Campus-v17.2.zip)**

解压后用 Blender 5.3 打开 `LuMing.blend`，在场景列表中选择「鹿鸣路 17 · 四季」即可编辑校园。贴图已嵌入文件中。想预览不同的光照，可以把时间轴从第 1 帧移到第 96 帧。

仓库中的 [`Assets/Art/Campus.lum`](Assets/Art/Campus.lum) 是导出给 Unity 使用的校园模型数据。修改 `.blend` 后，Unity 场景不会自动同步。当前模型包仅包含可编辑源文件、授权说明和 CC0 正文。

<!-- 待填写：如后续提供 .lum 导出工具，在这里补充下载地址和转换说明。 -->

## 在 Unity 中运行

工程使用 Unity `2022.3.62f3c1` 和内置渲染管线，建议在安装了中文字体的 Windows 电脑上运行。

校园模型使用 [Git LFS](https://git-lfs.com/) 管理。安装 Git 和 Git LFS 后，在终端运行以下命令。

```sh
git lfs install
git clone https://github.com/FrozenLake07/YCZX-Unity-Campus.git
cd YCZX-Unity-Campus
git lfs pull
```

打开工程前，确认 `Assets/Art/Campus.lum` 大小约为 517 MiB。如果文件只有几百字节，说明模型还没下载完成，请在工程目录里重新运行 `git lfs pull`。

1. 在 Unity Hub 中添加克隆得到的 `YCZX-Unity-Campus` 文件夹，选择上述版本的编辑器打开。
2. 等待首次资源导入完成，在 Project 窗口中双击 [`Assets/LuMing.unity`](Assets/LuMing.unity)。
3. 点击 **Play**，再点击 **Game** 窗口，即可从鹿鸣湖畔开始漫游。

## 当前问题

- **场景还原**　部分室内尺寸根据照片估算，教室开间、桌椅间距等细节可能与实景有出入。
- **碰撞范围**　小件家具、球网和围栏使用简化的碰撞模型，实际能走到的位置可能与画面中的边缘略有偏差。
- **远景植被**　为了保持漫游流畅，远处的树冠使用平面贴图。飞行俯瞰时，树冠的立体感会减弱。

如果你发现哪处和记忆中的盐中不同，欢迎在 [Issues](https://github.com/FrozenLake07/YCZX-Unity-Campus/issues) 留下**地点、参考年份和具体差异**。遇到运行问题时，请附上版本号、操作步骤和截图。

<!-- 待填写：补充已确认的问题、受影响的地点、临时解决办法及对应 Issue。 -->

## 未来期望

<!-- 待填写：以下为可选示例，按自己的想法增删或调整顺序。 -->
- [ ] 对照不同时期的校园影像，校准教室布局、楼梯朝向和连廊位置。
- [ ] 补充更多可进入的室内空间，让大家能沿着记忆中的路线走回教室。
- [ ] 改善远处树冠的显示效果，让配置较低的电脑也能流畅浏览校园。

## 素材来源

| 素材 | 来源与用途 |
| --- | --- |
| 校园模型 | 使用 AI 辅助建模，在 Blender 中制作并导出到 Unity。部分建筑内部尺寸参考校园影像估算。 |
| 校徽 | 取自[江苏省盐城中学官网](https://www.yczxsouth.cn/xsyg)，用于校园场景和 Windows 应用图标。 |
| 路面、墙面与树皮 | Poly Haven 的 [Asphalt 02](https://polyhaven.com/a/asphalt_02)、[Concrete Wall 004](https://polyhaven.com/a/concrete_wall_004)、[Bark Platanus](https://polyhaven.com/a/bark_platanus) 等。 |
| 天空环境贴图 | Poly Haven 的 [Kloofendal 38d Partly Cloudy](https://polyhaven.com/a/kloofendal_38d_partly_cloudy_puresky)、[Spruit Sunrise](https://polyhaven.com/a/spruit_sunrise) 和 [Qwantani Dusk 2](https://polyhaven.com/a/qwantani_dusk_2_puresky)。 |

<!-- 待填写：核对并补充环境声和脚步声（Canopy.wav、Rushes.wav、Foot.wav）的作者、原始链接和许可。其他第三方模型、纹理和参考资料也可按上表格式添加。 -->

## 授权范围

- **Unity 工程**　采用 [MIT 许可证](LICENSE)。分发软件或其实质部分时，请保留版权和许可声明。
- **Blender 校园模型**　按 [CC0 1.0](LICENSES/CC0-1.0.txt) 开放，可修改、再发布和商用，无需署名。导出到 Unity 中的相应模型数据同样适用。
- **校徽和照片**　均排除在上述 MIT 和 CC0 之外，包括嵌入模型或应用程序中的副本。相关权利由各权利人保留。
- **第三方素材**　沿用各自的条款。上表中的 Poly Haven 素材采用 [CC0](https://polyhaven.com/license)。

详见[项目授权范围说明](LICENSING.md)。模型压缩包也附有 `NOTICE.txt` 和 `CC0-1.0.txt`。

<!-- 待填写：补充协作者及致谢。 -->
