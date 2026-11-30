# 极简闹钟 · Mini Alarm

一个**单文件网页闹钟**，外加一层 22KB 的 Windows 外壳（WebView2）。双击就能用，不装依赖、不联网注册、数据全在本机。

![截图](assets/screenshot.png)

## 下载

不想看代码，直接去 **[Releases](https://github.com/Cimshy/mini-alarm/releases/latest)** 下载现成的：

| 文件 | 是什么 | 怎么用 |
| --- | --- | --- |
| `mini-alarm-windows-x64-v1.0.0.zip` | 桌面版完整包（exe + 界面 + 依赖 DLL + 源码） | 解压到任意可写目录，双击 `极简闹钟.exe` |
| `minimal-alarm.html` | 单文件网页版，零依赖 | 双击用 Chrome / Edge 打开 |

桌面版要求 Win10 1903+ 或 Win11（64 位），需 .NET Framework 4.8 与 WebView2 Runtime（系统通常自带）；**别放在 `C:\Program Files`**，那里没写入权限，程序会把数据转存到 `%LOCALAPPDATA%`。

## 功能

- **多个闹钟**，24 小时制，可编辑「到点要做的事」
- **到点语音播报事项**：中文御姐音，念 3 遍后自动结束，**全程没有任何提示音 / 滴滴声**
- **右下角悬浮提示卡**：铃铛图标闪烁晃动 + 时间 + 事项，可「停止」或「5 分钟后再提醒」
- **每晚 0 点自动汇总**：今天做了哪些、完成了多少，再提醒明天要做什么
- **今日 / 明日清单**，可勾选完成
- **时间源二选一**：网络授时（苏宁、jsDelivr、worldtimeapi 三级兜底）或自定义时间
- **每日一句**：内置 110 条古诗词 / 名言，另接今日诗词与一言接口，每分钟换一句
- **天气**：按 IP 定位，实时温度 + 湿度（Open-Meteo），15 分钟刷新一次
- **外观**：跟随系统 / 深邃 / 显色 / 自定义背景（照片或视频，只换背景不动配色）
- **数据迁移**：一键导出 JSON 备份，换电脑导入即可

## 两种用法

**1. 浏览器里跑**：双击 `极简闹钟.html`。Chrome / Edge 都行，但刷新后要先点一下页面，浏览器才允许语音出声。

**2. 桌面程序**：双击 `极简闹钟.exe`。原生窗口、无地址栏，语音不需要先点击。

整个文件夹就是程序，没有任何安装痕迹。拷到 U 盘、网盘、另一台电脑，解压后双击照样用，闹钟和设置都在 `数据` 子目录里跟着走。

依赖（Win10 1903+ / Win11 都自带）：

- .NET Framework 4.8
- Microsoft Edge WebView2 Runtime（装过 Edge 就有）

缺了会弹窗给下载地址，不会一闪而过。

## 目录结构

```
极简闹钟.exe            外壳程序（22KB）
极简闹钟.html           全部界面与逻辑，单文件、零依赖
WebView2Loader.dll      WebView2 原生加载器
Microsoft.Web.WebView2.*.dll
使用说明.txt
源码/                   外壳的 C# 源码与编译脚本
   Program.cs
   app.manifest
   app.ico
   build.ps1
数据/                   首次运行生成：闹钟、完成记录、设置、自定义背景
```

想改界面或功能，直接编辑 `极简闹钟.html`，在窗口里按 **F5** 就能看到效果，不用重新编译。

## 一些实现上的取舍

- **语音**：走 `speechSynthesis`，音色靠 `pitch 0.78 / rate 0.9` 加系统女声（Huihui / Yaoyao）压出御姐感。桌面版外壳传了 `--autoplay-policy=no-user-gesture-required`，绕开 Chromium「必须先交互才许说话」的限制，实测无点击也能正常播报。
- **页面来源**：桌面版用 `SetVirtualHostNameToFolderMapping` 把文件夹映射为 `https://alarm.local`，而不是 `file://`。这样 localStorage、IndexedDB 都有完整权限，自定义视频背景也存得下。
- **提示音**：全程只用 TTS，没有任何音频文件、没有 `AudioContext`，所以不存在「先叮一声再说话」。
- **数据**：`localStorage` 存结构和设置，自定义背景的图片/视频走 `IndexedDB`（失败时退化为 `localStorage` 的 dataURL）。

## 重新编译外壳

需要 .NET Framework 自带的 `csc`（Windows 自带），以及 NuGet 包 `Microsoft.Web.WebView2` 里的三个 DLL（已随仓库提供）。

```powershell
cd 源码
.\build.ps1
```

## License

MIT
