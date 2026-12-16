# GlideDesk

A supervised desktop assistant for Windows. Ask where to click, follow a highlighted target, or review one proposed mouse or keyboard action at a time. Written in C# with Windows Forms and System.Speech.

![GlideDesk main window](preview.png)

## Try it in a minute

On 64-bit Windows 10 or 11 with .NET Framework 4.8 and Windows speech components, download and extract this repository. From PowerShell in the extracted folder run

```powershell
.\build.cmd test
.\GlideDesk.exe
```

The build uses the Windows .NET Framework compiler. No NuGet packages are required. Select **Demo** to see the target ring without taking a screenshot or calling a model.

## Connect a vision model

- **Gemini (default)** — Get a [Gemini API key](https://aistudio.google.com/apikey) for your project. Leave Gemini selected, paste your key into the masked box beside `gemini-3.8-flash`, then click **Test**. The test sends a generated blue circle and a fixed prompt to the selected model. It never captures your screen or uses your preferences. A successful check identifies the blue circle. Check your [API limits](https://aistudio.google.com/rate-limit) and billing separately from your Gemini app subscription.
- **Local** — Install [Ollama](https://ollama.com/download/windows), start it and run `ollama pull qwen3-vl:4b`. The left field should match the installed model. The app expects an OpenAI-compatible vision chat endpoint on 127.0.0.1 port 11434 with JSON output support. Performance depends on your hardware.
- **Cloud** — Select **OpenAI**, enter your API key in the masked right field and choose a vision model supporting Chat Completions and JSON mode. API usage is billed separately. The key is kept in memory only. Never put keys in the task or preferences.

Changing providers clears the key field. Keys stay in memory for this session. There is no automatic fallback to another service. Gemini requests use [Google’s OpenAI-compatible endpoint](https://ai.google.dev/gemini-api/docs/openai) directly. No OpenAI account is needed for Gemini. A test uses one API request. Each task can use up to 12 more.

## First task

1. Open a blank Notepad document on the primary monitor. Close private windows and notifications.
2. Keep **Guide only** checked. Type “Show me where to open the File menu” or choose **Dictate** and speak one sentence. Check the transcript.
3. Press **Start** and review the screen-sharing prompt. Follow the ring manually, then choose **I did it** for another observation.
4. For assisted editing, uncheck **Guide only** before starting a new task. Try “Type Hello in the blank document, then stop.” Inspect the proposed action and target before approval.
5. **Ctrl+Alt+S** stops the session. **Ctrl+Alt+G** interrupts and brings back the panel. Editing your task cancels the current plan. **Save** stores only custom instructions in `%LOCALAPPDATA%\GlideDesk\preferences.txt`.

## How it works

Desktop.cs hides the floating panel and captures the primary display. Planner.cs sends the resized JPEG, instructions and step history to the selected endpoint. It parses one JSON decision and checks the action type, coordinates, key names and text length. The UI blocks control in guide mode. In action mode it checks foreground focus and compares the area around pointer targets before applying an approved step. Each new observation repeats the cycle, up to 12 per task.

## Limits and privacy

This is an experimental personal project. Models can misread controls, follow malicious on-screen instructions or miss changes within a window. Approval and visual checks are imperfect. Avoid terminals, private data, credentials, payments, destructive actions and elevated windows. Stop cannot undo an action or recall data already sent. Cloud tasks transmit the whole primary display to the provider you select (Google or OpenAI). Avoid private information, especially on free tiers where inputs may be used to improve products. GlideDesk does not save screen images to disk.

Speech requires an installed Windows recognizer for your language. Dictation uses one utterance at a time. There is no continuous voice streaming, unattended execution, drag support or secondary-monitor targeting. Text entry uses Windows SendKeys and may vary by layout. A shortcut conflict is reported on startup.

## Verification

`build.cmd test` constructs the form offscreen and runs offline fixtures for model response decoding, coordinate mapping, malformed actions, disallowed keys, multiline text rejection request formatting, endpoint selection and sample image generation. These checks do not exercise a live model, microphone or actual desktop input.
