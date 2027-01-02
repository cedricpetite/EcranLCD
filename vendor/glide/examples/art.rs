//! Draws the app icon and the installer pictures with the same glass as the cursor itself.
//! Run `cargo run --example art` after changing the look.
#![allow(dead_code)]

#[path = "../src/fx.rs"]
mod fx;
#[path = "../src/glide.rs"]
mod glide;
#[path = "icon.rs"]
mod icon;
#[path = "../src/shape.rs"]
mod shape;
#[path = "../src/text.rs"]
mod text;

use fx::{Effects, Scene, Tag, TagInput};
use glide::{Glide, Input, Spring, feel};
use shape::*;
use std::fs::write;
use tiny_skia::*;

fn hex(c: u32) -> Color {
    rgba((c >> 16) as u8, (c >> 8) as u8, c as u8, 1.0)
}

/// Graphite and silver waves, on a 1200 by 800 field.
fn wallpaper(out: &mut PixmapMut, t: Transform) {
    let mut layer = |points: &[[f32; 6]], from: (f32, f32), stops: [u32; 2], a: (f32, f32), b: (f32, f32)| {
        let mut p = PathBuilder::new();
        p.move_to(from.0, from.1);
        for q in points {
            if q[0].is_nan() { p.line_to(q[4], q[5]) } else { p.cubic_to(q[0], q[1], q[2], q[3], q[4], q[5]) }
        }
        p.close();
        let paint = gradient(a, b, &[(0.0, hex(stops[0])), (1.0, hex(stops[1]))]);
        out.fill_path(&p.finish().unwrap(), &paint, FillRule::Winding, t, None);
    };
    let line = |x, y| [f32::NAN, 0.0, 0.0, 0.0, x, y];
    let ground = [line(1200.0, 800.0), line(0.0, 800.0)];
    let with = |a: [f32; 6], b: [f32; 6]| [a, b, ground[0], ground[1]];
    layer(&[line(1200.0, 0.0), ground[0], ground[1]], (0.0, 0.0), [0x4A5465, 0x14161B], (0.0, 0.0), (0.0, 800.0));
    layer(
        &with([260.0, 300.0, 420.0, 640.0, 700.0, 430.0], [980.0, 220.0, 1040.0, 120.0, 1200.0, 190.0]),
        (0.0, 520.0),
        [0x79869A, 0x20242C],
        (0.0, 190.0),
        (1200.0, 800.0),
    );
    layer(
        &with([280.0, 480.0, 440.0, 740.0, 740.0, 540.0], [1040.0, 340.0, 1060.0, 300.0, 1200.0, 330.0]),
        (0.0, 668.0),
        [0xEEF2F6, 0x8D9AAB],
        (0.0, 0.0),
        (1200.0, 0.0),
    );
    layer(
        &with([300.0, 600.0, 460.0, 800.0, 760.0, 630.0], [1060.0, 460.0, 1040.0, 400.0, 1200.0, 390.0]),
        (0.0, 740.0),
        [0x8B97A8, 0x2B303A],
        (0.0, 0.0),
        (1200.0, 0.0),
    );
}

fn behind(p: &Pixmap) -> Behind {
    let px = p.pixels().iter().map(|c| (c.red() as u32) << 16 | (c.green() as u32) << 8 | c.blue() as u32).collect();
    Behind { x: 0, y: 0, w: p.width() as i32, h: p.height() as i32, px }
}

fn cursor(p: &mut Pixmap, shape: usize, material: usize, at: (f32, f32), scale: f32) {
    let mut g = Glide::new(0.0, 0.0);
    g.blend = [Spring::default(); SHAPES];
    g.blend[shape].x = 1.0;
    g.tone.x = 1.0;
    let b = behind(p);
    Artist::new().draw(
        &mut p.as_mut(),
        &g,
        at,
        &Look { material, tint: 0, scale, time: 1.2, behind: Some(&b), corner: (0.0, 0.0), shadow: true },
    );
}

/// The app icon. Drawn large once, for tiny sizes and for the others, then scaled down.
fn sized(px: u32) -> Pixmap {
    static LARGE: [std::sync::OnceLock<Pixmap>; 2] = [const { std::sync::OnceLock::new() }; 2];
    let small = px <= 32;
    shrink(LARGE[small as usize].get_or_init(|| icon::draw(small, false)), px)
}

/// Averages whole blocks, which keeps thin lines that plain scaling would drop.
fn shrink(p: &Pixmap, px: u32) -> Pixmap {
    let mut out = Pixmap::new(px, px).unwrap();
    let k = p.width() as f32 / px as f32;
    for i in 0..px * px {
        let (x, y) = ((i % px) as f32 * k, (i / px) as f32 * k);
        let mut sum = [0u32; 5];
        for y in y as u32..((y + k) as u32).max(y as u32 + 1) {
            for x in x as u32..((x + k) as u32).max(x as u32 + 1) {
                let c = p.pixel(x, y).unwrap();
                for (s, v) in sum.iter_mut().zip([c.red(), c.green(), c.blue(), c.alpha(), 1]) {
                    *s += v as u32;
                }
            }
        }
        let c = |n: usize| (sum[n] / sum[4]) as u8;
        out.pixels_mut()[i as usize] = PremultipliedColorU8::from_rgba(c(0), c(1), c(2), c(3)).unwrap();
    }
    out
}

fn ico(sizes: &[u32]) -> Vec<u8> {
    let pictures: Vec<Vec<u8>> = sizes
        .iter()
        .map(|&px| {
            let p = sized(px);
            if px >= 256 {
                return p.encode_png().unwrap();
            }
            let mut b = vec![];
            b.extend([40, px, px * 2, 1 | 32 << 16, 0, 0, 0, 0, 0, 0].iter().flat_map(|v: &u32| v.to_le_bytes()));
            for i in (0..px).rev().flat_map(|y| (0..px).map(move |x| y * px + x)) {
                let c = p.pixels()[i as usize].demultiply();
                b.extend([c.blue(), c.green(), c.red(), c.alpha()]);
            }
            b.extend(vec![0; (px.div_ceil(32) * 4 * px) as usize]); // the old-style mask: alpha does the work
            b
        })
        .collect();
    let mut out = vec![0, 0, 1, 0, sizes.len() as u8, 0];
    let mut at = 6 + 16 * sizes.len() as u32;
    for (px, b) in sizes.iter().zip(&pictures) {
        out.extend([*px as u8, *px as u8, 0, 0, 1, 0, 32, 0]); // 256 is written as 0
        out.extend((b.len() as u32).to_le_bytes());
        out.extend(at.to_le_bytes());
        at += b.len() as u32;
    }
    out.extend(pictures.concat());
    out
}

fn bmp(p: &Pixmap) -> Vec<u8> {
    let (w, h) = (p.width(), p.height());
    let row = (w * 3).div_ceil(4) * 4;
    let mut b = b"BM".to_vec();
    b.extend([54 + row * h, 0, 54, 40, w, h, 1 | 24 << 16, 0, row * h, 0, 0, 0, 0].iter().flat_map(|v| v.to_le_bytes()));
    for y in (0..h).rev() {
        for x in 0..w {
            let c = p.pixel(x, y).unwrap();
            b.extend([c.blue(), c.green(), c.red()]);
        }
        b.resize(b.len() + (row - w * 3) as usize, 0);
    }
    b
}

/// See-through round corners, as on the cards in the README.
fn round(p: &mut Pixmap) {
    let (w, h) = (p.width() as f32, p.height() as f32);
    let r = w / 48.0;
    let k = r * 0.4477;
    let mut b = PathBuilder::new();
    b.move_to(r, 0.0);
    b.line_to(w - r, 0.0);
    b.cubic_to(w - k, 0.0, w, k, w, r);
    b.line_to(w, h - r);
    b.cubic_to(w, h - k, w - k, h, w - r, h);
    b.line_to(r, h);
    b.cubic_to(k, h, 0.0, h - k, 0.0, h - r);
    b.line_to(0.0, r);
    b.cubic_to(0.0, k, k, 0.0, r, 0.0);
    b.close();
    let mut mask = Mask::new(p.width(), p.height()).unwrap();
    mask.fill_path(&b.finish().unwrap(), FillRule::Winding, true, Transform::identity());
    p.apply_mask(&mask);
}

/// The moving picture for the README: `cargo run --release --example art film` writes raw frames, then
/// ffmpeg -f rawvideo -pix_fmt rgba -s 960x480 -r 30 -i target/film.rgba -vf unpremultiply=inplace=1 -loop 0 -quality 80 docs/glide.webp
fn film() {
    // seconds to get there, seconds to stay, place, shape, material
    let stops = [
        (0.55, 0.45, 300.0, 120.0, HAND, GLASS),
        (0.6, 0.6, 640.0, 250.0, ZOOM_IN, GLASS),
        (0.6, 0.5, 200.0, 290.0, ARROW, METAL),
        (0.55, 0.9, 520.0, 110.0, ARROW, METAL),
        (0.6, 0.5, 760.0, 280.0, HAND, INK),
        (0.55, 1.3, 330.0, 200.0, ARROW, INK),
        (0.6, 1.0, 700.0, 110.0, OPEN, CLAY),
        (0.6, 0.9, 450.0, 270.0, ARROW, CLAY),
        (0.7, 1.4, 130.0, 110.0, ARROW, GLASS),
    ];
    let mut back = Pixmap::new(960, 480).unwrap();
    wallpaper(&mut back.as_mut(), Transform::from_row(0.8, 0.0, 0.0, 0.8, 0.0, -150.0));
    let b = behind(&back);
    let (scale, size) = (1.6f32, 1.9f64);
    let c = scale * size as f32;
    let mut artist = Artist::new();
    let (mut g, mut tag, mut effects) = (Glide::new(130.0, 110.0), Tag::new(130.0, 110.0), Effects::default());
    g.size.x = size;
    let (mut from, mut now, mut dark, mut frames) = ((130.0, 110.0), 0.0, true, vec![]);
    // twice around, keeping the second, so that it loops
    for (lap, n) in (0..2).flat_map(|lap| (0..stops.len()).map(move |n| (lap, n))) {
        let (go, stay, x, y, shape, material) = stops[n];
        let ticks = ((go + stay) * 60.0) as usize;
        for tick in 0..ticks {
            let (t, dt) = (tick as f64 / 60.0, 1.0 / 60.0);
            now += dt;
            let u = (t / go).min(1.0);
            let u = u * u * (3.0 - 2.0 * u);
            // a hand moves in curves
            let curve = (u * std::f64::consts::PI).sin() * 34.0;
            let at = (from.0 + (x - from.0) * u, from.1 + (y - from.1) * u - curve);
            let clicked = matches!(shape, HAND | ZOOM_IN) && tick == (go * 60.0) as usize + 8;
            let held = matches!(shape, HAND | ZOOM_IN) && (0.13..0.24).contains(&(t - go));
            if let Some(v) = b.brightness(at.0 as i32, at.1 as i32, 40) {
                dark = v < 125;
            }
            let mut look = if u > 0.3 { shape } else { ARROW };
            // the open hand takes hold and pulls something along
            let pull = if shape == OPEN { ((t - go - 0.2) / 0.6).clamp(0.0, 1.0) } else { 0.0 };
            if pull > 0.0 && pull < 1.0 {
                look = GRAB;
            }
            let at = (at.0 - 60.0 * pull, at.1 + 30.0 * pull);
            let feel = feel(1, material, true, 1.0);
            g.step(
                &Input { x: at.0, y: at.1, clicked, held, shape: look, scale: scale as f64, calm: false, exact: false, size, dark },
                &feel,
                dt,
            );
            if clicked {
                effects.click(at.0, at.1, now);
            }
            if n == 3 && t > go && t < go + 0.6 && tick % 7 == 0 {
                effects.scroll(-120);
                g.scrolled(&feel);
            }
            effects.step(now, dt, (g.x.x + (20.0 * c + 13.0 * scale) as f64, g.y.x + (9.0 * c) as f64));
            let parts = match n {
                7 if t > go => vec![(None, "Copied".to_string())],
                8 if t > go => vec![(Some(true), "Muted".to_string())],
                _ => vec![],
            };
            let focus = (n == 5 && t > 0.3).then_some((0.62, 25 * 60));
            let input =
                TagInput { x: g.x.x, y: g.y.x, vx: g.x.v / scale as f64, parts: &parts, focus, side: false, up: false, calm: false };
            tag.step(&input, dt);
            if lap == 0 || tick % 2 == 1 {
                continue;
            }
            let mut p = back.clone();
            let scene = Scene { material, tint: 0, tone: g.tone.x as f32, u: scale, c, behind: Some(&b), corner: (0.0, 0.0) };
            effects.draw(&mut p.as_mut(), &scene, now);
            tag.draw(&mut p.as_mut(), &scene);
            let look = Look { material, tint: 0, scale: c, time: now as f32, behind: Some(&b), corner: (0.0, 0.0), shadow: true };
            artist.draw(&mut p.as_mut(), &g, (g.x.x as f32, g.y.x as f32), &look);
            round(&mut p);
            frames.extend_from_slice(p.data());
        }
        from = if shape == OPEN { (x - 60.0, y + 30.0) } else { (x, y) };
    }
    write("target/film.rgba", frames).unwrap();
}

fn main() {
    if std::env::args().nth(1).as_deref() == Some("film") {
        return film();
    }
    write("assets/glide.ico", ico(&[16, 20, 24, 32, 40, 48, 64, 256])).unwrap();
    sized(256).save_png("docs/icon.png").unwrap();

    // installer: tall picture for the first and last page, small one for the top of the others
    let mut side = Pixmap::new(328, 628).unwrap();
    let all = Rect::from_xywh(0.0, 0.0, 328.0, 628.0).unwrap();
    let back = gradient((0.0, 0.0), (120.0, 628.0), &[(0.0, hex(0x5A6475)), (0.35, hex(0x3D4554)), (1.0, hex(0x0C0D11))]);
    side.fill_rect(all, &back, Transform::identity(), None);
    // the same ribbon as in the app window
    let mut p = PathBuilder::new();
    p.move_to(170.0, 262.0);
    p.cubic_to(270.0, 290.0, 336.0, 380.0, 306.0, 560.0);
    p.cubic_to(300.0, 440.0, 240.0, 352.0, 136.0, 332.0);
    p.close();
    let light = |a| rgba(0xE9, 0xEE, 0xF4, a);
    let ribbon = gradient((140.0, 262.0), (270.0, 560.0), &[(0.14, light(0.0)), (0.42, light(0.65)), (1.0, light(0.0))]);
    side.fill_path(&p.finish().unwrap(), &ribbon, FillRule::Winding, Transform::identity(), None);
    let arrow = shrink(&Pixmap::load_png("ui/big-glass.png").unwrap(), 256);
    side.draw_pixmap(28, 130, arrow.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
    write("installer/side.bmp", bmp(&side)).unwrap();
    let mut top = Pixmap::new(300, 114).unwrap();
    top.fill(Color::WHITE);
    top.draw_pixmap(214, 21, sized(72).as_ref(), &PixmapPaint::default(), Transform::identity(), None);
    write("installer/top.bmp", bmp(&top)).unwrap();

    // every small size side by side, to check by eye
    let mut p = Pixmap::new(420, 90).unwrap();
    let mut x = 10;
    for px in [72, 48, 40, 32, 24, 20, 16] {
        p.draw_pixmap(x, 10, sized(px).as_ref(), &PixmapPaint::default(), Transform::identity(), None);
        x += px as i32 + 14;
    }
    p.save_png("target/icons.png").unwrap();

    // the pictures in the app window and the panel; ui/big-glass.png comes from icon.rs
    for (m, name) in [(METAL, "metal"), (INK, "ink"), (CLAY, "clay")] {
        let mut p = Pixmap::new(1024, 1024).unwrap();
        cursor(&mut p, ARROW, m, (188.0, 140.0), 19.6);
        p.save_png(format!("ui/big-{name}.png")).unwrap();
    }

    // a close look at every material, for checking by eye and for the README
    let mut p = Pixmap::new(1200, 520).unwrap();
    wallpaper(&mut p.as_mut(), Transform::from_row(1.0, 0.0, 0.0, 1.0, 0.0, -270.0));
    for (i, (shape, material)) in [(ARROW, GLASS), (HAND, GLASS), (ARROW, METAL), (ARROW, INK), (ARROW, CLAY)].into_iter().enumerate() {
        cursor(&mut p, shape, material, (60.0 + i as f32 * 230.0 + if shape == HAND { 30.0 } else { 0.0 }, 120.0), 6.0);
        cursor(&mut p, shape, material, (120.0 + i as f32 * 230.0, 400.0), 1.5);
    }
    p.save_png("docs/materials.png").unwrap();

    // every shape it can take
    let mut p = Pixmap::new(1200, 300).unwrap();
    wallpaper(&mut p.as_mut(), Transform::from_row(1.0, 0.0, 0.0, 1.0, 0.0, -330.0));
    let shapes = [ARROW, HAND, TEXT, LOADER, TICK, ZOOM_IN, ZOOM_OUT, OPEN, GRAB, MOVE, RESIZE_WE, RESIZE_NWSE, NO, CROSS, HELP, UP];
    for (i, shape) in shapes.into_iter().enumerate() {
        let down = if matches!(shape, ARROW | HAND | LOADER | TICK | HELP | UP) { -28.0 } else { 0.0 };
        cursor(&mut p, shape, GLASS, (80.0 + (i % 8) as f32 * 148.0, 85.0 + (i / 8) as f32 * 135.0 + down), 2.4);
    }
    p.save_png("docs/cursors.png").unwrap();

    // high contrast, over something light and something dark
    let mut p = Pixmap::new(1200, 260).unwrap();
    p.fill(hex(0xF4F6F9));
    p.fill_rect(Rect::from_xywh(600.0, 0.0, 600.0, 260.0).unwrap(), &solid(hex(0x14161B)), Transform::identity(), None);
    for (i, shape) in [ARROW, HAND, TEXT, ZOOM_IN].into_iter().enumerate() {
        for (side, tone) in [(0.0, 0.0), (600.0, 1.0)] {
            let mut g = Glide::new(0.0, 0.0);
            g.blend = [Spring::default(); SHAPES];
            g.blend[shape].x = 1.0;
            g.tone.x = tone;
            let down = if matches!(shape, ARROW | HAND) { -52.0 } else { 0.0 };
            let at = (side + 90.0 + i as f32 * 140.0 - if shape == ARROW { 30.0 } else { 0.0 }, 130.0 + down);
            let look = Look { material: CONTRAST, tint: 0, scale: 3.6, time: 1.2, behind: None, corner: (0.0, 0.0), shadow: true };
            Artist::new().draw(&mut p.as_mut(), &g, at, &look);
        }
    }
    p.save_png("docs/contrast.png").unwrap();

    // the dot at the real mouse position with the cursor on its way there, and the typing badge
    let mut p = Pixmap::new(1200, 300).unwrap();
    wallpaper(&mut p.as_mut(), Transform::from_row(1.0, 0.0, 0.0, 1.0, 0.0, -330.0));
    let b = behind(&p);
    let mut g = Glide::new(0.0, 0.0);
    let far = Input {
        x: 300.0,
        y: -90.0,
        clicked: false,
        held: false,
        shape: ARROW,
        scale: 1.0,
        calm: false,
        exact: false,
        size: 1.0,
        dark: true,
    };
    let smooth = feel(1, GLASS, true, 1.0);
    (0..5).for_each(|_| g.step(&far, &smooth, 0.016));
    let look = Look { material: GLASS, tint: 0, scale: 3.2, time: 1.2, behind: Some(&b), corner: (0.0, 0.0), shadow: true };
    Artist::new().draw(&mut p.as_mut(), &g, (215.0, 135.0), &look);
    fx::dot(&mut p.as_mut(), 400.0, 78.0, 13.0);
    cursor(&mut p, TEXT, GLASS, (760.0, 120.0), 3.2);
    let mut tag = Tag::new(760.0, 120.0);
    let parts = [(None, "Typing".to_string())];
    let input = TagInput { x: 760.0, y: 120.0, vx: 0.0, parts: &parts, focus: None, side: false, up: false, calm: false };
    (0..200).for_each(|_| tag.step(&input, 0.016));
    tag.draw(&mut p.as_mut(), &Scene { material: GLASS, tint: 0, tone: 1.0, u: 2.4, c: 2.4, behind: Some(&b), corner: (0.0, 0.0) });
    p.save_png("docs/dot.png").unwrap();

    // docs/panel.png is a picture of the real windows, the others are drawn above
    for name in ["cursors", "contrast", "dot", "panel"] {
        let file = format!("docs/{name}.png");
        let mut p = Pixmap::load_png(&file).unwrap();
        round(&mut p);
        p.save_png(file).unwrap();
    }
}
