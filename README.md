# Anemoiapolis Chapter 1 修改器 / Trainer

《Anemoiapolis Chapter 1》(Steam AppID 1522960 · Unity 2021.3.11f1 Mono · HDRP) 的 BepInEx 5 插件式修改器，中英文界面。

## 安装

把压缩包内容合并到游戏目录：

```
D:\steam\steamapps\common\AnemoiapolisChapter1\
├── winhttp.dll
├── doorstop_config.ini
├── .doorstop_version
├── 启动修改器.bat          ← 双击即可：自动部署 + 启动
└── BepInEx\
    ├── core\ ...
    └── plugins\AnemoiaTrainer.dll
```

也可以直接双击 `启动修改器.bat`，它会自动找到游戏目录、部署文件并启动游戏。

进入关卡后按 **M** 打开菜单。

## 热键

| 键 | 功能 |
| --- | --- |
| **M** | 打开 / 关闭菜单（打开时自动释放鼠标） |
| V | 显示 / 隐藏顶部 HUD |
| F | 穿墙 / 飞行开关 |
| G | 复制准星瞄准的物体 |
| B | 删除上一个放置物 |
| K | 在准星处放点光源 |
| J | 随身光源 |
| H | 混乱模式 |
| N | 回主菜单 |
| P / O | 记录 / 回传位置 |
| Insert / Home | 向前传送 8m / 30m |
| PgUp / PgDn | 上升 / 下降 1.5m |
| `[` / `]` | 移动速度 −/+ |
| End / Del | 清光源 / 清物体 |
| Esc | 关闭菜单 |

游戏会过滤 F1–F12，所以热键全部避开 F 键。

### 穿墙中

| 键 | 动作 |
| --- | --- |
| W A S D | 沿视角前后左右平移 |
| Q / E | 上升 / 下降 |
| Shift | 三倍速 |

穿墙时不受重力影响，可以自由上下前后左右移动。

## 功能

**移动** — 移动速度（改写 `NewPlayerFPS.speed`）、飞行速度、重力（可归零漂浮）、穿墙/自由飞行、位置记录回传、准星传送、垂直升降

**光源** — 场景光源颜色与强度覆盖（关闭时完整还原）、放置点光源 / 聚光灯（HDRP `HDAdditionalLightData`）、随身光、开关场景光源、环境光、雾密度

**画面** — FOV 30–140、远裁剪 50–3000m、渲染缩放 0.4–1.0、帧率上限 0–360、垂直同步、阴影、抗锯齿（关 / FXAA / TAA / SMAA）

**放置** — 立方体 / 球体 / 圆柱、复制准星物体（自动禁用副本上的游戏逻辑）、召唤场景素材、旋转缩放删除

**场景** — 扫描出全部 21 个关卡，点击直接进入；上一关 / 下一关 / 回主菜单；带筛选框

**趣味** — 时间缩放 0.05–4×、幽灵 AI 五项参数（攻击性 / 最低速度 / 转向速度 / 追击距离 / 橡皮筋）、冻结幽灵、召唤幽灵、抓钩射程、发射自己、弹幕、全体物理化、爆炸、注水排水、混乱模式

## 技术说明

- **注入方式**：BepInEx 5.4.23.6 + 官方 UnityDoorstop 4.6（`winhttp.dll` 代理）。自己写的 `UnityPlayer.dll` 代理会让游戏崩溃，因为 Unity 会从两个路径加载同一个 DLL。
- **安装时机**：BepInEx 的 `Awake` 在 Unity 构建首个场景时运行，此时创建的 GameObject 会随旧场景卸载而收不到 `Update`。所以组件改在 `SceneManager.sceneLoaded` 中创建，并显式 `MoveGameObjectToScene`。
- **字段访问**：全部经反射（`GameReflect`）。字段清单来自对 `Assembly-CSharp.dll` 的元数据解析（244 类型 / 1468 字段 / 1378 方法）；游戏更新改名时对应功能静默失效而不是崩溃。
- **输入**：游戏用新版 Input System 且禁用了旧接口，热键读取优先走 `Keyboard.current`，旧接口只在不抛异常时兜底。
- **菜单鼠标**：打开菜单时把 `Cursor.lockState` 设为 `None` 并每帧重申，关闭时还原。

## 构建

```
src\trainer\build.cmd
```

需要本地 .NET 8 SDK 的 Roslyn 编译器，针对游戏自带的 `mscorlib` / `UnityEngine` / HDRP 程序集和 `BepInEx.dll` 编译。

## 卸载

删除游戏目录下的 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`启动修改器.bat` 和 `BepInEx` 文件夹即可完全恢复。修改器不改动任何游戏本体文件。

## 许可

仅供单人离线使用。
