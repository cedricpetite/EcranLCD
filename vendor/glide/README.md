<div align="center">

<p><img src="docs/hero.png" width="100%" alt="Glide. A liquid glass mouse cursor for Windows that glides."></p>

[![Latest version](https://img.shields.io/github/v/release/fr4gout/glide?style=flat-square&label=version&labelColor=1b1f28&color=56617a)](https://github.com/fr4gout/glide/releases/latest)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-56617a?style=flat-square&labelColor=1b1f28)
![Made with Rust](https://img.shields.io/badge/made%20with-Rust-56617a?style=flat-square&labelColor=1b1f28)
[![MIT licence](https://img.shields.io/badge/licence-MIT-56617a?style=flat-square&labelColor=1b1f28)](LICENSE)

Your normal cursor jumps. Glide flows, with a soft, springy motion,<br>and your clicks still land exactly where you point.

<a href="https://github.com/fr4gout/glide/releases/latest"><img src="docs/download.png" width="220" alt="Download Glide"></a>

[Features](#features) · [Install](#install) · [Shortcuts](#shortcuts) · [Privacy](#privacy) · [Build it yourself](#build-it-yourself)

<img src="docs/glide.webp" width="100%" alt="The cursor gliding around, changing shape and material, with a focus timer and badges">

</div>

## Features

### Four materials, and your own colour

Glass bends what is behind it. Badges, click effects and the focus timer always match the material you pick. **Custom** is clay in any colour you like: pick one, or type its code.

<img src="docs/cards.png" width="100%" alt="The cursor in glass, metal, ink, clay and a custom colour">

### Every cursor glides

Not only the arrow. The hand, text, loading, zoom, grab, move, resize and scroll cursors are all redrawn.

<img src="docs/cursors.png" width="100%" alt="Arrow, hand, text, loading, done, zoom in and out, open and grabbing hand, move, resize, not allowed, crosshair, help and up arrow in glass">

### Easy to see

**High contrast** is a black and white cursor with a thick edge that shows on anything. It turns around by itself over dark things.

<img src="docs/contrast.png" width="100%" alt="High contrast cursors on something light and something dark">

**Real mouse position** puts a small dot on the exact spot while the cursor catches up. **Badges** tell you things right beside it.

<img src="docs/dot.png" width="100%" alt="A dot ahead of the glass cursor, and the Typing badge beside the text cursor">

### And the small things

| Feature | What it does |
|:--|:--|
| **No delay** | Turn it on and the cursor is exactly where your mouse is, while its shape stays liquid |
| **Three feels** | Crisp, Smooth or Liquid, with a slider for how much it glides |
| **Any size** | From 50% to 300% |
| **Badges** | Typing, Caps Lock, copied, keyboard language and your mic, even when you are muted in Discord and other call apps |
| **Focus timer** | A drop of water next to the cursor that slowly empties |
| **Scroll bead** | The cursor stretches and a small bead rolls beside it |
| **Drops** | Small drops fall off the cursor while it moves. Off at first, turn it on under Motion |
| **Zoom&nbsp;and&nbsp;grab** | A magnifier over pictures you can zoom, and a hand over maps you can drag, in Chrome and Edge |
| **Shake to find** | Lost the cursor? Shake the mouse |
| **Languages** | 18 of them: English, العربية, Español, Português, Français, Deutsch, Italiano, Türkçe, Русский, Українська, Polski, Bahasa Indonesia, Tiếng Việt, हिन्दी, বাংলা, 简体中文, 日本語, 한국어. Starts in the language of your Windows, and you can change it under App |
| **Calm** | It breathes when it rests, and fades away while a video plays |

### Light and dark

One window with every option, and a small panel near the clock. Both follow Windows, or the look you choose.

<img src="docs/panel.png" width="100%" alt="The app window in dark and light, and the small panel near the clock">

## Install

1. Download `Glide_..._setup.exe` from the [latest release](https://github.com/fr4gout/glide/releases/latest).
2. Run it. It installs just for you and needs no administrator.
3. Click the Glide icon near the clock for the small panel. For the app window, right-click the icon and choose **Settings**.

> [!NOTE]
> Windows may say "Windows protected your PC", because the installer is not code-signed. Choose **More info**, then **Run anyway**.

**You need** 64-bit Windows 10 or 11. The panel uses Microsoft Edge WebView2, which Windows 11 already has.

**Updates** take one click: press **Update** in the panel. It installs over the old version and keeps your settings.

## Shortcuts

| Keys | What they do |
|:--|:--|
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>G</kbd> | Glide on or off |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>+</kbd> or <kbd>-</kbd> | Bigger or smaller |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F</kbd> | Start or stop the focus timer |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>M</kbd> | Mute or unmute the microphone |

You can switch off each of them, or all at once, in the app window under **App**.

On some keyboards one of these types a letter or a common sign, such as <kbd>AltGr</kbd> + <kbd>+</kbd> for `]` in Italian. Glide leaves that shortcut to your keyboard. Everything here except the microphone is also in the menu of the icon near the clock.

## Privacy

Nothing about you leaves your PC.

- **Microphone:** Glide never listens to it. While an app uses it, Glide looks for that app's mute button, the way screen readers do, and reads only whether it is on. You can turn this off under Badges.
- **Keyboard:** the typing badge only knows that keys are being pressed, not which ones. Glide never reads what you copy.
- **Touchpads, touch screens and pens:** Glide only notices that one is in use, so that a resting finger does not pass for typing.
- **Screen:** the glass looks at the screen around the cursor only to draw itself. Nothing is saved.
- **Internet:** once a day, and when you open the panel, Glide asks GitHub if there is a newer version. Only signed updates are accepted. You can turn this off under App.

## Good to know

<details>
<summary><b>Why do some virus scanners flag Glide?</b></summary>
<br>

On 31 December 2026, 3 of 70 scanners on VirusTotal flagged the 1.2.0 installer: Arctic Wolf, Bkav Pro and SecureAge. The others, including Microsoft, Kaspersky, Bitdefender and ESET, found nothing. [See the report](https://www.virustotal.com/gui/file/1d2dbd746842240bcc1b5e43895ba2411b1c33d94639b2c88dec5d18195acf9b).

I believe these are false alarms. Glide is new and not code-signed, and it does things that scanners are careful about: it replaces the Windows cursors, notices mouse and key presses, looks at the screen around the cursor, and can update itself. [Privacy](#privacy) says what it does with each of them.

You do not have to take my word for it. All the code is here, and you can [build it yourself](#build-it-yourself). To check that your download is the real one, run this in PowerShell, in the folder you saved it to:

```powershell
Get-FileHash .\Glide_*_setup.exe
```

It should show the same letters and numbers as the `sha256` next to that file on its [release page](https://github.com/fr4gout/glide/releases). Please keep your antivirus on, and download Glide only from this page.

</details>

<details>
<summary><b>Does it show in screenshots, recordings and screen sharing?</b></summary>
<br>

It shows in recordings and screen sharing, and stays out of screenshots. If you share just one window, choose **One window** in the app window under App. People then see a still Glide cursor, because an app window is recorded without anything on top of it. NVIDIA's recorder refuses to start while **One window** is chosen.

</details>

<details>
<summary><b>When do I see my normal cursor?</b></summary>
<br>

In fullscreen games, over cursors made by other apps, and when Windows asks for administrator permission.

Over the Start menu, snap layouts, a taskbar that hides itself and other Windows menus, Glide keeps its look but does not glide, and click effects and badges do not show. Windows keeps those above normal apps like Glide.

</details>

<details>
<summary><b>What if Glide crashes?</b></summary>
<br>

Your normal cursor comes back. Glide runs as two processes, and the second one is there only for that.

</details>

<details>
<summary><b>Does the muted badge work in my language?</b></summary>
<br>

It knows the mute button in English and many other languages, but not every call app has been tested. If the badge does not show in yours, please [open an issue](https://github.com/fr4gout/glide/issues) and say what the button is called.

</details>

## Build it yourself

You need Rust (`x86_64-pc-windows-gnu`), MinGW and NSIS. Then, in Git Bash:

```sh
sh installer/build.sh
```

The installer appears in `release/`. For the programs alone, Visual Studio's build tools with the Windows SDK work too: `cargo build --release --bins`.

<details>
<summary><b>What is in each file</b></summary>
<br>

| File | What it holds |
|:--|:--|
| `src/main.rs` | The cursor program |
| `src/glide.rs` | The motion |
| `src/pace.rs` | When to draw, so that it shows without waiting |
| `src/shape.rs` | Cursor outlines, the materials and high contrast |
| `src/fx.rs` | Tail, clicks, scroll bead, badges and focus drop |
| `src/overlay.rs` | The see-through windows and the screen reader for the glass |
| `src/mic.rs` | Whether you are muted, in Windows or in a call |
| `src/sense.rs` | Browser cursors, typing, Caps Lock, language and copy signals, click sounds |
| `src/settings.rs` | Every setting |
| `src/panel.rs`, `ui/panel.html` | The panel near the clock and the app window |
| `src/words.rs`, `ui/words` | Everything Glide says, one file for each language |
| `src/update.rs` | Looking for, checking and installing updates |
| `examples/art.rs` | Draws the cursor pictures (`cargo run --release --example art`) |
| `examples/icon.rs` | Draws the app icon |
| `design/readme.html` | The banner, the cards and the button on this page |

</details>

---

<div align="center">

[Report a problem](https://github.com/fr4gout/glide/issues) · [All releases](https://github.com/fr4gout/glide/releases) · [MIT licence](LICENSE)

<sub>The font is Onest, under the SIL Open Font License.</sub>

</div>
