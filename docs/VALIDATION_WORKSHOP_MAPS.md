# 社区 Checkpoint 地图修复 / Community Checkpoint maps

2026-12-13，针对 1.1.0 启动器的本地修复；尚未作为新的 GitHub Release 发布。战术插件仍为 1.1.0。

旧扫描只读取工坊 VPK，地图下拉列表另以文件名含 `coop` 判断社区地图。结果是 14 张已完成下载、带有 Checkpoint 定义的散装地图完全遗漏。旧列表为 17 张，修复后为 31 张（13 张原版、18 张社区地图），扫描无错误。

修复使用 `maps/<地图名>.txt` 中的 `cpsetup.txt/checkpoint` 定义，支持散装 BSP/NAV/TXT 和 VPK。文件名含 `coop` 不再作为玩法证据。未完成的散装 BSP、缺少导航或只有 PvP 定义的地图不进入新增列表。地图订阅、下载和更新仍由 Steam 管理。

自动测试覆盖：

- 新下载地图经重新扫描出现，不依赖预先登记的工坊 ID。
- 散装地图、无 `coop` 后缀的 VPK、混合资源 VPK、超过 4 MiB 的资源提取。
- 不把注释或说明中的 `checkpoint` 当作玩法，不导入包内全局武器配置。
- 选中地图加入当前地图池，散装与提取后的 VPK 均保留原工坊 ID，供房间下载清单使用。
- 临时导航文件独立复制，服务端写入不会改变订阅原件；取消操作、拒绝路径越界和保留未登记文件的清理行为。
- 现有启动器自检（预设、难度、安装、界面语言、服务端生命周期等）通过。

两张实际地图通过原启动器的服务端准备与启动流程运行：

| 地图 | 格式 | 结果 |
| --- | --- | --- |
| `dust2_checkpoint_b8` | 散装 BSP/NAV/TXT | UDP 查询返回正确地图；加载 6 个目标；1.1.0 功能检查全部启用；退出清理成功 |
| `ins_abdallah_coop_fix` | 带额外武器配置的 VPK | 仅提取地图资源后成功启动；加载 6 个目标；1.1.0 功能检查全部启用；退出清理成功 |

顺序测试第二张时，首个服务端刚退出的进程短暂残留曾触发重复启动保护；确认进程已完全结束后，单独启动第二张通过。没有绕过该保护。

本轮未启动真人客户端，未修改显示设置；没有宣称完成全部社区地图的实战、素材视觉或异机工坊自动下载验证。需要额外外部资源的地图仍依赖其作者声明的完整订阅。

## English

The 1.1.0 scanner overlooked loose Workshop files and filtered community map names by the substring `coop`. Reading actual Checkpoint metadata increases the local catalog from 17 to 31 maps. The fix handles loose BSP/NAV/TXT files, pure VPK packages and asset extraction from mixed packages, while keeping Workshop source files unchanged.

Launcher regression tests pass. `dust2_checkpoint_b8` and `ins_abdallah_coop_fix` each booted through the production server startup path, reported the expected map over UDP, exposed six objectives and all 1.1.0 runtime capabilities, and cleaned up successfully. A transient process-exit overlap in the sequential harness was rejected by the existing duplicate-server guard; a separate launch passed after the previous process fully exited. No human-client, all-map gameplay or second-machine Workshop-download claim is made. This is a local fix, not yet a new GitHub Release.
