//! What the badges report, and the click sounds.

use crate::fx::Part;
use crate::shape::{ALIAS, CELL, COLUMN, GRAB, HAND, HOLD, OPEN, PAN, PAN_NS, PAN_TO, PAN_WE, ROW, ZOOM_IN, ZOOM_OUT};
use crate::words::word;
use crate::{mic, settings};
use std::ptr::null_mut;
use std::sync::OnceLock;
use std::sync::atomic::{AtomicBool, AtomicU32, Ordering::Relaxed};
use windows_sys::Win32::Globalization::*;
use windows_sys::Win32::Graphics::Gdi::*;
use windows_sys::Win32::Media::Audio::*;
use windows_sys::Win32::System::DataExchange::GetClipboardSequenceNumber;
use windows_sys::Win32::System::SystemInformation::GetTickCount;
use windows_sys::Win32::UI::Input::KeyboardAndMouse::*;
use windows_sys::Win32::UI::WindowsAndMessaging::*;

/// When the mouse, a finger or a pen last did something, in milliseconds since Windows started.
static MOUSE: AtomicU32 = AtomicU32::new(0);
/// The cursor moves but the mouse is silent: Windows tells us nothing over programs that run as administrator, such
/// as Task Manager. Then the mouse and the keys cannot be told apart. The next thing the mouse says clears it.
static DEAF: AtomicBool = AtomicBool::new(false);

/// The mouse itself reported something, or a touchpad, touch screen or pen.
pub fn mouse_spoke() {
    MOUSE.store(unsafe { GetTickCount() }, Relaxed);
    DEAF.store(false, Relaxed);
}

/// The cursor is somewhere else than before, however it got there.
pub fn cursor_moved() {
    if Hands::now().keys() {
        DEAF.store(true, Relaxed);
    }
}

fn down(key: VIRTUAL_KEY) -> bool {
    unsafe { GetAsyncKeyState(key as i32) as u16 & 0x8000 != 0 }
}

/// When there was input of any kind, when the mouse moved, and the time now. Which key it was is never known here.
pub struct Hands {
    input: u32,
    mouse: u32,
    tick: u32,
    deaf: bool,
}

impl Hands {
    pub fn now() -> Self {
        let mut last = LASTINPUTINFO { cbSize: size_of::<LASTINPUTINFO>() as u32, dwTime: 0 };
        unsafe {
            GetLastInputInfo(&mut last);
            Hands { input: last.dwTime, mouse: MOUSE.load(Relaxed), tick: GetTickCount(), deaf: DEAF.load(Relaxed) }
        }
    }

    /// The last input did not come from the mouse. A mouse on the move is heard about a little late, hence the 50.
    fn keys(&self) -> bool {
        !self.deaf && self.input.wrapping_sub(self.mouse) as i32 > 50
    }
}

/// Typing is a few keys in a row, not one shortcut.
#[derive(Default)]
struct Typing {
    seen: u32,
    strokes: u32,
    last: f64,
}

impl Typing {
    fn step(&mut self, hands: &Hands, shortcut: bool, now: f64) -> bool {
        // once it shows it waits longer, or it would come and go with every letter of someone who types slowly
        if now - self.last > if self.strokes >= 3 { 2.5 } else { 1.2 } {
            self.strokes = 0;
        }
        if hands.input != self.seen {
            self.seen = hands.input;
            if hands.keys() && !shortcut {
                (self.strokes, self.last) = (self.strokes + 1, now);
            }
        }
        self.strokes >= 3
    }
}

/// Browsers and editors hide the mouse cursor while you type, and some show it again after every letter, so it would
/// blink. This keeps the cursor until the mouse moves. Games hide it while the mouse is in use, so they are left alone.
#[derive(Default)]
pub struct Kept {
    was: Option<usize>,
    shape: Option<usize>,
    mouse: u32,
    drop_at: Option<f64>,
    /// When the last key was pressed, and where the cursor was.
    typed: Option<(f64, (i32, i32))>,
}

impl Kept {
    /// `held` while a mouse button is down.
    pub fn step(&mut self, shape: Option<usize>, gone: bool, hands: &Hands, at: (i32, i32), held: bool, now: f64) -> Option<usize> {
        if hands.keys() && hands.tick.wrapping_sub(hands.input) < 400 {
            (self.typed, self.mouse, self.drop_at) = (Some((now, at)), hands.mouse, None);
        }
        if !gone {
            *self = Kept { was: shape, typed: self.typed, ..Kept::default() };
            return shape;
        }
        // typing shakes the desk, and a mouse that only trembles is not in use
        let typing = self.typed.is_some_and(|(t, (x, y))| now - t < 1.5 && !held && (at.0 - x).abs() + (at.1 - y).abs() <= 3);
        if let Some(was) = self.was.take()
            && typing
        {
            (self.shape, self.mouse) = (Some(was), hands.mouse);
        }
        // normally the app shows its cursor again as soon as the mouse moves; if it does not, let go
        let moving = hands.mouse != self.mouse && hands.tick.wrapping_sub(hands.mouse) < 100;
        if held || moving && now > *self.drop_at.get_or_insert(now + 0.2) {
            self.shape = None;
        }
        self.shape
    }
}

#[derive(Default)]
pub struct Grip(Option<usize>);

impl Grip {
    pub fn step(&mut self, shape: Option<usize>, held: bool) -> Option<usize> {
        let shape = if held && shape == Some(HAND) { Some(HOLD) } else { shape };
        self.0 = match shape {
            _ if !held => None,
            Some(HOLD) => Some(HOLD),
            Some(OPEN | GRAB) => Some(GRAB),
            _ => self.0,
        };
        shape.or(self.0)
    }
}

/// Notices that a screenshot is about to be taken, so that the cursor can stay out of it.
#[derive(Default)]
pub struct Snip {
    until: f64,
    win: Option<f64>,
    front: isize,
    tool: bool,
}

impl Snip {
    // ponytail: a tool that copies the screen the very moment PrtScn goes down can be quicker than us
    pub fn step(&mut self, now: f64) -> bool {
        let win = down(VK_LWIN) || down(VK_RWIN);
        // Win+Shift is held before the S, which is time enough. The lowest bit remembers a quick press.
        if unsafe { GetAsyncKeyState(VK_SNAPSHOT as i32) } != 0 || win && down(VK_SHIFT) {
            self.until = now + 2.0;
        }
        // Win+PrtScn: the key is held a little before. Only tapped, it opens the Start menu and nothing has to hide
        self.win = if win { self.win.or(Some(now)) } else { None };
        if self.win.is_some_and(|t| now - t > 0.15) {
            self.until = self.until.max(now + 0.3);
        }
        let front = unsafe { GetForegroundWindow() };
        if front as isize != self.front {
            self.front = front as isize;
            let mut pid = 0;
            unsafe { GetWindowThreadProcessId(front, &mut pid) };
            self.tool = TOOLS.contains(&mic::program(pid).as_str());
        }
        self.tool || now < self.until
    }
}

const TOOLS: [&str; 6] = ["snippingtool.exe", "screenclippinghost.exe", "sharex.exe", "lightshot.exe", "greenshot.exe", "flameshot.exe"];

/// Things worth a badge, collected ten times a second.
#[derive(Default)]
pub struct News {
    clipboard: u32,
    language: String,
    copied_until: f64,
    language_until: f64,
    typing: Typing,
    pub done_until: f64,
}

impl News {
    pub fn new() -> Self {
        News { clipboard: unsafe { GetClipboardSequenceNumber() }, ..News::default() }
    }

    pub fn parts(&mut self, now: f64) -> Vec<Part> {
        // only the counter that goes up on every copy; what was copied is never read
        let clipboard = unsafe { GetClipboardSequenceNumber() };
        if clipboard != self.clipboard {
            (self.clipboard, self.copied_until) = (clipboard, now + 1.5);
        }
        let language = language();
        if language != self.language && !language.is_empty() {
            if !self.language.is_empty() {
                self.language_until = now + 1.6;
            }
            self.language = language;
        }
        let shortcut = [VK_CONTROL, VK_MENU, VK_LWIN, VK_RWIN].into_iter().any(down);
        let typing = self.typing.step(&Hands::now(), shortcut, now);
        let caps = unsafe { GetKeyState(VK_CAPITAL as i32) } & 1 != 0;
        // 0 off, 1 only when muted, 2 always while something uses it
        let mic = match mic::state() {
            mic::MUTED if settings::is(settings::MIC) => Some(true),
            mic::LIVE if settings::get(settings::MIC) == 2 => Some(false),
            _ => None,
        };
        let all = [
            (now < self.done_until, None, word("badge_done")),
            (now < self.copied_until && settings::is(settings::COPIED), None, word("badge_copied")),
            (mic.is_some(), mic, word(if mic == Some(true) { "badge_muted" } else { "badge_live" })),
            (typing && settings::is(settings::TYPING), None, word("badge_typing")),
            (caps && settings::is(settings::CAPS), None, word("badge_caps")),
            (now < self.language_until && settings::is(settings::LANG), None, &self.language),
        ];
        all.into_iter().filter(|p| p.0).map(|p| (p.1, p.2.to_string())).collect()
    }
}

/// The keyboard layout of the window in front. Null when Windows does not say, as for some consoles.
pub fn layout() -> HKL {
    unsafe { GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), null_mut())) }
}

/// Whether people need Ctrl+Alt with this key for typing. AltGr is Ctrl+Alt to Windows, so on an Italian keyboard
/// a shortcut on Ctrl+Alt+Plus would take away the "]". Rare signs do not count: on US International these keys
/// type ×, ¥ and µ, and the shortcuts are worth more.
pub fn types_a_letter(key: VIRTUAL_KEY, layout: HKL) -> bool {
    match typed(key, layout) {
        Ok(text) => text.chars().any(|c| c.is_ascii_graphic() || c.is_alphabetic() && c != 'µ'),
        Err(_) => true,
    }
}

struct Accent;

/// What Ctrl+Alt with this key types, or an accent that waits for its letter.
fn typed(key: VIRTUAL_KEY, layout: HKL) -> Result<String, Accent> {
    let mut held = [0u8; 256];
    for k in [VK_CONTROL, VK_LCONTROL, VK_MENU, VK_RMENU] {
        held[k as usize] = 0x80;
    }
    let mut text = [0u16; 8];
    let n = unsafe {
        let scan = MapVirtualKeyExW(key as u32, MAPVK_VK_TO_VSC, layout);
        // 4: leave alone what is being typed right now
        ToUnicodeEx(key as u32, scan, held.as_ptr(), text.as_mut_ptr(), text.len() as i32, 4, layout)
    };
    let n = usize::try_from(n).map_err(|_| Accent)?;
    Ok(String::from_utf16_lossy(&text[..n.min(text.len())]))
}

/// Keyboard language of the window being typed in, such as "EN".
fn language() -> String {
    unsafe {
        let layout = layout();
        let mut name = [0u16; 9];
        let n = GetLocaleInfoW(layout as usize as u32 & 0xFFFF, LOCALE_SISO639LANGNAME, name.as_mut_ptr(), 9);
        String::from_utf16_lossy(&name[..(n - 1).max(0) as usize]).to_uppercase()
    }
}

/// A short tick with the character of the material, as a WAV file in memory.
fn tick(material: usize) -> Vec<u8> {
    const RATE: u32 = 44100;
    let (pitch, len) = [(900.0, 0.06), (1700.0, 0.12), (520.0, 0.06), (260.0, 0.06f32), (260.0, 0.06), (900.0, 0.06)][material];
    let mut turn = 0.0f32;
    let samples: Vec<u8> = (0..(len * 1.2 * RATE as f32) as u32)
        .flat_map(|i| {
            let t = i as f32 / RATE as f32;
            turn += pitch * 0.55f32.powf((t / 0.05).min(1.0)) / RATE as f32;
            let wave = (turn * std::f32::consts::TAU).sin();
            let start = (t / 0.001).min(1.0); // no pop at the beginning
            ((wave * start * (-t * 7.0 / len).exp() * 0.12 * 32767.0) as i16).to_le_bytes()
        })
        .collect();
    let mut wav = Vec::with_capacity(44 + samples.len());
    wav.extend(b"RIFF");
    wav.extend((36 + samples.len() as u32).to_le_bytes());
    wav.extend(b"WAVEfmt \x10\0\0\0\x01\0\x01\0");
    wav.extend(RATE.to_le_bytes());
    wav.extend((RATE * 2).to_le_bytes());
    wav.extend(b"\x02\0\x10\0data");
    wav.extend((samples.len() as u32).to_le_bytes());
    wav.extend(samples);
    wav
}

pub fn click(material: usize) {
    static SOUNDS: OnceLock<[Vec<u8>; 6]> = OnceLock::new();
    let wav = &SOUNDS.get_or_init(|| [0, 1, 2, 3, 4, 5].map(tick))[material];
    unsafe { PlaySoundW(wav.as_ptr() as _, null_mut(), SND_MEMORY | SND_ASYNC | SND_NODEFAULT) };
}

/// Cursors that Chrome, Edge and apps made with them bring along. Windows has no such cursors and each
/// browser numbers them differently, so they are known by their look: # dark, o light, ^ inverted, . empty, + in between.
/// The last number is how many quarter turns clockwise the picture is away from the cursor's.
const FOREIGN: [(usize, &[&[u8]], u8); 21] = [
    (ZOOM_IN, &MAGNIFIER_IN, 0),
    (ZOOM_OUT, &MAGNIFIER_OUT, 0),
    (OPEN, &OPEN_HAND, 0),
    (GRAB, &GRABBING_HAND, 0),
    (ALIAS, &LINK_ARROW, 0),
    (CELL, &FAT_CROSS, 0),
    (COLUMN, &COLUMNS, 0),
    (ROW, &ROWS, 0),
    (OPEN, &FIREFOX_OPEN_HAND, 0),
    (GRAB, &FIREFOX_GRABBING_HAND, 0),
    (PAN, &SCROLL_ANY, 0),
    (PAN_NS, &SCROLL_BOTH, 0),
    (PAN_WE, &SCROLL_BOTH, 1),
    (PAN_TO, &SCROLL_UP, 0),
    (PAN_TO + 1, &SCROLL_CORNER, 0),
    (PAN_TO + 2, &SCROLL_UP, 1),
    (PAN_TO + 3, &SCROLL_CORNER, 1),
    (PAN_TO + 4, &SCROLL_UP, 2),
    (PAN_TO + 5, &SCROLL_CORNER, 2),
    (PAN_TO + 6, &SCROLL_UP, 3),
    (PAN_TO + 7, &SCROLL_CORNER, 3),
];
const GREY: u32 = 0x808080;
const INVERTED: u32 = !GREY & 0xFFFFFF;
const MAGNIFIER_IN: [&[u8]; 16] = [
    b"....####........",
    b"..##oooo##......",
    b".#oooooooo#.....",
    b".#ooo##ooo#.....",
    b"#oooo##oooo#....",
    b"#oo######oo#....",
    b"#oo######oo#....",
    b"#oooo##oooo#....",
    b".#ooo##ooo#.....",
    b".#oooooooo#.....",
    b"..##oooo####....",
    b"....####..###...",
    b"...........###..",
    b"............###.",
    b".............###",
    b"..............#.",
];
const MAGNIFIER_OUT: [&[u8]; 16] = [
    b"....####........",
    b"..##oooo##......",
    b".#oooooooo#.....",
    b".#oooooooo#.....",
    b"#oooooooooo#....",
    b"#oo######oo#....",
    b"#oo######oo#....",
    b"#oooooooooo#....",
    b".#oooooooo#.....",
    b".#oooooooo#.....",
    b"..##oooo####....",
    b"....####..###...",
    b"...........###..",
    b"............###.",
    b".............###",
    b"..............#.",
];
const OPEN_HAND: [&[u8]; 21] = [
    b".....................",
    b".....................",
    b".....................",
    b"............##.......",
    b"........##.#oo###....",
    b".......#oo##oo#+o#...",
    b".......#oo++oo#oo#...",
    b".......#+o++oo#oo###.",
    b"........#oo+oo#oo#+o#",
    b"........#oo+oo+oo#oo#",
    b"........#oo+oo+oo#o+#",
    b"....###.#oooooooo+o.#",
    b"...#oo.#+oooooooooo#.",
    b"...#oooo.oooooooooo#.",
    b"....#oooo#oooooooo+#.",
    b".....#oooooooooooo#..",
    b"......#ooooooooooo#..",
    b".......#ooooooooo#...",
    b"........#oooooooo#...",
    b"........#ooooooo#....",
    b".........#######.....",
];
const GRABBING_HAND: [&[u8]; 21] = [
    b"....................",
    b"....................",
    b"....................",
    b"....................",
    b"....................",
    b"....................",
    b"....................",
    b"............##......",
    b".........##+oo###...",
    b"........#oo+oo+oo#..",
    b"........#oo+oo+oo##.",
    b"........#oooooooo+o#",
    b".......#+oooooooooo#",
    b"......#o.oooooooooo#",
    b"......#oo#oooooooo+#",
    b"......#ooooooooooo#.",
    b"......#ooooooooooo#.",
    b".......#ooooooooo#..",
    b"........#oooooooo#..",
    b"........#ooooooo#...",
    b".........#######....",
];
const LINK_ARROW: [&[u8]; 24] = [
    b"......................",
    b"......................",
    b"................oooooo",
    b"................o####o",
    b".......##........o###o",
    b".......#o#......o####o",
    b".......#oo#....o###o#o",
    b".......#ooo#...o##o.oo",
    b".......#oooo#..o#o....",
    b".......#ooooo#..o#o...",
    b".......#oooooo#..oo...",
    b".......#ooooooo#......",
    b".......#oooooooo#.....",
    b".......#ooooooooo#....",
    b".......#oooooo#####...",
    b".......#ooo#oo#.......",
    b".......#oo##oo#.......",
    b".......#o#.##oo#......",
    b".......##...#oo#......",
    b".......#.....#oo#.....",
    b".............#oo#.....",
    b"..............#oo#....",
    b"..............#oo#....",
    b"...............##.....",
];
const FAT_CROSS: [&[u8]; 15] = [
    b"....######.....",
    b"....#oooo##....",
    b"....#oooo##....",
    b"....#oooo##....",
    b"#####oooo#####.",
    b"#oooooooooooo##",
    b"#oooooooooooo##",
    b"#oooooooooooo##",
    b"#oooooooooooo##",
    b"#####oooo######",
    b".####oooo######",
    b"....#oooo##....",
    b"....#oooo##....",
    b"....#######....",
    b".....######....",
];
const COLUMNS: [&[u8]; 17] = [
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
    b"...^.....^.^.....^...",
    b"..^^.....^.^.....^^..",
    b".^^......^.^......^^.",
    b"^^^^^^^..^.^..^^^^^^^",
    b".^^......^.^......^^.",
    b"..^^.....^.^.....^^..",
    b"...^.....^.^.....^...",
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
    b".........^.^.........",
];
const ROWS: [&[u8]; 21] = [
    b"........^........",
    b".......^^^.......",
    b"......^^^^^......",
    b".....^^.^.^^.....",
    b"........^........",
    b"........^........",
    b"........^........",
    b".................",
    b".................",
    b"^^^^^^^^^^^^^^^^^",
    b".................",
    b"^^^^^^^^^^^^^^^^^",
    b".................",
    b".................",
    b"........^........",
    b"........^........",
    b"........^........",
    b".....^^.^.^^.....",
    b"......^^^^^......",
    b".......^^^.......",
    b"........^........",
];
const FIREFOX_OPEN_HAND: [&[u8]; 23] = [
    b".......................",
    b".......................",
    b".......................",
    b".......................",
    b".......................",
    b".......................",
    b".......................",
    b"..............##.......",
    b"..........##.#oo###....",
    b".........#oo##oo#oo#...",
    b".........#oo##oo#oo#.#.",
    b"..........#oo#oo#oo##o#",
    b"..........#oo#oo#oo#oo#",
    b"........##.#ooooooo#oo#",
    b".......#oo##oooooooooo#",
    b".......#ooo#ooooooooo#.",
    b"........#oooooooooooo#.",
    b".........#ooooooooooo#.",
    b".........#oooooooooo#..",
    b"..........#ooooooooo#..",
    b"...........#ooooooo#...",
    b"............#oooooo#...",
    b"............#oooooo#...",
];
const FIREFOX_GRABBING_HAND: [&[u8]; 23] = [
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"......................",
    b"...........##.##.##...",
    b"..........#oo#oo#oo##.",
    b"..........#oooooooo#o#",
    b"...........#ooooooooo#",
    b"..........##ooooooooo#",
    b".........#ooooooooooo#",
    b".........#oooooooooo#.",
    b"..........#ooooooooo#.",
    b"...........#ooooooo#..",
    b"............#oooooo#..",
    b"............#oooooo#..",
];
const SCROLL_ANY: [&[u8]; 27] = [
    b"...........................",
    b"...........................",
    b"...........................",
    b"...........................",
    b"...........................",
    b"............++####++.......",
    b"..........+#+oooooo+#+.....",
    b".........#+oooooooooo+#....",
    b"........#oooooo##oooooo#...",
    b".......#oooooo####oooooo#..",
    b"......++ooooo######ooooo++.",
    b"......#oooooooooooooooooo#.",
    b".....++oooooooooooooooooo++",
    b".....+oooo#oooooooooo#oooo+",
    b".....#ooo##oooo##oooo##ooo#",
    b".....#oo###ooo####ooo###oo#",
    b".....#oo###ooo####ooo###oo#",
    b".....#ooo##oooo##oooo##ooo#",
    b".....+oooo#oooooooooo#oooo+",
    b".....++oooooooooooooooooo++",
    b"......#oooooooooooooooooo#.",
    b"......++ooooo######ooooo++.",
    b".......+oooooo####oooooo#..",
    b"........#oooooo##oooooo#...",
    b".........#+oooooooooo+#....",
    b"..........+#+oooooo+#+.....",
    b"............++####++.......",
];
const SCROLL_BOTH: [&[u8]; 27] = [
    b"...........................",
    b"...........................",
    b"...........................",
    b"...........................",
    b"...........................",
    b"............++####++.......",
    b"..........+#+oooooo+#+.....",
    b".........#+oooooooooo+#....",
    b"........#oooooo##oooooo#...",
    b".......#oooooo####oooooo#..",
    b"......++ooooo######ooooo++.",
    b"......#oooooooooooooooooo#.",
    b".....++oooooooooooooooooo++",
    b".....+oooooooooooooooooooo+",
    b".....#ooooooooo##ooooooooo#",
    b".....#oooooooo####oooooooo#",
    b".....#oooooooo####oooooooo#",
    b".....#ooooooooo##ooooooooo#",
    b".....+oooooooooooooooooooo+",
    b".....++oooooooooooooooooo++",
    b"......#oooooooooooooooooo#.",
    b"......++ooooo######ooooo++.",
    b".......+oooooo####oooooo#..",
    b"........#oooooo##oooooo#...",
    b".........#+oooooooooo+#....",
    b"..........+#+oooooo+#+.....",
    b"............++####++.......",
];
const SCROLL_UP: [&[u8]; 19] = [
    b".....................",
    b".....................",
    b".....................",
    b".....................",
    b".....................",
    b".....................",
    b"..............oooo...",
    b".............oo##oo..",
    b"............oo####oo.",
    b"...........oo######oo",
    b"...........o########o",
    b"...........oooooooooo",
    b".....................",
    b"..............oooo...",
    b".............oo##oo..",
    b".............o####o..",
    b".............o####o..",
    b".............oo##oo..",
    b"..............oooo...",
];
const SCROLL_CORNER: [&[u8]; 19] = [
    b"........................",
    b"........................",
    b"........................",
    b"........................",
    b"........................",
    b"........................",
    b"........................",
    b"........................",
    b"................oooooooo",
    b"................o######o",
    b"................oo#####o",
    b".................oo####o",
    b"..................oo###o",
    b"..............oooo.oo##o",
    b".............oo##oo.oo#o",
    b".............o####o..ooo",
    b".............o####o.....",
    b".............oo##oo.....",
    b"..............oooo......",
];

/// How many of 32 by 32 pixels, drawn over mid grey, differ from one of the pictures above.
fn differs(px: &[u32; 1024], picture: &[&[u8]], turns: u8) -> usize {
    let wrong = |(i, p): (usize, &u32)| {
        let (x, y) = (0..turns).fold((i % 32, i / 32), |(x, y), _| (y, 31 - x));
        let want = picture.get(y).and_then(|row| row.get(x)).unwrap_or(&b'.');
        let is = match p >> 8 & 255 {
            _ if p & 0xFFFFFF == INVERTED => b'^',
            0..64 => b'#',
            193.. => b'o',
            _ => b'.',
        };
        is != *want && *want != b'+'
    };
    px.iter().enumerate().filter(|&p| wrong(p)).count()
}

/// Which of our shapes a browser's cursor stands for.
fn foreign(px: &[u32; 1024]) -> Option<usize> {
    let mut all = FOREIGN.map(|f| (differs(px, f.1, f.2), f.0));
    all.sort();
    let [best, next, ..] = all;
    // ponytail: strict, so that nothing else is taken for one of these. At 300% scaling Windows blurs them too
    // much and the normal cursor stays; compare at the full size if someone misses them there.
    let most = match best.1 {
        OPEN | GRAB => 44,
        PAN..=PAN_WE => 72,
        PAN_TO.. => 56,
        _ => 24,
    };
    // the scrolling ones blur the most, but one of them is always far ahead, unlike for a mere dot
    (best.0 <= most && (best.1 < PAN || next.0 >= best.0 + 12)).then_some(best.1)
}

/// Windows' own set for scrolling with the wheel held, from number 32652 on. It is not in the documentation.
const SCROLLING: [usize; 11] =
    [PAN_NS, PAN_WE, PAN, PAN_TO, PAN_TO + 4, PAN_TO + 6, PAN_TO + 2, PAN_TO + 7, PAN_TO + 1, PAN_TO + 5, PAN_TO + 3];

/// Looks at a cursor that is not one of the usual ones of Windows.
pub fn stranger(cursor: HCURSOR) -> Option<usize> {
    unsafe {
        if let Some(n) = (0..SCROLLING.len()).find(|n| LoadCursorW(null_mut(), (32652 + n) as _) == cursor) {
            return Some(SCROLLING[n]);
        }
        let mut info: BITMAPINFO = std::mem::zeroed();
        info.bmiHeader = BITMAPINFOHEADER { biSize: 40, biWidth: 32, biHeight: -32, biPlanes: 1, biBitCount: 32, ..std::mem::zeroed() };
        let mut bits = null_mut();
        let bitmap = CreateDIBSection(null_mut(), &info, DIB_RGB_COLORS, &mut bits, null_mut(), 0);
        if bitmap.is_null() {
            return None;
        }
        let dc = CreateCompatibleDC(null_mut());
        let old = SelectObject(dc, bitmap);
        let px = &mut *(bits as *mut [u32; 1024]);
        px.fill(GREY);
        let drawn = DrawIconEx(dc, 0, 0, cursor, 32, 32, 0, null_mut(), DI_NORMAL) != 0;
        GdiFlush();
        let found = if drawn { foreign(px) } else { None };
        SelectObject(dc, old);
        DeleteObject(bitmap);
        DeleteDC(dc);
        found
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_dot_is_no_scrolling_cursor() {
        let drawn = |rows: std::ops::Range<usize>| -> [u32; 1024] {
            std::array::from_fn(|i| match SCROLL_UP.get(i / 32).and_then(|row| row.get(i % 32)) {
                Some(b'#') if rows.contains(&(i / 32)) => 0,
                Some(b'o') if rows.contains(&(i / 32)) => 0xFFFFFF,
                _ => GREY,
            })
        };
        assert_eq!(foreign(&drawn(0..32)), Some(PAN_TO));
        assert_eq!(foreign(&drawn(13..32)), None); // only its dot
        assert_eq!(foreign(&drawn(0..0)), None);
    }

    /// Checks against a real browser, at the sizes Windows scales cursors to. Run by hand:
    /// GLIDE_BROWSER="path to chrome.dll" cargo test foreign -- --ignored --nocapture
    #[test]
    #[ignore = "needs a browser"]
    fn foreign_cursors_are_told_apart() {
        use windows_sys::Win32::System::LibraryLoader::*;
        let path: Vec<u16> = std::env::var("GLIDE_BROWSER").unwrap().encode_utf16().chain([0]).collect();
        unsafe {
            let dll = LoadLibraryExW(path.as_ptr(), null_mut(), LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            assert!(!dll.is_null());
            for size in [32, 40, 48, 64] {
                let all = (1..=u16::MAX as usize).map(|id| LoadImageW(dll, id as _, IMAGE_CURSOR, size, size, 0)).filter(|c| !c.is_null());
                let found: Vec<_> = all.map(stranger).collect();
                let count = FOREIGN.map(|f| found.iter().filter(|s| **s == Some(f.0)).count());
                println!("{size}: {} cursors, {count:?}", found.len());
                assert_eq!(count, [1; FOREIGN.len()], "at {size}");
            }
        }
    }

    /// Loads other keyboards for a moment: `cargo test -- --ignored letters --nocapture`
    #[test]
    #[ignore = "loads keyboards that may not be installed"]
    fn shortcuts_never_take_letters_away() {
        let keys = [('G', 'G' as u16), ('+', VK_OEM_PLUS), ('-', VK_OEM_MINUS), ('F', 'F' as u16), ('M', 'M' as u16)];
        let mut before = [null_mut(); 64];
        let n = unsafe { GetKeyboardLayoutList(64, before.as_mut_ptr()) } as usize;
        let taken = |id: &str| {
            let name: Vec<u16> = id.encode_utf16().chain([0]).collect();
            let layout = unsafe { LoadKeyboardLayoutW(name.as_ptr(), KLF_NOTELLSHELL) };
            let found: String = keys.iter().filter(|k| types_a_letter(k.1, layout)).map(|k| k.0).collect();
            let all = keys.map(|k| (k.0, typed(k.1, layout).unwrap_or("accent".into())));
            let all: Vec<_> = all.iter().filter(|k| !k.1.is_empty()).collect();
            if !before[..n].contains(&layout) {
                unsafe { UnloadKeyboardLayout(layout) };
            }
            println!("{id}: given up {found:?} of {all:?}");
            found
        };
        assert_eq!(taken("00000409"), ""); // US
        assert_eq!(taken("00020409"), ""); // US International, only rare signs
        assert!(taken("00000410").contains('+')); // Italian: ]
        assert!(taken("0000040a").contains('+')); // Spanish: ]
        assert_eq!(taken("00000407"), "+"); // German: ~, while the µ on M is rare
        for id in ["00000405", "0000040c", "00000415", "0000040e", "00000416", "00000816", "0000041f", "00000809", "00000445", "00000439"] {
            taken(id);
        }
    }

    #[test]
    fn typing_is_told_from_shortcuts_and_the_mouse() {
        let hands = |input, mouse| Hands { input, mouse, tick: input + 5, deaf: false };
        let run = |shortcut, mouse: fn(u32) -> u32| {
            let mut t = Typing::default();
            (1..=6).map(|i| t.step(&hands(9000 + i * 150, mouse(9000 + i * 150)), shortcut, i as f64 * 0.15)).collect::<Vec<_>>()
        };
        assert_eq!(run(false, |_| 5000), [false, false, true, true, true, true]);
        assert!(!run(true, |_| 5000).contains(&true)); // Ctrl held down
        assert!(!run(false, |i| i - 8).contains(&true)); // the mouse
        let mut t = Typing { seen: 9000, strokes: 5, last: 1.0 };
        assert!(t.step(&hands(9000, 5000), false, 2.0));
        assert!(t.step(&hands(9000, 5000), false, 3.3), "slow typing does not make it blink");
        assert!(!t.step(&hands(9000, 5000), false, 3.6)); // stopped
        // over Task Manager the mouse is silent, and moving it is not typing
        let mut t = Typing::default();
        assert!(!(1..=6).any(|i| t.step(&Hands { deaf: true, ..hands(9000 + i * 150, 5000) }, false, i as f64 * 0.15)));
    }

    #[test]
    fn the_cursor_stays_when_typing_hides_it_but_not_in_games() {
        let mut k = Kept::default();
        let h = |input, mouse| Hands { input, mouse, tick: input + 20, deaf: false };
        let (at, far) = ((50, 50), (90, 50));
        assert_eq!(k.step(Some(2), false, &h(9000, 8000), at, false, 1.0), Some(2));
        assert_eq!(k.step(None, true, &h(9000, 8000), at, false, 1.1), Some(2)); // hidden by a key
        assert_eq!(k.step(None, true, &Hands { tick: 15000, ..h(9000, 8000) }, at, false, 7.0), Some(2)); // a long pause
        assert_eq!(k.step(None, true, &h(15500, 8000), at, false, 9.0), Some(2));
        assert_eq!(k.step(None, true, &h(15900, 15900), at, false, 9.1), Some(2)); // the mouse moves: a moment for the app
        assert_eq!(k.step(None, true, &h(15950, 15950), far, false, 9.4), None); // and it stays hidden
        assert_eq!(k.step(Some(1), false, &h(15990, 15990), far, false, 9.5), Some(1));
        assert_eq!(k.step(None, true, &h(15999, 15995), far, false, 9.6), None); // hidden while the mouse is in use
    }

    /// The app shows its cursor after a letter and hides it with the next, while the mouse trembles on the desk.
    #[test]
    fn the_cursor_never_blinks_while_typing() {
        let mut k = Kept::default();
        let hands = |input, mouse, tick| Hands { input, mouse, tick, deaf: false };
        k.step(Some(2), false, &hands(8000, 8000, 8900), (50, 50), false, 0.0);
        for n in 0..40u32 {
            let (key, now) = (9000 + n * 200, n as f64 * 0.2);
            // the key, then 10 ms later the mouse moves by a pixel
            assert_eq!(k.step(None, true, &hands(key, key - 190, key), (50, 50), false, now), Some(2), "letter {n}");
            let shaken = hands(key + 10, key + 10, key + 16);
            assert_eq!(k.step(None, true, &shaken, (51, 50), false, now + 0.016), Some(2), "letter {n}, shaken");
            if n % 2 == 0 {
                assert_eq!(k.step(Some(2), false, &shaken, (51, 50), false, now + 0.03), Some(2));
                assert_eq!(k.step(None, true, &shaken, (51, 50), false, now + 0.05), Some(2), "letter {n}, hidden again");
            }
        }
        // looking around in a game with a button held
        assert_eq!(k.step(None, true, &hands(17000, 17000, 17000), (51, 50), true, 8.0), None);
    }

    #[test]
    fn the_hand_stays_closed_through_a_whole_drag() {
        let mut g = Grip::default();
        assert_eq!(g.step(Some(HAND), false), Some(HAND));
        assert_eq!(g.step(Some(HAND), true), Some(HOLD));
        assert!((0..1000).all(|_| g.step(None, true) == Some(HOLD)));
        assert_eq!(g.step(None, false), None);
        assert_eq!(g.step(None, true), None);
        assert_eq!((g.step(Some(OPEN), true), g.step(None, true)), (Some(OPEN), Some(GRAB)));
        assert_eq!((g.step(Some(0), true), g.step(None, true)), (Some(0), Some(GRAB)));
        assert_eq!((g.step(Some(0), false), g.step(None, true)), (Some(0), None));
    }

    #[test]
    fn the_sounds_are_valid_and_quiet() {
        for m in 0..6 {
            let wav = tick(m);
            assert_eq!(wav.len(), 44 + u32::from_le_bytes(wav[40..44].try_into().unwrap()) as usize);
            let loudest = wav[44..].as_chunks::<2>().0.iter().map(|s| i16::from_le_bytes(*s).unsigned_abs()).max().unwrap();
            assert!((500..5000).contains(&loudest), "{loudest}");
        }
    }
}
