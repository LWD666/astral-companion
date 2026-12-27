# 星轨伴行 · Astral Companion

**把夏日舞台搬到对话框旁边。** 打开 Codex 或 DeepSeek Harness，三张抓拍接上知更鸟的演唱。7 秒的开屏结束，晴歌就坐在海边。点一下她，她会在镜头前画一颗心，再签上名字。

[下载双角色版](https://github.com/LWD666/astral-companion/releases/tag/v3.2.1-rc.1) · [离线试用](https://github.com/LWD666/astral-companion/releases/download/v3.2.1-rc.1/AstralCompanion-offline-preview.zip) · [从流萤版升级](#从流萤版升级) · [构建与测试](#构建与测试) · [资源条款](ASSETS.md)

![星轨伴行第二款动态皮肤，知更鸟·晴歌在海边画心签名](docs/summer/robin.png)

## 选一个适合你的入口

每个入口都包含 **知更鸟·晴歌** 和 **流萤·末光**。只需下载你用的那一端。两位角色共用安装入口，分别保存偏好。

| 使用场景 | 下载 ZIP | 解压后怎么用 |
| --- | --- | --- |
| 只想先看一眼 | [离线互动预览](https://github.com/LWD666/astral-companion/releases/download/v3.2.1-rc.1/AstralCompanion-offline-preview.zip) | 用桌面浏览器打开 `preview.html`。可以换角色、看开屏、试签名，无需登录 |
| Windows 10 / 11 x64 上的 Codex | [Windows 绿色版 3.1.5](https://github.com/LWD666/astral-companion/releases/download/v3.2.1-rc.1/AstralCompanion-v3.1.5-win-x64.zip) | 运行 `星轨伴行/AstralCompanion.exe`，打开 Codex 并切到前台 |
| DeepSeek Harness Desktop 0.4 | [本地插件 3.2.1-rc.1](https://github.com/LWD666/astral-companion/releases/download/v3.2.1-rc.1/dsh-firefly-companion-v3.2.1-rc.1.zip) | 在「插件 → 添加插件」选择本地目录，指向解压后的 `dsh-firefly-companion` |

这次双端一起预发布，版本号分别跟随各自的程序。请用上表的成品包。GitHub 自动生成的 Source code 是给开发者的源码。[核对下载文件的 SHA-256](https://github.com/LWD666/astral-companion/releases/download/v3.2.1-rc.1/SHA256SUMS.txt)

## 两个工作台，两种陪伴方式

| Windows · Codex | DeepSeek Harness 0.4 |
| --- | --- |
| [![侧栏展开时，晴歌坐在输入框右后方，正文仍然可读](docs/summer/codex.png)](docs/summer/codex.png) | [![晴歌在新会话页，海滩背景延伸到侧栏和标题栏](docs/summer/dsh.png)](docs/summer/dsh.png) |
| 真实陪伴层搭配模拟对话。输入框自然遮住小腿，人物随可用空间调整位置。 | DSH 隔离测试窗口截图。打开[插件管理页](docs/summer/plugins.png)，角色会缩成页头头像，回到对话恢复全身。 |

**晴歌 · 夏日庆典**　点晴歌的脸看镜前签名，也可以看她扶镜回望、侧耳听海、举麦邀唱。DSH 开启状态联动后，思考或使用工具时她会侧耳倾听，回复时举起麦克风。

**流萤 · 末光**　保留蝶翼、沙漏和星砂。在 DSH 里可切换星夜与黎明。喜欢原来的配色，可以关掉背景，只留下角色。

**开屏**　晴歌的三次快门、演唱和片尾标志共 7 秒，1080p、60 帧/秒。随包开屏静音，点击可跳过。宣传片中的音乐只用于视频展示。角色由项目自己的 WebGL 2 网格动画驱动。

### Windows 绿色版

1. 完整解压，保留同目录的 `web`、DLL 和许可文件。需要 .NET Framework 4.8、Microsoft Edge WebView2 Runtime 和支持 WebGL 2 的显卡。
2. 左击系统托盘的星轨图标打开快捷控制。右击可切换角色、重播开屏、进入专注模式或退出陪伴。只想单独看角色，可选「打开独立欣赏窗」。
3. 晴歌推荐搭配 Codex「设置 → 外观 → 浅色」。托盘里的「浅色界面优化」调节陪伴层，Codex 的全局主题仍由你自己决定。

### DSH 插件

1. 将插件解压到准备长期保留的位置。选中含 `package.json`、`cordis.patch.yml` 和 `lib` 的那一层文件夹。
2. 刷新插件列表并启用，确认显示 `3.2.1-rc.1` 和「运行中」。旧名称 `dsh-firefly-companion` 是沿用的插件 ID，两位角色都在里面。
3. 进入「设置 → 星轨伴行」点角色卡。可以设置 30 / 60 帧、背景浓度、尺寸和状态联动。老用户首次打开可能仍看到流萤，选择晴歌即可。

## 从流萤版升级

- **Windows**　右击旧托盘图标，选「退出陪伴」。把新版解压到独立目录再运行，保留旧文件夹以便回退。旧版仍在运行时，新版只会打开欣赏窗。有自建登录任务的用户请核对启动路径。
- **DSH 0.4**　先停用原插件，将整个原目录备份到插件目录之外。把新版同名文件夹里的内容覆盖到原插件实际目录，保留已有链接和配置。刷新后启用原条目即可，避免注册两个同名插件。回退时停用插件并恢复备份。
- **仍用 DSH 0.3**　继续使用[流萤自动专注版 2.3.1-rc.2](https://github.com/LWD666/astral-companion/releases/tag/v2.3.1-rc.2) 或 [2.3.0 稳定版](https://github.com/LWD666/astral-companion/releases/tag/v2.3.0)。

<details>
<summary><strong>看不到人物、开屏没播，或想让鼠标穿透？</strong></summary>

- **看不到人物**　把对话页切回前台，收起弹窗、拉宽窗口。空间不足、正文遮挡或系统高对比度模式可能让人物暂时隐藏。Windows 检查托盘里的「显示陪伴层」，DSH 检查插件是否运行中。
- **开屏没播**　先选晴歌，确认开启自动播放且系统未要求减少动态效果。Windows 在 Codex 新启动后首次进入前台时播放。DSH 要等到有足够留白的对话页，单纯切角色不会自动重播。两端均可选「重播开屏」。
- **需要穿透点击**　Windows 在托盘取消「点按角色签名」，仍可用菜单里的「镜前签名」。DSH 只有阅读区外的可见人物接受点击。
- **界面更新后异常**　[提交问题](https://github.com/LWD666/astral-companion/issues)时附客户端版本、皮肤版本、窗口缩放和复现步骤。截图请先遮住会话、账号和本地路径。

</details>

## 构建与测试

双角色版从 [studio](studio/) 构建。使用 Python 3.10+，在仓库根目录运行以下命令。常规构建使用已随附的静音视频和图层，无需下载原始 PV。

```powershell
python -B -X utf8 studio/rebuild.py
```

在 Windows x64 上加 `--windows` 会同时编译桌面版并运行布局测试。构建不会安装或启动客户端。

| 产物 | 位置 |
| --- | --- |
| 单文件互动预览 | `studio/outputs/星轨伴行-晴歌首演版/星轨伴行-双角色互动.html` |
| DSH 安装包 | `studio/work/prod/combined-dsh/dsh-firefly-companion-3.2.1-rc.1.zip` |
| Windows 可执行程序 | `studio/work/prod/combined-win/bin/AstralCompanion.exe` |

[重建说明](studio/重建说明.md) · [Windows 测试](studio/work/prod/combined-win/host-notes.md) · [DSH 测试入口](studio/work/prod/combined-dsh/verify.ps1)。仓库根目录原有的 `run.py`、`web/`、`src/windows/` 和 `adapters/dsh/` 保留给旧版流萤使用。

## 隐私与许可

皮肤资源在本地加载，无需 API Key。Windows 陪伴程序根据窗口和控件边界安排位置，DSH 根据会话阶段切换动作。皮肤不读取聊天正文或输入内容。

星轨伴行是《崩坏：星穹铁道》非官方同人项目，与米哈游、OpenAI、DeepSeek 和微软没有隶属或代言关系。原创程序代码采用 [MIT 许可](LICENSE)。角色、美术、PV 画面、标志和衍生资源遵循[资源说明](ASSETS.md)，仅供个人免费非商业体验，禁止倒卖。WebView2 组件保留[微软许可](studio/work/prod/combined-win/sdk/LICENSE.txt)及[第三方声明](studio/work/prod/combined-win/sdk/NOTICE.txt)。
