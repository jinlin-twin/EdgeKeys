# EdgeKeys · Windows floating keyboard shortcuts

[简体中文](README.zh-CN.md) · [Download EdgeKeys.exe](https://github.com/jinlin-twin/EdgeKeys/releases/latest/download/EdgeKeys.exe) · [Releases](https://github.com/jinlin-twin/EdgeKeys/releases)

Use your mouse to copy, paste and undo in the active Windows app. Hover over a floating button on the screen edge to open a radial menu with up to five custom keyboard shortcuts.

![EdgeKeys collapsed, three-key fan and five-key radial menu](preview.png)

## Quick start

1. Download **EdgeKeys.exe** and run it on Windows 10 or 11 with .NET Framework 4.8. No installer is needed. The executable is unsigned.
2. Select text or focus an input field. Hover over the half-circle on the right edge and click **Copy**, **Paste** or **Undo**.
3. Right-click the center to open **Shortcut settings**. Choose **English** or **简体中文** and click **Save**. Set a row to **Hidden** to remove it.
4. Drag the center anywhere. After 1.2 seconds it snaps to the nearest edge of the primary work area. Move away or click elsewhere to dismiss the context menu.

![Configure Ctrl, Alt, Shift and Win combinations with the mouse](settings-en.png)

## Sharing one keyboard across two PCs

Run a copy on each PC. Each mouse controls shortcuts on its own computer, even when the physical keyboard is switched to the other one. EdgeKeys does not synchronize clipboards or send input over the network.

## How it works

C# and Windows Forms draw a translucent layered window. The shortcut buttons keep the target app in focus and use Windows SendInput. One to three shortcuts follow the edge. Four or five expand into a full circle. [View all layouts](grid.png).

Settings stay in %LOCALAPPDATA%\EdgeKeys\settings.txt. EdgeKeys does not collect telemetry. Elevated apps, secure desktops and some full-screen apps may reject synthetic input.

## Build

On 64-bit Windows with .NET Framework 4.8, quit EdgeKeys and run **build.cmd** from the project directory. It invokes the framework C# compiler and produces EdgeKeys.exe. No external packages are needed.
