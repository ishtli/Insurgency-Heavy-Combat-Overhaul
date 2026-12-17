# 更新记录 / Changelog

## 待发布：社区地图修复 / Unreleased: community maps

- 修复散装工坊地图未被扫描、文件名不含 `coop` 的 Checkpoint 地图被漏掉的问题。按地图玩法定义识别，并检查地图与导航文件完整性。
- 本地客户端和独立服务端均准备选中地图的资源，并将工坊条目写入房间下载清单。只把已加载的选中社区地图加入当前轮换。
- 混合 VPK 包按地图资源提取，不复制包内的全局武器配置。退出时清理本次资源，保留 Steam 订阅原件。
- English: discover loose and VPK Workshop maps from Checkpoint metadata, prepare client/server resources and Workshop IDs, and preserve subscribed files during cleanup. Mixed archives contribute map assets without copying global weapon overrides.
- [验证记录 / Validation](docs/VALIDATION_WORKSHOP_MAPS.md)

## 1.1.0 / v1.1.0

- 状态栏分行显示守点成功剩余时间、敌方控点倒计时及各自的暂停原因。
- 存活友军 Bot 与真人共同参与占点判定：单独守点可推进成功计时，双方争夺时两边暂停，死亡单位不计入。
- 复盘增加友军和我方在点字段；兼容旧日志。个人复活和真人额度耗尽后的失败重试规则不变。
- English: separate success/failure HUD clocks and pause reasons; living friendly Bots can defend and contest. Replay retains legacy compatibility.
- [更新说明](docs/RELEASE_NOTES_1.1.0.md) · [验证记录](docs/VALIDATION_1.1.0.md)

## 1.0.9 / v1.0.9

- 枪法 0–10、战术 0–6 独立设置，默认 3 / 4；原版枪法 0–3 可搭配增强战术。局内设置投票改为中英双语。
- 旧枪法 4–7 的瞄准参数移到新 6–9，补充较宽容的 4、5；10 保持 impossible。开火等待不慢于旧 5 档，战术执行不随枪法重排。
- 友军优先破片，购买计划为 3 破片 + 1 闪光；语音和文字提醒移到已提交的释放动画中，实际出手前约 0.1 秒。落点避让只看队友当前位置。
- 推进新目标后，存活敌人通过原生出生系统重新部署；闲置敌人使用原生导航回防。
- 原生反攻结束时钟只累计真人在点内、无敌人争夺的时间；空点、真人死亡与友军单独留点均暂停，敌人全灭不能提前结束。敌方独占 180 秒仍触发该点进攻重试。
- 闪光 : 破片默认 1:2，增加 1:3、3:1，同时影响敌方配装和出手选择。扩充离线复盘并检查生产二进制不含 QA 入口或退役医疗接口。
- 保留自定义预设、工坊订阅和显示设置。**友军 AI 尚未完成。**
- [更新说明](docs/RELEASE_NOTES_1.0.9.md) · [验证记录](docs/VALIDATION_1.0.9.md) · [枪法及开火时机](docs/AI_BALANCE.md)

English: independent Shooting 0–10 / Tactics 0–6 (default 3 / 4), bilingual votes, remapped lower-tier accuracy with the old grade-5 firing-wait floor, committed friendly frag warnings about 0.1 seconds before release, native enemy redeployment and actual-human-control defense timing. Enemy flash:frag defaults to 1:2, with 1:3 and 3:1 added. Extend review and production-binary checks. Preserve profiles and display settings; friendly AI remains unfinished.

## 1.0.8 / v1.0.8

- 安装／修复集成进启动器，右上方按钮与独立标签页提供环境检查、安装、修复、进度与取消；不再分发独立安装脚本。
- 安装与开服共用目录，保留配置和替换备份；修复 C 盘服务端无法加载 D 盘工坊 VPK，使用可复用、可随 Steam 更新的跨盘缓存。
- 移除固定工坊地图清单，地图订阅与下载由游戏和 Steam 管理；“房间分享”改为“局域网服务器设置”。
- 清理界面中的开发历史提示；保持 AI、玩法预设与显示设置。**友军 AI 尚未完成。**
- [更新说明](docs/RELEASE_NOTES_1.0.8.md) · [验证记录](docs/VALIDATION_1.0.8.md)

English: integrate server inspection/install/repair/progress/cancel into the launcher, unify server location and support cross-drive Workshop caching. Delegate map subscriptions to Steam/the game and replace sharing with LAN server settings. Remove historical UI notes. Gameplay and display settings remain unchanged; friendly AI is unfinished.

## 1.0.7 / v1.0.7

- 同版本重发：移除医疗包、医护职业、除颤器及 Lua Health Kit 必需依赖，保留自爆兵。旧预设自动迁移；安装器不再因缺少医疗插件提示未准备好，已安装服务端可继续使用。
- 新增“仅开服 / 服务器状态”：独立运行、采样状态、托盘监控、停止与稍后加入；本机客户端退出不再影响独立房间。
- 首页开局预设与第二页玩法配置分别保存、加载和导入；第二页内置只读 `Default`，通过新建副本自定义。
- 开放我方装备点数及敌方子弹／破片雷伤害百分比；伤害范围 0–100，默认子弹 100%、手雷 50%。
- 敌方闪光弹 : 手雷选择 1:1、3:4、4:3、1:2、2:1，默认 3:4。安全检查、出手频率和友军投掷策略不变。
- 新真人确认装备后直接部署，继承现有真人最大剩余额度；重连保留自身额度。真人与友军 Bot 合计最多 4 人，真人加入优先腾出 Bot 位置，友军 Bot 上限仍为 2。
- 保留原有发布开局预设、枪法／战术难度和显示设置。**友军 AI 尚未完成。**
- [更新说明](docs/RELEASE_NOTES_1.0.7.md) · [验证记录](docs/VALIDATION_1.0.7.md)

English: the same-version reissue removes medical kits, medic roles and the Lua Health Kit dependency while preserving bombers and migrating profiles. Add independent server hosting/status/tray controls; separate opening and gameplay profiles with immutable Default; expose friendly supply, bounded enemy bullet/frag percentages (100/50 default) and flash:frag weights (3:4 default). Deploy new humans after loadout confirmation with the highest human remaining quota, preserve reconnect quotas and cap humans plus friendly Bots at four. Preserve friendly throwing behavior and display settings. **Friendly AI remains unfinished.**

## 1.0.6 / v1.0.6

- 发布默认 `TacticalRehearsal-Main` 改为当前保存配置：Contact、20 敌／2 友、总体 4／战术 7、开局 5 次复活、沿用最高额度、重试加 1；友伤、虚拟局域网兼容和日志开启。
- 首页新增独立战术难度。总体档位控制枪法、反应与点射节奏，选择总体时同步战术；战术可另行上调，改变投掷执行与爆炸后推进时机。默认同步时保持旧版对应档位。
- 旧预设迁移为总体／战术同步；新增值保存在预设中。局内增加战术投票，个人及友军的两种档位写入复盘；地图配置重载保留已投票的两项设置。
- 启动器支持简体中文／English 即时切换；覆盖四个页面、选择项、依赖状态、提示及复盘摘要，不改变用户预设、AI 参数或显示设置。
- 修复首次安装 CMD 继承 PowerShell 7 模块路径后找不到校验命令、失败被 `pause` 改成成功退出码的问题。结束时保留窗口便于阅读结果。
- 安装前读取已选服务端目录；更新 Steam 应用元数据、最多重试三次并保留下载进度；校验实际 DLL、DHooks、地图和安装清单，明确提示缺少的医疗依赖。
- 沿用 1.0.5 的友军上限、掩护、跟随和姿态规则。**友军 AI 尚未完成。** 医疗包仍需单独安装；没有新增工坊依赖。
- [更新说明](docs/RELEASE_NOTES_1.0.6.md) · [验证记录](docs/VALIDATION_1.0.6.md)

English: split overall/shooting from upward-only tactical upgrades; preserve coupled legacy profiles, persist both voted tiers and include them in replay records. Add live Chinese/English launcher switching. Repair first-run CMD module-path and exit-code handling, respect the selected server folder, retry Steam metadata/download failures and validate actual runtime files. Medical support remains a separate required install. **Friendly AI is still unfinished.**

## 1.0.5 / v1.0.5

- 改善跨楼层和复杂转角跟随：组合原生导航、玩家实际路线与可通行选位，允许安全抄近路，不要求相同楼层或台阶。
- 友军上限统一为 2 名；旧预设的 3 名自动迁移为 2 名。楼梯、窄路增加位置固定、等待有时限的通行站位。
- 修复旧目标保留过久、楼梯边缘检查过严、到位后走回另一层及连续受阻推迟重新规划的问题。
- 保留跟随和持枪掩护优先、后方射界、软避让、有限回退与玩家拾取保枪；扩展归队日志。
- 探头窗口从实际起身后计时，选位检查真实开口和落脚高度；补充移动掩护、持道具掩护、后方接敌与低掩体的 Bot 对战验证。
- 修复合法掩护站位仍被旧队形误差判作未归队、持续禁止友军投掷的问题，保留移动掩护和后卫留枪限制。
- 修复原生选枪打断投掷、反复重置掏出计时的问题；实测完成语音提醒、拔销、真实释放和切回步枪，仍允许未拔销时切枪自保。
- 双方 Bot 蹲起有确认延迟、最短保持时间和原生动作过渡；友军始终禁趴，敌方仅允许远距离稳定交火时使用原生趴伏。
- 配套插件与 gamedata 成套升级、保留备份并在失败时恢复；启动前后检查导航、拾取和姿态接口，避免旧安装静默缺功能。
- **友军 AI 尚未完成。** 既有射击分档和显示设置不变；本版姿态与探头修复同时影响双方。
- [本版说明](docs/RELEASE_NOTES_1.0.5.md) · [验证记录](docs/VALIDATION_1.0.5.md)

English: cap friendlies at two, migrate legacy profiles, add bounded passage waiting positions and improve multilevel regrouping without requiring matching floors. Rate-limit stance transitions, forbid friendly prone and restrict enemy prone to distant firefights. Upgrade and verify the plugin/gamedata pair with backups. Retain gun-cover priority and firearm pickup protection. **Friendly AI remains unfinished.**

## 1.0.4 / v1.0.4

- 保留玩家拾取地上投掷物时不替换现有主、副武器的行为；正常配装确认仍可换装。
- 友军接入原生导航移动请求，保留射界、掩护、软避让与有限回退；不把玩家设成敌人。
- **截至本版本，友军 AI 尚未完成，跟随与掩护仍在改进中。**
- 补充导航和拾取复盘事件，统一日志版本标识。敌方难度、个人预设和显示设置沿用上一版。
- [本版说明](docs/RELEASE_NOTES_1.0.4.md) · [验证记录](docs/VALIDATION_1.0.4.md)

English: preserve human firearms during ground looting while retaining native grenade pickup; use native navigation for friendly following, extend replay diagnostics and preserve difficulty tuning. **Friendly AI remains unfinished.**

## 1.0.3 / v1.0.3

- 原 4 档射击移到新 7 档，降低 4–6 的枪法与反应，10 保持原值；战术分档保留。
- 按敌 4/5/6 → 友 4、敌 7/8/9/10 → 友 5/6/7/8 映射友军逐 Bot 控制。
- 重做友军路线走廊、自由选位、软避让、让行、卡住回退；跟随和侧后方掩护优先。
- 新受控投掷先发语音 / 文字提醒并等待至少 0.8 秒；减少双方惯常蹲趴。新增小队复盘字段。
- 详见 [本版说明](docs/RELEASE_NOTES_1.0.3.md) 与 [验证边界](docs/VALIDATION_1.0.3.md)。

English: remap old level-4 shooting to new 7, soften new 4–6, preserve 10; scale friendly grades, prioritize corridor following and cover, add soft separation/backtracking and gated pre-throw warnings. Reduce habitual crouch/prone and extend replay telemetry.

## 1.0.2 / v1.0.2

- 敌方未拉环时可针对真实直视切枪；拉环后保持投掷控制权。最多两人同时准备，其他持枪或排队，实际出手即让出名额；按真实储备弹药判断库存。
- 修复原生开火按钮绕过控制器反应 / 点射间隔，以及部分脱困、掩体等待仍携带奔跑指令的问题；安全侧移或后退使用地图碰撞与地面检查。
- 4–10 分档增加投掷落点和爆炸后推进延迟，保留共同感知 / 协作；持续目视时修正瞄准误差，并修复低档修正幅度导致相邻档位精度倒挂的问题。设计值与测试限制见 [AI 说明](docs/AI_BALANCE.md)。
- 设置页改为左侧依赖状态 / 来源链接，右侧按功能滚动。必需依赖固定启用，隐藏 AI 内部开关，仅保留一处加强敌人补给设置。两个复活额度选项均可点击切换。
- 首页增加记录开关；记录角色状态、AI 决策、投掷事件、实际受击与射击抽样，64 MiB 自动分段，可一键导出同局日志和摘要。

- 默认预设改为 `TacticalRehearsal-Main`，沿用用户保存的 Ministry、20 敌人、难度 5、3 名友军和现有模组设置。新增删除预设按钮；JSON 文件名改为可读名称加短校验值，旧哈希文件名自动迁移，设置保留。
- 友军维持固定 4 档逐 Bot 战术控制。玩家冲刺时跟跑；平时站在玩家后侧并让出通行线。接敌后优先守掩体，不执行敌军的主动侧绕、切角突击或爆炸后推进。
- 玩家实际看到的敌人，以及近距实际听到的脚步和枪声，会作为短时位置快照共享给友军；遮挡、烟雾、闪光、听程仍限制情报。玩家 HUD 不显示这些位置。
- 友军默认购买顺序为携行具、闪光和破片、护甲、枪械；先检查库存、弹道和友方安全，再尝试反清。计划投掷前播放游戏已有语音提示。友军出生后单独调整个人补给计数至玩家的 25 点，敌军加强配装保持 32 点。
- 隔离服务器已读取真实库存和补给；真人跟随手感、语音可听性与多机资源传递仍需后续实测。医疗包本版为必需外部依赖，公开包不重分发其源码或插件。

### English

- Add direct-aim self-defense, queued throw preparation, primed-throw command ownership and real reserve-ammo accounting. Fix movement/cover arbitration and native attack-button leakage through firing gates.
- Grade 4–10 execution across aim, reaction, grenade error and post-blast delay. Sustained visual correction preserves grade ordering; see [AI balance](docs/AI_BALANCE.md) for design values and test limits.
- Simplify settings into dependency status/source links and functional scrolling sections. Require dependencies, hide behavior knobs, expose one enemy-supply control and make both quota choices clickable.
- Add home-page recording, actor/decision/grenade telemetry, rotation and same-session review ZIP export.

- Set `TacticalRehearsal-Main` as the default using the owner's saved settings. Add preset deletion, readable JSON filenames, and safe migration of hash-only filenames.
- Keep friendly per-bot tactics at level 4. Friends follow the player's sprint, hold rear/side spacing, defend cover, and skip enemy assault and flanking actions.
- Share only human-confirmed visual and audible enemy snapshots with friends. Keep locations off the player's HUD, and play an existing game voice warning before a planned friendly grenade.
- Prioritize carrier, flash/frag grenades, armor, then guns. Adjust each friend's inventory budget to the player's 25 points after native auto-buy while enhanced enemy supply remains 32.
- Read actual inventory/supply in the isolated server. Human follow/audio experience and second-client delivery remain unverified. The original medical plugin is now required externally and is not redistributed.

## 1.0.1 / v1.0.1

- AI 有移动意图却卡住约 1 秒时，短暂交还原生寻路；敌军仍禁冲刺，友军只有远离存活玩家时可用原生冲刺追赶。
- 敌军自己的破片雷或闪光弹爆炸后，最多两名掌握附近目标情报的队员尝试约 1.5 秒推进；受击、射击或路径受阻则中止。
- 加入的友军 Bot 使用固定 4 档逐 Bot 战术控制，复用目视、听声、队内通报、掩体、反清和侧路；玩家持主副武器时可考虑现有投掷物，换其他物品时负责持枪掩护。
- 阵营隔离情报和投掷安全检查；游戏原生 AI cvar 是全局设置，不能给友军单独设一套原生参数。

### English

- Return blocked bots to native navigation briefly after about a second without progress. Enemy sprint remains disabled; distant friendly bots may use native sprint to catch up with a living player.
- After an enemy frag or flash detonates, at most two informed teammates attempt a roughly 1.5-second push, stopping on fire or unsafe geometry.
- Friendly bots use fixed level-4 per-bot tactics, sharing sight, hearing, team reports, cover, counterclear and local flanking. They consider carried grenades while a player holds a primary or secondary, and provide gun cover while the player uses another item.
- Team reports and grenade safety are isolated by side. Native AI cvars remain global rather than per-bot.

## 1.00 / v1.0.0

- 首次公开源码与可重现的 Windows 构建、干净打包脚本。
- 10 档名称改为 `impossible`，枪法与战术参数不增加。
- 首页只保留复活额度选项；开关和高级选项仍在模组设置，关闭时首页置灰。
- 补充配套 SMX 启动前检查，保留预设迁移与离线日志。
- 服务端位置支持环境变量、相对 / 绝对路径文件，兼容原有安装。
- 提供官方服务端安装脚本、依赖哈希、原作者署名和许可文件。
- 公开包不包含个人配置、实战日志、游戏 / 工坊素材或许可未确认的医疗包。

### English

- First public source release with reproducible Windows build and clean packaging scripts.
- Rename difficulty 10 to `impossible` without raising its parameters.
- Keep only primary respawn quotas on the home page; advanced options and enable toggle remain in module settings.
- Check the bundled plugin before launch; retain profile migration and offline logs.
- Add portable server location configuration, an official-runtime setup script and pinned archive hashes.
- Include attribution/licenses; omit private data, game/Workshop assets and the unconfirmed-license medical dependency.
