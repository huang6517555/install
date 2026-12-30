# 多语言项目打包与服务托管工具

当前完成：M0、M1、M2、M3、M4、M5

## 发布产物

Release 便携版位于 `dist/Packager-portable.zip`，解压后运行 `Packager.UI.exe`。

Inno Setup 安装包位于 `dist/Packager-setup.exe`。

工具自身是 WPF 桌面 EXE + 常驻 Agent；HTTP 服务是被打包项目的可选输出形态，不是工具自身的运行形态。

目标平台为 Windows 10/11 x64。M0 包含：

- `Packager.Core`：项目模型、能力矩阵、BuildPlan 二次校验、IPC 消息模型。
- `Packager.Detector`：Python、C#、C、JavaScript/TypeScript、HTML 探测，证据权重与四步置信度公式。
- `Packager.Agent`：当前用户 ACL 的 Named Pipe + JSON Lines 基础服务。
- `Packager.UI`：WPF 向导第 1–2 区骨架，支持项目目录选择、探测、语言确认和入口候选刷新。
- `tests/samples/`：五个确定样例和一个歧义样例。
- `Packager.Core.Parameters`：`parameters.json` 加载门禁、过滤、默认值归一和 token 解析。
- `Packager.Runtime`：Windows Launcher、静态 HTTP 托管、Job Object、服务 PID 与日志。
- `Packager.Packaging`：HTML HTTP staging、双 bat 和 ZIP 交付。
- `Packager.Builders`：Python PyInstaller、JavaScript/TypeScript esbuild + Node SEA 双路径与自动降级。
- M2 还包含端口注入/反代、健康检查、单调进度和便携式 EXE / ZIP 封装。
- M3 还包含 C#/C Builder、DLL 依赖诊断、Inno Setup 检测、staging 装配和 `.iss`/setup.exe 链路。
- M4 还包含统一诊断映射、产物校验、配置复用、日志导出、敏感信息脱敏和签名预留接口。
- M5 还包含 Capacitor Android 构建编排、HTML/JS Web 构建接入、APK 签名安全和专用进度映射。

验证命令：

```powershell
dotnet build Packager.sln --configuration Debug
dotnet test Packager.sln --configuration Debug
```

真实 EXE、setup.exe、APK 及工具链构建日志仍需在 Windows 10/11 x64 的后续阶段验收。
