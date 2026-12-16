# 星轨伴行 · 流萤

写代码时，流萤坐在窗边，发丝轻摆，蝶翼舒展。Codex 可以从托盘切换到「专注」。在新版 DSH 插件里，打开「插件」或「自动化任务」，流萤会自动收进页头的小圆框，给开关和任务卡片让出位置。

**[DSH 自动专注版 · v2.3.1-rc.2 预发布](https://github.com/LWD666/astral-companion/releases/tag/v2.3.1-rc.2)** · [v2.3.0 稳定版](https://github.com/LWD666/astral-companion/releases/tag/v2.3.0) · [资源使用说明](ASSETS.md)

非官方同人作品，仅限个人免费、非商业体验。两端都内置角色、动作和背景，无需为皮肤配置 API Key。

| 使用环境 | 下载 | 打开方式 |
| --- | --- | --- |
| DeepSeek Harness Desktop | [自动专注版 v2.3.1-rc.2](https://github.com/LWD666/astral-companion/releases/download/v2.3.1-rc.2/dsh-firefly-companion-v2.3.1-rc.2.zip) · [稳定版 v2.3.0](https://github.com/LWD666/astral-companion/releases/download/v2.3.0/dsh-firefly-companion-v2.3.0.zip) | 解压后在 DSH 中添加本地插件，两个版本选一个 |
| Windows x64 版 Codex | [Windows 绿色包 v2.2.0-rc.1](https://github.com/LWD666/astral-companion/releases/download/v2.2.0-rc.1/AstralCompanion-Firefly-v2.2.0-rc.1-win-x64.zip) | 解压后双击 `AstralCompanion.exe`，沿用第一期版本 |
| 先离线看看 | [仓库源码](https://github.com/LWD666/astral-companion/archive/refs/heads/main.zip) | 解压后双击 `web/preview.html` |

## DSH 实机展示 · 换页时，流萤也会换个位置

<table>
  <tr>
    <td width="50%"><a href="docs/dsh-focus/night-plugins.png"><img src="docs/dsh-focus/night-plugins.png" alt="星夜插件页，圆形流萤头像在刷新按钮左边，右侧开关完整可见" width="100%"></a></td>
    <td width="50%"><a href="docs/dsh-focus/dawn-tasks.png"><img src="docs/dsh-focus/dawn-tasks.png" alt="黎明自动化任务页，头像靠近新建按钮，下方两列推荐卡片清晰可见" width="100%"></a></td>
  </tr>
  <tr><td align="center"><b>星夜 · 插件</b><br>开关露出来了，向下滚动时头像还会缩小。</td><td align="center"><b>黎明 · 自动化任务</b><br>头像在「新建」左侧，任务说明和时间都能看清。</td></tr>
</table>

头像保留眨眼和发丝微动。回到对话，流萤自动恢复全身。星夜与黎明两套主题都沿用侧栏背后的天空，插件标题栏和任务卡片也跟着换色。无需手动开启专注模式。

以上为 Windows 上 DeepSeek Harness Desktop 0.3.0-rc.1 的独立测试窗口截图。点击图片可看原图，也可以[查看两套主题的 8 张实机图和升级步骤](docs/dsh-focus/README.md)。

## 角色与主题

- **星夜与黎明**　DSH 两套主题各覆盖 263 个 `--dsw-*` 颜色变量。星空延伸至顶栏、侧栏、账号区和会话页签，菜单与审批浮层保留磨砂底。
- **角色融入背景**　WebGL 2 着色器让翼尖在正文边缘逐渐淡出，沙漏下方的湖面与背景平滑衔接。窄窗或弹窗出现时，角色会缩小、移位或暂时隐藏。
- **跟随当前会话**　DSH 思考时流砂加快，回复时蝶翼展开，等待确认时出现光环。只有实时观察到同一轮开始和正常结束，才会闪光一次。
- **记住你的偏好**　DSH 在本机保存 11 项设置，包括人物大小、边距、背景浓度和 30 / 60 FPS。窗口失焦后目标降到 12 FPS，隐藏时暂停。

## DSH 三步安装

<table>
  <tr>
    <td width="50%"><img src="docs/dsh-night.png" alt="星夜主题下的观测计划示例" width="100%"></td>
    <td width="50%"><img src="docs/dsh-dawn.png" alt="黎明主题下的观测计划示例" width="100%"></td>
  </tr>
  <tr><td align="center">流萤 · 星夜</td><td align="center">流萤 · 黎明</td></tr>
</table>

两张预览均使用虚构会话和 DSH 样式在本地离线渲染。

1. [下载自动专注版 ZIP](https://github.com/LWD666/astral-companion/releases/download/v2.3.1-rc.2/dsh-firefly-companion-v2.3.1-rc.2.zip)，全部解压到准备长期保留的位置。打开 `dsh-firefly-companion` 文件夹，确认里面有 `package.json`、`cordis.patch.yml` 和 `lib`。
2. 在 DeepSeek Harness Desktop 打开「插件 → 添加插件」，选本地目录或粘贴上一步的文件夹完整路径。核对名称 `dsh-firefly-companion` 和版本 `2.3.1-rc.2`，安装并启用。
3. 从「应用 → 退出」关闭 DSH，再重新打开。切到「插件」看页头头像，再回到新会话看全身立绘。「设置 → 星轨伴行」中可切换星夜或黎明。

已有旧版的用户请先看[升级与回退](docs/dsh-focus/README.md)。安装后请保留插件目录。需要 DSH Desktop 的本地插件功能、WebGL 2 和至少 4096 像素的纹理上限。已在 DSH 0.3.0-rc.1 上实测，其他版本的界面与接口可能不同。

[插件设置、备份与回滚](adapters/dsh/README.md) · [插件源码](adapters/dsh/src)

## Windows Codex 桌面端

默认皮肤为「流萤·末光」。第一期的托盘、独立欣赏窗、专注模式和本地预览均可继续使用。

### Windows 源码更新 · 2.2.0.5

- **掉线恢复**　Codex 窗口关闭后，皮肤会释放绘图进程，重新打开 Codex 时再连接。绘图进程连续异常退出时最多重试 3 次，手动退出后保持关闭。
- **缩略图旁的黑块**　人物避开右侧缩略图，星空背景保持连续，避免横向图片列表导致整层消失或留下黑块。
- **切回时闪烁**　切回 Codex 时立即调整皮肤窗口层级，减少短暂消失，不抢焦点、不全局置顶。

以上修复已合入 Windows 源码。可运行 `python -B run.py` 编译使用。上方的 Windows 绿色包仍为 v2.2.0-rc.1，尚未包含这些修改。此次自动专注更新仅适用于 DSH。

![流萤与星砂，绿色版在 Windows 独立欣赏窗中的实际画面](docs/流萤-绿色包实测.png)

<table>
  <tr>
    <td width="64%"><img src="docs/desktop.jpg" alt="Windows 版 Codex 空白会话中的流萤陪伴层" width="100%"></td>
    <td width="36%"><img src="docs/desktop.webp" alt="流萤发丝、蝶翼与星砂的动态局部实录" width="100%"></td>
  </tr>
  <tr>
    <td align="center">Codex 桌面端 · 空白会话实机截图</td>
    <td align="center">陪伴层 · 动态细节</td>
  </tr>
</table>

### 选一种打开方式

| 你想做什么 | 怎么开始 |
| --- | --- |
| 直接在 Codex 旁使用 | [下载 Windows x64 绿色包](https://github.com/LWD666/astral-companion/releases/download/v2.2.0-rc.1/AstralCompanion-Firefly-v2.2.0-rc.1-win-x64.zip)。全部解压，双击 **AstralCompanion.exe** |
| 先看看流萤 | 下载或克隆仓库后，双击 [web/preview.html](web/preview.html)，在本地浏览器欣赏。无需编译，可离线使用 |
| 从源码启动桌面版 | 在 Windows 上安装 Python 3.10 或更新版本。在仓库根目录打开终端，运行 `python -B run.py` |

GitHub 自动提供的 **Source code (zip)** 和 **Code → Download ZIP** 是源码，内含完整流萤预览。想双击 EXE 请选绿色包。不要把 EXE 单独拖出来，保留同目录的 DLL 与 `web` 文件夹。

### 第一次使用

1. 打开 Windows 版 Codex，进入聊天页，尽量展宽窗口。
2. 双击 `AstralCompanion.exe`，看右下角的青色晶叶托盘图标。若图标被折叠，点任务栏的上箭头。
3. 初次启动若没有找到可显示的区域，程序会先打开独立欣赏窗。关闭欣赏窗后，托盘中的陪伴程序仍会等候 Codex。切回聊天页，给输入框右侧留出空白。

双击托盘图标可隐藏或显示。右击可切换「陪伴」「专注」，调整大小、位置、背景浓度、沙漏、星尘和 30 / 60 FPS 上限。切换深浅主题会改变背景，角色形态保持不变。独立欣赏窗内按 Esc 可离开欣赏模式。

要停止运行，在托盘菜单选择「退出陪伴」，再关闭另行打开的欣赏窗。没有安装服务，也不会写入开机启动项。退出后可以移除解压目录。偏好与 WebView2 缓存保存在 `%LOCALAPPDATA%\AstralCompanion\Firefly`。

### 没看到流萤时

- 先用托盘菜单「打开独立欣赏窗」。若画面正常，检查「显示陪伴层」是否开启，关闭遮挡输入框的弹窗，再展宽 Codex。界面出现多选回答面板时，陪伴层可能暂时隐藏，提交回答后通常恢复。
- 窗口最小化、系统高对比度模式或无法可靠识别输入区时会暂停显示。系统启用减少动态效果后可能只显示静态画面。
- 需要 Windows x64、.NET Framework 4.8、支持 WebGL 2 和至少 4096 像素纹理的显卡环境，以及 Microsoft Edge WebView2 Runtime（可在微软官网下载）。绿色包带有 WebView2 接口组件，系统仍需安装运行时。
- 遇到下载或安全提示，请先核对来源及发布页提供的 SHA-256。请勿关闭系统防护。

## 开发者与本地 AI 助手

```powershell
git clone https://github.com/LWD666/astral-companion.git
cd astral-companion
python -B run.py
```

首次构建从 NuGet 下载固定版本的 Microsoft.Web.WebView2 SDK，校验整包及所需文件的 SHA-256，使用 .NET Framework 的 C# 编译器生成 `build/Firefly/AstralCompanion.exe`。以后可直接启动该 EXE。构建前请退出旧进程。

- `python -B run.py --studio` 编译并单独欣赏流萤。
- `python -B run.py --build-only` 仅编译。离线时可加 `--sdk-dir <已校验的SDK目录>`，所需五个文件和哈希见 [run.py](run.py)。
- 安装 Playwright 与 Chromium 后，可运行 `python -B tests/preview.py` 测试预览。
- 在编译产物目录运行 `.\AstralCompanion.exe --selftest` 测试独立窗口，运行 `.\AstralCompanion.exe --selftest --follow` 测试模拟窗口跟随。两项应分别查看 `proof/native.txt` 的结果。
- 在仓库根目录用 PowerShell 运行 `.\tests\session-test.ps1`，用模拟窗口事件和测试进程验证待机、重新连接、异常重试和手动退出。
- 已自行配置登录启动的用户可以给新版 EXE 添加 `--on-login` 参数。没有可用的 Codex 窗口时，程序在托盘等待，不加载绘图组件。程序不创建登录项或计划任务。故障记录保存在本机偏好目录的 `recovery.log`，约 128 KiB 轮换一次。

播放器通过独立透明窗口工作，不修改 Codex 文件。窗口适配只检查进程、位置、可见性和控件边界，不读取对话正文、输入内容或账号凭据。播放器使用本地资源，不需要调用模型。Codex 客户端更新可能影响窗口识别。

DSH 的构建和测试命令见 [适配器指南](adapters/dsh/README.md)。目前不提供 macOS、Antigravity 或 ChatGPT 网页插件。仓库中的本地预览页不会向聊天网站注入内容。

## 许可与署名

- **程序代码**　Copyright © 2026 LWD666，采用 [MIT 许可](LICENSE)。可依照 MIT 条款使用、修改、分发及商用程序代码。
- **流萤同人资源**　不适用 MIT。流萤角色版权归米哈游所有。仅限非商业个人免费体验，严禁商用与倒卖。具体范围见 [资源说明](ASSETS.md)。请勿将含角色资源的整包用于商业用途。
- **第三方组件**　遵循各自许可。Windows 绿色包中保留 Microsoft 的 LICENSE.txt 与 NOTICE.txt。

本项目为《崩坏：星穹铁道》非官方同人作品，与米哈游、OpenAI、DeepSeek 或微软没有隶属或代言关系。
