# EdgeKeys · Windows floating keyboard shortcuts

[简体中文](README.zh-CN.md) · [Download EdgeKeys.exe](https://github.com/jinlin-twin/EdgeKeys/releases/latest/download/EdgeKeys.exe) · [Releases](https://github.com/jinlin-twin/EdgeKeys/releases)

Use your mouse to copy, paste and undo in the active Windows app. Hover over a floating button on the screen edge to open a radial menu with up to five custom keyboard shortcuts.

![EdgeKeys collapsed, three-key fan and five-key radial menu](preview.png)

## Quick start

1. Download **EdgeKeys.exe** and run it on Windows 10 or 11 with .NET Framework 4.8. No installer is needed. The executable is unsigned.
2. Select text or focus an input field. Hover over the half-circle on the right edge and click **Copy**, **Paste** or **Undo**.
3. Right-click the center to open **Shortcut settings**. Choose **English** or **简体中文** and click **Save**.
4. Select any left or right Ctrl, Alt, Shift or Win buttons. The main key is optional. To remove a row, deselect all modifiers and choose **None**.

## Single shortcut and trigger modes · v1.1.0

For **Right Alt** alone, select **R Alt**, leave the key at **None** and clear the other rows. Hover over the half-circle to reveal one full button. Left-click or hold it directly. There is no submenu. Move it by dragging with the right mouse button. With multiple shortcuts, drag the center with the left button. The control snaps to the nearest edge after 1.2 seconds.

| Trigger | Mouse action |
| --- | --- |
| Tap | Click to send one press and release. |
| Hold | Press and hold the left button. Release anywhere to let go. |
| Lock | Click to keep the keys down. Click again to release. A white ring marks the active shortcut. |

Only one shortcut stays down at a time. A change of foreground window, a right-click on the control or a normal exit releases held keys. Hold and Lock keep a key down without generating repeat presses. Some layouts treat Right Alt as AltGr. Global shortcut tools can intercept it before it reaches the focused app.

Version 1.0 settings load in Tap mode. Existing generic modifiers map to their left-side equivalents.

![Configure Ctrl, Alt, Shift and Win combinations with the mouse](settings-en.png)

## Sharing one keyboard across two PCs

Run a copy on each PC. Each mouse controls shortcuts on its own computer, even when the physical keyboard is switched to the other one. EdgeKeys does not synchronize clipboards or send input over the network.

## How it works

C# and Windows Forms draw a translucent layered window. The shortcut buttons keep the target app in focus and use Windows SendInput. One shortcut expands in place. Two or three follow the edge. Four or five expand into a full circle. [View all layouts](grid.png).

Settings stay in %LOCALAPPDATA%\EdgeKeys\settings.txt. EdgeKeys does not collect telemetry. Elevated apps, secure desktops and some full-screen apps may reject synthetic input.

## Build

On 64-bit Windows with .NET Framework 4.8, quit EdgeKeys and run **build.cmd** from the project directory. It invokes the framework C# compiler and produces EdgeKeys.exe. No external packages are needed.
