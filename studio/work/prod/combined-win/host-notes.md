# 星轨伴行 · Windows 双角色版

本轮在原流萤 v2.2.0.7 及晴歌单角色宿主基础上合并。编译在独立目录进行，不包含安装动作。

## 构建

将完整双角色网页目录放在相邻的 combined-web/，或通过 --web 指向它。需要 Windows 10/11 x64、.NET Framework 4.8、Python 3.10+。sdk/ 内为 Microsoft.Web.WebView2 1.0.4370.26，构建前和复制后核对 3 个 DLL 与 2 个许可文件的 SHA-256。无下载和包管理操作。

```powershell
python -B -X utf8 build.py --web ../combined-web --tests
```

可用 --host-only 只编译宿主。编译程序不会启动真实客户端。源码包括 src/windows/、tests/、sdk/、build.py、版权和资源说明。发布便携包采用 bin/ 中的 AstralCompanion.exe、3 个 DLL、说明和许可文件、web/。不要带入测试缓存、proof、build 或历史备份。

## 宿主与角色

- 使用单一 Windows x64 程序、单一托盘。原有 --on-login 入口可复用。看护进程与渲染进程分离，渲染器退出或客户端离开时沿用原本的恢复与待机机制。单实例、就绪事件和待机事件独立于旧版。
- 默认启动晴歌。两套配置分别保存于 %LOCALAPPDATA%\AstralCompanion\Desktop\preferences.json 的 robin 与 firefly 项。第一次从 Firefly 和 Robin-Summer 下的 preferences.json 只读导入，之后独立保存。保留旧配置。
- 左击托盘弹出本地 panel.html，右击可打开高级菜单。欣赏窗是同进程第二个本地 WebView2。角色选项通过受限字符串指令发给宿主。用户启动第二次时通过本地通知事件唤起已有欣赏窗。独立 --studio 也可在未启动陪伴层时使用。
- 切换时同一个透明控制器重载所选角色的页面，隐藏上个画面并重新测量。流萤使用原始 firefly/preview.html?overlay，保留星夜、黎明、沙漏、蝶翼、星砂、微光、浓度、可见性与输入区遮罩。晴歌使用 overlay.html，角色主体靠右，伸入正文的部分按文字范围柔化，头部或主体小区域可点按签名。关闭点按功能可完全穿透。页面不能打开外站、下载或请求权限。
- 每次新客户端进程首次符合条件的窗口播放所选角色开屏，晴歌不依赖输入框的定位回执。仅在 Codex 前台、空间可用、无菜单且未减少动效时播放。开屏不抢焦点，点击跳过，超时收起。右侧未能安全显示、宽屏菜单及输入控件情况由原 UIA 几何判定处理。不会读取对话或键入内容。
- 安装前应备份原版和登录项信息，待托盘正常退出后再升级。不可同时运行多个旧版陪伴托盘。以原有登录入口启动时检测到流萤或晴歌旧守护程序会安静退出。手工启动检测到旧版时只打开欣赏窗。升级或回退应使用完整对应版本，避免混用不同版本的网页和程序。

## 可复验测试

在本目录依次执行，原生合成测试不选择实际 Codex 窗口。preview 测试约十余秒，合成跟随测试最长约两分钟。日志请分别留存。测试产生的 proof/ 与 test-profile/ 仅供本机使用。

```powershell
foreach ($case in @('overlay','studio','firefly')) {
  $argstr = switch ($case) {
    'overlay' {'--selftest --follow'}
    'studio' {'--selftest'}
    'firefly' {'--selftest --firefly'}
  }
  $proc = Start-Process -FilePath "$PWD/bin/AstralCompanion.exe" -ArgumentList $argstr -WorkingDirectory "$PWD/bin" -WindowStyle Hidden -PassThru -Wait
  Get-Content -LiteralPath bin/proof/native.txt -Encoding utf8
  Copy-Item -LiteralPath bin/proof/native.txt -Destination "bin/proof/qa-$case.txt" -Force
  if ($proc.ExitCode -ne 0) {throw "原生自测失败"}
}
& '.\tests\session-test.ps1'
```

构建期检查覆盖 4320 组晴歌避让、108 组面板 DPI 和位置、配置独立与序列化、资源限制和过期测量。原生测试覆盖 WinForms 绘制、Hide/Show、两种原生开屏、面板指令、签名、暂停恢复、两次角色切换及流萤昼夜 WebGL。独立会话测试模拟 10 次关闭、13 次队列检查、异常恢复和两种退出。未用这些结果替代用户实际账户的安装与交互验收。
## 晴歌开场与背景融合测试

- web/robin.mp4 在本机预读。晴歌 1920 × 1080、60 帧/秒的视频铺满宿主与显示器工作区的交集，包含标题栏并避开任务栏。WebView2 使用居中 cover，DirectComposition 使用统一缩放倍率。在 3072 × 1824 窗口中，视频表面为 1819 × 1080。重播时，开屏完全遮住角色后暂停背后的动作，最后 2.3 秒启动下方皮肤，最后约 0.64 秒平滑淡出。保留点击跳过、减少动态效果及失焦退出。流萤独立沿用原有构图。
- 自测模拟普通窗口和 3072 × 1824 客户区，验证自动播放、一次性门控、角色动态进入和点击跳过。proof/DayOpen.png 及 DayClosed.png 使用测试程序排版的示例正文与透明皮肤合成。颜色对比度由模拟色值和实际陪伴层像素计算。
- Windows 3.1.3 的跟随页在同一海滩图中增加舞台、云层和海面的显色。布局根据输入框与阅读边界估计空白范围。靠近正文时保持均匀的低浓度底图，输入区额外降低覆盖率。没有添加黑色遮罩。专注模式、小窗口、仅人物和菜单仍按原有逻辑避让。开关不会改写 Codex 本身的配置。
- HostDarkOpen.png 与 HostDarkClosed.png 用同一个晴歌图层合成深色底白字，模拟当前宿主尚未应用浅色配置的情形。SunnyClear.png 是隔离 WebView2 在无文字遮挡时输出的透明图层。这里只读取陪伴程序自己的渲染结果。原生文件版本与 DSH 插件版本独立。

## 侧栏及坐姿测试

3.1.5 使用 UI Automation 已有的控件类型与边界，不读取文字。在内存中保留有限区域的占用范围和一个匿名滚动参照。晴歌浅色默认靠下签名姿态以窗口留白计算等比尺寸，在侧栏切换时适配，滚动时保持相同取景。窗口移动、编辑框换行和滚动可能需要一次测量才会跟上。测量暂不可用时先保护阅读范围，不能安全定位时继续使用原有暂停策略。

输入卡的内边距与圆角由默认布局估计，卡内让出整块人物像素。超高输入框、弹窗或侧边浮动控件、手动偏移、上方或中部锚点、专注模式及非默认姿态沿用保守避让。头部点击窗只覆盖脸部，不会占用输入框。

在原生跟随自测中，SeatOpen.png 和 SeatClosed.png 使用合成排版。SeatActor、SeatCard、SeatFull 分别代表完整避让、只遮住输入卡、无遮挡的人物透明层。所有样本定格同一姿势，比较同尺寸下的 alpha 总量。OUTSIDE 的分母是只扣除输入卡的人物图层，whole 的分母是整张人物图层。几何测试还覆盖 3456 组操作按钮高度、侧栏宽度、显示器原点、DPI 与锚点排列。

