# 星轨伴行 · 流萤

让流萤坐在 Codex 窗口的右下角。写代码时可以看见轻摆的发丝、展开的蝶翼和沙漏，想留出更多阅读空间，切到「专注」就好。

**默认皮肤就是流萤·末光。** 角色、动作、昼夜背景和特效均已打包，无需另找素材或配置 API Key。目前支持 Windows x64 版 Codex。非官方同人作品，免费提供个人非商业体验。

[下载 Windows 绿色包](https://github.com/LWD666/astral-companion/releases/tag/v2.2.0-rc.1) · [安装与启动](#选一种打开方式) · [资源使用说明](ASSETS.md)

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

## 选一种打开方式

| 你想做什么 | 怎么开始 |
| --- | --- |
| 直接在 Codex 旁使用 | 到 [Releases](https://github.com/LWD666/astral-companion/releases) 的 Assets 区选择文件名以 **win-x64.zip** 结尾的绿色包。全部解压，双击 **AstralCompanion.exe** |
| 先看看流萤 | 下载或克隆仓库后，双击 [web/preview.html](web/preview.html)，在本地浏览器欣赏。无需编译，可离线使用 |
| 从源码启动桌面版 | 在 Windows 上安装 Python 3.10 或更新版本。在仓库根目录打开终端，运行 `python -B run.py` |

GitHub 自动提供的 **Source code (zip)** 和 **Code → Download ZIP** 是源码，内含完整流萤预览。想双击 EXE 请选绿色包。不要把 EXE 单独拖出来，保留同目录的 DLL 与 `web` 文件夹。

## 第一次使用

1. 打开 Windows 版 Codex，进入聊天页，尽量展宽窗口。
2. 双击 `AstralCompanion.exe`，看右下角的青色晶叶托盘图标。若图标被折叠，点任务栏的上箭头。
3. 初次启动若没有找到可显示的区域，程序会先打开独立欣赏窗。关闭欣赏窗后，托盘中的陪伴程序仍会等候 Codex。切回聊天页，给输入框右侧留出空白。

双击托盘图标可隐藏或显示。右击可切换「陪伴」「专注」，调整大小、位置、背景浓度、沙漏、星尘和 30 / 60 FPS 上限。切换深浅主题会改变背景，角色形态保持不变。独立欣赏窗内按 Esc 可离开欣赏模式。

要停止运行，在托盘菜单选择「退出陪伴」，再关闭另行打开的欣赏窗。没有安装服务，也不会写入开机启动项。退出后可以移除解压目录。偏好与 WebView2 缓存保存在 `%LOCALAPPDATA%\AstralCompanion\Firefly`。

## 没看到流萤时

- 先用托盘菜单「打开独立欣赏窗」。若画面正常，检查「显示陪伴层」是否开启，关闭遮挡输入框的弹窗，再展宽 Codex。界面出现多选回答面板时，陪伴层可能暂时隐藏，提交回答后通常恢复。
- 窗口最小化、系统高对比度模式或无法可靠识别输入区时会暂停显示。系统启用减少动态效果后可能只显示静态画面。
- 需要 Windows x64、.NET Framework 4.8、支持 WebGL 2 和至少 4096 像素纹理的显卡环境，以及 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。绿色包带有 WebView2 接口组件，系统仍需安装运行时。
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

播放器通过独立透明窗口工作，不修改 Codex 文件。窗口适配只检查进程、位置、可见性和控件边界，不读取对话正文、输入内容或账号凭据。播放器使用本地资源，不需要调用模型。Codex 客户端更新可能影响窗口识别。

**适配计划**　后续优先研究 DeepSeek Harness（DSH）和新角色。暂不提供 DSH、macOS、Antigravity 或 ChatGPT 网页插件。仓库中的本地预览页不会向聊天网站注入内容。

## 许可与署名

- **程序代码**　Copyright © 2026 LWD666，采用 [MIT 许可](LICENSE)。可依照 MIT 条款使用、修改、分发及商用程序代码。
- **流萤同人资源**　不适用 MIT。流萤角色版权归米哈游所有。仅限非商业个人免费体验，严禁商用与倒卖。具体范围见 [资源说明](ASSETS.md)。请勿将含角色资源的整包用于商业用途。
- **第三方组件**　遵循各自许可。Windows 绿色包中保留 Microsoft 的 LICENSE.txt 与 NOTICE.txt。

本项目为《崩坏：星穹铁道》非官方同人作品，与米哈游、OpenAI 或微软没有隶属或代言关系。
