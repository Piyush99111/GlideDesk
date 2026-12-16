# GlideDesk

A floating Windows assistant for navigating the desktop by voice or text. Drag **Glide** to move the bar. Use the sliders button on the right to open or collapse **Options**. The mint **Run** button starts a task. The red **Stop** button cancels it and mutes the microphone.

![Floating command bar](bar.png)

## Start without a key

Download and extract the source on 64-bit Windows 10 or 11 with .NET Framework 4.8 and Windows speech components. Open PowerShell in that folder and run

```powershell
.\build.cmd test
.\GlideDesk.exe
```

Select **Options → Guide**, enter **next tab** and press Enter. You should see the keyboard shortcut without uploading a screenshot. Select **Smart** to run supported browser shortcuts, or choose **Demo** to see the target marker.

![Expanded options and controls](preview.png)

## Decide what GlideDesk can do

| Mode | Behavior |
| --- | --- |
| Smart (default) | Runs listed browser navigation shortcuts in recognized browsers. Allows up to two model-suggested scrolls in a foreground browser per vision task with a 1.2 second warning. Move the pointer during the warning to cancel. Clicks, text, model-proposed key presses and other actions require review. |
| Guide | Explains and points. You perform every step. |
| Dry run | Previews one proposed step without sending input. Vision previews still share the selected screen. |
| Supervised | Requires confirmation for each action, including local shortcuts. |

**Ctrl+Alt+S** stops the task and microphone. **Ctrl+Alt+G** cancels and focuses the task field. **Enter** runs the current task. For a browser shortcut, bring the intended browser forward before focusing GlideDesk. Check that the correct tab is active. Process-name checks cannot verify the page.

## Voice and Wispr Flow

The microphone starts off. Choose **Options → Voice input**. **Ctrl+Alt+D** activates the current voice option. Windows recognition uses an installed desktop speech recognizer. Install English speech support if needed.

| Choice | How to use it |
| --- | --- |
| Push to talk | Hold **Mic**, speak, release and review the transcript. Press Enter to run. The hotkey starts or cancels one utterance. |
| Continuous | Select **Mic** to accept successive utterances while idle. Each recognized request starts a new task. Say **stop** to mute or use the stop shortcut. |
| Hey Glide | Select **Mic**, then say **Hey Glide, next tab**. Alternatively say **Hey Glide**, then give one request within six seconds. |
| Wispr Flow | Select **Mic** to focus the task field. Use your installed [Flow](https://wisprflow.ai/) dictation shortcut, check the text, then press Enter. Flow operates separately under its own privacy settings and plan limits. |

Continuous and wake modes listen locally while **Live** is visible. They can mishear nearby speech. Use Guide first. The wake phrase is checked against recognized text. These modes do not stream audio to Gemini. During an active task, voice accepts stop rather than replanning. **Speak replies** uses local Windows text-to-speech. Avoid private information when others can hear you.

## Keep costs at zero

- Gemini is optional. Use a [Google AI Studio key](https://aistudio.google.com/apikey) belonging to a **free-tier project without a linked billing account**. Check [billing](https://ai.google.dev/gemini-api/docs/billing) yourself before ticking the box. GlideDesk cannot inspect account billing. The checkbox is a local declaration, not a spending cap. It resets when the key changes. No paid OpenAI endpoint is enabled in this build.
- **Test** sends a synthetic blue circle and fixed prompt. A vision task requests permission to send your selected display, instructions and step history. A task has up to eight observations. Free quotas and model availability may change.
- To use local vision, install [Ollama](https://ollama.com/download/windows) and run `ollama pull qwen3-vl:4b`. Select **Ollama** to use the local endpoint directly. On a Gemini HTTP 429 response during a task, GlideDesk offers to retry the current frame and continue that task through local Ollama. Declining ends the task. The key is never forwarded. Use a trusted local server and a locally downloaded model. Cloud-tagged model names are blocked.
- Keys are kept in memory. Switching providers clears the key. **Save** writes custom instructions only to `%LOCALAPPDATA%\GlideDesk\preferences.txt`. Keep secrets out of preferences and task text.

## Offline shortcuts

| Local phrases | Where they work |
| --- | --- |
| scroll down, scroll up, page down, page up | Page Down or Page Up in the active app |
| go to top, go to bottom | Ctrl+Home or Ctrl+End in the active app |
| new tab, next tab, previous tab | Chrome, Edge, Firefox, Brave, Opera and Vivaldi |
| zoom in, zoom out, reset zoom, find on page | Same browsers |

Exact phrases ignore case, extra whitespace and trailing periods. The status line in Options shows **Offline** or **Vision**. Local commands bypass screenshots and model calls. Other tasks require screen consent and a provider. Browser checks use the process name and cannot verify the selected tab.

Smart still asks before **new tab** and **find on page**. Local shortcuts target the foreground app. The display selector only affects vision tasks.

## Limits and testing

This experimental assistant captures one display at a time. Reopen it after changing monitor layout. Gemini receives the entire selected display when you authorize vision. Close sensitive windows and notifications beforehand. Do not use it for payments, credentials, deletion or privileged apps. Stop cannot recall submitted data or undo previous input. Duplicate JPEGs end a task early. A moving clock can defeat this check.

`build.cmd test` exercises compact and expanded form layout, shortcut rules, wake-phrase parsing, simulated voice requests, mode boundaries, billing confirmation, model restrictions, coordinates and synthetic model responses. It needs no microphone, provider or desktop interaction. The optional `GlideDesk.exe --speech-test` checks an installed desktop recognizer with an emulated phrase (exit 0 for success, 18 for unavailable or failed). Live audio, model behavior and physical input still require device testing.
