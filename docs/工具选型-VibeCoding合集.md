# VibeCoding 工具合集 · 在宣传片里的可用性评估

> 结论先行：**核心 Already 到位（Remotion + FFmpeg）；唯一真正有增量价值的是 Three.js（1–2 个 hero 镜头）；Anime.js / Tween.js / Ammo.js / SuperCollider 对这支 90 秒产品片属于"能不用就不用"；TSL 只在做 3D 镜头时才需要。**

## 一、逐项判断（数据为 2026-12-01 实时）

| 工具 | 实时规模 | 在我们片子里能干什么 | 结论 | 理由 |
|---|---|---|---|---|
| **Remotion** | 77.0k★ · v4.0.548 | 逐帧编排、弹簧动效、字幕、音频、批量渲染 | ✅ **已采用** | 当前 `promo/` 工程就是它；每幕一个 React 组件，改文案重渲即可 |
| **FFmpeg** | 68.6k★ | 编码、混音、loudnorm、抽帧、拼段 | ✅ **已采用** | 已用它做 90s 配乐裁剪、-14 LUFS 归一、抽帧自检 |
| **Three.js** | 120.0k★ | 真实 3D：玻璃材质、景深、粒子、相机轨道 | ✅ **局部采用（1–2 镜）** | 幕 1 的"胶囊悬在桌面上方"和幕 6 的"岛屿收缩成点"用 CSS 3D 只能近似；真 3D 能做出体积感与真实反射。用 `@remotion/three` 逐帧驱动、`useCurrentFrame` 取值，保证确定性 |
| **Anime.js** | 75.3k★ | DOM/SVG 时间线动画、路径描边 | ⚠️ **不引入** | 它的能力（时间线、缓动、路径描边）Remotion + CSS 已覆盖；引入等于两套时间轴打架 |
| **Tween.js** | 10.2k★ | 数值缓动引擎 | ❌ **不引入** | 与 Remotion 的 `spring()`/`interpolate()` 完全重复 |
| **Ammo.js** | 4.6k★ | 3D 物理：重力、碰撞、反弹 | ❌ **不引入（本期）** | 物理"真"不等于"好看"：产品片要的是可控的过冲回弹，弹簧曲线比刚体模拟更好调；且 WASM 在逐帧渲染里易引入时序抖动（违反我们"确定性渲染"规则） |
| **TSL Textures** | Three.js 内模块 | 代码生成材质纹理（磨砂玻璃、噪点、纸纹） | ⏸️ **条件采用** | 只有做 3D 镜头时才需要；届时用 TSL 生成玻璃/纸材质，省掉贴图资源 |
| **SuperCollider** | 6.9k★ | 代码合成音频、颗粒合成、实时交互声 | ⏸️ **不采用（本期）** | 需要装客户端；我们的 SFX 已用 Python/numpy 合成（12 个音效 + 3 音品牌铃），且配乐用了 Mixkit 免费商用曲。除非要做"品牌专属音"（signature sound），否则不值得 |

## 二、真正值得做的事：给两个 hero 镜头加真 3D

**为什么 CSS 3D 不够**：我们现在用 `perspective + rotateY + 倒影` 模拟景深，静态帧能过，但一动就露馅——倒影不会随视角变化，玻璃没有折射，产品翻转时没有体积厚度。

**方案（Remotion + @remotion/three）**

| 镜头 | 3D 内容 | 收益 |
|---|---|---|
| 幕 1 开场 | 胶囊以真实厚度悬浮在暗色桌面上方；左上角一束体积光；地面有接触阴影与镜面反射；相机缓慢推近 + 3° 环绕 | 开场质感直接决定"是不是大厂片" |
| 幕 6 落版 | 岛体收缩成一个发光的点（真实球体 + 辉光），点再展开成品牌卡；周围粒子缓慢漂浮 | "收束落版"用真 3D 才有的体积感 |

**技术要点（保证确定性 + 可重复渲染）**
1. `useCurrentFrame()` 驱动所有动画，**不使用 `clock.getElapsedTime()`**
2. `Renderer` 每帧 `render()` 后由 Remotion 抓帧，`gl={{ preserveDrawingBuffer: true, antialias: true }}`
3. 材质用 PBR：`MeshPhysicalMaterial({ transmission: 0.9, roughness: 0.15, ior: 1.45 })` 做玻璃；`MeshStandardMaterial` + 环境贴图做桌面
4. 光照：一个 `DirectionalLight`（暖）+ 一个 `RectAreaLight`（窗光）+ `Environment` 贴图提供反射
5. 风险：headless WebGL 需要 `--gl=angle`（我们已在 `remotion.config.ts` 设置）✓；单帧渲染时长会增加约 3–5 倍，这两个镜头预算 15–20 分钟渲染

## 三、调整后的技术栈

```
素材层  Verjot --run shoot → 17 张 2× 透明底真机定帧 + 3 个 256px 应用图标
动效层  Remotion 4.0.548（主）+ @remotion/three（仅幕 1 / 幕 6 的 3D 段）
音频层  Mixkit 120BPM 免费商用曲 + Python/numpy 合成的 12 个 SFX（钉帧）
合成层  FFmpeg：loudnorm → -14 LUFS、h264 1080p30、faststart
检查层  抽帧自检 + 风格契约七条禁止/七条必须逐条核对
```

## 四、不采用的理由（写下来，避免以后反复讨论）

- **Anime.js / Tween.js**：与 Remotion 的时间轴与弹簧重复，多一套引擎 = 多一处不同步的 bug
- **Ammo.js**：物理真实感对产品片是负担；我们需要的"弹一下回弹两次"用 `spring(damping: 11)` 一次就调好，物理引擎要调质量/摩擦/恢复系数三组参数
- **SuperCollider**：音色上限确实更高，但本期 12 个音效已够用；如果以后要做"岛记开机的品牌音"，再单独起一个小工程用它合成
- **TSL**：跟着 Three.js 镜头走，做 3D 时再引入，不做就不引

## 五、下一步

1. 幕 1 按**新风格契约 + CSS 3D** 先出一版（快，30 分钟），你确认真机质感与节奏
2. 幕 1 定稿后，把开场 3 秒升级为 **Three.js 真 3D 版**做 A/B 对比，你选一个方向
3. 幕 6 落版同理
4. 其余四幕沿用 CSS 3D（成本低、可控、足够像样）
