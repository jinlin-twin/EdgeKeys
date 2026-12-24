# 轻键 EdgeKeys · Windows 鼠标悬浮快捷键

[English](README.md) · [下载 EdgeKeys.exe](https://github.com/jinlin-twin/EdgeKeys/releases/latest/download/EdgeKeys.exe) · [版本记录](https://github.com/jinlin-twin/EdgeKeys/releases)

轻键让你用鼠标点击悬浮球，在当前窗口执行复制、粘贴、撤销等键盘快捷键。适合两台电脑共用一把键盘、每台电脑各有鼠标的场景。两台电脑分别运行，互不依赖，无需联网，不同步剪贴板。

![悬浮球半隐藏、三键扇形和五键环形菜单](preview.png)

## 快速使用

1. 在配有 .NET Framework 4.8 的 Windows 10 或 11 上下载并运行 **EdgeKeys.exe**。无需安装，程序未做数字签名。
2. 选中文字或点进输入框，把鼠标移到右边缘的半圆，点击复制、粘贴或撤销。
3. 右键中心球，打开「设置快捷键」。右上角可切换简体中文和 English，保存后生效。英文界面下请选择 **Shortcut settings → 简体中文 → Save**。
4. 选择 Ctrl、Alt、Shift、Win 和主键，最多配置五组。选择「不显示」隐藏对应位置。一至三个位置沿边缘展开，四到五个时展开完整圆环。
5. 拖动中心球，松手 1.2 秒后自动吸附到主屏幕工作区最近的边缘。移远鼠标或在别处单击即可收起右键菜单。

![轻键中英文语言切换与自定义快捷键设置](settings-preview.png)

[查看四条边的全部布局](grid.png)

## 隐私和兼容性

轻键通过 Windows SendInput 向前台窗口发送按键，不采集遥测数据。配置保存在 %LOCALAPPDATA%\EdgeKeys\settings.txt。管理员窗口、安全桌面及部分全屏程序可能拒绝模拟按键。

## 编译

在已安装 .NET Framework 4.8 的 64 位 Windows 上退出轻键，运行项目目录中的 **build.cmd** 即可生成 EdgeKeys.exe。使用 C# 和 Windows Forms，无需第三方依赖。
