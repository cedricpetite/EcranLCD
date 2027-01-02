//! The app icon: our glass cursor on graphite, with the curve it glides along.
//! Worked out per pixel (height, slope, bending, reflections), because the live cursor is drawn for
//! speed at small sizes and looks rough when it is blown up. Used by art.rs.
//! `cargo run --release --example icon` writes target/icon.png to look at.

use tiny_skia::{Pixmap, PremultipliedColorU8};

/// Everything below is measured on a 512 by 512 picture.
const N: usize = 1024;
const K: f32 = N as f32 / 512.0;

type V3 = [f32; 3];
fn mix(a: V3, b: V3, t: f32) -> V3 {
    [0, 1, 2].map(|i| a[i] + (b[i] - a[i]) * t)
}
fn step(a: f32, b: f32, v: f32) -> f32 {
    let t = ((v - a) / (b - a)).clamp(0.0, 1.0);
    t * t * (3.0 - 2.0 * t)
}
fn hex(c: u32) -> V3 {
    [c >> 16, c >> 8, c].map(|v| (v & 255) as f32 / 255.0)
}

/// The arrow's outline, `k` times its size with its middle at `x`, `y`.
fn arrow(x: f32, y: f32, k: f32) -> Vec<(f32, f32)> {
    let quads: [[f32; 6]; 7] = [
        [3.0, 0.0, 4.6, 0.0, 6.0, 1.3],
        [22.0, 16.2, 25.6, 20.2, 20.6, 20.7],
        [14.2, 21.2, 11.8, 21.4, 10.2, 23.2],
        [6.0, 27.8, 2.2, 31.0, 1.6, 26.0],
        [1.6, 26.0, 0.8, 14.7, 0.0, 3.4],
        [0.0, 3.4, -0.2, 0.0, 3.0, 0.0],
        [3.0, 0.0, 3.0, 0.0, 3.0, 0.0],
    ];
    let quad = |q: &[f32; 6], t: f32| {
        let l = |a: f32, b: f32, c: f32| (a * (1.0 - t) + b * t) * (1.0 - t) + (b * (1.0 - t) + c * t) * t;
        (x + (l(q[0], q[2], q[4]) - 11.6) * k, y + (l(q[1], q[3], q[5]) - 14.2) * k)
    };
    quads[..6].iter().flat_map(|q| (0..=16).map(move |i| quad(q, i as f32 / 16.0))).collect()
}

/// Distance to a line of points, and how far along it (0 to 1) the nearest place is.
fn near(line: &[(f32, f32)], x: f32, y: f32) -> (f32, f32) {
    let mut best = (f32::MAX, 0.0);
    for (i, s) in line.windows(2).enumerate() {
        let (dx, dy) = (s[1].0 - s[0].0, s[1].1 - s[0].1);
        let t = (((x - s[0].0) * dx + (y - s[0].1) * dy) / (dx * dx + dy * dy).max(1e-6)).clamp(0.0, 1.0);
        let d = (x - s[0].0 - dx * t).hypot(y - s[0].1 - dy * t);
        if d < best.0 {
            best = (d, (i as f32 + t) / (line.len() - 1) as f32);
        }
    }
    best
}

fn blur(src: &[f32], radius: f32) -> Vec<f32> {
    let r = (radius * K).max(1.0) as isize;
    let mut a = src.to_vec();
    for _ in 0..3 {
        for along in [1usize, N] {
            let mut b = vec![0.0; N * N];
            for line in 0..N {
                let start = line * if along == 1 { N } else { 1 };
                let at = |i: isize| a[start + i.clamp(0, N as isize - 1) as usize * along];
                let mut sum: f32 = (-r..=r).map(at).sum();
                for i in 0..N as isize {
                    b[start + i as usize * along] = sum / (2 * r + 1) as f32;
                    sum += at(i + r + 1) - at(i - r);
                }
            }
            a = b;
        }
    }
    a
}

/// Graphite with a soft light from the top left, and the silver curve.
fn ground(line: &[(f32, f32)], x: f32, y: f32, soft: f32) -> V3 {
    let base = mix(hex(0x3d4554), hex(0x0c0d11), step(-40.0, 520.0, y * 0.85 + x * 0.25));
    let light = (-((x - 130.0) / 250.0).powi(2) - ((y - 10.0) / 170.0).powi(2)).exp();
    let base = mix(base, hex(0x8b9ab0), light * 0.55);
    let (d, t) = near(line, x, y);
    let wide = 1.5 + 44.0 * (1.0 - t).powf(0.75);
    let inside = 1.0 - step(wide - 1.6 - soft, wide + 0.4 + soft, d);
    let across = d / wide;
    let silver = mix(hex(0xf6f9fc), hex(0x8f9cad), across * across);
    mix(base, silver, inside * (1.0 - t).powf(0.7) * step(0.0, 0.3, t) * 0.95)
}

/// What the glass reflects: a bright window above left, a faint one below right, dark in between.
fn room(n: V3) -> f32 {
    let up = -(n[0] * 0.55 + n[1] * 0.83);
    step(0.3, 0.75, up) * 0.95 + step(0.35, 0.8, -up) * 0.6
}

/// `small` is for tiny sizes. `alone` leaves out the tile and keeps just the arrow and its shadow.
pub fn draw(small: bool, alone: bool) -> Pixmap {
    // tiny icons get a bigger arrow and no fine detail, or it would all be lost
    let (x0, y0, k) = if small { (236.0, 246.0, 13.4) } else { (222.0, 226.0, 11.0) };
    let shape = arrow(x0, y0, k);
    let curve: Vec<(f32, f32)> = (0..=60)
        .map(|i| {
            let (t, u) = (i as f32 / 60.0, 1.0 - i as f32 / 60.0);
            let l = |a: f32, b: f32, c: f32, d: f32| u * u * u * a + 3.0 * u * u * t * b + 3.0 * u * t * t * c + t * t * t * d;
            (l(232.0, 356.0, 432.0, 430.0), l(262.0, 276.0, 340.0, 470.0))
        })
        .collect();
    let at = |i: usize| ((i % N) as f32 / K + 0.25, (i / N) as f32 / K + 0.25);
    let inside = |x: f32, y: f32| {
        let mut odd = false;
        for i in 0..shape.len() {
            let (a, b) = (shape[i], shape[(i + 1) % shape.len()]);
            if (a.1 > y) != (b.1 > y) && x < (b.0 - a.0) * (y - a.1) / (b.1 - a.1) + a.0 {
                odd = !odd;
            }
        }
        odd
    };
    let closed: Vec<_> = shape.iter().copied().chain([shape[0]]).collect();
    // how deep inside the arrow each pixel is; negative outside
    let depth: Vec<f32> = (0..N * N)
        .map(|i| {
            let (x, y) = at(i);
            near(&closed, x, y).0 * if inside(x, y) { 1.0 } else { -1.0 }
        })
        .collect();
    let cover: Vec<f32> = depth.iter().map(|d| (d * K + 0.5).clamp(0.0, 1.0)).collect();
    // a rounded edge that levels off into a gently domed middle
    let bevel = 3.3 * k;
    let height: Vec<f32> = depth
        .iter()
        .map(|d| {
            let t = (d / bevel).clamp(0.0, 1.0);
            (1.0 - (1.0 - t).powi(2)).sqrt() * bevel * 0.85 + d.max(0.0) * 0.1
        })
        .collect();
    let height = blur(&height, 4.5);
    let soft = blur(&cover, 11.0);
    let tight = blur(&cover, 3.5);
    let glow = blur(&cover, 20.0);

    let mut out = Pixmap::new(N as u32, N as u32).unwrap();
    for i in 0..N * N {
        let (x, y) = at(i);
        let shifted = |m: &[f32], dx: f32, dy: f32| {
            let (px, py) = ((i % N) as f32 - dx * K, (i / N) as f32 - dy * K);
            m[py.clamp(0.0, N as f32 - 1.0) as usize * N + px.clamp(0.0, N as f32 - 1.0) as usize]
        };
        let mut c = ground(&curve, x, y, 0.0);
        c = mix(c, [0.0, 0.0, 0.01], shifted(&soft, 8.0, 18.0) * 0.6);
        c = mix(c, [0.0, 0.0, 0.01], shifted(&tight, 2.0, 5.0) * 0.35);
        if cover[i] > 0.0 && i % N > 1 && i % N < N - 2 && i / N > 1 && i / N < N - 2 {
            let sx = (height[i + 1] - height[i - 1]) * K / 2.0;
            let sy = (height[i + N] - height[i - N]) * K / 2.0;
            let long = (sx * sx + sy * sy + 1.0).sqrt();
            let n = [-sx / long, -sy / long, 1.0 / long];
            // each colour bends a little differently, like in real glass
            let bent = [0, 1, 2].map(|ch| {
                let far = (60.0 + 5.0 * ch as f32) * k / 11.0;
                ground(&curve, x - n[0] * far + (x0 - x) * 0.12, y - n[1] * far + (y0 - y) * 0.12, 6.0)[ch]
            });
            let along = ((x - x0) * 0.5 + (y - y0) * 0.86) / (15.0 * k);
            // clear, but lit: brighter at the top, as in the picture that was chosen
            let milk = 0.8 - 0.56 * step(-0.8, 0.45, along) + if small { 0.2 } else { 0.0 };
            let mut g = mix(bent, hex(0xeef3f9), milk);
            let slope = 1.0 - n[2];
            // edges turn dark where they face away, then catch the light
            let away = (n[0] * 0.5 + n[1] * 0.86).max(0.0);
            g = mix(g, hex(0x1a1f29), (slope * 1.5).min(1.0) * away * 0.8);
            let shine = room(n) * (0.25 + 0.75 * step(0.08, 0.45, slope));
            g = mix(g, [1.0, 1.0, 1.0], shine.min(1.0));
            // light gathers inside, opposite the lamp
            let pool = (-((along - 0.62) / 0.2).powi(2)).exp() * step(3.0, 26.0, depth[i]);
            g = mix(g, hex(0xffffff), pool * 0.45);
            // the thin bright line around the rim
            let rim = (1.0 - step(0.6, 3.4, depth[i])) * (0.62 + 0.38 * (n[0] * 0.55 + n[1] * 0.83).abs());
            g = mix(g, [1.0, 1.0, 1.0], rim * 0.9);
            // a wet highlight near the tip
            let (hx, hy) = (x - (x0 - 6.6 * k), y - (y0 - 7.2 * k));
            let (hx, hy) = (hx * 0.96 + hy * 0.26, hy * 0.96 - hx * 0.26);
            let wet = (-(hx / (1.25 * k)).powi(2) - (hy / (3.6 * k)).powi(2)).exp();
            g = mix(g, [1.0, 1.0, 1.0], wet * 0.75);
            c = mix(c, g, cover[i]);
        } else {
            // a little light spills through the glass onto the ground
            let spill = shifted(&glow, 16.0, 30.0) * (1.0 - shifted(&soft, 4.0, 8.0));
            c = mix(c, hex(0xb9c8dc), spill * 0.10);
        }
        // the tile: a rounded square with a lit edge
        let m = if small { 0.0 } else { 14.0 };
        let half = 256.0 - m;
        let p = 4.6f32;
        let r = (((x - 256.0).abs() / half).powf(p) + ((y - 256.0).abs() / half).powf(p)).powf(1.0 / p);
        let from_edge = (1.0 - r) * half;
        let edge = (1.0 - step(1.0, 4.0, from_edge)) * (0.42 - 0.3 * y / 512.0);
        c = mix(c, [1.0, 1.0, 1.0], edge);
        let mut a = (from_edge * K + 0.5).clamp(0.0, 1.0);
        if alone {
            let shade = (shifted(&soft, 8.0, 18.0) * 0.6 + shifted(&tight, 2.0, 5.0) * 0.35).min(0.8);
            a = cover[i] + (1.0 - cover[i]) * shade;
            c = if cover[i] > 0.0 { c } else { [0.0; 3] };
        }
        let q = |v: f32| (v.clamp(0.0, 1.0) * a * 255.0 + 0.5) as u8;
        let alpha = (a * 255.0 + 0.5) as u8;
        let [r, g, b] = c.map(|v| q(v).min(alpha));
        out.pixels_mut()[i] = PremultipliedColorU8::from_rgba(r, g, b, alpha).unwrap();
    }
    out
}

#[allow(dead_code)] // art.rs has its own
fn main() {
    draw(false, false).save_png("target/icon.png").unwrap();
    draw(true, false).save_png("target/icon-small.png").unwrap();
    draw(false, true).save_png("target/big-glass.png").unwrap();
}
