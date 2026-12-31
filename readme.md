<div align="center">
  <img src="Assets/Ghost-v2.png" width="88" alt="">
  <h1>Ghost AutoTyper</h1>
  <p>Prepare text once. Type it into a Windows app at your own pace.</p>
  <p><a href="https://youtu.be/EkOeYhEI8e4"><strong>▶ Watch the 22-second demo on YouTube</strong></a></p>
  <p><a href="#build-and-run">Build and run</a> &nbsp; · &nbsp; <a href="#first-run">First run</a> &nbsp; · &nbsp; <a href="#typing-settings">Typing settings</a> &nbsp; · &nbsp; <a href="#troubleshooting">Troubleshooting</a></p>
  <img src="Assets/editor.png" width="530" alt="Ghost AutoTyper editor with a sample project update, 120 WPM, 100% accuracy, and an estimated duration of 18 seconds">
  <p><kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>S</kbd> to start in the destination window &nbsp; · &nbsp; <kbd>Esc</kbd> to stop</p>
</div>

## Build and run

The desktop app shown above uses **C# and WPF**. It runs on 64-bit Windows with the .NET Framework 4.x compiler and WPF libraries. No Python installation is needed.

From the repository root, run these commands in PowerShell.

```powershell
.\Native\build.ps1
.\Native\Ghost.exe
```

After the first build, open `Native\Ghost.exe` directly. Close the app before rebuilding.

> **Looking for downloads?** The [GitHub Actions workflow](.github/workflows/build.yml) packages the [earlier Python app](autotyper.py). To get the interface and shortcuts shown here, build the Windows version above.

## First run

1. Open Ghost AutoTyper and paste a short sentence. Paste accepts plain text and blocks images. Select text and use **B**, **I**, or **U** to add formatting.
2. Check the estimate beside the character count. For your first test, keep accuracy at **100%**.
3. Open a blank document in Notepad, click where you want the text, and press **Ctrl+Alt+S**. Typing begins after three seconds.
4. Press **Esc** to cancel the countdown or stop typing. Repeated start shortcuts are ignored while a run is active.

**Prefer the mouse?** Click **Start typing**, then switch directly to the destination within three seconds. Ghost locks onto the first other window you select. Switching windows again stops the run.

> [!IMPORTANT]
> The lock tracks a window. It cannot distinguish tabs or fields inside that window. Keep the cursor in place until typing finishes. Line breaks and tabs send Enter and Tab, which can submit a form or move focus.

## Typing settings

| Control | Default | What it changes |
| --- | --- | --- |
| Speed | 120 WPM | Choose 1–600 words per minute. Timing assumes five characters per word. |
| Accuracy | 100% | Lower values simulate occasional wrong letters followed by Backspace and a correction. |
| Repeat | 1 | Type the text 1–9,999 times with a one-second pause between rounds. |
| Loop | Off | Repeat until stopped. The estimate changes to **Continuous**. |

The estimate includes the countdown, expected corrections, and pauses between rounds. Actual timing depends on Windows and the receiving app.

## Troubleshooting

| What you see | What to try |
| --- | --- |
| **Focus changed** | Click the destination again and press **Ctrl+Alt+S**. A new run starts from the beginning. |
| **Ctrl+Alt+S unavailable** | Close any other copy of Ghost and reopen the app, or use **Start typing**. |
| **Text only** | Copy the text itself. Screenshots and embedded pictures cannot be pasted. |
| Formatting behaves unexpectedly | Test in a rich-text editor that supports Ctrl+B, Ctrl+I, and Ctrl+U. Start with those styles off. |

## Project files

- [Typing engine and shortcuts](Native/Ghost.cs) · [Window layout](Native/Window.xaml) · [Build script](Native/build.ps1)
- [Windows tests](Native/test.ps1) check the editor, estimates, paste filtering, and window locking. The final check opens a temporary text field and needs foreground focus.
- [Privacy policy](PRIVACY.md)
