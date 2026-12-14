# Insurgency: Heavy Combat Overhaul / 叛乱：鏖战

COOP Checkpoint Overhaul: Intense Combat Against Smarter, Harsher AI | More Grenades & Suppressive Fire | Play Solo, Host LAN Co-op or Run a Dedicated Server

合作检查点模式大改｜与更智能、更凶悍的敌方 AI 激战，体验更密集的手雷与火力压制｜本地单人、局域网合作、独立开服

[English](#english) · [中文说明](#中文说明) · [Windows ZIP / 下载](https://github.com/ishtli/Insurgency-Heavy-Combat-Overhaul/releases/latest) · [ModDB](https://www.moddb.com/mods/insurgency-lan-tactical) · [Gameplay / 实机演示](https://youtu.be/UuXXtr9oeoQ)

## English

In this Checkpoint mod for Insurgency (2014), enemy bots listen for gunfire and share your last known position. Some keep firing at the corner you just left while others throw grenades. Move out of sight and their information can go stale. You can raise tactical difficulty without making the bots more accurate.

Play solo on your PC, start a LAN game or run a dedicated server without launching the game client. **Friendly AI is unfinished. Following and cover are still unreliable.**

Anyone can fork, modify, maintain and distribute the project code under [GPL-3.0-or-later](LICENSE). Third-party work keeps its original licenses and credits. The v1.1.0 download still uses the former name, Insurgency LAN Tactical.

### Steam Workshop support

Subscribe to these four Steam Workshop items and let Steam finish downloading them. The launcher reads the local subscriptions after **Refresh Downloads** and generates runtime adapter settings; it does not execute subscribed CFG files or modify the downloaded items.

| Workshop item | Subscribe | Used for |
| --- | --- | --- |
| 35 Angry Bots | [Steam Workshop 859127166](https://steamcommunity.com/sharedfiles/filedetails/?id=859127166) | Base gameplay, equipment and assets |
| Realistic bots | [Steam Workshop 3754471128](https://steamcommunity.com/sharedfiles/filedetails/?id=3754471128) | Bounded perception parameters |
| BR.1 – 35 Angry Bots Patch | [Steam Workshop 1494536195](https://steamcommunity.com/sharedfiles/filedetails/?id=1494536195) | Enemy loadout definitions |
| TCE – The Co-Op Experience | [Steam Workshop 2752265980](https://steamcommunity.com/sharedfiles/filedetails/?id=2752265980) | Weapon categories and behavior definitions |

The ZIP does not redistribute game or Workshop assets. This project has no separate Workshop ID, and automatic distribution of its generated adapter to another client has not passed two-client testing. See [DEPENDENCIES.md](docs/DEPENDENCIES.md) for sources and licenses.

### Project and features

**Insurgency: Heavy Combat Overhaul 1.1.0** is a Windows launcher and SourceMod gameplay helper for **Insurgency (2014), Steam App 222880**. It builds on the public 35 Angry Bots Workshop package. This is not a Sandstorm mod or an exact reproduction of a private server.

The project prioritizes locally tested single-player co-op. A 1–4 player LAN workflow is intended, but multi-client resource distribution and every map's restart/spawn behavior are not fully validated.

New in 1.1.0: the status panel shows separate **defense-success remaining time** and **enemy-occupation remaining time**, with pause reasons. Living human players or friendly Bots count as defenders; a contested or empty point pauses both clocks. Success uses the current native counterattack duration; enemy-exclusive occupation retains its separate 180-second failure threshold. Shooting 0–10 and Tactics 0–6 remain independent (default 3 / 4). The read-only gameplay `Default` uses friendly supply 25, enhanced enemy supply 32, **flash : frag 1 : 2, bullet damage 100%, frag damage 50%**. Ratios 1:1, 3:4, 4:3, 1:2, 2:1, 1:3 and 3:1 affect both enemy loadout preference and selection. Finite inventory slots are rounded; unavailable types fall back. Friendlies prefer frags independently. Damage percentages accept 0–100 and only scale the specified enemy damage against the security team.

New human arrivals deploy after choosing a class/loadout, inheriting the highest remaining quota among existing humans. Reconnecting identities retain their own quota. Humans plus friendly Bots are capped at four; human arrivals displace Bots. Friendly Bots remain capped at two.

- Checkpoint map selection, saved profiles with readable JSON filenames, load/save/import/export/delete, independent AI difficulty, enemy count and friendly bots. The default profile is `TacticalRehearsal-Main`: Contact, 20 enemies, 2 friendlies, shooting 3, tactics 4, 10 rounds, 5 extra starting lives, carry the highest allowance, and +1 life per retry. Friendly fire, virtual LAN compatibility and logs are on.
- Native AB shooting 0–3 and softer-to-stronger custom shooting 4–10. Accuracy is remapped upward by two grades below 10; reaction is never slower than the former grade-5 floor. **`impossible`** retains the top aim parameters; human skill equivalence is not claimed.
- Independent **Shooting 0–10** and **Tactics 0–6** selectors and votes. Changing one preserves the other. Native shooting 0–3 can use every enhanced tactical grade without enabling the custom aiming controller. Tactical 0 is the lowest enhanced grade, not an off switch. Old tactical 4–10 is displayed as 0–6 while preserving saved behavior.
- Individual extra-respawn quotas, opening allowance 0–10, fixed or highest-allocated quota at the next objective.
- Failed attacks and defenses restart the attack on that objective, add the configured allowance and refill personal quotas. Attack-to-defense preserves remaining lives.
- Persistent HP, armor tier, enemy count, lives and objective status; kill confirmation only.
- Enemy-exclusive defense timer, votes, friendly-bot management and safer fallback spawn locations.
- Collision/ground-checked local recovery for blocked bots, preserving known cover. At most two informed enemies attempt a short post-blast push, with difficulty-dependent delay and aborts for blocked routes or incoming fire.
- Friendly shooting grades map enemy 4/5/6 to friend 4, then enemy 7/8/9/10 to friend 5/6/7/8. Follow and gun cover take priority. A route corridor permits side lanes and shortcuts; predictive spacing, yielding and bounded backtracking avoid crowding without larger collision hulls. Rear/side sectors retain coverage. Committed throws use stock voice plus text warning about 0.1 seconds before actual release. Friendlies prioritize frags. Landing-point clearance considers current teammate positions, not a blast exclusion radius or future player movement.
- A home-page logging switch, actor states and AI decision/grenade events, automatic 64 MiB rotation and one ZIP export containing all same-session parts and offline summaries. No automatic uploads.

Friendly and enemy reports stay within their teams. Sight and direct-aim detection honor physical obstruction, smoke and flash; shared positions are snapshots. Unprimed throws can switch to self-defense; primed throws keep command ownership through release. Enemy preparation is queued with two slots, released at actual throw, preserving gun cover without consuming cooldown while waiting.

**Friendly AI remains unfinished; following and cover are still under development.** Ground-loot protection preserves a human player’s current firearms while native grenade pickup remains available. Friendly following combines engine navigation, physically connected points from the leader’s grounded route and reachable nearby positions on the correct floor.

Friendly per-bot shooting follows the grade mapping above; native cvars remain global. Buy plans are clipped to the selected friendly budget before native purchase, then per-client totals are normalized; defaults are 25 for friendlies and 32 for enhanced enemies. Version 1.0.9 isolated-server inventory checks found three frags/one flash and 25 supply for friends. Enemy capacity varies by role/carrier. Human players can edit their kits. Follow feel, audible warnings and complex multi-map engagements still require human checks; see the 1.0.5 validation record.

The settings tab shows required dependency status/source links on the left and functional sections in one scrollable right pane. Required modules stay enabled; hidden AI knobs are normalized on profile load. Only one enhanced-enemy supply control is exposed.

### Installation

1. Download the **Windows release ZIP** from [Releases](https://github.com/ishtli/Insurgency-Heavy-Combat-Overhaul/releases) and extract the entire folder. GitHub's source ZIP is not a ready-to-run build.
2. Install the original game and subscribe to the four Workshop items linked above.
3. Open `InsurgencyLAN.exe`, choose **Install / Repair → Check environment**, then **Install / Repair Server** if needed. The launcher downloads Valve server files and verified official Metamod/SourceMod archives, then deploys bundled plugins. Progress and cancellation are in the same tab; no setup script is required.
4. Return home, refresh downloads, confirm dependencies, choose a Checkpoint map and start a local room. Routine play requires no game-console commands.

Existing servers can be selected on the installation tab. Repair reuses downloads, preserves settings and backs up replaced files. Cross-drive mounts use a persistent server-side cache, refreshed when Steam updates the source files. File checks do not replace an actual launch test.

See [INSTALL.md](docs/INSTALL.md) for an existing server or custom path. Select **English** at the top right to switch the launcher immediately; the preference is stored separately from gameplay profiles. Pages, settings, messages and newly generated review summaries are localized. In-game HUD/chat strings are not fully translated by this release. Display settings remain untouched.

### Dependencies

Server runtime archives are not redistributed. SuicideBomber is included with its MIT source and notice.

No external medical plugin is required. Native and enhanced theaters use non-medical equipment and retain suicide bombers. Legacy profiles migrate without deleting owner plugin files or modifying Workshop originals.

### Profiles, networking and logs

The home page contains only opening lives, retry increment and fixed/highest quota selection. Advanced options and the module toggle remain under module settings; disabling the module grays out the home controls without erasing values.

Opening presets live in `presets/`; gameplay configurations live in `presets/gameplay/`. Loading either leaves the other page unchanged. `Default` is embedded and read-only; use **New Copy** to edit it. The logging switch belongs to opening presets. Legacy whole-profile files can be loaded on the home page for opening settings or imported on page two for gameplay settings. Existing non-default Main gameplay is preserved as a separate migrated configuration at startup. Close the old room and launcher, then copy the entire old `presets/` tree into the new folder when upgrading.

Choose **Server only / Status → Start Server Only** to host without starting a client. It uses both pages' current settings and monitors process health, map, population, FPS, memory and uptime. Closing the launcher window hides it to the tray and keeps monitoring. Use **Stop Server** or the tray's stop-and-exit action to end the room. You can launch a client and join later; exiting it leaves this independent server running. The original home-page one-click mode still stops its server when its client exits.

The highest quota is the largest **allocated** allowance reached on this map, including retry bonuses, not the unused remainder. Personal respawn defaults to 7 seconds; friendly bots do not determine human-team retry eligibility.

**LAN server settings** provides interface selection and address/join-link copying. Use the game's LAN browser on a physical LAN, or a reachable IP/link over Tailscale, which does not carry LAN broadcasts automatically. Friends do not need the launcher, but complete second-client adapter distribution remains unverified. Do not expose RCON publicly.

Manage map subscriptions/downloads in the game or Steam Workshop, then refresh downloads on the home tab. There is no fixed recommendation list. Missing maps from old presets retain their name and are flagged before launch.

Per-map logs are under `insurgency/addons/sourcemod/data/lan-replays` in the server directory. The launcher can generate/read offline summaries. Logs avoid player names, SteamIDs, IPs, chat and RCON passwords. Damage events, shotgun pellets and sampled shots have different counting semantics; see [REPLAY.md](docs/REPLAY.md).

### Build, package and license

On Windows with .NET Framework 4.x and PowerShell:

```powershell
.\scripts\build.ps1 -SelfTest
.\scripts\package.ps1 -Version 1.1.0
```

The build downloads a pinned official SourceMod SDK when no local scripting path is provided. `dist/` contains the complete Windows ZIP and SHA-256 checksum. The release omits personal profiles, server paths, logs, credentials and game/Workshop assets.

CI builds, self-tests and packages on Windows. Automated checks do not establish real in-game balance, full-map correctness or multi-client compatibility. Report reproducible issues without exposing private logs or credentials.

Project code: [GPL-3.0-or-later](LICENSE). SuicideBomber: [MIT](LICENSES/SuicideBomber-MIT.txt). Upstream gamedata, SourceMod notices and all external dependencies are listed in [DEPENDENCIES.md](docs/DEPENDENCIES.md).

## 中文说明

在《叛乱》（2014）的 Checkpoint 模式中，敌方 AI 会听声辨位，共享最后一次发现你的位置。你刚离开拐角，子弹还在往那面墙上打，手雷也跟着到了。悄悄转移后，敌人可能会扑空。战术难度和枪法可以分开调。

支持本地单人、局域网合作，也可以只开服务器，房主无需进入游戏。**AI 队友尚未完善，跟随与掩护仍不稳定。**

任何人都可以按 [GPL-3.0-or-later](LICENSE) 接手、修改、维护和分发项目代码。第三方作品保留原署名和许可。1.1.0 下载包仍沿用旧名「叛乱局域网战术版」。

1.1.0：[本版变化](docs/RELEASE_NOTES_1.1.0.md) · [AI 难度设计](docs/AI_BALANCE.md) · [实际验证与限制](docs/VALIDATION_1.1.0.md)

### 创意工坊支持

先在 Steam 订阅下列四项，并等待游戏下载完成。启动器点“刷新下载”后读取本机已下载的工坊内容，生成运行时适配设置；不会执行订阅包里的 CFG，也不会改动订阅原文件。

| 创意工坊内容 | 订阅链接 | 本项目中的用途 |
| --- | --- | --- |
| 35 Angry Bots | [Steam 工坊 859127166](https://steamcommunity.com/sharedfiles/filedetails/?id=859127166) | 基础玩法、装备和素材 |
| Realistic bots | [Steam 工坊 3754471128](https://steamcommunity.com/sharedfiles/filedetails/?id=3754471128) | 读取感知配置中的受限参数 |
| BR.1 – 35 Angry Bots Patch | [Steam 工坊 1494536195](https://steamcommunity.com/sharedfiles/filedetails/?id=1494536195) | 读取敌方配装定义 |
| TCE – The Co-Op Experience | [Steam 工坊 2752265980](https://steamcommunity.com/sharedfiles/filedetails/?id=2752265980) | 读取武器分类和行为定义 |

游戏与工坊资源不随本项目的 ZIP 重分发。本项目尚无独立工坊 ID；生成适配内容的跨客户端自动分发尚未完成双端验证。各项来源与许可见 [依赖说明](docs/DEPENDENCIES.md)。

### 项目与功能

Windows 上的 **Insurgency 2014** 本地合作启动器与 SourceMod 战术辅助插件。以公开版 **35 Angry Bots** 为基础，提供 AI 难度、个人复活、阶段失败重试、状态显示和离线复盘。

**1.1.0：状态栏分开显示守点成功剩余时间与敌方控点倒计时，并标明暂停原因。** 存活真人或友军 Bot 在点内、无敌人争夺时都会累计成功守点时间；双方争夺时两边均暂停，尸体不计入。成功时长沿用本次原生反攻设定，敌方独占失败阈值仍为 180 秒。枪法 0–10、战术 0–6 保持独立，默认 3 / 4。

发布默认配置：Contact、20 名敌军、2 名友军、枪法 3、战术 4、整图 10 轮；开局 5 次额外复活，新目标沿用本图最高额度，每次失败重试加 1。友军伤害、虚拟局域网兼容与游玩日志默认开启。

第二页 `Default`：我方 25 点、增强敌方 32 点；**闪光弹 : 手雷 = 1 : 2，子弹伤害 100%，手雷伤害 50%**。点“新建副本”后可编辑。伤害数字框允许输入 0–100；只影响敌方 Bot 对玩家及友军的相应伤害，不改变枪法、反应或射速。比例提供 1:1、3:4、4:3、1:2、2:1、1:3、3:1，同时影响敌方配装倾向和出手选择。实际携弹量受点数及携行具限制；友军独立优先破片雷。

**截至本版本，友军 AI 尚未完成，跟随与掩护仍在改进中。**

支持游戏 Steam App **222880**，不是《Insurgency: Sandstorm》。项目优先验证单人本地体验，1–4 人合作是目标；跨电脑资源下载与所有地图的回滚仍需要更多实测。没有宣称取得或完整复刻某个私人服务器的配置。

| 模块 | 行为 |
| --- | --- |
| 开局与预设 | 首页保存、加载、导入、导出只作用于首页选项；第二页玩法配置单独管理，Default 不可覆盖。JSON 含明文名称 |
| 仅开服 | 不启动游戏；显示进程、地图、真人／队友／敌军人数、内存、服务端 FPS 和运行时间。关闭窗口转到托盘；可停止服务器或稍后启动客户端加入 |
| 枪法 0–3 | 保留原版 AB 射击控制，可同时使用任意增强战术档位 |
| 枪法 4–9 | 调整瞄准质量，快速开火但低档较不准；旧 4 档瞄准移到新 6，旧 5–7 移到新 7–9 |
| 难度 10 | `impossible`，以快速而准确的头胸射击与及时反清为调校目标；不宣称已等同某个人类段位 |
| 战术 0–6 | 新手、入门、简单、正常、略好、稍难、高级配合；独立选择投掷精度与爆炸后前压时机，切换枪法不覆盖战术 |
| 敌人数 | 5 / 10 / 15 / 20 / 25 / 30 / 35，可独立于难度选择 |
| 个人复活 | 每人独立额度；开局额外复活可选 0–10 次，首次部署免费 |
| 中途加入 | 新玩家确认职业与装备后直接部署，继承其他真人当前剩余复活次数的最大值；重连保留自身额度。真人与 AI 队友合计最多 4 人，真人加入时优先移除 AI 队友 |
| 新目标额度 | 固定次数，或沿用本图曾分配的最高额度；攻转守不补满 |
| 失败重试 | 进攻、守点失败均恢复到该点的进攻开始；按设置增加并补满额度 |
| 状态显示 | 常驻显示 HP、护甲等级、敌人数、剩余复活及目标进度；只提示击杀 |
| 守点 | 真人或存活友军 Bot 在点内、无敌人争夺时累计成功时间；双方争夺时两边计时均暂停，空点也暂停。成功剩余与敌方独占失败剩余分行显示，均标明暂停原因；敌方独占阈值 180 秒，耗尽回到该点进攻 |
| 新目标部署 | 存活敌军经原生出生系统重新部署到当前进攻目标；闲置敌人用原生导航回防，接敌后让位于战斗行为 |
| 局内投票 | 中英双语：枪法 0–10、战术 0–6、敌人数、队友增删；房主可免投票冷却 |
| 移动与协同 | 敌军保留有地面和碰撞检查的脱困、爆炸后短时推进；友军用原生导航追随玩家附近的位置，保留卡住后的有限回退。真实接敌时持枪掩护，不主动侧绕突击 |
| 玩家拾取 | 保留现有主、副武器，按原生规则补充投掷物；配装菜单确认仍允许换装 |
| 友军 Bot（未完成） | 跟随与掩护优先，分配侧面与后方射界；移动时持枪接敌，玩家持投掷物等道具时掩护来敌方向。路线有自由度，提前避让，窄路缩队让行，不扩大碰撞体。原生释放动画确认后，在出手前约 0.1 秒发出语音和文字提醒；以破片雷为主 |
| 复盘 | 首页勾选记录；保存真人与 Bot 状态、接敌决策、投掷出手和爆炸、实际受击及射击抽样；日志页一键导出同局各分段和摘要 ZIP |

增强 AI 包含听觉、记忆、共享情报、预瞄、投掷、切角、局部侧路和掩体辅助。目视和直视威胁须通过实际射线、烟雾、闪光检查；声音和共享情报保留位置快照，不持续读取躲藏者坐标。未拉环的 Bot 被直视时可切枪；已拉环的投掷保持对视角和武器的控制直至出手。敌方同时准备投掷最多两人，其余持枪或排队；出手即释放名额，等待不消耗投掷冷却。

友军逐 Bot 射击档位随敌方变化：敌 4/5/6 → 友 4，敌 7/8/9/10 → 友 5/6/7/8。友军行为仍以跟随、掩护和保守反清为先；原生 AI cvar 仍是全局设置，映射针对本插件的逐 Bot 控制。友军购买计划先按 25 点预算裁剪，再由原生系统购买，出生后校准个人补给计数；敌方加强配装默认 32 点，设置页只保留这一处敌方点数入口。友军购买计划为 3 破片 + 1 闪光、预算 25 点；敌军数量随原生职业和携行具变化，不承诺所有职业携弹一致。真人仍可手动改装。隔离测试的范围及未完成的真人听感、复杂交战验证见本版验证记录。投掷提醒使用本体 Security 语音，无需额外音效订阅。

“玩法设置 / 依赖状态”左侧显示来源与安装状态，点击打开原作者页面；右侧按功能连续滚动。四项工坊与自爆兵固定启用，AI 内部调参不向玩家开放。加载旧预设时会统一必需依赖和隐藏参数，保留公开的玩法设置。

### 下载与第一次安装

1. 从 [Releases](https://github.com/ishtli/Insurgency-Heavy-Combat-Overhaul/releases) 下载 **Windows 发布 ZIP**，完整解压。不要只取出 EXE，也不要把 GitHub 的 `Source code.zip` 当成成品。
2. 安装正版游戏与 Steam，订阅下表的工坊内容，等待下载完成。
3. 运行 `InsurgencyLAN.exe`，点击右上角 **安装 / 修复**，先“检查环境”，需要时点击“一键安装 / 修复”。首次会从 Valve 下载数 GB 的服务端文件，再安装官方 Metamod / SourceMod 和配套插件。进度、结果与取消按钮都在页面内，无需运行安装脚本。
4. 回到首页，点“刷新下载”，确认依赖齐备，加载 `TacticalRehearsal-Main`，选择 Checkpoint 地图，再点“开始本地游戏 / 开局域网房”。日常开局不需要游戏控制台。

已有服务端可在安装页选择原目录，修复复用下载、保留配置并备份替换文件。服务端和游戏可以在不同磁盘：首次跨盘开局建立资源缓存，之后复用，Steam 更新后按文件刷新。详见 [安装说明](docs/INSTALL.md)。环境检查验证文件，不替代实际开局验证。

右上角选择 **简体中文 / English**，无需重启启动器；语言选择单独保存，不改变预设或游戏显示设置。英文覆盖启动器页面、选项、提示和新生成的复盘摘要；局内设置投票采用双语；其余 HUD／聊天文本尚未完整英文化。

枪法 0–10 和战术 0–6 可自由组合。枪法 0–3 仍由本体射击控制，战术 0 也代表增强战术的最低档，并非关闭战术。默认枪法 3 / 战术 4 使用原版枪法与增强感知、协作、掩体和投掷。界面的战术数字是旧 4–10 的重新编号；旧预设保留实际战术强度。

### 其他外部依赖

| 内容 | 来源 | 用途 |
| --- | --- | --- |
| SuicideBomber | [rrrfffrrr / vulpes33](https://github.com/vulpes33/Insurgency-server-plugins) | 固定启用的自爆兵，MIT 来源，包含源码与编译插件 |

地图、SteamCMD、Metamod 和 SourceMod 运行时也不随本项目发布包重分发。

本版使用无医护装备列表并保留自爆兵，无需额外医疗插件。旧预设自动迁移；不删除用户插件文件或修改工坊原文件。详见 [依赖说明](docs/DEPENDENCIES.md)。

### 复活设置与局域网

首页只保留开局次数、每次重试增量、固定 / 沿用最大额度；两个互斥选项都可直接点击切换。重生等待、重试上限、重生点后退、守点计时等在“玩法设置 / 依赖状态”的对应功能区调整；关闭阶段模块后首页对应区域变灰，已有数值保留。

开局预设保存在启动器旁的 `presets/`，第二页玩法配置在 `presets/gameplay/`，两者互不覆盖。内置 `Default` 只读；修改前点“新建副本”，保存后可单独选择、导入或导出。首页日志开关仍属于开局预设。文件名与 JSON 都包含明文名称。旧整套预设在首页加载时只提取首页选项；在第二页导入时只提取玩法设置。启动时会将旧 Main 的非默认玩法保存为独立迁移配置。升级时先关闭旧房间及启动器，再复制整个旧 `presets/` 文件夹（含子目录）到新版。

只开房间：先选好首页和第二页配置，再到“仅开服 / 服务器状态”点“仅启动服务器”。就绪后可以分享地址；房主不必进入游戏。关闭启动器窗口会进入托盘继续监控，点击“停止服务器”或托盘“停止房间并退出”才结束独立房间。以后点“启动游戏并加入”也可以，退出该客户端不会关服。首页原有一键开局仍在退出游戏后自动关服。

“沿用最大额度”指本图曾分配的最高额外复活额度，包含失败重试增加的额度，**不是剩余未用次数**。默认个人复活等待 7 秒；AI 队友的生死和额度不参与真人失败判断。

“局域网服务器设置”提供网卡选择、刷新与地址 / 加入链接复制。普通 LAN 使用游戏服务器浏览器；Tailscale 使用好友可访问的地址或链接，不会自动转发 LAN 广播。朋友无需启动器，但跨客户端适配内容的传递尚未完成双端回归，不保证仅订阅就能完整自动配置。不要向公网开放 RCON 端口。

地图在游戏或 Steam 工坊中订阅、下载；首页“刷新下载”读取已下载的合作地图，不再提供固定推荐清单。旧预设指定但未下载的地图保留名称，并在开局检查中提示补齐资源。

### 离线复盘

首页“虚拟局域网兼容”右侧的“记录游玩日志”控制开关。日志位于服务端 `insurgency/addons/sourcemod/data/lan-replays`；“日志 / 复盘”可读取摘要、导出同局复盘包。导出的 ZIP 包含同一局的所有分段、文本和 JSON 摘要，不包含预设、RCON 配置或原始服务器日志。

保存配置、阶段、复活与实际受击；真人状态每秒一次、Bot 每两秒一次，关键 AI 决策和投掷事件单独记录，敌方子弹仍限速抽样。64 MiB 自动续写下一段，不删除旧记录。不记录昵称、SteamID、IP、聊天或 RCON 密码，不自动上传。受击事件数不等于子弹数，射击采样不能计算完整命中率；日志也不能代替客户端画面验证。详见 [日志口径](docs/REPLAY.md)。

### 从源码构建与发布

需要 Windows、系统 .NET Framework 4.x 编译器和 PowerShell。构建脚本可从官方地址下载并校验固定版本 SourceMod SDK，也可传入已有 `scripting` 目录：

```powershell
.\scripts\build.ps1 -SelfTest
# 使用已有 SDK：
.\scripts\build.ps1 -SourceModScripting 'C:\SDK\sourcemod\scripting' -SelfTest
.\scripts\package.ps1 -Version 1.1.0
```

输出在 `dist/`：完整 Windows ZIP 与 `SHA256SUMS.txt`。只上传这些公开成品；不要上传自己的 `presets/`、`server-path.txt`、实战日志、服务端目录、RCON 配置或游戏资源。源码授权文件与对应 SourcePawn 源码随包提供。

CI 执行 Windows 构建、自测与干净打包。数学、模拟与界面自测不替代真人客户端、各地图出生点、阶段恢复和多机联机验证。

### 问题反馈与许可

在 [Issues](https://github.com/ishtli/Insurgency-Heavy-Combat-Overhaul/issues) 提供版本、地图、难度、模组开关、复现步骤。先查看日志内容再决定是否公开附上；不要提交密码、身份信息或未经检查的完整控制台日志。

本项目代码采用 [GPL-3.0-or-later](LICENSE)。SuicideBomber 保留 [MIT 许可](LICENSES/SuicideBomber-MIT.txt)，gamedata 和 SourceMod 相关声明见 [依赖说明](docs/DEPENDENCIES.md)。工坊内容、游戏和其他外部项目保留各自权利；本仓库不是它们的官方发布渠道。

---
