# 盐中 · 鹿鸣路

**江苏省盐城中学 3D 校园漫游** · [YCZX-Unity-Campus](https://github.com/FrozenLake07/YCZX-Unity-Campus)

**[在线打开《云游盐中》](https://frozenlake07.github.io/YCZX-Unity-Campus/)** · [轻量单文件（199 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.6.2/LuMing-v17.6.2-Lite.html) · [完整单文件（567 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.6.2/LuMing-v17.6.2-Full.html)

电脑下载 HTML 后可用最新版 Edge 或 Chrome 直接打开。iPhone 和安卓手机推荐使用在线版，打开后可将网页添加到主屏幕。

**[下载网页版 v17.6.2（Windows x64，约 458 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.6.2/LuMing-Web-v17.6.2-Windows-x64.zip)**

完整解压后，双击 `LuMing\LuMing.cmd` 即可在本机浏览器中漫游。浏览期间请保留命令窗口。

**[下载 Windows 版 v17.10（约 1,453 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.10/YCZX-Unity-Campus-v17.10-Windows-x64.zip)** · [版本记录](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases) · [反馈问题](https://github.com/FrozenLake07/YCZX-Unity-Campus/issues)

完整解压后，在 64 位 Windows 上双击 `LuMing.exe` 即可漫游。请保留同目录的文件和文件夹，无需安装 Unity 或 Blender。

## Blender 建模文件获取

**下载 Blender 校园模型 v17.10** · [第 1 卷（约 1,984 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.10/YCZX-Blender-Campus-v17.10.zip.001) · [第 2 卷（约 362 MiB）](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.10/YCZX-Blender-Campus-v17.10.zip.002)

两卷都要下载。将 `.zip.001` 和 `.zip.002` 保存在同一目录，保持文件名不变，用 7-Zip 打开 `.001` 并解压一次即可。[核对文件 SHA-256](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.10/SHA256SUMS.txt)

解压后用 Blender 5.3 打开 `LuMing.blend`，在场景列表中选择「鹿鸣路 17.10 · 校园」即可编辑校园。贴图已嵌入文件中。想预览不同的光照，可以把时间轴从第 1 帧移到第 96 帧。

仓库中的 [`Assets/Art/Campus.lum`](Assets/Art/Campus.lum) 是导出给 Unity 使用的校园模型数据。修改 `.blend` 后，Unity 场景不会自动同步。当前模型包仅包含可编辑源文件、授权说明和 CC0 正文。

## 更新日志

### v17.10 · 光与影，风与叶

本次发布合并了 17.7 至 17.10 的改进，包含 Windows 漫游版、Unity 工程和 Blender 模型。网页版仍为 v17.6.2。

[![西门梧桐路，秋晨的光束穿过树冠](Highlights/17.10/avenue.jpg)](Highlights/17.10/avenue.jpg)

*光与影 · 秋晨，西门梧桐路。*

| 风 · 樱花飞过教学楼 | 风 · 梧桐叶横过路面 |
| :---: | :---: |
| [![教学楼 A 旁，花瓣飘出樱花树冠](Highlights/17.10/gust.jpg)](Highlights/17.10/gust.jpg) | [![梧桐路上，落叶在不同高度翻转](Highlights/17.10/drift.jpg)](Highlights/17.10/drift.jpg) |
| **叶 · 雪松枝头的针束** | **叶 · 秋日的红枫** |
| [![雪松的针叶从枝头向四周展开](Highlights/17.10/vein.jpg)](Highlights/17.10/vein.jpg) | [![午后，阳光照亮红枫的裂叶](Highlights/17.10/leaf.jpg)](Highlights/17.10/leaf.jpg) |

点开可看大图。以上五幅用 Blender Cycles 拍摄，按机位调整了日照、林雾、景深和补光。两幅「风」取自模型中花瓣与落叶的实际飘落轨迹。下文的紫藤长廊、鹿鸣湖和图书馆均为 Unity 17.10 实机画面。

**花木与四季**

- 春天到紫藤架下和教学楼 A 旁看落花，秋天沿西门梧桐路看落叶。夏季偶有青叶和月季花瓣，冬季停止生成新落物。按 F6 输入 `季节 春` 或 `季节 秋` 可切换季节。
- 阵风吹过时，枝梢、叶柄、花穗与草尖依次摆动。花叶从枝头飘下，翻转、触地、轻弹、滑动后逐渐消退。七类落物使用 10,155 个经过地形校验的候选位置，按 718 个区域分时触发。轨迹预先计算，车辆与行人不会改变落点。
- 近景使用 53 种植物部件原型，分别制作弯曲的叶片、花瓣和针叶。樱花补齐瓣缘缺口、透光和树皮横纹，紫藤区分旗瓣、翼瓣、龙骨瓣与花苞。荷叶呈放射状叶脉，梧桐与榉树的叶缘、反光各有区别。
- 重排草地和灌木的疏密、朝向与高度，补齐草坡、路沿和树池的过渡。南门绿篱的顶部与转角添了细梢，生活区圆岛的雪松长出放射状针束。西门 40 株挡路的植物移回绿地。
- 根据窗格、外机和方树池校正教学楼 A 旁四株樱花的 52 条主枝和 87 株低篱，让花枝伸向路面。

[![紫藤长廊，近处的花穗和卷曲花瓣](Highlights/17.10/wisteria.jpg)](Highlights/17.10/wisteria.jpg)

**建筑与场地**

- 南门重排校名墙板缝，修圆石球和石座磨边，校正湖边校训石的坡面、刻字与路沿。按轴线和断面修整了校园内 895 段柱身、柱头等圆形构件的轮廓。
- 鹿鸣湖畔依据外柱间距收窄宣德亭匾额和金字，修正檐下回纹、钉帽、对岸树冠、灌木、窗帘和玻璃反光。
- 操场看台前两对外柱移出跑道，柱顶重新接到屋架。校准体育馆网架、斜撑、两翼、幕墙和临湖转角，调整场地线漆磨损与馆内南看台的暗红色踏步。南看台保留在三楼高度。
- 行政楼按实拍调整西墙六排成对短窗、南面五扇小方窗和转角挑台。报告厅重排雨棚吊点，移除南墙上推测的装饰，恢复校风、学风、教风题字。
- 第一食堂校正圆柱、横梁、灯具和三级台阶。艺术中心调整台前音箱、台裙、侧墙、木质椅背与灰蓝座垫。实验楼首层重做水磨石，阶梯教室调整二层半圆廊内圈与广场。

[![鹿鸣湖，荷叶与夏日倒影](Highlights/17.10/lake.jpg)](Highlights/17.10/lake.jpg)

**教学楼与阅览空间**

- 中庭重排铺地嵌条、板缝和点石。教学楼 A、B 各五层的走廊两端补齐男女卫生间，共 40 间。男厕靠近楼梯，A 楼北男南女，B 楼南男北女。
- A 楼西端保留原梯，东端楼梯移至短走廊尽头，梯段沿南北方向。B 楼西端去掉重复楼梯，东端改为东西向。同步校正平台与走廊的通行。
- 按实拍补齐隔间、钢槽、蹲便、百叶、冲水管线、地漏、洗手台、镜面和瓷砖。女厕按描述把小便槽一侧改成隔间。没有实测尺寸的区域按照片和现有开间估算。
- 教室绿色注塑课桌呈细哑光，图书馆弧形阅览桌顺着木纹反光。阅览区补上 14 处照明，调整地坪的磨砂质感与漫反射。

[![图书馆，弧形阅览桌与木纹](Highlights/17.10/library.jpg)](Highlights/17.10/library.jpg)

**光影、材质与漫游**

- 高画质下，林间光束随树冠和建筑遮挡变化。Blender 在两片林地设置局部体积，Unity 根据方向光阴影与场景深度计算受光区域。室外补光考虑朝向、遮挡和地表反射。
- 通过法线、粗糙度与微表面纹理区分石英晶粒、凿槽、金属字、砖缝、纸张和玻璃。对照实拍在窗下、墙脚、腰线和楼梯处补上局部流痕与磨损，减弱远处细纹的闪烁。Unity 环境反射采样位置增加到 22 处。
- 修复西门石球旁的误爬升和转头时树冠突然消失。按空间和材质分组绘制，精简网格索引。室内可跳过楼板完全遮住的树冠，单独保留投影。远景使用简化枝叶。
- 近景筛选开销降低，独立花叶和光照增加了显卡负载。RTX 5060 Laptop 在 1080p、最高画质、8× MSAA 下的固定机位帧率中位数为常用视角 33.58 帧/秒、植被近景 33.28 帧/秒，均低于 17.9。

### v17.6.1 · 云游盐中

- 新增[在线漫游](https://frozenlake07.github.io/YCZX-Unity-Campus/)和[两种离线 HTML](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/tag/v17.6.1)，两版均保留 72 个导览地点、四季和天气。
- 更新 87 间教室的课表。每天下午五节，周三、周五下午第四节为体活课。其他时段为模拟排课。

### v17.6 · 网页漫游

[版本详情](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/tag/v17.6) · [网页源码和复建说明](Web/开发说明.md)

- 新增网页版，支持切换四季、时段和天气。可在西门梧桐路、鹿鸣湖和紫藤长廊等地点间切换。
- 调整大平台、大数据中心和校史馆，接通行政楼与报告厅之间的门厅。更新教学楼、课桌和阅览区。

### v17.5 · 花廊盛放与樱花近景

[下载 Windows 版 v17.5](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.5/YCZX-Unity-Campus-v17.5-Windows-x64.zip) · [下载 Blender 模型 v17.5](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.5/YCZX-Blender-Campus-v17.5.zip) · [版本详情](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/tag/v17.5)

- 重做教学楼 A 旁的粉樱、半圆连廊和鹿鸣湖畔的白花。近看能看到花瓣上的细脉、卷边和花蕊，夏秋有独立的展叶层。
- 沿教学楼入口、白廊、弯道和廊尾补入 3,560 串紫藤，让花穗从梁架内外错落垂下。按 `F6` 选春季可看盛花。
- 把教学楼前的砖格接过缓坡，重铺樱花路转角和白廊东侧坡口，拓宽八角亭东口与圆形场地之间的步道。

### v17.4 · 春日紫藤与樱花

[下载 Windows 版 v17.4](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.4/YCZX-Unity-Campus-v17.4-Windows-x64.zip) · [下载 Blender 模型 v17.4](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/download/v17.4/YCZX-Blender-Campus-v17.4.zip) · [版本详情](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/tag/v17.4)

- 从教学楼到弯道和廊尾，重做紫藤长廊的木架、老藤、花穗、长椅和花池。重新铺设廊下石板与亭内地面，修整坡口和砖缝。
- 校正教学楼 A 旁的粉樱、半圆连廊和鹿鸣湖畔的白花树，补充近景花瓣、花苞和花蕊。按 `F6` 切换到春季即可赏花。
- 调整湖岸植被、林荫路树冠和教学楼玻璃，减轻移动时的闪烁。此版 `Campus.lum` 为 1,308,346,032 字节，约 1,248 MiB。

### [v17.3](https://github.com/FrozenLake07/YCZX-Unity-Campus/releases/tag/v17.3) · 校园实景校准

- 调整教学楼窗洞、楼梯、体育馆看台、校园铺装和夜间照明，补充湖畔植物、校园周边远景与实景对照机位。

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

## 当前问题

- **场景还原**　部分室内尺寸根据照片估算，教室开间、桌椅间距等细节可能与实景有出入。

                因为缺乏对应素材导致如下问题
                在实验楼，体育馆，艺术中心片区存在较多错误，食堂没有经过校验（因为我很少去）
                这不代表别的地方没有错误，实际上很多细节也有较大出入
- **碰撞范围**　小件家具、球网和围栏使用简化的碰撞模型，实际能走到的位置可能与画面中的边缘略有偏差。
- **远景植被**　为了保持漫游流畅，远处的树冠使用平面贴图。飞行俯瞰时，树冠的立体感会减弱。

                其实近景植被也没多精细，还是要再push一下AI
- **部分建模重叠导致产生高频抖动**

如果你发现哪处存在问题，非常欢迎在 [Issues](https://github.com/FrozenLake07/YCZX-Unity-Campus/issues) 或者找1812143231@qq.com，留下**地点和具体差异**。***要是有对应的素材就更好了***遇到运行问题时，请附上版本号、操作步骤和截图。


## 未来期望

- [ ] 参考更多素材，完善基本模型
- [ ] 补充更多可进入的室内空间
- [ ] 改善远处植被的显示效果，尽可能还原盐中的美丽风景
- [ ] 制作服务器版，线上其乐融融回盐中

## 素材来源

| 素材 | 来源与用途 |
| --- | --- |
| 校园模型 | 使用 AI 辅助建模，在 Blender 中制作并导出到 Unity。部分建筑内部尺寸参考校园影像估算。 |
| 路面、墙面与树皮 | Poly Haven 的 [Asphalt 02](https://polyhaven.com/a/asphalt_02)、[Concrete Wall 004](https://polyhaven.com/a/concrete_wall_004)、[Bark Platanus](https://polyhaven.com/a/bark_platanus) 等。 |
| 天空环境贴图 | Poly Haven 的 [Kloofendal 38d Partly Cloudy](https://polyhaven.com/a/kloofendal_38d_partly_cloudy_puresky)、[Spruit Sunrise](https://polyhaven.com/a/spruit_sunrise) 和 [Qwantani Dusk 2](https://polyhaven.com/a/qwantani_dusk_2_puresky)。 |


## 授权范围

- **Unity 工程**　采用 [MIT 许可证](LICENSE)。分发软件或其实质部分时，请保留版权和许可声明。
- **Blender 校园模型**　按 [CC0 1.0](LICENSES/CC0-1.0.txt) 开放，可修改、再发布和商用，无需署名。导出到 Unity 中的相应模型数据同样适用。
- **照片**　排除在上述 MIT 和 CC0 之外，包括嵌入模型或应用程序中的副本。相关权利由各权利人保留。
- **第三方素材**　沿用各自的条款。上表中的 Poly Haven 素材采用 [CC0](https://polyhaven.com/license)。

详见[项目授权范围说明](LICENSING.md)。模型压缩包也附有 `NOTICE.txt` 和 `CC0-1.0.txt`。

## 致谢和其他
        非常感谢为我提供素材的同学，感谢OpenAI在我想整活的时候恰好发布了6.3 Astra这个强大的模型
 **另外，欢迎在steam创意工坊订阅CS地图[盐城中学-鹿鸣湖行动](https://steamcommunity.com/sharedfiles/filedetails/?id=3856772705)**
