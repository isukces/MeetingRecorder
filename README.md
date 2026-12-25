# MeetingRecorder

[Polski](README-pl.md) | English

MeetingRecorder is a lightweight Windows desktop application for recording audio during online meetings, video calls and voice conversations (Microsoft Teams, Discord, Zoom, Google Meet and similar). It captures the microphone and/or the system output through WASAPI and writes a single file — no integration with any messenger API is required.

![MeetingRecorder main window](Doc/main-screen.png)

## What this program is not

It is only an audio recorder, not a conferencing application:

- It does not capture video or the screen — only audio from the microphone and/or the system output.
- It is not a messenger: it does not make calls, does not join or control meetings, and does not exchange messages.
- It does not add any processing to the audio — no noise removal, no mixing of participants, no transcripts.
- Transcription (speech-to-text) is not implemented yet. It may be added in a future version, but no release date is planned so far. The program can only start an external tool of your choice with the recorded file.
- It does not bypass any protection of the recorded application — it records only what Windows exposes through WASAPI.

If you need a built-in recorder, use the one shipped with your conferencing tool (for example Discord or Teams). MeetingRecorder exists for the cases where the tool you use has no such feature, or where you prefer a separate, independent recording.

## Features

- Two independent sources: **Microphone** (WASAPI capture) and **System Audio** (WASAPI loopback).
- Each source can be disabled (`None`), muted, and adjusted with an independent gain slider.
- Live level meters in dBFS (−60…0 dBFS) with green / yellow / red overload indication, active before and during recording.
- Transport controls: Record, Pause, Resume, Stop, with recording time and status indicator.
- Output formats: **WAV** (PCM 16-bit, 48 kHz, stereo) and **MP3** (Windows Media Foundation encoder, 192 kbit/s).
- Routing modes: microphone in the left channel and system audio in the right channel, or a mixed mono track with clipping protection.
- Automatic file naming: `Meeting_yyyy-MM-dd_HH-mm-ss.<ext>`.
- After a recording is finished, a dialog asks what to do with the saved file: show it in the file manager or start a configured external program with the audio file path.
- External programs are managed in the interface (recording settings → **Edit…**) — a friendly label, the executable file and optional arguments. The full path of the audio file is always passed as the first argument; `%1` in the argument template stands for that path.
- The same dialog can be opened later from the output panel, for the last recording.
- Settings (devices, output folder, format, gain, mute state, external programs, window geometry) persisted as JSON in `%LocalAppData%\MeetingRecorder\`.
- Recordings are streamed to disk — memory usage does not grow with recording length.

## Requirements

- Windows 10 / 11 (x64)
- .NET 10 SDK (see `global.json`)
- MP3 output requires the Windows Media Foundation MP3 encoder; when it is unavailable, use WAV.

## Build

```powershell
dotnet build App/MeetingRecorder.sln
```

Publish a self-contained Windows x64 build:

```powershell
dotnet publish App/MeetingRecorder/MeetingRecorder.csproj -c Release -r win-x64 --self-contained true
```

## Tests

The test project uses xunit.v3 and runs as an in-process runner:

```powershell
dotnet run --project App/tests/MeetingRecorder.Tests/MeetingRecorder.Tests.csproj
```

## Installer

The installer is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php). Publish the application first, then compile the script:

```powershell
dotnet publish App/MeetingRecorder/MeetingRecorder.csproj -c Release -r win-x64 --self-contained true
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" Install\MeetingRecorder.iss
```

The setup executable is written to `Install/Out/MeetingRecorder-Setup-<version>.exe`.

## Automatic release

The [Release workflow](.github/workflows/release.yml) runs on GitHub Actions: it restores, builds and tests the solution, publishes a self-contained build, compiles the Inno Setup installer and publishes it as a GitHub release.

- Push a tag to trigger a release: `git tag v1.26.1128.1 && git push origin v1.26.1128.1`
- Or run the workflow manually from the **Actions** tab (`workflow_dispatch`) and provide the tag.

## Project structure

- `App/MeetingRecorder` — WPF application (MVVM): audio capture, mixing, level metering, file writing, settings.
- `App/tests/MeetingRecorder.Tests` — unit tests for the audio router, sample queue, file writer, recording state machine and settings.

## License

MIT — see [`LICENSE`](LICENSE).

Copyright © Internet Sukces Piotr Stęclik.

This project was written entirely by artificial intelligence, using the **Roo Code** agent with the **SOL** and **minimax-m3.1-flash** models. It contains no hand-written code — the human has been promoted from code author to reviewer of a machine's hallucinations.
