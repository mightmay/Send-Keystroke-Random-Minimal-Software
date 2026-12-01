# ClipTyper - Standalone Human Keystroke Sender

A lightweight, standalone Windows application (single `.exe`, under 60 KB) that monitors your clipboard and types its content into any target application with authentic, randomized human typing behavior.

---

## Key Features

1. **100% Standalone & Zero Dependencies**
   - Single standalone executable: `ClipTyper.exe`.
   - Built with the native Windows compiler targeting .NET Framework 4.5+ (pre-installed as a built-in OS component on Windows 7 SP1, 8, 8.1, 10, and 11).
   - **No Java, no .NET downloads, no installers, and no external runtime installations required.** Just double-click and run!

2. **Persistent & Always on Top**
   - By default, stays on top of other windows so you can easily view your clipboard preview while working across multiple apps.
   - Includes an **"Always on Top"** toggle if you ever want to turn it off.

3. **Minimize to System Tray**
   - When minimized or closed with tray mode enabled, it hides to the Windows System Tray with a dedicated tray icon.
   - Right-click tray menu allows you to trigger sending, restore the window, or exit.
   - Double-clicking the tray icon immediately restores the window.

4. **Real-time Clipboard Preview**
   - Automatically synchronizes with your Windows clipboard in real time using native Windows clipboard format notifications. Whenever you copy (`Ctrl + C`) text anywhere on your PC, the preview box updates instantly.
   - Displays character count, line count, and estimated human typing time.

5. **5-Second Screen Countdown Overlay**
   - When triggered, displays a sleek floating HUD overlay on your screen counting down from **5 seconds** (5... 4... 3... 2... 1...).
   - **Focus Preservation (`WS_EX_NOACTIVATE`)**: The countdown overlay is specially designed so it **never steals keyboard focus** from your target application (Notepad, browser, remote desktop, VM, game, terminal, etc.).
   - Includes subtle, rising audio countdown beeps (can be toggled on/off).

6. **"Real Random" Human-Like Typing Engine**
   - **True Cryptographic Entropy**: Powered by `RNGCryptoServiceProvider` rather than predictable pseudo-random seeds.
   - **Log-Normal & Gaussian Distribution**: Human motor responses follow a log-normal latency curve rather than a robotic flat delay. Characters cluster around natural typing speeds with occasional hesitation.
   - **Key Dwell Times**: Simulates actual physical key depression (KeyDown -> 30ms-65ms dwell -> KeyUp).
   - **Linguistic & Motor Rhythm Variations**:
     - *Sentence endings* (`.`, `!`, `?`): Natural pause of 300ms–600ms.
     - *Clause breaks* (`,`, `;`, `:`): Pause of 140ms–300ms.
     - *Word boundaries* (spaces): Thumb spacebar cadence variation.
     - *Shifted characters* (uppercase & symbols): Muscle travel latency (+25ms–55ms).
     - *Newlines* (`Enter`): Line break pause (+350ms–700ms).
     - *Human hesitations*: Occasional brief micro-pauses (simulating glances at source text).
   - **Universal Unicode Support**: Uses native Win32 `SendInput` with `KEYEVENTF_UNICODE`, guaranteeing 100% accuracy for all symbols, braces `{ } [ ] ( )`, punctuation, and international characters regardless of your active keyboard layout.

7. **Global Shortcut: `Ctrl + Alt + C`**
   - Press **`Ctrl + Alt + C`** from **anywhere in Windows**—even while typing inside another app or when ClipTyper is minimized to the system tray.
   - Instantly starts the 5-second countdown overlay and types your clipboard content directly into your active window!

8. **Instant Emergency Cancel (`ESC`)**
   - Press **`ESC`** at any time during the countdown or while typing to immediately cancel/abort the keystrokes.

---

## How to Trigger Keystrokes (3 Easy Ways)

You can start the 5-second countdown and send keystrokes in any of the following ways:

1. **Large UI Button**: Click the prominent **`▶  SEND KEYSTROKE (5s Overlay)`** button right inside the app window. You have 5 full seconds to click inside your target document or input field.
2. **Quick Send Button**: Click the **`▶ Send (5s)`** button located directly on the clipboard preview header.
3. **Global Shortcut**: Press **`Ctrl + Alt + C`** anywhere in Windows (even inside games, browser, remote desktop, Notepad, or when ClipTyper is minimized to tray). Focus stays directly on your active document.
4. **System Tray Menu**: Right-click the ClipTyper icon in your system tray and select **"Send Keystroke (5s)"**.

> **Emergency Abort**: Press the **`ESC`** key at any moment to cancel the countdown or immediately stop typing.

---

## Rebuilding

To rebuild `ClipTyper.exe` from source on any Windows machine:
- Simply run `build.bat` in this folder.
