# 星轨伴行 · 流萤 DSH 原生插件 v2.3.1-rc.2

[项目主页](https://github.com/LWD666/astral-companion) · [已发布版本](https://github.com/LWD666/astral-companion/releases) · [星夜](https://github.com/LWD666/astral-companion/blob/main/docs/dsh-night.png) · [黎明](https://github.com/LWD666/astral-companion/blob/main/docs/dsh-dawn.png)

新会话和对话页显示完整的流萤。进入「插件」或「自动化任务」时，流萤自动切换为页头的圆形专注头像，保留眨眼和发丝微动，收起蝶翼、沙漏和星尘。返回对话后自动恢复全身，无需更改偏好。

星夜和黎明主题的这两页与侧栏共用一张背景。滚动插件列表时，固定标题栏会加深底色，避免文字叠在一起。仅立绘模式保留 DSH 原配色。

## 安装

1. 将 `dsh-firefly-companion-v2.3.1-rc.2.zip` 全部解压到准备长期保留的位置。打开 `dsh-firefly-companion` 文件夹，确认里面有 `package.json`、`cordis.patch.yml` 和 `lib`。
2. 在 DeepSeek Harness Desktop 打开「插件 → 添加插件」，选本地目录或粘贴上一步的文件夹完整路径。核对名称 `dsh-firefly-companion` 和版本 `2.3.1-rc.2`，安装并启用。
3. 完全退出 DSH（包括托盘）再启动。打开新对话确认人物可见，再切到插件和自动化任务检查右侧控件。切回对话即可继续使用。在「设置 → 星轨伴行」可以切换星夜或黎明。

安装后请保留插件目录。已用本地链接安装的用户请先停用旧版，避免重复加载。需要 DSH Desktop 的本地插件功能、WebGL 2 和至少 4096 像素的纹理上限。已用 DSH 0.3.0-rc.1 的宿主模块做离线测试，其他版本的界面与接口可能不同。

## 设置

首次默认「流萤·星夜（推荐）」，背景沉浸度 78%，毛玻璃 16 px，30 FPS，人物缩放及动画幅度均为 100%，边距 12 px，开启 AI 联动。设置即时生效，同一客户端存储来源重新加载后自动恢复。选择「恢复默认」可一次复原。

| 选项 | 行为 |
| --- | --- |
| 显示流萤 | 总开关。关闭后移除人物、星空、皮肤样式、主题注册、颜色覆盖和会话订阅，保留设置入口。 |
| 主题 | 星夜采用深靛蓝与星萤青，黎明采用雾紫和浅青。「仅立绘（原生主题）」撤销插件换肤并隐藏背景，跟随 DSH 原有配色。 |
| 星空背景、背景沉浸度 | 0–100%。关闭星空后继续保留所选主题的界面配色。 |
| 毛玻璃 | 可关闭或调节至 0–32 px。菜单、审批与设置底色保持高不透明度。 |
| 缩放、边距 | 45–150% 和 0–64 px。可用空间不足时优先保护正文、输入区和弹层，实际尺寸以诊断为准。 |
| 动画幅度、帧率 | 0–130%，30 或 60 FPS。失焦目标 12 FPS，页面隐藏暂停。系统减少动态效果或幅度为零时保留静态姿态。 |
| AI 状态联动 | 关闭后解除会话订阅，保留待机动画。 |

## 观察联动

- 待机时自然呼吸、眨眼，发丝、衣摆和长翼各自运动。思考时流砂加速，回复时长翼舒展，工具阶段星光规律起伏，等待确认时出现柔光环。
- 只有当前会话实时收到同一轮开始和明确正常结束，才会轻闪一次。停止、错误、历史加载和后台会话都不触发成功光效。中途切入正在进行的会话仍可显示细分状态，缺少实时开始时跳过完成闪光。
- DSH 0.3.0-rc.1从 uiSession.adapter.current 选定会话，从 sessions.list 和 pendingInteractions 取得运行和等待状态，只处理 binding.eventSource 的实时追加通知。细分接口缺失时退回 running / idle，无法定位会话时诊断显示 unknown，人物保持待机。
- 布局仅读取元素位置、尺寸和主题标记。正文区域的翼尖连续淡化。窄屏没有足够留白时，整幅缩小至低透明度，可能与正文视觉重叠。原生顶层弹窗可能盖住部分图层。画布不接受鼠标或键盘事件。

## 自检与隐私

诊断中的「专注头像」表示正在使用页头留白。页头滚出屏幕、工具栏太挤、弹层占位或无法识别主界面时，画布会暂时隐藏，WebGL 2 显示 `paused`。有空间后会自动恢复。

诊断提供版本、纹理上限、画布宽度、帧率、丢失与恢复计数、订阅能力和状态枚举。帧率需观察至少一秒。ready 为就绪，background 为失焦，paused 为隐藏，still 为静态，lost 等待上下文恢复，unavailable 表示缺少 WebGL 2，failed 表示图形或资源初始化失败。需要至少 4096 的纹理上限。

localStorage 仅使用 `dsh-firefly-companion.ui.v1`，只存 11 项皮肤偏好。关闭插件或切回原生仍保留偏好。存储不可用时面板会提示，配置仅本次有效。仅在主动点击时写入剪贴板。插件不读取聊天正文、推理文本、工具参数、错误正文和凭据，不保存会话键，不建立外部连接。资源在模块工厂内解码。程序许可与同人资源限制见 [LICENSE](https://github.com/LWD666/astral-companion/blob/main/LICENSE) 和 [ASSETS.md](https://github.com/LWD666/astral-companion/blob/main/ASSETS.md)。非官方同人作品，仅可个人免费非商业体验。

## 停用、备份与回滚

日常停用或卸载请使用 DSH 插件管理器。若只想还原界面，先试「恢复默认」或关闭「显示流萤」。

以下脚本仅适用于 Windows。它们按 `DSH_HOME` 查找 `profiles/desktop`，未设置时默认从用户主目录下的 `.dsh` 查找。自定义目录的用户请先核对环境变量。执行脚本前完全退出 DSH，确认该目录中的四份配置都存在。

- 安装前可在插件目录运行 `.\tools\install-local-plugin.ps1`。它只做检查、加密备份并显示安装指引。单独备份用 `.\tools\backup-dsh-profile.ps1`。
- 脚本只备份 `package.json`、`cordis.yml`、`cordis.patch.yml` 和 `pnpm-lock.yaml`，发现疑似凭据会中止。备份保存在上述主目录的 `astral-companion-snapshots` 子目录，使用 Windows 当前用户 DPAPI 加密。记下备份 ID，不要共享快照。
- 仅在需要恢复安装前配置时，先在插件管理器卸载，彻底退出后运行 `.\tools\uninstall-local-plugin.ps1 -RestoreId <备份ID> -WhatIf`。核对目标后去掉 `-WhatIf` 再确认。**恢复会覆盖这四个文件在备份之后的所有改动**，脚本会先另存一份恢复前快照。备份无法还原其他依赖或插件文件。

## 从仓库源码构建与复验

发布 ZIP 已有可用的 `lib`。开发请从完整仓库进入 `adapters/dsh`，使用 Node.js 18+。构建会校验共享的 `web/skin.js` 和 `web/mark.png`，无需安装 npm 依赖。

```powershell
node tools/build.mjs
npm test
.\tests\migration.test.ps1
.\tests\profile.test.ps1
```

宿主和视觉测试另需将 `DSH_ASAR` 指向受信任的本机 DSH Desktop 0.3.0-rc.1 安装目录中的 `resources/app.asar`。测试读取其中的程序模块，以模拟会话运行。视觉测试使用 Python 3.11+、Playwright、Chromium、Pillow 和 NumPy。

```powershell
npm run test:host
python -B tests/visual.py
```

在完整源码中运行 `python -B tools/package.py` 可校验构建并生成插件 ZIP，输出位于仓库根目录的 `build/release`。
