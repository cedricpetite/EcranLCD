//! Every setting, shared by the cursor and the settings window. Stored as "name value" lines.

use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicU32, Ordering::Relaxed};
use windows_sys::Win32::System::Registry::*;
use windows_sys::core::w;

/// name, default, lowest, highest
pub const KEYS: [(&str, u32, u32, u32); 34] = [
    ("on", 1, 0, 1),
    ("feel", 1, 0, 2),
    ("material", 0, 0, 4),
    ("size", 100, 50, 300),
    ("stretch", 1, 0, 1),
    ("tail", 1, 0, 1),
    ("clicks", 1, 0, 1),
    ("shake", 1, 0, 1),
    ("sound", 0, 0, 1),
    ("mic", 1, 0, 2),
    ("caps", 1, 0, 1),
    ("lang", 1, 0, 1),
    ("copied", 1, 0, 1),
    ("focus", 25, 1, 180),
    ("bend", 1, 0, 1),
    ("scroll", 1, 0, 1),
    ("updates", 0, 0, 1),
    ("share", 0, 0, 1),
    ("strength", 100, 0, 200),
    ("breathe", 1, 0, 1),
    ("video", 1, 0, 1),
    ("look", 0, 0, 2),
    ("typing", 1, 0, 1),
    ("contrast", 0, 0, 1),
    ("dot", 0, 0, 1),
    ("keys", 1, 0, 1),
    ("key_glide", 1, 0, 1),
    ("key_size", 1, 0, 1),
    ("key_focus", 1, 0, 1),
    ("key_mic", 1, 0, 1),
    ("instant", 0, 0, 1),
    ("color", 0xC1DCC1, 0, 0xFFFFFF),
    ("drops", 0, 0, 1),
    ("language", 0, 0, 17),
];
pub const ON: usize = 0;
pub const FEEL: usize = 1;
pub const MATERIAL: usize = 2;
pub const SIZE: usize = 3;
pub const STRETCH: usize = 4;
pub const TAIL: usize = 5;
pub const CLICKS: usize = 6;
pub const SHAKE: usize = 7;
pub const SOUND: usize = 8;
/// 0: no badge, 1: when muted, 2: also while an app is using it.
pub const MIC: usize = 9;
pub const CAPS: usize = 10;
pub const LANG: usize = 11;
pub const COPIED: usize = 12;
pub const FOCUS: usize = 13;
/// Glass bends what is behind it.
pub const BEND: usize = 14;
pub const SCROLL: usize = 15;
/// 0: recordings of the whole screen show Glide itself. 1: recordings of one window show a still picture of it.
pub const SHARE: usize = 17;
/// How much glide, in percent: 0 follows the mouse exactly.
pub const STRENGTH: usize = 18;
pub const BREATHE: usize = 19;
/// Fade away while a video plays and the mouse is still.
pub const VIDEO: usize = 20;
/// The app itself: 0 like Windows, 1 light, 2 dark.
pub const LOOK: usize = 21;
pub const TYPING: usize = 22;
/// Black and white instead of the material, which stays chosen for later.
pub const CONTRAST: usize = 23;
/// A dot where the mouse really is.
pub const DOT: usize = 24;
/// All keyboard shortcuts, and then each of them. One counts only while both are on.
pub const SHORTCUTS: usize = 25;
pub const KEY_GLIDE: usize = 26;
pub const KEY_SIZE: usize = 27;
pub const KEY_FOCUS: usize = 28;
pub const KEY_MIC: usize = 29;
/// No delay: the cursor is exactly where the mouse is, and only its shape is springy.
pub const INSTANT: usize = 30;
/// What the custom material is made of, as 0xRRGGBB.
pub const COLOR: usize = 31;
/// Drops that fall off the cursor while it moves.
pub const DROPS: usize = 32;
/// What Glide speaks, by its place in words.rs. Starts out as what Windows speaks.
pub const LANGUAGE: usize = 33;

pub type Values = [u32; KEYS.len()];

static NOW: [AtomicU32; KEYS.len()] = [const { AtomicU32::new(0) }; KEYS.len()];

pub fn get(key: usize) -> u32 {
    NOW[key].load(Relaxed)
}

pub fn is(key: usize) -> bool {
    get(key) != 0
}

/// Changes one setting and saves. Reads the file first, so the other program's changes survive.
pub fn set(key: usize, value: u32) {
    load();
    NOW[key].store(value.clamp(KEYS[key].2, KEYS[key].3), Relaxed);
    if key == MATERIAL {
        NOW[CONTRAST].store(0, Relaxed); // whoever picks a material wants to see it
    }
    save();
}

/// Anything missing, damaged or out of range falls back to something usable.
pub fn parse(text: &str, mut values: Values) -> Values {
    // the first prototype saved just "feel size"
    let numbers: Vec<u32> = text.split_whitespace().map_while(|n| n.parse().ok()).collect();
    if let [feel, size] = numbers[..] {
        (values[FEEL], values[SIZE]) = (feel, size);
    }
    for line in text.lines() {
        if let Some((name, value)) = line.split_once(' ')
            && let Some(key) = KEYS.iter().position(|k| k.0 == name)
            && let Ok(value) = value.trim().parse()
        {
            values[key] = value;
        }
    }
    for (v, k) in values.iter_mut().zip(KEYS) {
        *v = (*v).clamp(k.2, k.3);
    }
    values
}

fn file() -> Option<PathBuf> {
    Some(Path::new(&std::env::var_os("APPDATA")?).join("Glide").join("settings.txt"))
}

/// False when there was nothing saved yet, which means this is the first run.
pub fn load() -> bool {
    let text = file().and_then(|f| std::fs::read_to_string(f).ok());
    let mut defaults = KEYS.map(|k| k.1);
    defaults[SIZE] = windows_pointer_percent();
    defaults[LANGUAGE] = crate::words::windows_language();
    for (now, v) in NOW.iter().zip(parse(text.as_deref().unwrap_or(""), defaults)) {
        now.store(v, Relaxed);
    }
    text.is_some()
}

/// Not being able to save is no reason to disturb anyone: the choice still works until Glide closes.
pub fn save() {
    let Some(f) = file() else { return };
    let text: String = KEYS.iter().zip(&NOW).map(|(k, v)| format!("{} {}\n", k.0, v.load(Relaxed))).collect();
    let part = f.with_extension("new");
    _ = f.parent().map(std::fs::create_dir_all);
    if std::fs::write(&part, text).is_ok() {
        _ = std::fs::rename(part, f);
    }
}

/// The pointer size chosen in Windows' accessibility settings, so Glide starts out matching it.
pub fn windows_pointer_percent() -> u32 {
    let (mut base, mut len) = (32u32, 4u32);
    let at = w!("Control Panel\\Cursors");
    let into = &mut base as *mut u32 as _;
    unsafe { RegGetValueW(HKEY_CURRENT_USER, at, w!("CursorBaseSize"), RRF_RT_REG_DWORD, std::ptr::null_mut(), into, &mut len) };
    base.clamp(16, 256) * 100 / 32
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn damaged_settings_never_break_the_cursor() {
        let d = KEYS.map(|k| k.1);
        assert_eq!(parse("", d), d);
        assert_eq!(parse("size what\nsize\n\u{0}\u{1} 9\nmaterial -3", d), d);
        let v = parse("size 99999\nmaterial 7\nfeel 2\nunknown 4\ncolor 99999999", d);
        assert_eq!((v[SIZE], v[MATERIAL], v[FEEL], v[TAIL], v[COLOR]), (300, 4, 2, 1, 0xFFFFFF));
        let old = parse("2 150", d);
        assert_eq!((old[FEEL], old[SIZE]), (2, 150));
    }
}
