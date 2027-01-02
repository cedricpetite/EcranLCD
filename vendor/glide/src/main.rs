#![windows_subsystem = "windows"]

mod fx;
mod glide;
mod mic;
mod overlay;
mod pace;
mod sense;
#[allow(dead_code)] // the settings window uses the rest
mod settings;
mod shape;
mod text;
#[allow(dead_code)] // the panel uses the rest
mod words;

use fx::{Effects, Scene, Tag, TagInput};
use glide::{Glide, Input, Shake, breath, feel};
use overlay::{Eye, Overlay, dib, to_bgra};
use pace::Pace;
use settings::{get, is, set};
use shape::*;
use std::os::windows::process::CommandExt;
use std::ptr::{null, null_mut};
use std::sync::atomic::{AtomicBool, AtomicI32, AtomicIsize, AtomicU32, AtomicU64, Ordering::Relaxed};
use std::time::Instant;
use tiny_skia::Pixmap;
use windows_sys::Win32::Foundation::*;
use windows_sys::Win32::Graphics::Dwm::DwmFlush;
use windows_sys::Win32::Graphics::Gdi::*;
use windows_sys::Win32::System::Diagnostics::Debug::MessageBeep;
use windows_sys::Win32::System::LibraryLoader::*;
use windows_sys::Win32::System::Power::*;
use windows_sys::Win32::System::SystemInformation::GetTickCount64;
use windows_sys::Win32::System::Threading::*;
use windows_sys::Win32::UI::HiDpi::*;
use windows_sys::Win32::UI::Input::KeyboardAndMouse::*;
use windows_sys::Win32::UI::Input::*;
use windows_sys::Win32::UI::Magnification::*;
use windows_sys::Win32::UI::Shell::*;
use windows_sys::Win32::UI::WindowsAndMessaging::*;
use windows_sys::core::w;
use words::{wide, word};

const TRAY: u32 = WM_APP + 1;
/// Sent by the settings window: something was saved, and start focus time for so many seconds (0 stops it).
const RELOAD: u32 = WM_APP + 2;
const FOCUS: u32 = WM_APP + 3;

const TOGGLE: usize = 1;
const QUIT: usize = 2;
const SETTINGS: usize = 3;
const FOCUS_ITEM: usize = 4;
const CONTRAST_ITEM: usize = 5;
const FEEL: usize = 10;
const MATERIAL: usize = 20;
/// Menu ids for sizes are this plus the percentage.
const PERCENT: usize = 1000;
const SIZES: [u32; 5] = [75, 100, 150, 200, 300];

static MENU_ASKED: AtomicBool = AtomicBool::new(false);
/// Wheel movement since the last frame, 120 to a notch.
static WHEEL: AtomicI32 = AtomicI32::new(0);
/// Windows may have put its own cursors back, as it does with a new theme or screen.
static UNDRESSED: AtomicBool = AtomicBool::new(false);
/// Windows adds a shadow to every cursor.
static SHADED: AtomicBool = AtomicBool::new(false);
static TASKBAR_CREATED: AtomicU32 = AtomicU32::new(0);
static ICON: AtomicIsize = AtomicIsize::new(0);
/// The language of its tip.
static TIP: AtomicU32 = AtomicU32::new(0);
/// When focus time ends, in milliseconds since Windows started (0 when off), and how long it is in total.
static FOCUS_END: AtomicU64 = AtomicU64::new(0);
static FOCUS_LEN: AtomicU64 = AtomicU64::new(1);

/// Whether a game has the whole screen. See `watch_for_games`.
static GAME: AtomicBool = AtomicBool::new(false);

#[derive(Clone, Copy, PartialEq)]
enum Place {
    Desktop,
    /// The Start menu, snap layouts and other layers that Windows always keeps above us.
    Above,
    Game,
}

/// Glass and the scroll bead over Windows' own menus: a system cursor, drawn again as the mouse moves or scrolls.
#[derive(Default)]
struct MenuGlass {
    /// Whether it is glass that bends.
    bend: bool,
    at: (i32, i32),
    moved: Option<Instant>,
    drawn: Option<((i32, i32), u32, u32)>,
    /// The scale at which a cursor turned out to fit.
    fits: Option<(u32, f32)>,
    /// The cursor with the scroll bead on it, which has to go again.
    beaded: Option<(usize, u32)>,
}

impl MenuGlass {
    /// Draws what has changed on the cursor `worn`, a shape and its number, and says whether it is dark there.
    /// `scene` is how it looks at rest, `bead` has the time and how much of it went by.
    unsafe fn step(
        &mut self,
        eye: &Eye,
        artist: &mut Artist,
        worn: Option<(usize, u32)>,
        at: POINT,
        scene: fx::Scene,
        bead: (&mut Effects, f64, f64),
    ) -> bool {
        let (material, u, c, dark) = (scene.material, scene.u, scene.c, scene.tone > 0.5);
        let (effects, now, dt) = bead;
        // another cursor took over while this one had the bead on it
        if let Some((shape, id)) = self.beaded.take_if(|b| Some(*b) != worn) {
            let (pic, hot, _) = sketch(artist, shape, material, c, dark, None);
            unsafe { wear(icon(pic, Some(hot)), id) };
        }
        if self.at != (at.x, at.y) {
            (self.at, self.moved) = ((at.x, at.y), Some(Instant::now()));
        }
        let moving = self.bend && worn.is_some() && self.moved.is_some_and(|t| t.elapsed().as_millis() < 300);
        let near = (60.0 * c) as i32;
        let around = |r: i32| (at.x - r, at.y - r, 2 * r, 2 * r);
        eye.look_bare(around(near + 100), moving, 4); // some room for a mouse on the move
        let serial = eye.serial();
        let behind = eye.latest();
        let fits = self.fits.filter(|f| worn.is_some_and(|w| w.1 == f.0)).map_or(c, |f| f.1);
        effects.step(now, dt, (at.x as f64 + (20.0 * fits + 13.0 * u) as f64, at.y as f64 + (9.0 * fits) as f64));
        let scrolling = effects.active();
        let bent = self.bend && overlay::covers(&behind, around(near));
        if let Some((shape, id)) = worn
            && let view = Some((self.at, serial, id))
            && (scrolling || self.beaded.is_some() || bent && self.drawn != view)
        {
            let under = bent.then_some(&*behind);
            let (mut pic, mut hot, c) = sketch(artist, shape, material, fits, dark, under.map(|b| (b, at)));
            if scrolling {
                (pic, hot) = with_bead(pic, hot, effects, at, fx::Scene { behind: under, ..scene }, now);
            }
            unsafe { wear(icon(pic, Some(hot)), id) };
            (self.drawn, self.fits, self.beaded) = (view, Some((id, c)), scrolling.then_some((shape, id)));
        }
        unsafe {
            if !moving && !scrolling {
                MsgWaitForMultipleObjects(0, null(), 0, 30, QS_ALLINPUT);
            } else if DwmFlush() != 0 {
                Sleep(8);
            }
        }
        behind.brightness(at.x, at.y, near / 2).map_or(dark, |b| b < if dark { 140 } else { 115 })
    }
}

/// The scroll bead beside a cursor whose tip is at `at`, in one picture. Without it if Windows would not show one so large.
fn with_bead(pic: Pixmap, hot: (u32, u32), effects: &Effects, at: POINT, scene: fx::Scene, now: f64) -> (Pixmap, (u32, u32)) {
    let Some(r) = effects.bounds(scene.u, now) else { return (pic, hot) };
    // all of it seen from the tip
    let (left, top) = (-(hot.0 as i32), -(hot.1 as i32));
    let (x, y) = (left.min(r.x.floor() as i32 - at.x), top.min(r.y.floor() as i32 - at.y));
    let x1 = (left + pic.width() as i32).max((r.x + r.w).ceil() as i32 - at.x);
    let y1 = (top + pic.height() as i32).max((r.y + r.h).ceil() as i32 - at.y);
    if x1 - x > WIDEST || y1 - y > WIDEST {
        return (pic, hot);
    }
    let mut both = Pixmap::new((x1 - x) as u32, (y1 - y) as u32).unwrap();
    both.draw_pixmap(left - x, top - y, pic.as_ref(), &Default::default(), Default::default(), None);
    effects.draw(&mut both.as_mut(), &fx::Scene { corner: ((at.x + x) as f32, (at.y + y) as f32), ..scene }, now);
    (both, (-x as u32, -y as u32))
}

/// Glide as the Windows cursor itself. Windows moves that one without us, so it is exactly as quick as the normal
/// cursor however busy the computer is; all we do is change its picture. A window can never be that quick: it is
/// put together with the rest of the screen, and by then the mouse is somewhere else.
#[derive(Default)]
struct Native {
    /// The Windows cursor in use, and what is on it.
    now: Option<(u32, Pixmap, (u32, u32))>,
    /// The other ones, whose picture is out of date. Done one at a time, so that no frame has to wait for all.
    stale: Vec<u32>,
}

/// The largest cursor that Windows was seen to show as it is.
const WIDEST: i32 = 192;

impl Native {
    /// Changes what the cursor `id` looks like. False when it is too large for one, or Windows has no room for it.
    unsafe fn show(&mut self, artist: &mut Artist, g: &Glide, look: Look, at: (i32, i32), opacity: u8, id: u32) -> bool {
        let Some((pic, hot)) = portrait(artist, g, look, at, opacity) else { return false };
        if self.now.as_ref().is_some_and(|n| n.0 == id && n.1 == pic && n.2 == hot) {
            return true;
        }
        // whoever was in use last keeps the picture of that very moment, so tidy it up
        if let Some(was) = self.now.as_ref().map(|n| n.0).filter(|was| *was != id && !self.stale.contains(was)) {
            self.stale.push(was);
        }
        let done = unsafe { wear(icon(pic.clone(), Some(hot)), id) };
        self.now = done.then_some((id, pic, hot));
        done
    }

    /// Gives the cursor `id` the look it has at rest.
    unsafe fn dress(artist: &mut Artist, shape: usize, id: u32, material: usize, c: f32, dark: bool) {
        let look = Look { material, tint: get(settings::COLOR), scale: c, time: 1.2, behind: None, corner: (0.0, 0.0), shadow: true };
        if let Some((pic, hot)) = portrait(artist, &posing(shape, dark), look, (0, 0), 255) {
            unsafe { wear(icon(pic, Some(hot)), id) };
        }
    }
}

/// The cursor with its tip at `at` on the screen, cut to size, and where in the picture the tip is.
fn portrait(artist: &mut Artist, g: &Glide, look: Look, at: (i32, i32), opacity: u8) -> Option<(Pixmap, (u32, u32))> {
    let look = Look { shadow: !SHADED.load(Relaxed), ..look };
    let [x, y, x1, y1] = artist.reach(g, &look);
    if x1 - x > WIDEST || y1 - y > WIDEST {
        return None;
    }
    let mut pic = Pixmap::new((x1 - x) as u32, (y1 - y) as u32)?;
    let look = Look { corner: ((at.0 + x) as f32, (at.1 + y) as f32), ..look };
    artist.draw(&mut pic.as_mut(), g, (-x as f32, -y as f32), &look);
    if opacity < 255 {
        pic.data_mut().iter_mut().for_each(|b| *b = (*b as u32 * opacity as u32 / 255) as u8);
    }
    Some((pic, (-x as u32, -y as u32)))
}

/// Puts a picture on one of Windows' cursors, which then owns it.
unsafe fn wear(cursor: HCURSOR, id: u32) -> bool {
    unsafe {
        let done = !cursor.is_null() && SetSystemCursor(cursor, id) != 0;
        if !done && !cursor.is_null() {
            DestroyCursor(cursor);
        }
        done
    }
}

fn main() {
    let args: Vec<String> = std::env::args().collect();
    if let [_, flag, pid] = &args[..]
        && flag == "--guard"
    {
        return guard(pid.parse().unwrap_or(0));
    }
    let quiet = args.iter().any(|a| a == "--quiet");
    unsafe {
        let _only_one = CreateMutexW(null(), 0, w!("Local\\GlideCursor"));
        if GetLastError() == ERROR_ALREADY_EXISTS {
            return panel(&["--window"]); // opened a second time: they are looking for the window
        }
        SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        // While an administrator's program is in front, Windows can take us for hung. It then covers our windows
        // with a frozen copy ("Ghost") that is not see-through: a black box around the cursor.
        DisableProcessWindowsGhosting();
        // Without the guard a crash could leave no cursor at all, so no guard means no Glide.
        let guard = std::env::current_exe().and_then(|exe| {
            let id = std::process::id().to_string();
            std::process::Command::new(exe).args(["--guard", &id]).creation_flags(CREATE_NO_WINDOW).spawn()
        });
        if guard.is_err() {
            return sorry();
        }
        started();
        let first_time = !settings::load();
        set(settings::ON, 1);
        if first_time && !quiet {
            panel(&["--window"]);
        }
        run();
        undress();
        MagShowSystemCursor(1);
        MagUninitialize();
    }
}

/// Raw mouse input wakes us from sleep; the position itself is read each frame. A finger resting on a touchpad is input
/// too, but the mouse says nothing, and that passed for typing. So pens (2), touch screens (4) and touchpads (5) are
/// heard as well. Listening to the keyboard would tell it just as well, but that is what spies do, and nobody
/// should have to wonder. False when Windows refused one of them.
// ponytail: a palm on the touchpad hides the Typing badge; reading which touches are palms would bring it back
fn hear_hands(hwnd: HWND) -> bool {
    [(1, 2), (0x0D, 2), (0x0D, 4), (0x0D, 5)].map(|(page, usage)| {
        let device = RAWINPUTDEVICE { usUsagePage: page, usUsage: usage, dwFlags: RIDEV_INPUTSINK, hwndTarget: hwnd };
        unsafe { RegisterRawInputDevices(&device, 1, size_of::<RAWINPUTDEVICE>() as u32) != 0 }
    }) == [true; 4]
}

fn sorry() {
    settings::load(); // for the language, because this can come before anything else
    unsafe { MessageBoxW(null_mut(), wide("sorry_start").as_ptr(), w!("Glide"), MB_ICONWARNING | words::box_side()) };
}

fn open_settings() {
    panel(&[]);
}

fn panel(args: &[&str]) {
    if let Ok(exe) = std::env::current_exe() {
        _ = std::process::Command::new(exe.with_file_name("GlidePanel.exe")).args(args).spawn();
    }
}

/// Windows shows its "app starting" cursor until a new program first waits for a message, so do that once.
unsafe fn started() {
    unsafe {
        PostThreadMessageW(GetCurrentThreadId(), WM_NULL, 0, 0);
        GetMessageW(&mut std::mem::zeroed(), null_mut(), 0, 0);
    }
}

/// Runs as a second process. Waits for Glide to end, however it ends, then brings the normal cursor back.
fn guard(pid: u32) {
    unsafe {
        started();
        let glide = OpenProcess(PROCESS_SYNCHRONIZE, 0, pid);
        if !glide.is_null() {
            WaitForSingleObject(glide, INFINITE);
        }
        MagInitialize();
        MagShowSystemCursor(1);
        undress();
        MagUninitialize();
    }
}

unsafe fn focus(hwnd: HWND, seconds: u64) {
    let end = if seconds == 0 { 0 } else { (unsafe { GetTickCount64() }) + seconds * 1000 };
    FOCUS_LEN.store(seconds.max(1) * 1000, Relaxed);
    FOCUS_END.store(end, Relaxed);
    // the settings window reads this to show the same countdown
    unsafe { SetPropW(hwnd, w!("GlideFocusEnd"), end as usize as HANDLE) };
}

unsafe fn flip_focus(hwnd: HWND) {
    let minutes = if FOCUS_END.load(Relaxed) == 0 { get(settings::FOCUS) } else { 0 };
    unsafe { focus(hwnd, minutes as u64 * 60) };
}

/// The shortcuts we really have, one bit for each id: another program may have been first.
static TAKEN: AtomicU32 = AtomicU32::new(0);

/// Takes the shortcuts that are switched on, except those that type a letter on this keyboard.
unsafe fn shortcuts(hwnd: HWND, layout: HKL) {
    let keys = [
        ('G' as u16, MOD_NOREPEAT, settings::KEY_GLIDE),
        (VK_OEM_PLUS, 0, settings::KEY_SIZE),
        (VK_OEM_MINUS, 0, settings::KEY_SIZE),
        ('F' as u16, MOD_NOREPEAT, settings::KEY_FOCUS),
        ('M' as u16, MOD_NOREPEAT, settings::KEY_MIC),
    ];
    let mut taken = 0;
    for (id, (key, repeat, switch)) in (1..).zip(keys) {
        unsafe {
            UnregisterHotKey(hwnd, id);
            let wanted = is(settings::SHORTCUTS) && is(switch) && !sense::types_a_letter(key, layout);
            if wanted && RegisterHotKey(hwnd, id, MOD_CONTROL | MOD_ALT | repeat, key as u32) != 0 {
                taken |= 1 << id;
            }
        }
    }
    TAKEN.store(taken, Relaxed);
}

unsafe fn run() {
    unsafe {
        let instance = GetModuleHandleW(null());
        let class = w!("GlideCursor");
        RegisterClassW(&WNDCLASSW { lpfnWndProc: Some(wndproc), lpszClassName: class, hInstance: instance, ..std::mem::zeroed() });
        let extra = w!("GlideExtra");
        RegisterClassW(&WNDCLASSW { lpfnWndProc: Some(DefWindowProcW), lpszClassName: extra, hInstance: instance, ..std::mem::zeroed() });
        // later windows sit above earlier ones
        let mut fx_window = Overlay::new(extra, null(), instance);
        let mut tag_window = Overlay::new(extra, null(), instance);
        let mut cursor = Overlay::new(class, w!("Glide"), instance);
        let mut dot_window = Overlay::new(extra, null(), instance);
        let hwnd = cursor.hwnd;
        if hwnd.is_null() {
            return;
        }
        hear_hands(hwnd);
        TASKBAR_CREATED.store(RegisterWindowMessageW(w!("TaskbarCreated")), Relaxed);
        let mut artist = Artist::new();
        ICON.store(tray_icon() as isize, Relaxed);
        tray(hwnd, NIM_ADD);
        mic::watch();
        let eye = Eye::new([fx_window.hwnd, tag_window.hwnd, dot_window.hwnd, hwnd]);
        // hiding the normal cursor needs this, and it has to come after the eye
        if MagInitialize() == 0 {
            tray(hwnd, NIM_DELETE);
            return sorry();
        }

        let known = [
            (IDC_ARROW, ARROW),
            (IDC_APPSTARTING, ARROW),
            (IDC_HAND, HAND),
            (IDC_IBEAM, TEXT),
            (IDC_WAIT, LOADER),
            (IDC_SIZEWE, RESIZE_WE),
            (IDC_SIZENS, RESIZE_NS),
            (IDC_SIZENWSE, RESIZE_NWSE),
            (IDC_SIZENESW, RESIZE_NESW),
            (IDC_SIZEALL, MOVE),
            (IDC_NO, NO),
            (IDC_CROSS, CROSS),
            (IDC_HELP, HELP),
            (IDC_UPARROW, UP),
        ]
        .map(|(id, shape)| (LoadCursorW(null_mut(), id), shape, id as usize as u32));
        let mut worn = None;
        let (mut native, mut native_dark, mut plain) = (Native::default(), false, false);
        let mut pace = Pace::new();
        // a frame is little work, but late is late
        SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_HIGHEST);
        let mut menu_glass = MenuGlass::default();

        let mut g = Glide::new(0.0, 0.0);
        let mut tag = Tag::new(0.0, 0.0);
        let (mut effects, mut shake, mut news) = (Effects::default(), Shake::default(), sense::News::new());
        let (mut parts, mut screen) = (vec![], RECT { left: 0, top: 0, right: 0, bottom: 0 });
        let start = Instant::now();
        let (mut last, mut checked) = (0.0, -1.0);
        let (mut calm, mut hidden, mut dark) = (false, false, false);
        let (mut bending, mut waiting, mut tick_until) = (None, None::<f64>, 0.0);
        let (mut dragged, mut scrolled) = ((0.0, 0.0), -1.0);
        let mut seen = None;
        // whether we are drawing at all, in our window or on Windows' own cursor
        let mut active = false;
        let mut stranger = (null_mut(), None);
        let mut was_at = (0, 0);
        let (mut keyboard, mut switches) = (null_mut(), [0; 5]);
        let (mut snip, mut kept, mut grip) = (sense::Snip::default(), sense::Kept::default(), sense::Grip::default());
        // when the mouse last did something, how far the cursor has swollen, and how visible it is
        let (mut stirred, mut swell, mut fade, mut video) = ((0.0, (0, 0)), 0.0, 1.0f64, false);
        // the swell the cursor window was last painted with: breathing repaints only when it moved
        let mut swell_shown = -1.0f64;

        watch_for_games();
        loop {
            let mut msg: MSG = std::mem::zeroed();
            while PeekMessageW(&mut msg, null_mut(), 0, 0, PM_REMOVE) != 0 {
                if msg.message == WM_QUIT {
                    tray(hwnd, NIM_DELETE);
                    return;
                }
                DispatchMessageW(&msg);
            }
            let asked = MENU_ASKED.swap(false, Relaxed);
            // looking around ten times a second takes a moment, so it comes before the wait and never makes a frame late
            let now = start.elapsed().as_secs_f64();
            if now - checked > 0.1 {
                let mut at = POINT { x: 0, y: 0 };
                GetCursorPos(&mut at);
                checked = now;
                let layout = Some(sense::layout()).filter(|l| !l.is_null()).unwrap_or(keyboard);
                let now_on = std::array::from_fn(|i| get(settings::SHORTCUTS + i));
                if (layout, now_on) != (keyboard, switches) {
                    (keyboard, switches) = (layout, now_on);
                    shortcuts(hwnd, layout);
                }
                calm = animations_off();
                SHADED.store(cursor_shadow(), Relaxed);
                // with larger pointers chosen in Windows it might resize ours
                plain = settings::windows_pointer_percent() == 100;
                video = is(settings::VIDEO) && video_playing();
                parts = news.parts(now);
                screen = screen_at(at);
                for w in [&fx_window, &tag_window, &cursor, &dot_window] {
                    w.stay_on_top();
                }
            }
            pace.wait();
            let begun = Instant::now();
            let now = (begun - start).as_secs_f64();

            let mut info = CURSORINFO { cbSize: size_of::<CURSORINFO>() as u32, ..std::mem::zeroed() };
            // Windows refuses this while another desktop has the screen: administrator prompts, the lock screen
            let readable = GetCursorInfo(&mut info) != 0;
            let at = info.ptScreenPos;
            // quick enough for every frame, so the cursor is not lost behind a menu of Windows that just opened
            let place = place_of(at);
            if std::mem::replace(&mut was_at, (at.x, at.y)) != (at.x, at.y) {
                sense::cursor_moved();
            }
            let scale = scale_at(at);
            let end = FOCUS_END.load(Relaxed);
            let left = end.saturating_sub(GetTickCount64());
            if end != 0 && left == 0 {
                focus(hwnd, 0);
                MessageBeep(MB_OK);
                news.done_until = now + 5.0;
                parts = news.parts(now);
                if active && !calm {
                    effects.burst(tag.orb_at(scale, scale * g.size.x as f32), now);
                }
            }
            let material = if is(settings::CONTRAST) { CONTRAST } else { get(settings::MATERIAL) as usize };
            let tint = get(settings::COLOR);
            let bend_wanted = material == GLASS && is(settings::BEND);
            let still = is(settings::SHARE);
            // Recordings see us. They do not when a picture stands in, or where the glass could never bend without
            // seeing itself. Nowhere else, because NVIDIA's recorder refuses to work while any window asks for this
            let out = still || bend_wanted && eye.blind();
            // for a screenshot the normal cursor comes back, which Windows leaves out
            let snipping = snip.step(now);
            if bending.map(|b: (bool, bool)| b.0) != Some(out) {
                let ok = [&fx_window, &tag_window, &cursor, &dot_window].map(|w| w.leave_out_of_captures(out));
                bending = Some((out, ok == [true; 4]));
            }
            // when neither way works, the glass stays clear
            let alone = bend_wanted && eye.clean() || out && bending.is_some_and(|b| b.1);
            let bend = bend_wanted && alone;

            // Anything we cannot draw faithfully keeps the normal cursor: app-made cursors, hidden
            // cursors in games and videos, and when Glide is off.
            let shape = known.iter().find(|k| k.0 == info.hCursor).map(|k| k.1).or_else(|| {
                if stranger.0 != info.hCursor {
                    stranger = (info.hCursor, sense::stranger(info.hCursor));
                }
                stranger.1
            });
            let gone = info.flags == 0 || info.hCursor.is_null();
            let clicks = [VK_LBUTTON, VK_RBUTTON, VK_MBUTTON].map(|k| GetAsyncKeyState(k as i32) as u16);
            let shape = if gone { shape } else { grip.step(shape, clicks[0] & 0x8000 != 0) };
            let held = clicks.iter().any(|c| c & 0x8000 != 0);
            let shape = kept.step(shape, gone, &sense::Hands::now(), (at.x, at.y), held, now);
            let showing = gone || info.flags == CURSOR_SHOWING;
            let shape = shape.filter(|_| is(settings::ON) && readable && showing && place == Place::Desktop && !asked && !snipping);
            // recorders draw Windows' own cursor even while it is hidden, so while we draw it wears something else
            // and so it does over Windows' own menus, where we cannot draw
            let stand_in = readable && place == Place::Above && is(settings::ON) && !asked && !snipping;
            // not while sharing: the menu would stay in the picture afterwards
            let menu_bend = stand_in && bend_wanted && !still;
            // without any delay to draw we can be the Windows cursor itself, wherever Windows leaves its size alone
            let exact = is(settings::INSTANT) || calm || get(settings::STRENGTH) == 0;
            let as_it_is = plain && scale == GetDpiForSystem() as f32 / 96.0;
            let ours = exact && as_it_is && !stand_in;
            if UNDRESSED.swap(false, Relaxed) && worn.is_some() {
                worn = None;
            }
            // our own ones follow light and dark one by one, see below
            let costume =
                (still || stand_in || ours).then(|| (material, tint, get(settings::SIZE), scale.to_bits(), dark && !ours, menu_bend, ours));
            if (shape.is_some() || stand_in) && worn != Some(costume) {
                for (_, shape, id) in known {
                    if ours {
                        Native::dress(&mut artist, shape, id, material, scale * get(settings::SIZE) as f32 / 100.0, dark);
                    } else {
                        wear(costume.map_or_else(|| blank(), |_| picture(&mut artist, shape, material, scale, dark)), id);
                    }
                }
                (native, native_dark) = (Native::default(), dark);
                seen = None; // draw, even if nothing moves
                worn = Some(costume);
                menu_glass = MenuGlass::default();
            } else if shape.is_none()
                && !stand_in
                && worn.is_some()
                && (asked || snipping || !readable || place != Place::Desktop || known.iter().any(|k| k.0 == info.hCursor))
            {
                // off the desktop we never draw, so there the cursors go back even if this one is not a Windows one.
                // Administrator prompts share these cursors, and would have none while ours are blank
                undress();
                (worn, native) = (None, Native::default());
            }
            let Some(shape) = shape else {
                if std::mem::take(&mut active) || !stand_in {
                    effects.clear();
                }
                if hidden {
                    MagShowSystemCursor(1);
                    hidden = false;
                }
                for w in [&mut fx_window, &mut tag_window, &mut cursor, &mut dot_window] {
                    w.hide();
                }
                waiting = None;
                let wheel = WHEEL.swap(0, Relaxed);
                if stand_in {
                    if wheel != 0 && is(settings::SCROLL) && !calm && as_it_is {
                        effects.scroll(wheel);
                    }
                    let on = known.iter().find(|k| k.0 == info.hCursor).map(|k| (k.1, k.2));
                    let c = scale * get(settings::SIZE) as f32 / 100.0;
                    let scene = fx::Scene { material, tint, tone: dark as u8 as f32, u: scale, c, behind: None, corner: (0.0, 0.0) };
                    let bead = (&mut effects, now, now - last);
                    menu_glass.bend = menu_bend;
                    dark = menu_glass.step(&eye, &mut artist, on, at, scene, bead);
                    last = now;
                    continue;
                }
                eye.close();
                if asked {
                    menu(hwnd); // blocks this loop, which is why the mouse was handed back first
                } else {
                    MsgWaitForMultipleObjects(0, null(), 0, 30, QS_ALLINPUT);
                }
                continue;
            };
            // a finished wait earns a tick
            if shape == LOADER {
                waiting.get_or_insert(now);
            } else if waiting.take().is_some_and(|t| now - t > 0.4) {
                tick_until = now + 0.7;
            }
            let shape = if shape != LOADER && now < tick_until { TICK } else { shape };

            let chosen = get(settings::SIZE) as f64 / 100.0;
            if !active {
                active = true;
                seen = None; // nothing of us is on the screen yet, so draw even if the mouse is still
                g = Glide::new(at.x as f64, at.y as f64);
                g.size.x = chosen;
                g.wear(shape);
                g.tone.x = dark as u8 as f64;
                tag.jump(g.x.x, g.y.x);
                last = now;
                (stirred.0, swell, fade) = (now, 0.0, 1.0);
            }
            let clicked = clicks.iter().any(|c| c & 1 != 0);
            let shaking = shake.step(at.x as f64, g.speed, held, now) && is(settings::SHAKE) && !calm;
            let size = if shaking { (chosen * 3.1).min(4.0) } else { chosen };

            // the screen behind: for the glass to bend, and to know whether we are over something dark
            let serial = eye.serial();
            let behind = eye.latest();
            let c = scale * g.size.x as f32; // pixels per design pixel, for the cursor
            // when our own cursor is in the picture, look beside it instead of under it
            let beside = AROUND.map(|v| v * c);
            let (x, y) = (g.x.x as f32, g.y.x as f32);
            let light = if alone {
                behind.brightness(x as i32, y as i32, (24.0 * c) as i32 + 1)
            } else {
                let around =
                    ((x + beside[0]) as i32, (y + beside[1]) as i32, (beside[2] - beside[0]) as i32, (beside[3] - beside[1]) as i32);
                overlay::covers(&behind, around).then(|| behind.beside(x, y, c)).flatten()
            };
            if let Some(b) = light {
                dark = b < if dark { 140 } else { 115 };
            }

            // the Windows cursor to draw on, if this is one of them
            let on = known.iter().find(|k| ours && k.0 == info.hCursor).map(|k| k.2);
            if ours {
                if std::mem::replace(&mut native_dark, dark) != dark {
                    native.stale = known.map(|k| k.2).to_vec();
                }
                if let Some(id) = native.stale.pop()
                    && on != Some(id)
                    && let Some(k) = known.iter().find(|k| k.2 == id)
                {
                    Native::dress(&mut artist, k.1, id, material, scale * chosen as f32, dark);
                    native.now.take_if(|n| n.0 == id);
                }
            }

            let wheel = WHEEL.swap(0, Relaxed);
            if (at.x, at.y) != stirred.1 || held || clicked || wheel != 0 {
                (stirred.0, stirred.1) = (now, (at.x, at.y));
            }
            let still = now - stirred.0;
            // a badge or the focus drop would float around alone, so they keep the cursor visible
            let gone = video && still > 2.5 && !tag.visible() && shape != LOADER;
            let breath = if is(settings::BREATHE) && !calm && !gone { breath(still) } else { 0.0 };
            if wheel != 0 {
                scrolled = now;
            }
            let secs = left.div_ceil(1000) as u32;
            let state = Some((
                (at.x, at.y),
                (shape, on),
                held,
                size.to_bits(),
                scale.to_bits(),
                material,
                tint,
                dark,
                secs,
                parts.clone(),
                if bend { serial } else { 0 },
            ));
            // a page keeps sliding after the last notch, and the glass has to keep up with it
            let scrolling = now - scrolled < 0.6;
            let fading = fade != !gone as u8 as f64;
            let moving = !(gone && fade == 0.0)
                && (scrolling || fading || !(state == seen && !clicked && g.at_rest() && tag.at_rest(g.x.x, g.y.x) && !effects.active()));

            // read a little further than the cursor reaches, more so when it is on its way somewhere
            let (x, y) = ((g.x.x as f32).min(at.x as f32), (g.y.x as f32).min(at.y as f32));
            let (x1, y1) = ((g.x.x as f32).max(at.x as f32), (g.y.x as f32).max(at.y as f32));
            let ahead = (g.speed.min(7000.0) * 0.03) as f32 * scale + 24.0 * scale;
            // what the glass needs right now, without the part that is only for what comes next;
            // without bent glass only the patch that says light or dark is wanted, with room for a mouse on the move
            let (mut area, mut near) = if bend {
                let (gx, gy, edge) = (g.x.x as f32, g.y.x as f32, 24.0 * scale);
                (
                    [x - 20.0 * c - ahead, y - 20.0 * c - ahead, x1 + 40.0 * c + ahead, y1 + 45.0 * c + ahead],
                    [gx - 20.0 * c - edge, gy - 20.0 * c - edge, gx + 40.0 * c + edge, gy + 45.0 * c + edge],
                )
            } else {
                let room = 40.0 * scale;
                let (gx, gy) = (g.x.x as f32, g.y.x as f32);
                let small = [gx + beside[0] - room, gy + beside[1] - room, gx + beside[2] + room, gy + beside[3] + room];
                (small, small)
            };
            if bend && let Some(r) = tag.bounds(scale, c) {
                let with = |a: [f32; 4], (x, y): (f32, f32)| [a[0].min(x), a[1].min(y), a[2].max(x + r.w), a[3].max(y + r.h)];
                let late = tag.behind(g.x.x, g.y.x);
                (area, near) = (with(area, (r.x, r.y)), with(near, (r.x + late.0, r.y + late.1)));
            }
            // drops are glass too. What lies too far away for the magnifier is cut off below
            if bend
                && is(settings::DROPS)
                && let Some(r) = effects.bounds(scale, now)
            {
                area = [area[0].min(r.x), area[1].min(r.y), area[2].max(r.x + r.w), area[3].max(r.y + r.h)];
            }
            let area = area.map(|v| (v / 16.0).floor() as i32 * 16);
            // a faster mouse must not ask for a larger magnifier: each one costs a lot of memory
            let most = overlay::block((near[2] - near[0]).max(near[3] - near[1]) as i32 + 32).min(overlay::most()) - 16;
            let (x0, x1) = overlay::fit((area[0], area[2]), (near[0] + near[2]) as i32 / 2, most);
            let (y0, y1) = overlay::fit((area[1], area[3]), (near[1] + near[3]) as i32 / 2, most);
            // a new area is read at once. In the same one only a sliding page is in a hurry, and without glass it
            // only has to tell light from dark
            let pause = match (bend, scrolling) {
                (true, true) => 4,
                (true, false) => 16,
                _ => 60,
            };
            let area = (x0, y0, x1 - x0 + 16, y1 - y0 + 16);
            if bend_wanted {
                eye.look(area, moving, pause);
            } else {
                eye.look_bare(area, moving, pause);
            }

            // at rest and nothing new: no redraw, just sleep until the mouse moves. The timeout
            // notices the shape changing under a still mouse.
            let resting = !moving;
            if resting && breath == 0.0 && swell == 0.0 {
                MsgWaitForMultipleObjects(0, null(), 0, 60, QS_ALLINPUT);
                last = start.elapsed().as_secs_f64();
                continue;
            }
            seen = state;

            let feel = feel(get(settings::FEEL) as usize, material, is(settings::STRETCH), get(settings::STRENGTH) as f64 / 100.0);
            let input = Input { x: at.x as f64, y: at.y as f64, clicked, held, shape, scale: scale as f64, calm, exact, size, dark };
            let dt = now - last;
            last = now;
            g.step(&input, &feel, dt);
            // it lets go of its breath as soon as you move
            swell = if still > 0.0 { breath } else { swell * 0.8 };
            if swell < 0.0005 {
                swell = 0.0;
            }
            // rounded for display only, so a still breath is not repainted every frame
            // (rounding the decay itself would stick at a nonzero fixed point)
            let shown = (swell * 250.0).round() / 250.0;
            fade = if gone { (fade - dt * 2.0).max(0.0) } else { (fade + dt * 9.0).min(1.0) };
            cursor.opacity = (fade * 255.0) as u8;
            let c = scale * g.size.x as f32;
            if clicked {
                if is(settings::CLICKS) && !calm {
                    effects.click(at.x as f64, at.y as f64, now);
                }
                if is(settings::SOUND) {
                    sense::click(material);
                }
            }
            let here = (g.x.x + 4.0 * c as f64, g.y.x + 6.0 * c as f64);
            if held && is(settings::TAIL) && !calm && (here.0 - dragged.0).hypot(here.1 - dragged.1) > 0.5 {
                effects.drag(here.0, here.1, now);
            }
            dragged = here;
            if is(settings::DROPS) && !calm && !gone {
                effects.shed((g.x.x + 9.0 * c as f64, g.y.x + 13.0 * c as f64), (g.x.v, g.y.v), c.min(2.0 * scale), scale, now);
            }
            if wheel != 0 && is(settings::SCROLL) && !calm {
                effects.scroll(wheel);
                g.scrolled(&feel);
            }
            effects.step(now, dt, (g.x.x + (20.0 * c + 13.0 * scale) as f64, g.y.x + (9.0 * c) as f64));
            let reach = tag.reach() * scale + 18.0 * c;
            let input = TagInput {
                x: g.x.x,
                y: g.y.x,
                vx: g.x.v / scale as f64,
                parts: &parts,
                focus: (secs > 0).then(|| (left as f32 / FOCUS_LEN.load(Relaxed) as f32, secs)),
                side: g.x.x as f32 + reach > screen.right as f32,
                up: g.y.x as f32 + 20.0 * c + 50.0 * scale > screen.bottom as f32,
                calm,
            };
            tag.step(&input, dt);

            let behind = bend.then_some(&*behind);
            let scene = |r: &fx::Rect| Scene { material, tint, tone: g.tone.x as f32, u: scale, c, behind, corner: (r.x, r.y) };
            // breathing only moves the cursor itself
            if !resting {
                match effects.bounds(scale, now) {
                    Some(r) => fx_window.paint(r.x as i32, r.y as i32, r.w as i32, r.h as i32, |p| effects.draw(p, &scene(&r), now)),
                    None => fx_window.hide(),
                }
                match tag.bounds(scale, c) {
                    Some(r) => tag_window.paint(r.x as i32, r.y as i32, r.w as i32, r.h as i32, |p| tag.draw(p, &scene(&r))),
                    None => tag_window.hide(),
                }
            }
            let look = Look { material, tint, scale: c * (1.0 + shown as f32), time: now as f32, behind, corner: (0.0, 0.0), shadow: true };
            let native_now = on.is_some_and(|id| native.show(&mut artist, &g, look, (at.x, at.y), cursor.opacity, id));
            if native_now {
                // the window is hidden here, so the next fallback frame must paint whatever the swell is
                swell_shown = -1.0;
                if hidden {
                    MagShowSystemCursor(1);
                    hidden = false;
                }
                cursor.hide();
            } else {
                // the window sits on whole pixels; the leftover fraction goes into the drawing
                let room = (g.size.x as f32 * 4.0).ceil() / 4.0 * scale;
                let px = (SIZE * room).ceil() as i32;
                let corner = ((g.x.x as f32 - ORIGIN * room).floor(), (g.y.x as f32 - ORIGIN * room).floor());
                let look = Look { material, tint, scale: c * (1.0 + shown as f32), time: now as f32, behind, corner, shadow: true };
                if !resting || shown != swell_shown {
                    swell_shown = shown;
                    cursor.paint(corner.0 as i32, corner.1 as i32, px, px, |p| {
                        artist.draw(p, &g, (g.x.x as f32 - corner.0, g.y.x as f32 - corner.1), &look)
                    });
                }
            }
            // where a click lands, while the cursor is still on its way there
            let behind = (at.x as f64 - g.x.x).hypot(at.y as f64 - g.y.x) as f32 / scale;
            let strength = if is(settings::DOT) { fx::dot_strength(behind) } else { 0.0 };
            if strength > 0.0 {
                let r = 4.0 * scale * (g.size.x as f32).max(0.5).sqrt();
                let half = r.ceil() as i32 + 2;
                dot_window.opacity = (strength * 255.0) as u8;
                // the middle of the pixel the mouse points at
                let middle = half as f32 + 0.5;
                dot_window.paint(at.x - half, at.y - half, 2 * half + 1, 2 * half + 1, |p| fx::dot(p, middle, middle, r));
            } else {
                dot_window.hide();
            }
            if !native_now && !hidden {
                hidden = MagShowSystemCursor(0) != 0;
            }

            if resting {
                // breathing is slow, so a few pictures a second are plenty
                MsgWaitForMultipleObjects(0, null(), 0, 90, QS_ALLINPUT);
            } else {
                pace.show(begun.elapsed().as_secs_f64());
            }
        }
    }
}

unsafe fn scale_at(at: POINT) -> f32 {
    unsafe {
        let (mut x, mut y) = (96, 96);
        GetDpiForMonitor(MonitorFromPoint(at, MONITOR_DEFAULTTONEAREST), MDT_EFFECTIVE_DPI, &mut x, &mut y);
        x as f32 / 96.0
    }
}

unsafe fn screen_at(at: POINT) -> RECT {
    unsafe {
        let mut info = MONITORINFO { cbSize: size_of::<MONITORINFO>() as u32, ..std::mem::zeroed() };
        GetMonitorInfoW(MonitorFromPoint(at, MONITOR_DEFAULTTONEAREST), &mut info);
        info.rcMonitor
    }
}

unsafe fn animations_off() -> bool {
    unsafe {
        let mut on = 1i32;
        SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, &mut on as *mut i32 as _, 0);
        on == 0
    }
}

unsafe fn cursor_shadow() -> bool {
    unsafe {
        let mut on = 0i32;
        SystemParametersInfoW(SPI_GETCURSORSHADOW, 0, &mut on as *mut i32 as _, 0);
        on != 0
    }
}

/// Windows can take long to answer this, 200 ms were seen while a hidden taskbar slid in, and the cursor must not wait
/// for it. So it is asked beside the drawing.
fn watch_for_games() {
    std::thread::spawn(|| {
        loop {
            let mut state = 0;
            let known = unsafe { SHQueryUserNotificationState(&mut state) } == 0;
            GAME.store(known && state == QUNS_RUNNING_D3D_FULL_SCREEN, Relaxed);
            std::thread::sleep(std::time::Duration::from_millis(100));
        }
    });
}

unsafe fn place_of(at: POINT) -> Place {
    unsafe {
        if GAME.load(Relaxed) {
            return Place::Game;
        }
        // GetWindowBand is undocumented; if it ever goes away we just skip this check
        let user32 = GetModuleHandleW(w!("user32.dll"));
        let Some(f) = GetProcAddress(user32, c"GetWindowBand".as_ptr() as _) else {
            return Place::Desktop;
        };
        let get_band: unsafe extern "system" fn(HWND, *mut u32) -> i32 = std::mem::transmute(f);
        let mut band = 0;
        const DESKTOP: u32 = 1;
        let above = get_band(GetAncestor(WindowFromPoint(at), GA_ROOT), &mut band) != 0 && band > DESKTOP;
        if above { Place::Above } else { Place::Desktop }
    }
}

unsafe fn tray_icon() -> HICON {
    unsafe {
        let (w, h) = (GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON));
        let icon = LoadImageW(GetModuleHandleW(null()), 1 as _, IMAGE_ICON, w, h, 0);
        if icon.is_null() { LoadIconW(null_mut(), IDI_APPLICATION) } else { icon }
    }
}

/// An app keeps the screen awake, which is what playing a video does.
unsafe fn video_playing() -> bool {
    let mut state = 0u32;
    unsafe {
        CallNtPowerInformation(SystemExecutionState, null(), 0, &mut state as *mut u32 as _, 4) == 0 && state & ES_DISPLAY_REQUIRED != 0
    }
}

/// An icon, or a cursor when it has a hot spot. Null when Windows is out of memory for pictures.
unsafe fn icon(mut pic: Pixmap, hot: Option<(u32, u32)>) -> HICON {
    unsafe {
        let (px, tall) = (pic.width(), pic.height());
        let (color, bits) = dib(px as i32, tall as i32);
        if color.is_null() {
            return null_mut();
        }
        // Windows ignores transparency when there is only nothing, and shows a black square
        pic.data_mut()[3] = pic.data()[3].max(1);
        // for old programs that know nothing of see-through colours: one bit for every pixel to leave alone
        let wide = (px.div_ceil(16) * 2) as usize;
        let mut holes = vec![0u8; wide * tall as usize];
        for (i, _) in pic.pixels().iter().enumerate().filter(|(_, p)| p.alpha() < 128) {
            let (x, y) = (i % px as usize, i / px as usize);
            holes[y * wide + x / 8] |= 128 >> (x % 8);
        }
        // unlike a window, an icon wants its colours as they are, not already dimmed by their transparency
        let mut data = pic.take_demultiplied();
        to_bgra(&mut data);
        std::ptr::copy_nonoverlapping(data.as_ptr(), bits, data.len());
        let mask = CreateBitmap(px as i32, tall as i32, 1, 1, holes.as_ptr() as _);
        let (x, y) = hot.unwrap_or_default();
        let icon = CreateIconIndirect(&ICONINFO { fIcon: hot.is_none() as i32, xHotspot: x, yHotspot: y, hbmMask: mask, hbmColor: color });
        DeleteObject(color);
        DeleteObject(mask);
        icon
    }
}

/// A cursor with nothing on it. Some recorders draw a black and white one as a white square, so it is a
/// colour one, with a single pixel nobody can see: Windows ignores transparency when there is only nothing.
unsafe fn blank() -> HCURSOR {
    unsafe { icon(Pixmap::new(32, 32).unwrap(), Some((0, 0))) }
}

/// Glide standing still, as a normal Windows cursor.
unsafe fn picture(artist: &mut Artist, shape: usize, material: usize, scale: f32, dark: bool) -> HCURSOR {
    let (pic, hot, _) = sketch(artist, shape, material, scale * get(settings::SIZE) as f32 / 100.0, dark, None);
    unsafe { icon(pic, Some(hot)) }
}

/// The cursor standing still in one shape.
fn posing(shape: usize, dark: bool) -> Glide {
    let mut g = Glide::new(0.0, 0.0);
    g.blend.iter_mut().enumerate().for_each(|(i, b)| b.x = (i == shape) as u8 as f64);
    g.tone.x = dark as u8 as f64;
    g
}

type Under<'a> = Option<(&'a Behind, POINT)>;

/// That picture, where its tip is, and the scale that made it fit. Glass bends what is under it.
fn sketch(artist: &mut Artist, shape: usize, material: usize, mut c: f32, dark: bool, under: Under) -> (Pixmap, (u32, u32), f32) {
    let g = posing(shape, dark);
    // Windows squeezes anything larger than this, and the tip would no longer be where the mouse is
    let most = unsafe { GetSystemMetrics(SM_CXCURSOR) }.max(32) as u32;
    loop {
        let hot = (18.0 * c).ceil() as u32;
        let px = hot + (40.0 * c).ceil() as u32;
        let mut pic = Pixmap::new(px, px).unwrap();
        let corner = under.map_or((0.0, 0.0), |(_, at)| ((at.x - hot as i32) as f32, (at.y - hot as i32) as f32));
        let look = Look {
            material,
            tint: get(settings::COLOR),
            scale: c,
            time: 1.2,
            behind: under.map(|u| u.0),
            corner,
            shadow: !SHADED.load(Relaxed),
        };
        artist.draw(&mut pic.as_mut(), &g, (hot as f32, hot as f32), &look);
        let drawn = pic.pixels().iter().enumerate().filter(|(_, p)| p.alpha() > 24).map(|(i, _)| (i as u32 % px, i as u32 / px));
        let (x, y, x1, y1) = drawn.fold((hot, hot, hot, hot), |b, (x, y)| (b.0.min(x), b.1.min(y), b.2.max(x), b.3.max(y)));
        let size = (x1 - x).max(y1 - y) + 1;
        if size > most && c > 0.1 {
            c *= (most as f32 / size as f32).min(0.97);
            continue;
        }
        let mut cut = Pixmap::new(most, most).unwrap();
        cut.draw_pixmap(-(x as i32), -(y as i32), pic.as_ref(), &Default::default(), Default::default(), None);
        return (cut, (hot - x, hot - y), c);
    }
}

/// Gives Windows its own cursors back.
unsafe fn undress() {
    unsafe { SystemParametersInfoW(SPI_SETCURSORS, 0, null_mut(), 0) };
}

/// Adds, changes or removes the icon near the clock.
unsafe fn tray(hwnd: HWND, what: NOTIFY_ICON_MESSAGE) {
    unsafe {
        let mut n: NOTIFYICONDATAW = std::mem::zeroed();
        n.cbSize = size_of::<NOTIFYICONDATAW>() as u32;
        n.hWnd = hwnd;
        n.uID = 1;
        n.uFlags = NIF_ICON | NIF_MESSAGE | NIF_TIP;
        n.uCallbackMessage = TRAY;
        n.hIcon = ICON.load(Relaxed) as HICON;
        TIP.store(get(settings::LANGUAGE), Relaxed);
        for (to, from) in n.szTip.iter_mut().zip(word("tip").encode_utf16()) {
            *to = from;
        }
        Shell_NotifyIconW(what, &n);
    }
}

unsafe fn menu(hwnd: HWND) {
    unsafe {
        let m = CreatePopupMenu();
        let tick = |on: bool| if on { MF_CHECKED } else { 0 };
        let line = |m| AppendMenuW(m, MF_SEPARATOR, 0, null());
        // names the shortcut only when it works
        let label = |name: &'static str, id: u32, keys: &str| -> Vec<u16> {
            let keys = if TAKEN.load(Relaxed) & 1 << id != 0 { keys } else { "" };
            format!("{}\t{keys}\0", word(name)).encode_utf16().collect()
        };
        AppendMenuW(m, 0, SETTINGS, wide("settings").as_ptr());
        SetMenuDefaultItem(m, SETTINGS as u32, 0);
        AppendMenuW(m, tick(is(settings::ON)), TOGGLE, label("glide_cursor", 1, "Ctrl+Alt+G").as_ptr());
        let focus = if FOCUS_END.load(Relaxed) == 0 { "menu_focus_start" } else { "menu_focus_stop" };
        AppendMenuW(m, 0, FOCUS_ITEM, label(focus, 4, "Ctrl+Alt+F").as_ptr());
        line(m);
        for (i, name) in ["glass", "metal", "ink", "clay", "custom"].into_iter().enumerate() {
            AppendMenuW(m, tick(!is(settings::CONTRAST) && get(settings::MATERIAL) as usize == i), MATERIAL + i, wide(name).as_ptr());
        }
        AppendMenuW(m, tick(is(settings::CONTRAST)), CONTRAST_ITEM, wide("contrast").as_ptr());
        line(m);
        for (i, name) in ["crisp", "smooth", "liquid"].into_iter().enumerate() {
            AppendMenuW(m, tick(get(settings::FEEL) as usize == i), FEEL + i, wide(name).as_ptr());
        }
        line(m);
        let sizes = CreatePopupMenu();
        for percent in SIZES {
            let name: Vec<u16> = format!("{percent}%\0").encode_utf16().collect();
            AppendMenuW(sizes, tick(get(settings::SIZE) == percent), PERCENT + percent as usize, name.as_ptr());
        }
        // the parent menu owns this one and destroys it too
        AppendMenuW(m, MF_POPUP, sizes as usize, label("size", 2, word("menu_size_keys")).as_ptr());
        line(m);
        AppendMenuW(m, 0, QUIT, wide("quit").as_ptr());
        let mut at = POINT { x: 0, y: 0 };
        GetCursorPos(&mut at);
        SetForegroundWindow(hwnd); // or the menu would not close when clicking elsewhere
        let side = if words::right_to_left() { TPM_LAYOUTRTL } else { 0 };
        let picked = TrackPopupMenu(m, TPM_RETURNCMD | TPM_NONOTIFY | TPM_BOTTOMALIGN | side, at.x, at.y, 0, hwnd, null()) as usize;
        DestroyMenu(m);
        match picked {
            SETTINGS => panel(&["--window"]),
            TOGGLE => set(settings::ON, !is(settings::ON) as u32),
            FOCUS_ITEM => flip_focus(hwnd),
            CONTRAST_ITEM => set(settings::CONTRAST, !is(settings::CONTRAST) as u32),
            QUIT => PostQuitMessage(0),
            p if p >= PERCENT => set(settings::SIZE, (p - PERCENT) as u32),
            p if p >= MATERIAL => set(settings::MATERIAL, (p - MATERIAL) as u32),
            p if p >= FEEL => set(settings::FEEL, (p - FEEL) as u32),
            _ => {}
        }
    }
}

unsafe extern "system" fn wndproc(hwnd: HWND, msg: u32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    unsafe {
        match msg {
            WM_HOTKEY => match wp {
                2 => set(settings::SIZE, get(settings::SIZE) + 25),
                3 => set(settings::SIZE, get(settings::SIZE) - 25),
                4 => flip_focus(hwnd),
                5 => mic::flip(),
                _ => set(settings::ON, !is(settings::ON) as u32),
            },
            WM_INPUT => {
                sense::mouse_spoke(); // or a finger or a pen
                let mut raw: RAWINPUT = std::mem::zeroed();
                let mut size = size_of::<RAWINPUT>() as u32;
                let n = GetRawInputData(lp as _, RID_INPUT, &mut raw as *mut _ as _, &mut size, size_of::<RAWINPUTHEADER>() as u32);
                let button = raw.data.mouse.Anonymous.Anonymous;
                if n != u32::MAX && raw.header.dwType == RIM_TYPEMOUSE && button.usButtonFlags as u32 & RI_MOUSE_WHEEL != 0 {
                    WHEEL.fetch_add(button.usButtonData as i16 as i32, Relaxed);
                }
                return DefWindowProcW(hwnd, msg, wp, lp); // it frees the input
            }
            RELOAD => {
                settings::load();
                if get(settings::LANGUAGE) != TIP.load(Relaxed) {
                    tray(hwnd, NIM_MODIFY);
                }
            }
            FOCUS => focus(hwnd, (wp as u64).min(180 * 60)),
            TRAY if lp as u32 == WM_LBUTTONUP => open_settings(),
            TRAY if lp as u32 == WM_RBUTTONUP => MENU_ASKED.store(true, Relaxed),
            WM_DISPLAYCHANGE | WM_THEMECHANGED => UNDRESSED.store(true, Relaxed),
            WM_SETTINGCHANGE if wp as u32 == SPI_SETCURSORS => UNDRESSED.store(true, Relaxed),
            WM_CLOSE | WM_ENDSESSION => PostQuitMessage(0),
            _ if msg == TASKBAR_CREATED.load(Relaxed) && msg != 0 => tray(hwnd, NIM_ADD),
            _ => return DefWindowProcW(hwnd, msg, wp, lp),
        }
        0
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn glass_in_a_picture_bends_what_is_behind_it() {
        let stripes = (0..200 * 200).map(|i| if i % 200 / 4 % 2 == 0 { 0 } else { 0xFFFFFF }).collect();
        let screen = Behind { x: 500, y: 300, w: 200, h: 200, px: stripes };
        let mut artist = Artist::new();
        let mut draw =
            |under: Option<(i32, i32)>| sketch(&mut artist, ARROW, GLASS, 1.0, false, under.map(|(x, y)| (&screen, POINT { x, y })));
        let (plain, tip, _) = draw(None);
        let (bent, same_tip, _) = draw(Some((600, 400)));
        assert_eq!(tip, same_tip);
        let count = |light: std::ops::Range<u8>| bent.pixels().iter().filter(|p| p.alpha() > 250 && light.contains(&p.green())).count();
        assert!(count(0..110) > 40 && count(180..255) > 40, "both stripes show");
        assert!(draw(Some((604, 400))).0 != bent, "it follows the mouse");
        assert!(draw(Some((0, 0))).0 == plain, "nothing was read there");
    }

    /// The picture in the glass used to flicker over text while the cursor moved slowly.
    #[test]
    fn glass_is_calm_under_a_slow_cursor() {
        const N: usize = 600;
        // like text: thin dark strokes on white
        let px = (0..N * N).map(|i| if i % N / 2 % 4 == 0 && i / N / 9 % 2 == 0 { 0x202020 } else { 0xFFFFFF }).collect();
        let screen = Behind { x: 0, y: 0, w: N as i32, h: N as i32, px };
        let (mut artist, g) = (Artist::new(), posing(ARROW, false));
        // how many pixels of a hundred change a lot when the cursor moves a tenth of a pixel
        for (scale, most) in [(1.0f32, 0.5), (1.5, 0.3), (2.0, 0.3), (3.0, 0.4)] {
            let px = (SIZE * scale).ceil() as usize;
            let (mut before, mut jumps, mut all) = (vec![0u8; N * N], 0, 0);
            for n in 0..60 {
                let (x, y) = (250.0 + n as f32 * 0.1, 250.0 + n as f32 * 0.04);
                let corner = ((x - ORIGIN * scale).floor(), (y - ORIGIN * scale).floor());
                let look = Look { material: GLASS, tint: 0, scale, time: 1.0, behind: Some(&screen), corner, shadow: false };
                let mut pic = Pixmap::new(px as u32, px as u32).unwrap();
                artist.draw(&mut pic.as_mut(), &g, (x - corner.0, y - corner.1), &look);
                let mut now = vec![0u8; N * N];
                for (i, p) in pic.pixels().iter().enumerate().filter(|(_, p)| p.alpha() == 255) {
                    now[(corner.1 as usize + i / px) * N + corner.0 as usize + i % px] = p.green().max(1);
                }
                let both = before.iter().zip(&now).filter(|(a, b)| **a > 0 && **b > 0);
                let (big, count) = both.fold((0, 0), |s, (a, b)| (s.0 + (a.abs_diff(*b) > 60) as usize, s.1 + 1));
                (jumps, all, before) = (jumps + big, all + count, now);
            }
            let share = jumps as f64 * 100.0 / all as f64;
            println!("scale {scale}: {share:.2} of 100 pixels jump");
            assert!(share < most, "scale {scale}: {share}");
        }
    }

    /// A panic while drawing ends Glide, and the normal cursor comes back.
    #[test]
    fn a_wildly_shaken_mouse_never_breaks_the_drawing() {
        let mut seed = 7u32;
        let mut any = |n: u32| {
            seed = seed.wrapping_mul(1664525).wrapping_add(1013904223);
            (seed >> 8) % n
        };
        let mut artist = Artist::new();
        let parts = [(Some(true), "Muted".to_string()), (None, "Caps".to_string())];
        // 60 rounds passed too, but take half a minute
        for round in 0..10 {
            let (material, scale) = (round % 6, [1.0, 1.25, 1.5, 2.0f32][any(4) as usize]);
            let feel = feel(any(3) as usize, material, true, any(9) as f64 / 4.0);
            let chosen = [0.5, 1.0, 2.0, 3.0f64][any(4) as usize];
            let (mut g, mut tag, mut effects, mut shake) = (Glide::new(0.0, 0.0), Tag::new(0.0, 0.0), Effects::default(), Shake::default());
            let mut behind = Behind::default();
            let (mut now, mut at) = (0.0, (0, 0));
            for n in 0..40 {
                let dt = [0.0, 0.002, 0.007, 0.016, 0.3][any(5) as usize];
                now += dt;
                // from one side of two screens to the other and back
                at = if any(4) == 0 { at } else { (if n % 2 == 0 { -1920 } else { 0 } + any(1920) as i32, any(1080) as i32) };
                let size = if shake.step(at.0 as f64, g.speed, false, now) { (chosen * 3.1).min(4.0) } else { chosen };
                let (clicked, shape) = (any(5) == 0, any(SHAPES as u32) as usize);
                let (x, y) = (at.0 as f64, at.1 as f64);
                let input = Input {
                    x,
                    y,
                    clicked,
                    held: any(2) == 0,
                    shape,
                    scale: scale as f64,
                    calm: false,
                    exact: false,
                    size,
                    dark: any(2) == 0,
                };
                g.step(&input, &feel, dt);
                let c = scale * g.size.x as f32;
                if clicked {
                    effects.click(x, y, now);
                }
                effects.drag(g.x.x, g.y.x, now);
                effects.scroll(any(3) as i32 * 120 - 120);
                effects.step(now, dt, (g.x.x + (20.0 * c + 13.0 * scale) as f64, g.y.x + (9.0 * c) as f64));
                let vx = g.x.v / scale as f64;
                let focus = Some((0.5, 700));
                tag.step(&TagInput { x: g.x.x, y: g.y.x, vx, parts: &parts, focus, side: any(2) == 0, up: any(2) == 0, calm: false }, dt);

                let scene = |r: &fx::Rect| Scene {
                    material,
                    tint: 0x44FF44,
                    tone: g.tone.x as f32,
                    u: scale,
                    c,
                    behind: Some(&behind),
                    corner: (r.x, r.y),
                };
                let sheet = |w: f32, h: f32| Pixmap::new(w as u32, h as u32).unwrap();
                if let Some(r) = effects.bounds(scale, now) {
                    effects.draw(&mut sheet(r.w, r.h).as_mut(), &scene(&r), now);
                }
                if let Some(r) = tag.bounds(scale, c) {
                    tag.draw(&mut sheet(r.w, r.h).as_mut(), &scene(&r));
                }
                let room = (g.size.x as f32 * 4.0).ceil() / 4.0 * scale;
                let px = (SIZE * room).ceil();
                let corner = ((g.x.x as f32 - ORIGIN * room).floor(), (g.y.x as f32 - ORIGIN * room).floor());
                let look = Look { material, tint: 0, scale: c, time: now as f32, behind: Some(&behind), corner, shadow: true };
                artist.draw(&mut sheet(px, px).as_mut(), &g, (g.x.x as f32 - corner.0, g.y.x as f32 - corner.1), &look);
                // the picture of the screen is always a little late
                let (bx, by) = (g.x.x as i32 - 150, g.y.x as i32 - 150);
                behind = Behind { x: bx, y: by, w: 300, h: 300, px: vec![0x808080; 300 * 300] };
            }
        }
    }

    #[test]
    fn windows_lets_us_hear_the_mouse_and_touch() {
        let window = unsafe { Overlay::new(w!("Static"), null(), null_mut()) };
        assert!(hear_hands(window.hwnd));
    }

    /// Over Windows' own menus. Writes target/bead.png to look at.
    #[test]
    fn the_scroll_bead_fits_beside_a_cursor() {
        let mut artist = Artist::new();
        let at = POINT { x: -500, y: 300 };
        let mut sheet = Pixmap::new(200 * 6, 200).unwrap();
        sheet.fill(tiny_skia::Color::from_rgba8(90, 120, 150, 255));
        for material in 0..6 {
            let u = [1.0, 1.25, 1.5, 2.0, 1.5, 1.0][material];
            let (pic, hot, c) = sketch(&mut artist, ARROW, material, u, false, None);
            let mut effects = Effects::default();
            effects.scroll(-120);
            for n in 0..12 {
                let beside = (at.x as f64 + (20.0 * c + 13.0 * u) as f64, at.y as f64 + (9.0 * c) as f64);
                effects.step(n as f64 * 0.016, 0.016, beside);
            }
            let scene = fx::Scene { material, tint: 0x44FF44, tone: 0.0, u, c, behind: None, corner: (0.0, 0.0) };
            let (both, tip) = with_bead(pic.clone(), hot, &effects, at, scene, 0.2);
            assert!(both.width() > pic.width(), "no bead on material {material}");
            // the cursor itself stays exactly where it was, seen from its tip
            for (i, p) in pic.pixels().iter().enumerate().filter(|(_, p)| p.alpha() > 200) {
                let (x, y) = (i as u32 % pic.width() + tip.0 - hot.0, i as u32 / pic.width() + tip.1 - hot.1);
                assert_eq!(both.pixel(x, y), Some(*p), "material {material}");
            }
            sheet.draw_pixmap(material as i32 * 200 + 5, 5, both.as_ref(), &Default::default(), Default::default(), None);
        }
        sheet.save_png("target/bead.png").unwrap();
    }

    #[test]
    fn a_picture_that_fits_is_drawn_the_same_again() {
        let mut artist = Artist::new();
        for shape in 0..SHAPES {
            let (first, tip, c) = sketch(&mut artist, shape, GLASS, 3.0, false, None);
            assert!(c < 3.0, "shape {shape} has to shrink");
            assert!(sketch(&mut artist, shape, GLASS, c, false, None) == (first, tip, c), "shape {shape}");
        }
    }
}
