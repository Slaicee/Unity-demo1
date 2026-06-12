# Swallow — Unity 3D 收集游戏项目总结

> 一个 Unity 3D 学习实践项目，涵盖角色控制（手动/NavMesh双模式）、金币收集系统、小地图渲染、AssetBundle 加载验证等功能。项目采用模块化设计，各系统通过 `[SerializeField]` 注入依赖，松耦合、易扩展。

---

## 目录

1. [项目结构](#1-项目结构)
2. [玩家系统](#2-玩家系统)
3. [金币系统](#3-金币系统)
4. [导航寻路系统](#4-导航寻路系统)
5. [小地图系统](#5-小地图系统)
6. [AssetBundle 系统](#6-assetbundle-系统)
7. [编辑器工具](#7-编辑器工具)
8. [技术要点总结](#8-技术要点总结)

---

## 1. 项目结构

```
Assets/
├── Prefabs/
│   ├── Player.prefab          # 玩家预制体
│   ├── Coin.prefab            # 金币预制体（标记为 AB 包名 "coin"）
│   └── NavIndicator.prefab    # 导航点击指示器
├── Scenes/                    # 场景文件
├── Scripts/
│   ├── PlayerMovement.cs      # 玩家移动（手动 + NavMesh 双模式）
│   ├── PlayerStamina.cs       # 体力系统
│   ├── StaminaBarUI.cs        # 体力条 UI
│   ├── CameraFollow.cs        # 手动模式摄像机跟随（第一/三人称）
│   ├── Coin.cs                # 金币实体（旋转、浮动、触发拾取）
│   ├── CoinCollector.cs       # 金币收集器（计数、音效、粒子）
│   ├── CoinCounterUI.cs       # 金币计数 UI
│   ├── CoinSpawner.cs         # 金币生成器（区域随机、射线贴地、距离剔除）
│   ├── NavModeHandler.cs      # 导航模式切换与控制
│   ├── NavPathRenderer.cs     # NavMesh 路径可视化（LineRenderer）
│   ├── NavIndicator.cs        # 导航点击指示器（消融动画）
│   ├── MinimapCamera.cs       # 小地图正交摄像机
│   ├── MinimapIcon.cs         # 小地图图标标记
│   ├── ABTestLoader.cs        # AB 包运行时加载验证
│   └── Editor/
│       ├── AssetBundleBuilder.cs   # AB 包构建工具
│       └── NavMeshBaker.cs         # NavMesh 烘焙工具
├── StreamingAssets/           # 构建输出的 AssetBundle 文件
│   ├── coin                   # coin AssetBundle
│   └── ...
└── Shaders/                   # 自定义 Shader
```

---

## 2. 玩家系统

### 2.1 PlayerMovement — 双模式移动控制

**文件**: `Scripts/PlayerMovement.cs`

#### 实现思路

玩家移动采用**手动模式**和**NavMesh 导航模式**双模式设计，通过 `IsNavMode` 属性切换。两种模式共享同一套 Rigidbody 物理驱动，保证移动手感一致。

- **手动模式**: WASD 平移 + 鼠标水平旋转 + Space 多段跳
- **导航模式**: 鼠标右键设置目标点，NavMeshAgent 计算路径，手动提取 `desiredVelocity` 驱动 Rigidbody

关键设计决策：NavMeshAgent 设置 `updatePosition=false, updateRotation=false`，将位置和旋转的控制权完全交给 Rigidbody 物理系统，避免 Agent 与物理系统冲突。

#### 代码分析

```
核心架构:
┌─────────────────────────────────────────┐
│              PlayerMovement              │
│                                         │
│  Update()          FixedUpdate()        │
│  ├─ 冲刺输入判断    ├─ 地面检测          │
│  ├─ 手动: WASD+鼠标 ├─ IsNavMode?        │
│  └─ 导航: (无)      │  ├─ FixedUpdateNav()│
│                      │  └─ FixedUpdateManual()
│                      └─ 跳跃处理          │
└─────────────────────────────────────────┘
```

**关键代码段**:

- `FixedUpdateManual()` — 手动模式：用 `rb.MoveRotation` 控制朝向，直接设置 `rb.velocity` 的水平分量，保留 Y 轴重力速度
- `FixedUpdateNav()` — 导航模式：`agent.nextPosition = rb.position` 同步 Agent 与物理位置，从 `agent.desiredVelocity` 提取速度向量
- `SetNavModeActive()` — 模式切换：进入时 `agent.Warp()` 校准位置，退出时 `agent.ResetPath()`

**设计亮点**:
- 多段跳 (`maxJumpCount`) 而非传统二段跳，通过 `jumpCount` 计数器 + 着地重置实现
- 使用 `Physics.CheckSphere` 而非 `OnCollisionStay` 做地面检测，更稳定可靠

### 2.2 PlayerStamina — 体力系统

**文件**: `Scripts/PlayerStamina.cs`

#### 实现思路

基于时间的资源管理系统。冲刺时消耗体力，停止冲刺后延迟恢复。引入 **"力竭"（Exhausted）状态**：体力耗尽后必须恢复到一定比例才能再次冲刺/跳跃，防止玩家无限连点利用短暂恢复。

#### 代码分析

**状态机**:

```
        sprintDrain > 0
  [正常] ───────────────► [消耗中]
    ▲                        │
    │ regenDelay后恢复       │ 体力归零
    │                        ▼
    └─────────────────── [力竭]
         恢复到 >50% 解除
```

**关键参数**:
| 参数 | 默认值 | 说明 |
|------|--------|------|
| `maxStamina` | 100 | 最大体力 |
| `sprintDrainRate` | 25/s | 冲刺消耗速率 |
| `jumpCost` | 30 | 跳跃固定消耗 |
| `regenRate` | 20/s | 恢复速率 |
| `regenDelay` | 0.5s | 停止冲刺后延迟恢复 |
| `exhaustedRecoveryRatio` | 0.5 | 力竭恢复阈值 |

**设计亮点**:
- 属性封装：`CanSprint` / `CanStartSprint` / `CanJump` / `IsExhausted` 通过属性计算，避免状态同步错误
- `minSprintThreshold` (15) 防止玩家在极低体力时起跑即停，提升体验

### 2.3 CameraFollow — 摄像机跟随（第一/三人称）

**文件**: `Scripts/CameraFollow.cs`

#### 实现思路

Tab 键切换第一/三人称视角。第一人称使用头部偏移量（`y=1.7`），第三人称使用斜后方偏移量（`y=2, z=-4`）。鼠标垂直移动控制俯仰角（pitch），水平旋转跟随玩家 Rigidbody。

#### 代码分析

**关键点**:
- 使用 `Rigidbody.position/rotation` 而非 `Transform`，保证物理插值模式下的平滑性
- 第三人称位置使用**指数平滑** (`1 - exp(-followSpeed * dt)`)，帧率无关且无过冲
- 第一人称位置直接设置（无插值），避免延迟导致的晕眩感

### 2.4 StaminaBarUI — 体力条 UI

**文件**: `Scripts/StaminaBarUI.cs`

#### 实现思路

使用 `Image.fillAmount` + `Mathf.MoveTowards` 实现平滑过渡。颜色分三段插值：绿(>50%) → 黄(25-50%) → 红(<25%)。

**设计亮点**: 使用 `displayPercent` 平滑变量独立于实际值，避免体力突变时的视觉跳变。

---

## 3. 金币系统

### 3.1 Coin — 金币实体

**文件**: `Scripts/Coin.cs`

#### 实现思路

金币是场景中的可收集物品。每帧绕 Y 轴旋转 + 正弦波上下浮动，视觉上呈现悬浮旋转效果。使用 `OnTriggerEnter` 检测玩家碰撞，触发 `UnityEvent<Coin> OnCollected` 事件后自毁。

**关键设计**: 使用 `UnityEvent` 而非直接引用 `CoinCollector`，解耦金币与收集逻辑——任何系统都可以订阅收集事件。

**浮动算法**: 在 `Start` 中记录初始位置，每帧用 `sin(Time.time * frequency + randomOffset)` 计算偏移。`randomOffset` 确保多个金币浮动相位不同，不会"齐步走"。

### 3.2 CoinSpawner — 金币生成器

**文件**: `Scripts/CoinSpawner.cs`

#### 实现思路

核心挑战：在复杂地形（高低差、桥梁、水面）上正确放置金币。解决方案：

1. **区域限定**: 配置多个 `spawnZones`（支持 Collider bounds 或点半径）
2. **射线贴地**: 从区域上方 100m 向下射线，命中 `terrainLayer` 即为有效位置
3. **高度过滤**: 拒绝比玩家高出 `maxHeightAbovePlayer` 的位置
4. **距离剔除**: 每帧检查金币与玩家距离，超出 `cullDistance` 则销毁并补充
5. **定期补充**: 每 `respawnInterval` 秒补充到 `maxCoinsInWorld` 数量

**设计亮点**:
- `CullDistantCoins()` 保证金币始终分布在玩家周围可达范围
- `TrackCoinLife()` 协程追踪金币生命周期，金币销毁时自动从 `activeCoins` 移除
- `GetRandomPointInZone()` 优先使用 Collider.bounds，回退到圆形随机

### 3.3 CoinCollector — 金币收集器

**文件**: `Scripts/CoinCollector.cs`

#### 实现思路

挂载在玩家上，提供 `Collect(Coin)` 方法由 Coin 的 `OnCollected` 事件调用。负责：累加计数 → 播放音效 → 播放粒子 → 触发 `OnCountChanged` 事件通知 UI。

**设计亮点**: 使用 `UnityEvent<int>` 而非直接引用 UI，符合观察者模式，UI 可独立替换。

### 3.4 CoinCounterUI — 金币计数 UI

**文件**: `Scripts/CoinCounterUI.cs`

#### 实现思路

使用 `Mathf.SmoothDamp` 实现计数的平滑缓动效果（类似老虎机数字滚动）。`countUpDuration` 控制过渡速度。

---

## 4. 导航寻路系统

### 4.1 整体架构

```
用户输入 (鼠标右键)
    │
    ▼
NavModeHandler.TrySetDestination()
    │
    ├── Raycast 获取点击世界坐标
    ├── NavMesh.SamplePosition 投影到 NavMesh
    ├── PlayerMovement.SetNavDestination() → NavMeshAgent.SetDestination()
    └── SpawnClickIndicator() 生成指示器
    │
    ▼
PlayerMovement.FixedUpdateNav()
    │
    ├── agent.nextPosition = rb.position  (同步)
    ├── 提取 agent.desiredVelocity
    └── rb.velocity = desiredVelocity → Rigidbody 驱动移动
    │
    ▼
NavPathRenderer (LateUpdate)
    │
    └── LineRenderer 绘制 agent.path.corners
```

### 4.2 NavModeHandler — 导航模式控制器

**文件**: `Scripts/NavModeHandler.cs`

#### 实现思路

Ctrl 键切换手动/导航模式。进入导航模式时：
- 切换摄像机（主摄像机 → 俯视导航摄像机）
- 释放鼠标指针（`CursorLockMode.None`）
- 激活 NavMeshAgent
- 鼠标悬停时实时绘制预览路径

#### 代码分析

**摄像机切换逻辑**: 进入导航模式 `mainCamera.enabled = false; navCamera.enabled = true`，退出时反向操作。导航摄像机固定在玩家上方 40m 俯视。

**路径预览**: `UpdatePathPreview()` 每帧从鼠标位置发射射线 → `NavMesh.SamplePosition` 投影 → `NavPathRenderer.ShowPreview()` 绘制蓝色预览路径。

### 4.3 NavPathRenderer — 路径可视化

**文件**: `Scripts/NavPathRenderer.cs`

#### 实现思路

使用 `LineRenderer` 绘制两种路径：
- **预览路径**（浅蓝色）: 鼠标悬停时通过 `NavMesh.CalculatePath` 计算
- **活跃路径**（金色）: 读取 `agent.path.corners` 实时绘制

**设计要点**:
- Y 轴微抬 `pathYOffset=0.15` 避免与地面 z-fighting
- 使用 `Sprites/Default` 材质 + `Tile` 纹理模式
- `LateUpdate` 中更新，确保路径数据已就绪

### 4.4 NavIndicator — 点击指示器

**文件**: `Scripts/NavIndicator.cs`

#### 实现思路

右键点击后在目标位置生成指示器，通过 Shader 属性 `_Progress`（0→1）驱动消融动画，到达 `lifetime` 后自毁。

**设计要点**: 使用 `MaterialPropertyBlock` 替代方案——直接操作 `material` 实例（自动创建副本），销毁时清理避免内存泄漏。

---

## 5. 小地图系统

### 5.1 渲染原理

```
┌──────────────────────────────────────────────┐
│  1. MinimapCamera (正交, 90°俯视)             │
│     cullingMask = "Minimap" 图层              │
│     渲染目标 = RenderTexture (256×256)         │
│                       │                       │
│                       ▼                       │
│  2. RenderTexture                             │
│                       │                       │
│                       ▼                       │
│  3. UI Canvas → RawImage (显示RenderTexture)   │
│                                               │
│  MinimapIcon: 创建 Minimap 图层子物体          │
│  → 子物体上的 SpriteRenderer 被小地图相机渲染  │
└──────────────────────────────────────────────┘
```

### 5.2 MinimapCamera — 小地图摄像机

**文件**: `Scripts/MinimapCamera.cs`

#### 实现思路

正交摄像机在玩家正上方垂直俯视，只渲染 "Minimap" 图层。

**性能优化**: `reduceFrameRate` + `updateEveryNFrames=4` —— 小地图每 4 帧更新一次位置，对于 256×256 分辨率完全无感知差异。

**缩放**: 鼠标滚轮调整 `orthographicSize`（10~50），控制可视范围。

### 5.3 MinimapIcon — 小地图图标

**文件**: `Scripts/MinimapIcon.cs`

#### 实现思路

挂载到任意需要在小地图显示的物体上。在 `Start` 中创建子物体：
1. 设置图层为 "Minimap"
2. 子物体面朝上（`Euler(90,0,0)`）
3. 添加 `SpriteRenderer`，使用指定 Sprite 或程序生成圆形

**设计亮点**: 不修改物体本身图层，通过子物体隔离——父物体保持原有图层和渲染行为。程序化圆形纹理生成（`CreateCircleSprite`）避免必须指定图标素材。

---

## 6. AssetBundle 系统

### 6.1 概述

项目包含一个最小化的 AssetBundle 构建与加载验证流程。目前只有 **coin** 一个 AB 包，包含 Coin.prefab 单一资源。

### 6.2 AssetBundleBuilder — 编辑器构建工具

**文件**: `Editor/AssetBundleBuilder.cs`

#### 实现思路

菜单栏 `Tools > Build AssetBundles` 一键构建：

1. 确保 `StreamingAssets` 目录存在
2. 自动给 `Assets/Prefabs/Coin.prefab` 设置 AssetBundle 标签 "coin"
3. 调用 `BuildPipeline.BuildAssetBundles()` 输出到 `StreamingAssets`
4. 打印构建清单

**构建参数**: `StandaloneWindows64`, `BuildAssetBundleOptions.None`

### 6.3 ABTestLoader — 运行时加载验证

**文件**: `Scripts/ABTestLoader.cs`

#### 实现思路

按 T 键触发验证流程：

```
T键按下
  │
  ▼
StartCoroutine(LoadAndSpawn())
  │
  ├── 1. AssetBundle.LoadFromFileAsync(streamingAssets/coin)
  ├── 2. coinBundle.LoadAssetAsync<GameObject>("Assets/Prefabs/Coin.prefab")
  └── 3. Instantiate(prefab) → 场景中生成 Coin
```

**设计要点**:
- 协程异步加载，不阻塞主线程
- 重复按 T 时先卸载旧 AB（`Unload(false)` 保留已实例化对象），再加载新 AB
- `OnDestroy` 中 `Unload(true)` 彻底清理

### 6.4 AB + Lua 热更新扩展方向

当前 AB 系统是最简验证版本，可作为以下扩展的基础：

| 扩展方向 | 说明 |
|---------|------|
| AB 管理器 | 封装加载/卸载/缓存/引用计数 |
| 版本管理 | version.json 比对，增量更新 |
| Lua 集成 | XLua CustomLoader 从 AB 加载 .lua.txt |
| 热更新流程 | 下载新AB → 卸载旧AB → 重载Lua → 无需重启 |
| 依赖管理 | AssetBundleManifest 解析 Bundle 间依赖 |

---

## 7. 编辑器工具

### 7.1 NavMeshBaker — NavMesh 烘焙工具

**文件**: `Editor/NavMeshBaker.cs`

菜单 `Tools > Bake NavMesh` / `Tools > Clear NavMesh`。封装 `NavMeshBuilder.BuildNavMesh()` 和 `ClearAllNavMeshes()`。

**安全措施**: `ValidateBake()` / `ValidateClear()` 在 Play 模式下禁用，防止运行时意外烘焙。

### 7.2 AssetBundleBuilder

见 [6.2 节](#62-assetbundlebuilder--编辑器构建工具)。

---

## 8. 技术要点总结

### 8.1 架构模式

| 模式 | 应用位置 | 说明 |
|------|---------|------|
| **依赖注入** | 全项目 | 通过 `[SerializeField]` 在 Inspector 中绑定，避免硬编码引用 |
| **观察者模式** | Coin → CoinCollector → UI | `UnityEvent` 解耦事件源与处理者 |
| **单例 (隐式)** | MainCamera | 通过 `Camera.main` 全局访问 |
| **策略模式** | PlayerMovement | `FixedUpdateManual` vs `FixedUpdateNav` |

### 8.2 Unity API 使用技巧

| 技巧 | 使用位置 | 说明 |
|------|---------|------|
| `Rigidbody.MoveRotation/Position` | PlayerMovement | 物理插值，比直接改 Transform 更平滑 |
| `Physics.CheckSphere` | PlayerMovement | 地面检测，比 OnCollisionStay 更可靠 |
| `NavMeshAgent.updatePosition=false` | PlayerMovement | Agent 不控制位置，由 Rigidbody 驱动 |
| `NavMesh.SamplePosition` | NavModeHandler | 将任意世界坐标投影到 NavMesh |
| `Mathf.SmoothDamp` | CoinCounterUI | 帧率无关的平滑过渡 |
| `1 - exp(-speed * dt)` | CameraFollow | 指数平滑，帧率无关 |
| `AssetBundle.LoadFromFileAsync` | ABTestLoader | 异步 AB 加载，不卡主线程 |
| `LayerMask + CullingMask` | MinimapCamera/Icon | 图层隔离渲染，性能高效 |
| `Material.SetFloat(_Progress)` | NavIndicator | Shader 属性驱动的消融动画 |
| `Texture2D.SetPixel + Sprite.Create` | MinimapIcon | 程序化生成纹理 |

### 8.3 性能优化

- 小地图降帧更新（每 4 帧一次）
- 金币距离剔除 + 数量上限控制
- LineRenderer 关阴影、关接收阴影
- AssetBundle 异步加载避免主线程阻塞

### 8.4 输入控制一览

| 按键 | 模式 | 功能 |
|------|------|------|
| WASD | 手动 | 移动 |
| 鼠标移动 | 手动 | 旋转视角（水平+垂直） |
| Space | 手动 | 多段跳 |
| Left Shift | 通用 | 冲刺 |
| Tab | 通用 | 第一/三人称切换 |
| Ctrl | 通用 | 切换导航模式 |
| 鼠标右键 | 导航 | 设置目标点 |
| Esc | 导航 | 退出导航模式 |
| T | 通用 | AB 包加载测试 |
| 鼠标滚轮 | 通用 | 小地图缩放 |
