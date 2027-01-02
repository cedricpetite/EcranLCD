//! The small glass panel near the clock and the app window. The cursor runs in its own small program; this one starts when one
//! of them is opened, stays ready for a few minutes so it opens at once the next time, and then leaves.
#![windows_subsystem = "windows"]

#[allow(dead_code)] // the cursor uses the rest
mod settings;
#[allow(dead_code)] // the cursor uses the rest
mod words;

use settings::{KEYS, get, is};
use std::borrow::Cow;
use std::ptr::{null, null_mut};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};
use tao::dpi::{LogicalSize, PhysicalPosition, PhysicalSize};
use tao::event::{Event, WindowEvent};
use tao::event_loop::{ControlFlow, EventLoopBuilder, EventLoopProxy, EventLoopWindowTarget};
use tao::platform::windows::{IconExtWindows, WindowBuilderExtWindows, WindowExtWindows};
use tao::window::{Icon, ResizeDirection, Window, WindowBuilder};
use windows_sys::Win32::Foundation::*;
use windows_sys::Win32::Graphics::Dwm::*;
use windows_sys::Win32::Graphics::Gdi::*;
use windows_sys::Win32::System::Registry::*;
use windows_sys::Win32::System::SystemInformation::GetTickCount64;
use windows_sys::Win32::System::Threading::*;
use windows_sys::Win32::UI::HiDpi::{GetDpiForMonitor, MDT_EFFECTIVE_DPI};
use windows_sys::Win32::UI::WindowsAndMessaging::*;
use windows_sys::core::w;
use wry::http::Response;
use wry::{NewWindowResponse, WebContext, WebView, WebViewBuilder, WebViewBuilderExtWindows};

const RELOAD: u32 = WM_APP + 2;
const FOCUS: u32 = WM_APP + 3;
const RUN: *const u16 = w!("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
/// Window size at 100% scaling: the panel plus room for its shadow and its bounce.
const ROOM: (f32, f32) = (404.0, 480.0);
/// How long it waits, hidden, before leaving.
const STAY: Duration = Duration::from_secs(30);

/// The running cursor's window, or null.
fn engine() -> HWND {
    unsafe { FindWindowW(w!("GlideCursor"), null()) }
}

fn tell(message: u32, value: usize) {
    let hwnd = engine();
    // a null window would send it to ourselves
    if !hwnd.is_null() {
        unsafe { PostMessageW(hwnd, message, value, 0) };
    }
}

fn start_engine() {
    if let Ok(exe) = std::env::current_exe() {
        _ = std::process::Command::new(exe.with_file_name("Glide.exe")).arg("--quiet").spawn();
    }
}

fn starts_with_windows() -> bool {
    unsafe { RegGetValueW(HKEY_CURRENT_USER, RUN, w!("Glide"), RRF_RT_REG_SZ, null_mut(), null_mut(), null_mut()) == 0 }
}

fn start_with_windows(on: bool) {
    unsafe {
        if !on {
            RegDeleteKeyValueW(HKEY_CURRENT_USER, RUN, w!("Glide"));
        } else if let Ok(exe) = std::env::current_exe() {
            let line = format!("\"{}\" --quiet\0", exe.with_file_name("Glide.exe").display());
            let line: Vec<u16> = line.encode_utf16().collect();
            RegSetKeyValueW(HKEY_CURRENT_USER, RUN, w!("Glide"), REG_SZ, line.as_ptr() as _, line.len() as u32 * 2);
        }
    }
}

/// What the page shows, as JSON. Every value is a number.
fn state() -> String {
    settings::load();
    let hwnd = engine();
    let end = if hwnd.is_null() { 0 } else { unsafe { GetPropW(hwnd, w!("GlideFocusEnd")) as u64 } };
    let left = end.saturating_sub(unsafe { GetTickCount64() });
    let mut out = format!("{{\"running\":{},\"startup\":{},\"left\":{left}", !hwnd.is_null() as u8, starts_with_windows() as u8);
    for (i, key) in KEYS.iter().enumerate() {
        out += &format!(",\"{}\":{}", key.0, get(i));
    }
    out + &format!(",\"dark\":{}", dark() as u8) + "}"
}

/// Commands from the page: "set name value", "focus seconds", "startup 0 or 1".
fn obey(command: &str) {
    let words: Vec<&str> = command.split(' ').collect();
    let number = |n: usize| words.get(n).and_then(|v| v.parse::<u32>().ok());
    match (words[0], number(1), number(2)) {
        ("set", _, Some(value)) => {
            let Some(key) = KEYS.iter().position(|k| Some(&k.0) == words.get(1)) else { return };
            settings::set(key, value);
            if key == settings::ON && is(settings::ON) && engine().is_null() {
                start_engine();
            }
            tell(RELOAD, 0);
        }
        ("focus", Some(seconds), _) => tell(FOCUS, seconds as usize),
        ("startup", Some(on), _) => start_with_windows(on != 0),
        _ => {}
    }
}

/// "Text size" in Windows' accessibility settings, 1 to 2.25. The pages grow with it, so their windows have to as well.
fn text_size() -> f32 {
    let (mut percent, mut len) = (100u32, 4u32);
    let into = &mut percent as *mut u32 as _;
    let at = w!("Software\\Microsoft\\Accessibility");
    unsafe { RegGetValueW(HKEY_CURRENT_USER, at, w!("TextScaleFactor"), RRF_RT_REG_DWORD, null_mut(), into, &mut len) };
    percent.clamp(100, 225) as f32 / 100.0
}

/// Puts the window in the corner by the clock, on the screen the mouse is on.
/// Returns a picture of the desktop that it is about to cover, for the glass to bend.
/// ponytail: one picture per opening. Clicking elsewhere closes the panel, so it rarely gets old.
fn place(window: &Window) -> Vec<u8> {
    unsafe {
        let mut at = POINT { x: 0, y: 0 };
        GetCursorPos(&mut at);
        let screen = MonitorFromPoint(at, MONITOR_DEFAULTTONEAREST);
        let mut info = MONITORINFO { cbSize: size_of::<MONITORINFO>() as u32, ..std::mem::zeroed() };
        GetMonitorInfoW(screen, &mut info);
        let (mut dpi, mut same) = (96, 96);
        GetDpiForMonitor(screen, MDT_EFFECTIVE_DPI, &mut dpi, &mut same);
        let area = info.rcWork;
        let scale = dpi as f32 / 96.0 * text_size();
        let fit = |v: f32, most: i32| ((v * scale) as i32).min(most).max(1);
        let (w, h) = (fit(ROOM.0, area.right - area.left), fit(ROOM.1, area.bottom - area.top));
        let (x, y) = (area.right - w, area.bottom - h);
        // twice, because moving to a screen with another scaling changes the size
        for _ in 0..2 {
            window.set_outer_position(PhysicalPosition::new(x, y));
            window.set_inner_size(PhysicalSize::new(w as u32, h as u32));
        }
        photograph(x, y, w, h)
    }
}

/// A piece of the screen as a BMP file in memory.
unsafe fn photograph(x: i32, y: i32, w: i32, h: i32) -> Vec<u8> {
    unsafe {
        let mut info: BITMAPINFO = std::mem::zeroed();
        info.bmiHeader = BITMAPINFOHEADER { biSize: 40, biWidth: w, biHeight: h, biPlanes: 1, biBitCount: 32, ..std::mem::zeroed() };
        let mut bits = null_mut();
        let bitmap = CreateDIBSection(null_mut(), &info, DIB_RGB_COLORS, &mut bits, null_mut(), 0);
        if bitmap.is_null() {
            return vec![];
        }
        let (screen, dc) = (GetDC(null_mut()), CreateCompatibleDC(null_mut()));
        let old = SelectObject(dc, bitmap);
        BitBlt(dc, 0, 0, w, h, screen, x, y, SRCCOPY);
        GdiFlush();
        let size = (w * h * 4) as usize;
        let mut file = Vec::with_capacity(54 + size);
        file.extend(b"BM");
        for v in [54 + size as u32, 0, 54, 40, w as u32, h as u32, 1 | 32 << 16, 0, size as u32, 0, 0, 0, 0] {
            file.extend(v.to_le_bytes());
        }
        file.extend(std::slice::from_raw_parts(bits as *const u8, size));
        file[54..].as_chunks_mut::<4>().0.iter_mut().for_each(|p| p[3] = 255);
        SelectObject(dc, old);
        DeleteObject(bitmap);
        DeleteDC(dc);
        ReleaseDC(null_mut(), screen);
        file
    }
}

/// The page asks for its files under these names; nothing else exists.
fn file(path: &str) -> Option<(&'static str, &'static [u8])> {
    Some(match path {
        "/" => ("text/html; charset=utf-8", include_bytes!("../ui/panel.html")),
        "/Onest.ttf" => ("font/ttf", include_bytes!("../assets/Onest.ttf")),
        "/window" => ("text/html; charset=utf-8", include_bytes!("../ui/panel.html")),
        "/icon.png" => ("image/png", include_bytes!("../ui/icon.png")),
        "/big-glass.png" => ("image/png", include_bytes!("../ui/big-glass.png")),
        "/big-metal.png" => ("image/png", include_bytes!("../ui/big-metal.png")),
        "/big-ink.png" => ("image/png", include_bytes!("../ui/big-ink.png")),
        "/big-clay.png" => ("image/png", include_bytes!("../ui/big-clay.png")),
        "/big-contrast.svg" => ("image/svg+xml", include_bytes!("../ui/big-contrast.svg")),
        _ => return None,
    })
}

/// Dark or light: what was chosen, or else what Windows uses for apps.
fn dark() -> bool {
    match get(settings::LOOK) {
        1 => false,
        2 => true,
        _ => unsafe {
            let (mut light, mut len) = (1u32, 4u32);
            let at = w!("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
            let into = &mut light as *mut u32 as _;
            RegGetValueW(HKEY_CURRENT_USER, at, w!("AppsUseLightTheme"), RRF_RT_REG_DWORD, null_mut(), into, &mut len);
            light == 0
        },
    }
}

/// The colour a window has before its page is there.
fn ground() -> (u8, u8, u8, u8) {
    if dark() { (0x22, 0x26, 0x2F, 255) } else { (0xEC, 0xEF, 0xF3, 255) }
}

type Mail = EventLoopProxy<String>;
type Picture = Arc<Mutex<Vec<u8>>>;

fn page(window: &Window, big: bool, context: &mut WebContext, mail: Mail, picture: Picture) -> wry::Result<WebView> {
    let builder = WebViewBuilder::new_with_web_context(context)
        .with_custom_protocol("glide".into(), move |_, request| {
            let path = request.uri().path();
            let (kind, body) = match file(path) {
                // the right colours from the first moment on
                Some((kind, bytes)) if kind.starts_with("text/html") && !dark() => {
                    let html = String::from_utf8_lossy(bytes).replacen("data-theme=\"dark\"", "data-theme=\"light\"", 1);
                    (kind, Cow::Owned(html.into_bytes()))
                }
                Some((kind, bytes)) => (kind, Cow::Borrowed(bytes)),
                None if path == "/words.js" => ("text/javascript; charset=utf-8", Cow::Owned(words::script().into_bytes())),
                None if path == "/behind" => ("image/bmp", Cow::Owned(picture.lock().unwrap().clone())),
                None => return Response::builder().status(404).body(Cow::Borrowed(&[][..])).unwrap_or_default(),
            };
            Response::builder().header("Content-Type", kind).header("Cache-Control", "no-store").body(body).unwrap_or_default()
        })
        .with_ipc_handler(move |request| _ = mail.send_event(request.into_body()))
        .with_additional_browser_args("--disable-background-networking --disable-component-update --disable-sync --no-first-run --proxy-server=127.0.0.1:9 --host-resolver-rules=\"MAP * ~NOTFOUND, EXCLUDE localhost\"")
        // WebView2 mape le scheme local sur http://glide.* ; aucun autre site n'est autorise.
        .with_navigation_handler(|url| url.starts_with("http://glide.") || url.starts_with("glide:"))
        .with_new_window_req_handler(|_, _| NewWindowResponse::Deny)
        .with_hotkeys_zoom(false);
    if big {
        builder.with_background_color(ground()).with_url("glide://localhost/window").build(window)
    } else {
        builder.with_transparent(true).with_url("glide://localhost/").build(window)
    }
}

/// The app window: like any other window, but its page draws the title bar.
fn big_window(target: &EventLoopWindowTarget<String>) -> Option<Window> {
    let size = LogicalSize::new(980.0, 640.0);
    let window = WindowBuilder::new()
        .with_title("Glide")
        .with_window_classname("GlideWindow")
        .with_window_icon(Icon::from_resource(1, None).ok())
        .with_decorations(false)
        .with_background_color(ground())
        .with_inner_size(size)
        .with_min_inner_size(LogicalSize::new(480.0, 500.0))
        .with_visible(false)
        .build(target)
        .ok()?;
    unsafe {
        let round = DWMWCP_ROUND;
        DwmSetWindowAttribute(window.hwnd() as HWND, DWMWA_WINDOW_CORNER_PREFERENCE as u32, &round as *const _ as _, 4);
        // in the middle of the screen the mouse is on
        let mut at = POINT { x: 0, y: 0 };
        GetCursorPos(&mut at);
        let mut info = MONITORINFO { cbSize: size_of::<MONITORINFO>() as u32, ..std::mem::zeroed() };
        GetMonitorInfoW(MonitorFromPoint(at, MONITOR_DEFAULTTONEAREST), &mut info);
        let area = info.rcWork;
        window.set_outer_position(PhysicalPosition::new(area.left + 40, area.top + 40)); // first, for its scaling
        let scale = window.scale_factor() * text_size() as f64;
        let (w, h) = ((size.width * scale) as i32, (size.height * scale) as i32);
        let (w, h) = (w.min(area.right - area.left - 24), h.min(area.bottom - area.top - 24));
        window.set_inner_size(PhysicalSize::new(w as u32, h as u32));
        window.set_outer_position(PhysicalPosition::new((area.left + area.right - w) / 2, (area.top + area.bottom - h) / 2));
    }
    Some(window)
}

fn small_window(target: &EventLoopWindowTarget<String>) -> Option<Window> {
    WindowBuilder::new()
        .with_title("Glide panel")
        .with_window_classname("GlidePanel")
        .with_decorations(false)
        .with_transparent(true)
        .with_undecorated_shadow(false)
        .with_resizable(false)
        .with_always_on_top(true)
        .with_skip_taskbar(true)
        .with_visible(false)
        .build(target)
        .ok()
}

/// What the page's title bar and edges ask for.
fn handle(window: &Window, what: &str) {
    use ResizeDirection::*;
    let side = |s| match s {
        "n" => North,
        "s" => South,
        "e" => East,
        "w" => West,
        "ne" => NorthEast,
        "nw" => NorthWest,
        "se" => SouthEast,
        _ => SouthWest,
    };
    match what {
        "min" => window.set_minimized(true),
        "max" => window.set_maximized(!window.is_maximized()),
        "close" => window.set_visible(false),
        "drag" => _ = window.drag_window(),
        _ => {
            if let Some(s) = what.strip_prefix("size ")
                && !window.is_maximized()
            {
                _ = window.drag_resize_window(side(s));
            }
        }
    }
}

fn no_webview() {
    unsafe { MessageBoxW(null_mut(), words::wide("sorry_webview").as_ptr(), w!("Glide"), MB_ICONWARNING | words::box_side()) };
}

fn main() {
    let flag = std::env::args().nth(1);
    // "--window" opens the app window, nothing opens the panel by the clock
    let first = if flag.as_deref() == Some("--window") { "window" } else { "open" };
    let doors = [("open", w!("Local\\GlidePanelOpen")), ("window", w!("Local\\GlideWindowOpen"))]
        .map(|(what, name)| (what, unsafe { CreateEventW(null(), 0, 0, name) } as usize));
    unsafe {
        let _only_one = CreateMutexW(null(), 0, w!("Local\\GlidePanel"));
        if GetLastError() == ERROR_ALREADY_EXISTS {
            AllowSetForegroundWindow(ASFW_ANY);
            doors.iter().filter(|d| d.0 == first).for_each(|d| _ = SetEvent(d.1 as HANDLE));
            return;
        }
    }
    settings::load();
    if engine().is_null() {
        start_engine();
    }

    let events = EventLoopBuilder::<String>::with_user_event().build();
    // opened again while we were waiting, hidden
    for (what, door) in doors {
        let mail = events.create_proxy();
        std::thread::spawn(move || {
            while unsafe { WaitForSingleObject(door as HANDLE, INFINITE) } == WAIT_OBJECT_0 {
                _ = mail.send_event(what.into());
            }
        });
    }
    let mail = events.create_proxy();
    _ = mail.send_event(first.into());

    let behind = Picture::default();
    let data = std::env::var_os("LOCALAPPDATA").map(|d| std::path::Path::new(&d).join("Glide").join("webview"));
    let mut context = WebContext::new(data);
    // a view must go before its window, and fields of a tuple leave from left to right
    let (mut small, mut big) = (None::<(WebView, Window)>, None::<(WebView, Window)>);

    let (mut open, mut focused, mut ready, mut count) = (false, false, false, 0);
    let (mut changed, mut looked, mut told) = (Instant::now(), Instant::now(), String::new());
    events.run(move |event, target, flow| {
        let (mut close, mut fresh) = (false, false);
        if let Event::WindowEvent { event: WindowEvent::CloseRequested, window_id, .. } = event {
            // Alt+F4 on the panel leaves the app window open. The installer asks this way too, app window first.
            close = big.is_some() && small.as_ref().is_some_and(|s| s.1.id() == window_id);
            if !close {
                *flow = ControlFlow::Exit;
                return;
            }
        }
        if let Event::UserEvent(command) = event {
            match command.as_str() {
                "window" => {
                    if big.is_none() {
                        let made = big_window(target).and_then(|w| {
                            w.set_visible(true); // the plain colour shows at once, the page follows
                            Some((page(&w, true, &mut context, mail.clone(), behind.clone()).ok()?, w))
                        });
                        if made.is_none() {
                            no_webview();
                        }
                        big = made;
                    }
                    if let Some((view, window)) = &big {
                        window.set_visible(true);
                        window.set_minimized(false);
                        window.set_focus();
                        _ = view.focus();
                    }
                    (close, fresh) = (true, true);
                }
                "win ready" => fresh = true,
                "ready" | "open" => {
                    ready |= command == "ready";
                    if small.is_none() {
                        let made = small_window(target);
                        small = made.and_then(|w| Some((page(&w, false, &mut context, mail.clone(), behind.clone()).ok()?, w)));
                        if small.is_none() {
                            no_webview();
                        }
                    }
                    // clicking the icon while the panel is open has just closed it, so leave it closed
                    if let Some((view, window)) = &small
                        && ready
                        && !open
                        && (count == 0 || changed.elapsed() > Duration::from_millis(450))
                    {
                        count += 1;
                        *behind.lock().unwrap() = place(window);
                        _ = view.evaluate_script(&format!("update({})", state()));
                        window.set_visible(true);
                        window.set_focus();
                        _ = view.focus();
                        _ = view.evaluate_script(&format!("show({count})"));
                        (open, focused, changed) = (true, false, Instant::now());
                    }
                }
                "close" => close = true,
                "win close" => {
                    *flow = ControlFlow::Exit;
                    return;
                }
                "quit" => {
                    tell(WM_CLOSE, 0);
                    *flow = ControlFlow::Exit;
                    return;
                }
                command => {
                    if let Some(what) = command.strip_prefix("win ") {
                        big.iter().for_each(|b| handle(&b.1, what));
                        changed = Instant::now();
                    } else {
                        obey(command);
                        fresh = true;
                    }
                }
            }
        }
        let big_shown = big.as_ref().is_some_and(|b| b.1.is_visible() && !b.1.is_minimized());
        // shortcuts and the tray menu change things too; pages only hear about it when something is different
        if (open || big_shown) && (fresh || looked.elapsed() > Duration::from_millis(400)) {
            looked = Instant::now();
            let now = state();
            let but_the_clock =
                now.split(',').filter(|p| !p.starts_with("\"left\":")).chain([if now.contains("\"left\":0,") { "" } else { "on" }]);
            let but_the_clock: String = but_the_clock.collect();
            if fresh || but_the_clock != told {
                told = but_the_clock;
                for (view, _) in small.iter().chain(&big) {
                    _ = view.evaluate_script(&format!("update({now})"));
                }
            }
        }
        if let Some((view, window)) = &small {
            let front = unsafe { GetForegroundWindow() } == window.hwnd() as HWND;
            focused |= open && front;
            // clicked somewhere else
            if open && (close || focused && !front) {
                (open, changed) = (false, Instant::now());
                _ = view.evaluate_script("shut()");
            } else if !open && window.is_visible() && changed.elapsed() > Duration::from_millis(230) {
                window.set_visible(false);
            }
        }
        let small_shown = small.as_ref().is_some_and(|s| s.1.is_visible());
        if big.as_ref().is_some_and(|b| b.1.is_visible()) {
            changed = changed.max(looked);
        } else if !small_shown && changed.elapsed() > STAY {
            *flow = ControlFlow::Exit;
            return;
        }
        let nap = if small_shown {
            60
        } else if big_shown {
            400
        } else {
            5000
        };
        *flow = ControlFlow::WaitUntil(Instant::now() + Duration::from_millis(nap));
    });
}
