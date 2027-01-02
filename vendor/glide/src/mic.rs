//! Whether you can be heard: the microphone's switch in Windows, and the mute button of the app you are
//! calling with. The microphone is never listened to, and nothing else in that app is looked at or kept.

use crate::settings;
use std::sync::atomic::{AtomicBool, AtomicU8, Ordering::Relaxed};
use std::time::{Duration, Instant};
use windows::Win32::Foundation::HWND;
use windows::Win32::Media::Audio::{Endpoints::IAudioEndpointVolume, *};
use windows::Win32::System::Com::*;
use windows::Win32::System::Variant::VARIANT;
use windows::Win32::UI::Accessibility::*;
use windows::core::{Interface, Result};
use windows_sys::Win32::Foundation::{CloseHandle, LPARAM};
use windows_sys::Win32::System::Threading::*;
use windows_sys::Win32::UI::WindowsAndMessaging::*;

pub const MUTED: u8 = 1;
/// An app is using the microphone and it is not muted.
pub const LIVE: u8 = 2;

static STATE: AtomicU8 = AtomicU8::new(0);
static FLIP: AtomicBool = AtomicBool::new(false);

pub fn state() -> u8 {
    STATE.load(Relaxed)
}

pub fn flip() {
    FLIP.store(true, Relaxed);
}

/// Mutes, unmutes and watches the microphone.
pub fn watch() {
    std::thread::spawn(|| {
        unsafe { _ = CoInitializeEx(None, COINIT_MULTITHREADED) };
        let (mut before, mut news, mut n) = (None, false, 0u32);
        let mut button = Button::default();
        loop {
            std::thread::sleep(Duration::from_millis(80));
            let flip = FLIP.swap(false, Relaxed);
            n += 1;
            if !flip && (n % 6 != 0 || !settings::is(settings::MIC)) {
                continue;
            }
            // asked for afresh each time, because people plug in headsets
            let now = switch(flip).ok();
            // a microphone that has been muted all along is not news
            if now != before {
                news = now == Some(true) && before == Some(false);
                before = now;
            }
            let users = users().unwrap_or_default();
            if users.is_empty() {
                button.found = None;
            }
            let silent = !users.is_empty() && users.iter().all(|u| u.1);
            let muted = news || silent || users.iter().find_map(|u| button.pressed(&u.0)) == Some(true);
            STATE.store(if muted { MUTED } else { !users.is_empty() as u8 * LIVE }, Relaxed);
        }
    });
}

fn devices() -> Result<IMMDeviceEnumerator> {
    unsafe { CoCreateInstance(&MMDeviceEnumerator, None, CLSCTX_ALL) }
}

/// Windows' own switch on the microphone that calls use.
fn switch(flip: bool) -> Result<bool> {
    unsafe {
        let mic: IAudioEndpointVolume = devices()?.GetDefaultAudioEndpoint(eCapture, eCommunications)?.Activate(CLSCTX_ALL, None)?;
        if flip {
            mic.SetMute(!mic.GetMute()?.as_bool(), std::ptr::null())?;
        }
        Ok(mic.GetMute()?.as_bool())
    }
}

/// Programs that are using a microphone, and whether Windows has that one muted.
fn users() -> Result<Vec<(String, bool)>> {
    let mut users = vec![];
    unsafe {
        let mics = devices()?.EnumAudioEndpoints(eCapture, DEVICE_STATE_ACTIVE)?;
        for i in 0..mics.GetCount()? {
            let mic = mics.Item(i)?;
            let muted = mic.Activate::<IAudioEndpointVolume>(CLSCTX_ALL, None)?.GetMute()?.as_bool();
            let sessions = mic.Activate::<IAudioSessionManager2>(CLSCTX_ALL, None)?.GetSessionEnumerator()?;
            for s in 0..sessions.GetCount()? {
                let s: IAudioSessionControl2 = sessions.GetSession(s)?.cast()?;
                if s.GetState()? == AudioSessionStateActive {
                    users.push((program(s.GetProcessId().unwrap_or(0)), muted));
                }
            }
        }
    }
    Ok(users)
}

thread_local! {
    /// pid -> (exe name, when asked): asking Windows per window and session, several times a second, is the expensive part.
    /// shortcut: a pid reused within the few seconds an entry lives can show the old name; upgrade to creation-time checks if that ever matters
    static NAMES: std::cell::RefCell<std::collections::HashMap<u32, (String, Instant)>> = std::cell::RefCell::new(std::collections::HashMap::new());
}

/// File name of a running program, such as "discord.exe". Empty when Windows will not say.
pub fn program(pid: u32) -> String {
    if pid != 0 {
        let hit = NAMES.with(|n| {
            let mut n = n.borrow_mut();
            match n.get(&pid) {
                Some((name, t)) if t.elapsed() < Duration::from_secs(5) => Some(name.clone()),
                Some(_) => {
                    n.remove(&pid);
                    None
                }
                None => None,
            }
        });
        if let Some(name) = hit {
            return name;
        }
    }
    let name = program_fresh(pid);
    if pid != 0 && !name.is_empty() {
        NAMES.with(|n| {
            let mut n = n.borrow_mut();
            if n.len() > 128 {
                n.clear();
            }
            n.insert(pid, (name.clone(), Instant::now()));
        });
    }
    name
}

fn program_fresh(pid: u32) -> String {
    unsafe {
        let p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, pid);
        if p.is_null() {
            return String::new();
        }
        let (mut name, mut n) = ([0u16; 1024], 1024);
        let ok = QueryFullProcessImageNameW(p, 0, name.as_mut_ptr(), &mut n) != 0;
        CloseHandle(p);
        let path = String::from_utf16_lossy(&name[..if ok { n as usize } else { 0 }]);
        path.rsplit('\\').next().unwrap_or_default().to_lowercase()
    }
}

/// What mute buttons are called: pressing it mutes you.
// ponytail: whole phrases, so a language or a wording that is missing shows no badge; add it here
const MUTE: &[&str] = &[
    "mute", // English
    "stummschalten",
    "stumm schalten",
    "stumm",
    "mikrofon stummschalten", // German
    "rendre muet",
    "couper le micro",
    "désactiver le son",
    "muet", // French
    "silenciar",
    "silenciar micrófono",
    "silenciar el micrófono", // Spanish
    "silenciar microfone",
    "mutar",
    "ativar mudo",
    "desativar som", // Portuguese
    "silenzia",
    "silenzia microfono",
    "disattiva audio", // Italian
    "dempen",
    "microfoon dempen", // Dutch
    "wycisz",
    "wycisz mikrofon", // Polish
    "откл. микрофон",
    "отключить микрофон",
    "отключить звук",
    "заглушить", // Russian
    "вимкнути звук",
    "заглушити", // Ukrainian
    "sustur",
    "sesi kapat", // Turkish
    "ミュート",
    "음소거",
    "마이크 음소거",
    "静音",
    "靜音", // Japanese, Korean, Chinese
    "म्यूट करें",
    "মিউট করুন", // Hindi, Bengali
];
/// Pressing it lets people hear you again, so you are muted now.
const UNMUTE: &[&str] = &[
    "unmute",
    "turn on mic",
    "turn on microphone",
    "stummschaltung aufheben",
    "mikrofon aktivieren",
    "mikrofon einschalten",
    "réactiver le micro",
    "réactiver le son",
    "activer le micro",
    "activer le microphone",
    "ne plus rendre muet",
    "activar micrófono",
    "activar el micrófono",
    "reactivar audio",
    "activar audio",
    "dejar de silenciar",
    "desactivar silencio",
    "ativar microfone",
    "ativar o microfone",
    "ligar microfone",
    "ligar o microfone",
    "ativar som",
    "desativar mudo",
    "desmutar",
    "attiva microfono",
    "attiva il microfono",
    "riattiva audio",
    "attiva audio",
    "microfoon aanzetten",
    "microfoon inschakelen",
    "dempen opheffen",
    "włącz mikrofon",
    "wyłącz wyciszenie",
    "anuluj wyciszenie",
    "включить микрофон",
    "вкл. микрофон",
    "включить звук",
    "увімкнути мікрофон",
    "ввімкнути мікрофон",
    "увімкнути звук",
    "mikrofonu aç",
    "sesi aç",
    "susturmayı kaldır",
    "マイクをオンにする",
    "ミュートを解除",
    "ミュート解除",
    "마이크 켜기",
    "음소거 해제",
    "마이크 음소거 해제",
    "取消静音",
    "取消靜音",
    "解除静音",
    "打开麦克风",
    "開啟麥克風",
    "माइक्रोफ़ोन चालू करें",
    "अनम्यूट करें",
    "মাইক্রোফোন চালু করুন",
    "আনমিউট করুন",
    "aktifkan mikrofon",
];
/// Pressing it switches the microphone off, so you can be heard now.
const MIC_OFF: &[&str] = &[
    "turn off mic",
    "turn off microphone",
    "mikrofon deaktivieren",
    "mikrofon ausschalten",
    "désactiver le micro",
    "désactiver le microphone",
    "desactivar micrófono",
    "desactivar el micrófono",
    "desativar microfone",
    "desativar o microfone",
    "desligar microfone",
    "desligar o microfone",
    "disattiva microfono",
    "disattiva il microfono",
    "microfoon uitzetten",
    "microfoon uitschakelen",
    "wyłącz mikrofon",
    "выключить микрофон",
    "вимкнути мікрофон",
    "mikrofonu kapat",
    "マイクをオフにする",
    "마이크 끄기",
    "关闭麦克风",
    "關閉麥克風",
    "माइक्रोफ़ोन बंद करें",
    "মাইক্রোফোন বন্ধ করুন",
    "nonaktifkan mikrofon",
    "matikan mikrofon",
];
/// How the word microphone looks in those languages.
const MIC: &[&str] = &["mic", "mikro", "микро", "мікро", "マイク", "마이크", "麦克风", "麥克風", "माइक", "মাইক", "microfoon"];

/// What a button says about being muted, going by its name and whether it is switched on.
fn verdict(name: &str, on: Option<bool>, browser: bool) -> Option<bool> {
    let name = name.to_lowercase();
    let starts = |word: &&str| name.strip_prefix(*word).is_some_and(|rest| !rest.starts_with(char::is_alphanumeric));
    // in a browser, "Mute" alone usually belongs to a video
    if browser && !MIC.iter().any(|m| name.contains(m)) {
        None
    } else if UNMUTE.iter().any(starts) {
        Some(true) // first, because in some languages it begins with the word for mute
    } else if MUTE.iter().any(starts) {
        Some(on.unwrap_or(false))
    } else {
        MIC_OFF.iter().any(starts).then_some(false)
    }
}

/// The mute button of a call app, found the way screen readers find it.
#[derive(Default)]
struct Button {
    ui: Option<IUIAutomation>,
    found: Option<(String, IUIAutomationElement)>,
    searched: Option<Instant>,
}

impl Button {
    /// None when the app has no such button, or it cannot be seen right now.
    fn pressed(&mut self, app: &str) -> Option<bool> {
        if app.is_empty() {
            return None;
        }
        if let Some((of, button)) = &self.found
            && of == app
            && let Some((muted, _)) = read(button, app)
        {
            return Some(muted);
        }
        self.found = None;
        // going through a whole window takes a moment, so not too often
        if self.searched.is_some_and(|t| t.elapsed() < Duration::from_secs(2)) {
            return None;
        }
        self.searched = Some(Instant::now());
        let button = self.search(app).ok()??;
        let muted = read(&button, app)?.0;
        self.found = Some((app.to_string(), button));
        Some(muted)
    }

    fn search(&mut self, app: &str) -> Result<Option<IUIAutomationElement>> {
        unsafe {
            if self.ui.is_none() {
                self.ui = Some(CoCreateInstance(&CUIAutomation, None, CLSCTX_ALL)?);
            }
            let Some(ui) = &self.ui else { return Ok(None) };
            let buttons = ui.CreatePropertyCondition(UIA_ControlTypePropertyId, &VARIANT::from(UIA_ButtonControlTypeId.0))?;
            let mut second = None;
            for window in windows_of(app) {
                let Ok(all) = ui.ElementFromHandle(HWND(window as _)).and_then(|w| w.FindAll(TreeScope_Descendants, &buttons)) else {
                    continue;
                };
                for i in 0..all.Length()? {
                    let button = all.GetElement(i)?;
                    match read(&button, app) {
                        // a real switch knows best; a plain button may be about something else
                        Some((_, true)) => return Ok(Some(button)),
                        Some(_) if second.is_none() => second = Some(button),
                        _ => {}
                    }
                }
            }
            Ok(second)
        }
    }
}

/// Muted or not, and whether the button is a switch.
fn read(button: &IUIAutomationElement, app: &str) -> Option<(bool, bool)> {
    let browser = ["chrome.exe", "msedge.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe"].contains(&app);
    unsafe {
        let name = button.CurrentName().ok()?.to_string();
        verdict(&name, None, browser)?;
        let switch = button.GetCurrentPatternAs::<IUIAutomationTogglePattern>(UIA_TogglePatternId);
        let on = switch.and_then(|s| s.CurrentToggleState()).ok().map(|s| s == ToggleState_On);
        Some((verdict(&name, on, browser)?, on.is_some()))
    }
}

fn windows_of(app: &str) -> Vec<isize> {
    unsafe extern "system" fn each(window: windows_sys::Win32::Foundation::HWND, all: LPARAM) -> i32 {
        unsafe {
            if GetWindowTextLengthW(window) > 0 {
                (*(all as *mut Vec<isize>)).push(window as isize);
            }
        }
        1
    }
    let mut all: Vec<isize> = vec![];
    unsafe { EnumWindows(Some(each), &mut all as *mut _ as LPARAM) };
    all.retain(|&w| {
        let mut pid = 0;
        unsafe { GetWindowThreadProcessId(w as _, &mut pid) };
        program(pid) == app
    });
    all
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn mute_buttons_are_understood() {
        // Discord: a switch that is always called Mute
        assert_eq!(verdict("Mute", Some(true), false), Some(true));
        assert_eq!(verdict("Mute", Some(false), false), Some(false));
        // Zoom, Teams and Meet: the name says what pressing it would do
        assert_eq!(verdict("Unmute my audio", None, false), Some(true));
        assert_eq!(verdict("Mute mic (Ctrl+Shift+M)", None, false), Some(false));
        assert_eq!(verdict("Turn on microphone (ctrl + d)", None, true), Some(true));
        assert_eq!(verdict("Turn off microphone (ctrl + d)", None, true), Some(false));
        // other languages
        assert_eq!(verdict("Stummschalten", Some(true), false), Some(true));
        assert_eq!(verdict("Rendre muet", Some(false), false), Some(false));
        assert_eq!(verdict("Désactiver le micro (Ctrl+D)", None, true), Some(false));
        assert_eq!(verdict("Включить микрофон (Ctrl+D)", None, true), Some(true));
        assert_eq!(verdict("음소거 해제", None, false), Some(true)); // begins with the word for mute
        assert_eq!(verdict("ミュートを解除", None, false), Some(true));
        assert_eq!(verdict("静音", Some(true), false), Some(true));
        assert_eq!(verdict("Silenciar", None, true), None); // a video in a browser
        // and these are about something else
        assert_eq!(verdict("Unmute (m)", None, true), None);
        assert_eq!(verdict("Deafen", Some(true), false), None);
        assert_eq!(verdict("Muted Words", None, false), None);
    }

    /// Prints what Glide would show right now: cargo test --release mute_state -- --ignored --nocapture
    #[test]
    #[ignore = "depends on the call you are in"]
    fn mute_state_right_now() {
        unsafe { _ = CoInitializeEx(None, COINIT_MULTITHREADED) };
        let mut button = Button::default();
        for _ in 0..3 {
            let t = Instant::now();
            for (app, silent) in users().unwrap() {
                println!("{app}: muted in Windows {silent}, muted in the app {:?}", button.pressed(&app));
            }
            println!("took {} ms", t.elapsed().as_millis());
        }
    }
}
