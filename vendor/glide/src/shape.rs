//! The look: cursor outlines that can melt into each other, and the materials they are made of.

use crate::glide::Glide;
use tiny_skia::*;

pub const ARROW: usize = 0;
pub const HAND: usize = 1;
pub const TEXT: usize = 2;
pub const DROP: usize = 3;
pub const LOADER: usize = 4;
pub const RESIZE_WE: usize = 5;
pub const RESIZE_NS: usize = 6;
pub const RESIZE_NWSE: usize = 7;
pub const RESIZE_NESW: usize = 8;
pub const TICK: usize = 9;
/// The magnifier, with a plus or a minus on it.
pub const ZOOM_IN: usize = 10;
pub const ZOOM_OUT: usize = 11;
/// Four arrows, not allowed, crosshair, help, up arrow.
pub const MOVE: usize = 12;
pub const NO: usize = 13;
pub const CROSS: usize = 14;
pub const HELP: usize = 15;
pub const UP: usize = 16;
/// A browser's open hand, and the same hand holding something.
pub const OPEN: usize = 17;
pub const GRAB: usize = 18;
pub const HOLD: usize = 19;
pub const ALIAS: usize = 20;
pub const CELL: usize = 21;
pub const COLUMN: usize = 22;
pub const ROW: usize = 23;
/// What browsers show after a press of the wheel, until the mouse says where to scroll: all four ways, or only two.
pub const PAN: usize = 24;
pub const PAN_NS: usize = 25;
pub const PAN_WE: usize = 26;
/// Scrolling up, and after it the seven other ways, clockwise.
pub const PAN_TO: usize = 27;
pub const SHAPES: usize = 35;

pub const GLASS: usize = 0;
pub const METAL: usize = 1;
pub const INK: usize = 2;
pub const CLAY: usize = 3;
/// Clay in a colour of your own.
pub const CUSTOM: usize = 4;
/// Not a material to pick but a switch: black and white, as easy to see as it gets.
pub const CONTRAST: usize = 5;

/// Every outline has the same number of points, so blending them is just adding.
const N: usize = 90;
type Outline = [(f32, f32); N];

/// Window size and hot spot in design pixels. The hot spot is (0, 0) in every outline.
pub const SIZE: f32 = 150.0;
pub const ORIGIN: f32 = 65.0;
pub const BASE: f32 = 1.12;

const PATHS: [&str; 9] = [
    "M 3 0 Q 4.6 0 6 1.3 L 22 16.2 Q 25.6 20.2 20.6 20.7 L 14.2 21.2 Q 11.8 21.4 10.2 23.2 L 6 27.8 Q 2.2 31 1.6 26 L 0 3.4 Q -.2 0 3 0",
    "M 0 -1 Q 3 -1 3 2 L 3 11 Q 5 9.5 7 11 Q 9 10 11 12 Q 14 11.5 14 15 L 14 21 Q 14 30 5 30 Q -2 30 -5 25 L -10 17.5 Q -11 14 -7.5 14 L -3 17 L -3 2 Q -3 -1 0 -1",
    "M 0 -13 Q 1.8 -13 1.8 -11 L 1.8 11 Q 1.8 13 0 13 Q -1.8 13 -1.8 11 L -1.8 -11 Q -1.8 -13 0 -13",
    "M 4 0 Q 8.4 0 10.2 3 Q 12 5.4 12 8 Q 12 11 10 13.5 Q 7.6 16 4 16 Q .4 16 -2 13.5 Q -4 11 -4 8 Q -4 5.4 -2.2 3 Q -.4 0 4 0",
    "M 3 12.5 Q 5 10.3 7 12.3 L 9.6 15 L 17 6.6 Q 19 4.6 21 6.4 Q 22.8 8.2 21 10.2 L 11.6 20.6 Q 9.6 22.6 7.6 20.6 L 3 16 Q 1.2 14.4 3 12.5",
    "M -1 .6 Q 0 -.4 1 .6 L 6.6 6.6 Q 7.8 8.2 5.8 8.4 L 2 8.4 L 2 22 Q 2 24 0 24 Q -2 24 -2 22 L -2 8.4 L -5.8 8.4 Q -7.8 8.2 -6.6 6.6 L -1 .6",
    "M -8.2 1 L -8.2 -8 Q -8.2 -10.2 -6.1 -10.2 Q -4 -10.2 -4 -8 L -4 -3 L -3.8 -11 Q -3.8 -13.2 -1.7 -13.2 Q .4 -13.2 .4 -11 L .4 -3.4 L .6 -10.2 Q .6 -12.4 2.7 -12.4 Q 4.8 -12.4 4.8 -10.2 L 4.8 -2.8 L 5 -7.4 Q 5 -9.6 7 -9.6 Q 9 -9.6 9 -7.4 L 9 4 Q 9 13 .5 13 Q -4.5 13 -7 9 L -12.6 2.2 Q -14.2 -.2 -12.2 -1.4 Q -10.6 -2.2 -9.2 -.6 L -8.2 1",
    "M -8.2 1 L -8.2 -3 Q -8.2 -5.2 -6.1 -5.2 Q -4 -5.2 -4 -2.6 L -3.8 -4.4 Q -3.8 -6.6 -1.7 -6.6 Q .4 -6.6 .4 -3.4 L .6 -4.2 Q .6 -6.4 2.7 -6.4 Q 4.8 -6.4 4.8 -3 Q 5 -5.4 7 -5.4 Q 9 -5.4 9 -3.2 L 9 4 Q 9 12 .5 12 Q -4.5 12 -7 8.6 L -10.6 3.6 Q -11.6 1.4 -10 .8 Q -8.8 .4 -8.2 1",
    "M -.4 5 Q 2 5 2.4 7.6 Q 2.8 5.6 4.8 5.6 Q 6.8 5.6 7 8.2 Q 7.4 6.6 9.2 6.6 Q 11 6.6 11.2 9.4 Q 11.6 8.2 12.8 8.2 Q 14.6 8.2 14.6 11 L 14.4 18 Q 14 27.6 5 27.6 Q -1.6 27.6 -4.8 22.6 L -8.6 17.6 Q -9.8 15.4 -8 14.6 Q -5.8 13.8 -4 16 L -3 17 L -3 8 Q -3 5 -.4 5",
];
/// The upper quarter of the four arrows and of the crosshair.
const ARM: &str =
    "-1.9 -1.9 L -1.9 -8.2 L -4.4 -8.2 Q -6 -8.4 -4.9 -9.6 L -1 -13.6 Q 0 -14.6 1 -13.6 L 4.9 -9.6 Q 6 -8.4 4.4 -8.2 L 1.9 -8.2 L 1.9 -1.9";
const HAIR: &str = "-1.3 -1.3 L -1.3 -12 Q -1.3 -13.2 0 -13.2 Q 1.3 -13.2 1.3 -12 L 1.3 -1.3";
const FAT: &str = "-3.6 -3.6 L -3.6 -9.4 Q -3.6 -11.4 -1.6 -11.4 L 1.6 -11.4 Q 3.6 -11.4 3.6 -9.4 L 3.6 -3.6";
const SPLIT: &str = "M -15 0 L -10 -5 Q -8.2 -6.4 -8.2 -4.2 L -8.2 -1.9 L -3.4 -1.9 L -3.4 -9.6 Q -3.4 -12 -1 -12 L 1 -12 Q 3.4 -12 3.4 -9.6 L 3.4 -1.9 L 8.2 -1.9 L 8.2 -4.2 Q 8.2 -6.4 10 -5 L 15 0 L 10 5 Q 8.2 6.4 8.2 4.2 L 8.2 1.9 L 3.4 1.9 L 3.4 9.6 Q 3.4 12 1 12 L -1 12 Q -3.4 12 -3.4 9.6 L -3.4 1.9 L -8.2 1.9 L -8.2 4.2 Q -8.2 6.4 -10 5 L -15 0";
const RESIZE: &str = "M -13 0 L -7.4 -5.6 Q -5.5 -7 -5.5 -4.6 L -5.5 -2 L 5.5 -2 L 5.5 -4.6 Q 5.5 -7 7.4 -5.6 L 13 0 L 7.4 5.6 Q 5.5 7 5.5 4.6 L 5.5 2 L -5.5 2 L -5.5 4.6 Q -5.5 7 -7.4 5.6 L -13 0";

/// The small arrow beside the alias cursor.
const SHORTCUT: [(f32, f32); 5] = [(16.0, 6.5), (22.5, 0.0), (17.6, 0.0), (22.5, 0.0), (22.5, 4.9)];

/// Loader character for each material: length, how much it breathes, thickness, speed.
const FLOW: [(f32, f32, f32, f32); 6] =
    [(1.5, 3.3, 4.3, 1.0), (3.0, 0.5, 3.6, 1.25), (1.8, 3.4, 4.9, 1.1), (1.3, 1.3, 5.6, 0.7), (1.3, 1.3, 5.6, 0.7), (2.4, 1.2, 4.4, 1.0)];

/// Radius of the magnifier.
const LENS: f32 = 10.0;

/// Reads the M/L/Q paths above and returns N points evenly spaced along them.
fn outline(d: &str) -> Outline {
    let mut t = d.split_whitespace();
    let mut poly: Vec<(f32, f32)> = vec![];
    while let Some(cmd) = t.next() {
        let mut p = || {
            let mut n = || t.next().unwrap().parse::<f32>().unwrap();
            (n(), n())
        };
        if cmd == "Q" {
            let (a, b, c) = (*poly.last().unwrap(), p(), p());
            for i in 1..=12 {
                let u = i as f32 / 12.0;
                let mix = |a: f32, b: f32, c: f32| (1.0 - u) * (1.0 - u) * a + 2.0 * u * (1.0 - u) * b + u * u * c;
                poly.push((mix(a.0, b.0, c.0), mix(a.1, b.1, c.1)));
            }
        } else {
            poly.push(p());
        }
    }
    let len = |w: &[(f32, f32)]| (w[1].0 - w[0].0).hypot(w[1].1 - w[0].1);
    let total: f32 = poly.windows(2).map(len).sum();
    let (mut seg, mut before) = (0, 0.0);
    std::array::from_fn(|i| {
        let at = total * i as f32 / N as f32;
        while seg + 2 < poly.len() && before + len(&poly[seg..seg + 2]) < at {
            before += len(&poly[seg..seg + 2]);
            seg += 1;
        }
        let (a, b) = (poly[seg], poly[seg + 1]);
        let u = ((at - before) / len(&poly[seg..seg + 2]).max(1e-6)).min(1.0);
        (a.0 + (b.0 - a.0) * u, a.1 + (b.1 - a.1) * u)
    })
}

/// A quarter, repeated all the way around.
fn four(quarter: &str) -> Outline {
    let mut path = String::new();
    for turn in 0..4 {
        path += if turn == 0 { "M " } else { "L " };
        let mut t = quarter.split_whitespace();
        while let Some(word) = t.next() {
            let Ok(mut x) = word.parse::<f32>() else {
                path += &format!("{word} ");
                continue;
            };
            let mut y: f32 = t.next().unwrap().parse().unwrap();
            (0..turn).for_each(|_| (x, y) = (-y, x));
            path += &format!("{x} {y} ");
        }
    }
    let start: Vec<_> = quarter.split_whitespace().take(2).collect();
    outline(&format!("{path}L {}", start.join(" ")))
}

/// Middle of the help bubble. Its point is the hot spot.
const BUBBLE: f32 = 12.6;

/// A magnifier around the hot spot with its handle to the lower right, a plain disc, a bubble, a larger disc, a pill,
/// and a drop that points up.
fn round() -> [Outline; 6] {
    let arc = |at: (f32, f32), from: i32, to: i32, r: f32| {
        (from..=to).step_by(6).map(move |a| {
            let (s, c) = (a as f32).to_radians().sin_cos();
            format!("L {} {} ", at.0 + c * r, at.1 + s * r)
        })
    };
    let closed = |path: String| outline(&path.replacen('L', "M", 1));
    [
        closed(arc((0.0, 0.0), -90, 30, LENS).chain(arc((14.0, 14.0), -45, 135, 2.7)).chain(arc((0.0, 0.0), 60, 270, LENS)).collect()),
        closed(arc((0.0, 0.0), -90, 270, LENS).collect()),
        closed(
            arc((0.7, 0.7), -135, -135, 1.0).chain(arc((BUBBLE, BUBBLE), -78, 168, LENS)).chain(arc((0.7, 0.7), -135, -135, 1.0)).collect(),
        ),
        closed(arc((0.0, 0.0), -90, 270, 12.5).collect()),
        closed(arc((0.0, -8.5), -90, 0, 7.0).chain(arc((0.0, 8.5), 0, 180, 7.0)).chain(arc((0.0, -8.5), 180, 270, 7.0)).collect()),
        outline(&format!(
            "M 0 -15.2 Q 1.2 -15.2 1.8 -14.2 {}L -1.8 -14.2 Q -1.2 -15.2 0 -15.2",
            arc((0.0, 0.0), -30, 210, 8.6).collect::<String>()
        )),
    ]
}

fn turned(o: Outline, degrees: f32) -> Outline {
    let (s, c) = degrees.to_radians().sin_cos();
    o.map(|(x, y)| (x * c - y * s, x * s + y * c))
}

/// Turned, but still starting at the top, so that one way swings into the next without folding up.
fn swung(o: Outline, degrees: f32) -> Outline {
    let mut o = turned(o, degrees);
    o.rotate_right((degrees / 360.0 * N as f32).round() as usize);
    o
}

/// Loading: a stream with a round head that stretches out and gathers in as it circles.
fn stream(t: f32, material: usize) -> Outline {
    let (short, breath, thick, speed) = FLOW[material];
    let t = t * speed;
    let e = (1.0 - (t * 2.6).cos()) / 2.0;
    let (len, head) = (short + breath * e, t * 5.2 + e * 1.5);
    let half = N / 2;
    std::array::from_fn(|i| {
        let (k, side) = if i < half { (half - 1 - i, 1.0) } else { (i - half, -1.0) };
        let u = (k as f32 / (half - 1) as f32).powf(1.7);
        let cap = (0.4 / len).min(0.45);
        let round = if u < cap { (1.0 - (1.0 - u / cap).powi(2)).max(0.0).sqrt() } else { 1.0 };
        let h = (thick * (1.0 - u).sqrt() * (1.0 - 0.35 * u) + 0.5) * round;
        let (a, r) = (head - len * u, 11.0 + side * h);
        (10.0 + a.cos() * r, 13.0 + a.sin() * r)
    })
}

pub fn rgba(r: u8, g: u8, b: u8, a: f32) -> Color {
    Color::from_rgba8(r, g, b, (a.clamp(0.0, 1.0) * 255.0) as u8)
}

pub fn mix(a: Color, b: Color, t: f32) -> Color {
    let t = t.clamp(0.0, 1.0);
    let m = |a: f32, b: f32| a + (b - a) * t;
    Color::from_rgba(m(a.red(), b.red()), m(a.green(), b.green()), m(a.blue(), b.blue()), m(a.alpha(), b.alpha())).unwrap_or(a)
}

/// The shades that clay of any one colour needs. ui/panel.html mixes the same ones for its picture.
pub struct Shades {
    pub light: Color,
    pub body: Color,
    pub shade: Color,
    /// The outline and the signs: dark, or light on a colour too dark for that.
    pub line: Color,
    pub deep: bool,
}

pub fn shades(tint: u32) -> Shades {
    let body = rgba((tint >> 16) as u8, (tint >> 8) as u8, tint as u8, 1.0);
    let (black, white) = (rgba(0, 0, 0, 1.0), rgba(255, 255, 255, 1.0));
    let [r, g, b] = [16, 8, 0].map(|shift| (tint >> shift) & 255);
    let deep = r * 299 + g * 587 + b * 114 < 71_400; // 0.28 of full brightness, the same in ui/panel.html
    let line = if deep { mix(body, white, 0.65) } else { mix(body, black, 0.55) };
    Shades { light: mix(body, white, 0.65), body, shade: mix(body, black, 0.2), line, deep }
}

pub fn gradient(from: (f32, f32), to: (f32, f32), stops: &[(f32, Color)]) -> Paint<'static> {
    let stops: Vec<_> = stops.iter().map(|s| GradientStop::new(s.0, s.1)).collect();
    let shader = LinearGradient::new(from.into(), to.into(), stops, SpreadMode::Pad, Transform::identity());
    Paint { shader: shader.unwrap_or(Shader::SolidColor(Color::TRANSPARENT)), ..Paint::default() }
}

/// White light that fades out from `at`.
fn glow(at: (f32, f32), r: f32, a: f32) -> Paint<'static> {
    let stops = vec![GradientStop::new(0.0, rgba(255, 255, 255, a)), GradientStop::new(1.0, rgba(255, 255, 255, 0.0))];
    let shader = RadialGradient::new(at.into(), 0.0, at.into(), r.max(0.1), stops, SpreadMode::Pad, Transform::identity());
    Paint { shader: shader.unwrap_or(Shader::SolidColor(Color::TRANSPARENT)), ..Paint::default() }
}

pub fn solid(c: Color) -> Paint<'static> {
    Paint { shader: Shader::SolidColor(c), ..Paint::default() }
}

/// What is on the screen behind the cursor, as 0xRRGGBB pixels.
#[derive(Default)]
pub struct Behind {
    pub x: i32,
    pub y: i32,
    pub w: i32,
    pub h: i32,
    pub px: Vec<u32>,
}

impl Behind {
    /// Red (16), green (8) or blue (0) at a point on the screen, blended between pixels. None outside what was read.
    fn at(&self, x: f32, y: f32, color: u32) -> Option<f32> {
        let (x, y) = (x - self.x as f32 - 0.5, y - self.y as f32 - 0.5);
        if x < 0.0 || y < 0.0 || x >= (self.w - 1) as f32 || y >= (self.h - 1) as f32 {
            return None;
        }
        let (i, j) = (x as usize, y as usize);
        let (u, v) = (x - i as f32, y - j as f32);
        let p = |i: usize, j: usize| (self.px[j * self.w as usize + i] >> color & 255) as f32;
        Some((p(i, j) * (1.0 - u) + p(i + 1, j) * u) * (1.0 - v) + (p(i, j + 1) * (1.0 - u) + p(i + 1, j + 1) * u) * v)
    }
}

impl Behind {
    /// Average brightness (0 to 255) of a square of the screen.
    pub fn brightness(&self, x: i32, y: i32, side: i32) -> Option<u32> {
        let (mut sum, mut n) = (0, 0);
        for y in y.max(self.y)..(y + side).min(self.y + self.h) {
            for x in x.max(self.x)..(x + side).min(self.x + self.w) {
                let p = self.px[((y - self.y) * self.w + x - self.x) as usize];
                sum += ((p >> 16 & 255) * 77 + (p >> 8 & 255) * 150 + (p & 255) * 29) >> 8;
                n += 1;
            }
        }
        (n > 0).then(|| sum / n)
    }

    /// Brightness around a cursor at `x`, `y` that is in the picture itself, and a little late there. It can cover only
    /// one of the three places at a time, so the middle one of them is right. `c` is pixels per design pixel.
    pub fn beside(&self, x: f32, y: f32, c: f32) -> Option<u32> {
        let at = |(dx, dy): (f32, f32)| self.brightness((x + dx * c) as i32, (y + dy * c) as i32, (SPOT * c) as i32 + 1);
        let mut found = Vec::from_iter(BESIDE.into_iter().filter_map(at));
        found.sort();
        found.get(found.len() / 2).copied()
    }
}

/// Above left, above right and below left of the tip, in design pixels. Below right is where badges are.
const BESIDE: [(f32, f32); 3] = [(-26.0, -26.0), (28.0, -26.0), (-26.0, 32.0)];
const SPOT: f32 = 14.0;
/// All of them together, from the tip: left, top, right, bottom.
pub const AROUND: [f32; 4] = [-26.0, -26.0, 42.0, 46.0];

/// How wide the bending edge of the glass is, and how far it throws the picture, in design pixels.
const BEVEL: f32 = 7.5;
const THROW: f32 = 15.0;

/// For a point inside the outline: the direction to the nearest edge, scaled by how strongly it bends. Just
/// outside, the nearest edge lies the other way, so there it is turned around and runs on smoothly.
fn bend(p: (f32, f32), edge: &[(f32, f32)], bevel: f32) -> (f32, f32) {
    let (mut best, mut to, mut inside) = (f32::MAX, (0.0, 0.0), false);
    let mut a = edge[edge.len() - 1];
    for &b in edge {
        let (ex, ey) = (b.0 - a.0, b.1 - a.1);
        let u = (((p.0 - a.0) * ex + (p.1 - a.1) * ey) / (ex * ex + ey * ey).max(1e-6)).clamp(0.0, 1.0);
        let d = (a.0 + ex * u - p.0, a.1 + ey * u - p.1);
        let q = d.0 * d.0 + d.1 * d.1;
        if q < best {
            (best, to) = (q, d);
        }
        // a line to the right crosses the outline an odd number of times
        inside ^= (a.1 > p.1) != (b.1 > p.1) && p.0 < a.0 + (p.1 - a.1) / ey * ex;
        a = b;
    }
    let d = best.sqrt();
    let k = (1.0 - (d / bevel).min(1.0)).powi(2) / d.max(0.35) * if inside { 1.0 } else { -1.0 };
    (to.0 * k, to.1 * k)
}

/// Real glass: every pixel shows what is behind it, pulled inward near the edge. Red, green and blue
/// bend by slightly different amounts, which gives the faint colour split of thick glass.
pub fn glass(out: &mut PixmapMut, edge: &[(f32, f32)], inside: &Mask, behind: &Behind, corner: (f32, f32), scale: f32) -> bool {
    surface(out, edge, inside, BEVEL * scale, scale, |x, y, bx, by| {
        // near the edge one pixel shows several of the screen. Looking at just one of them makes text flicker
        // under a slow cursor, so take the average along the way the glass bends
        let steep = bx.hypot(by).max(1e-6);
        let wide = 3.0 * THROW / BEVEL * steep.sqrt();
        let taps = if wide > 0.5 { 4 } else { 1 };
        let one = |split: f32, color: u32| {
            let mut sum = 0.0;
            for n in 0..taps {
                let along = ((n as f32 + 0.5) / taps as f32 - 0.5) * wide / steep - THROW * scale * split;
                sum += behind.at(corner.0 + x + bx * along, corner.1 + y + by * along, color)?;
            }
            Some(sum / taps as f32)
        };
        // a touch brighter than the background, the way thick glass gathers light
        let lit = |c: f32| c * 1.05 + 5.0;
        Some([lit(one(0.9, 16)?), lit(one(1.0, 8)?), lit(one(1.1, 0)?)])
    })
}

/// Polished metal: a rounded edge that mirrors a bright sky above and a dark floor below, around a
/// soft silver middle. `turn` slides the reflection as the cursor travels.
fn chrome(out: &mut PixmapMut, edge: &[(f32, f32)], inside: &Mask, middle: (f32, f32), size: f32, turn: f32, scale: f32) {
    const MIRROR: [(f32, [f32; 3]); 8] = [
        (-1.0, [150.0, 160.0, 172.0]), // light thrown back up by the floor
        (-0.72, [70.0, 78.0, 90.0]),
        (-0.36, [128.0, 138.0, 150.0]),
        (-0.12, [190.0, 198.0, 207.0]),
        (0.06, [226.0, 231.0, 236.0]),
        (0.26, [246.0, 249.0, 251.0]),
        (0.5, [205.0, 213.0, 221.0]),
        (0.8, [255.0, 255.0, 255.0]),
    ];
    surface(out, edge, inside, 9.0 * scale, scale, |x, y, bx, by| {
        let slope = -(bx * 0.55 + by * 0.83);
        let across = ((x - middle.0) * 0.6 - (y - middle.1) * 0.8) / size;
        let v = (slope * 1.05 + 0.08 + (across * 2.2 + turn).sin() * 0.2).clamp(-1.0, 0.799);
        let n = MIRROR.iter().position(|m| m.0 > v).unwrap_or(1).max(1);
        let ((a, from), (b, to)) = (MIRROR[n - 1], MIRROR[n]);
        let u = (v - a) / (b - a);
        let u = u * u * (3.0 - 2.0 * u);
        Some(std::array::from_fn(|i| from[i] + (to[i] - from[i]) * u))
    });
}

/// Colours every pixel inside the outline, given its place and which way (and how steeply) the
/// surface slopes there. `bevel` is how wide the sloping edge is. Pixels without a colour are left alone; false
/// when none had one.
fn surface(
    out: &mut PixmapMut,
    edge: &[(f32, f32)],
    inside: &Mask,
    bevel: f32,
    scale: f32,
    color: impl Fn(f32, f32, f32, f32) -> Option<[f32; 3]>,
) -> bool {
    let (mut x0, mut y0, mut x1, mut y1) = (f32::MAX, f32::MAX, f32::MIN, f32::MIN);
    for p in edge {
        (x0, y0, x1, y1) = (x0.min(p.0), y0.min(p.1), x1.max(p.0), y1.max(p.1));
    }
    let (w, h) = (out.width() as usize, out.height() as usize);
    // the grid below starts exactly at the outline: on whole pixels it would jump about under a slow cursor
    let (left, top) = (x0.max(0.0), y0.max(0.0));
    let (x0, y0) = (left as usize, top as usize);
    let (x1, y1) = ((x1.ceil() as usize).min(w - 1), (y1.ceil() as usize).min(h - 1));
    // big cursors work the bending out on a coarser grid and blend between, to stay fast
    let q = (scale / 1.4).ceil().max(1.0) as usize;
    let (gw, gh) = ((x1 - x0) / q + 2, (y1 - y0) / q + 2);
    let mask = inside.data();
    let mut grid: Vec<(f32, f32)> =
        (0..gw * gh).map(|n| bend((left + (n % gw * q) as f32, top + (n / gw * q) as f32), edge, bevel)).collect();
    // narrow parts slope both ways at once, and the middle must not flip from one pixel to the next
    for _ in 0..4 {
        let old = grid.clone();
        for y in 1..gh - 1 {
            for x in 1..gw - 1 {
                let i = y * gw + x;
                let sum = [i, i, i - 1, i + 1, i - gw, i + gw].iter().fold((0.0, 0.0), |s, &j| (s.0 + old[j].0, s.1 + old[j].1));
                grid[i] = (sum.0 / 6.0, sum.1 / 6.0);
            }
        }
    }
    let px = out.pixels_mut();
    let mut found = false;
    for y in y0..=y1 {
        for x in x0..=x1 {
            let cover = mask[y * w + x];
            if cover == 0 {
                continue;
            }
            let (u, v) = (((x as f32 + 0.5 - left) / q as f32).max(0.0), ((y as f32 + 0.5 - top) / q as f32).max(0.0));
            let (gx, gy) = (u as usize, v as usize);
            let (u, v) = (u.fract(), v.fract());
            let (a, b) = (grid[gy * gw + gx], grid[gy * gw + gx + 1]);
            let (c, d) = (grid[(gy + 1) * gw + gx], grid[(gy + 1) * gw + gx + 1]);
            let l = |a: f32, b: f32, c: f32, d: f32| (a * (1.0 - u) + b * u) * (1.0 - v) + (c * (1.0 - u) + d * u) * v;
            let (bx, by) = (l(a.0, b.0, c.0, d.0), l(a.1, b.1, c.1, d.1));
            let Some(new) = color(x as f32 + 0.5, y as f32 + 0.5, bx, by) else { continue };
            found = true;
            let k = cover as f32 / 255.0;
            let [r, g, b] = new.map(|c| (c.clamp(0.0, 255.0) * k) as u8);
            let under = px[y * w + x];
            let over = |new: u8, old: u8| new.saturating_add((old as f32 * (1.0 - k)) as u8);
            let alpha = over(cover, under.alpha());
            let (r, g, b) = (over(r, under.red()), over(g, under.green()), over(b, under.blue()));
            if let Some(p) = PremultipliedColorU8::from_rgba(r.min(alpha), g.min(alpha), b.min(alpha), alpha) {
                px[y * w + x] = p;
            }
        }
    }
    found
}

pub struct Artist {
    shapes: [Outline; SHAPES],
}

pub struct Look<'a> {
    pub material: usize,
    /// The colour of the custom material, as 0xRRGGBB.
    pub tint: u32,
    /// Pixels per design pixel, including the chosen cursor size.
    pub scale: f32,
    /// Seconds, drives the loader.
    pub time: f32,
    pub behind: Option<&'a Behind>,
    /// Where the canvas's top left corner is on the screen.
    pub corner: (f32, f32),
    /// Off where Windows adds a shadow of its own.
    pub shadow: bool,
}

impl Artist {
    pub fn new() -> Self {
        let r = outline(RESIZE);
        let split = outline(SPLIT);
        let p = PATHS.map(outline);
        let [lens, disc, bubble, pan, pill, drop] = round();
        Artist {
            shapes: [
                p[0],
                p[1],
                p[2],
                p[3],
                stream(0.0, 0),
                r,
                turned(r, 90.0),
                turned(r, 45.0),
                turned(r, -45.0),
                p[4],
                lens,
                lens,
                four(ARM),
                disc,
                four(HAIR),
                bubble,
                p[5],
                p[6],
                p[7],
                p[8],
                p[0],
                four(FAT),
                split,
                turned(split, 90.0),
                pan,
                pill,
                swung(pill, 90.0),
                drop,
                swung(drop, 45.0),
                swung(drop, 90.0),
                swung(drop, 135.0),
                swung(drop, 180.0),
                swung(drop, 225.0),
                swung(drop, 270.0),
                swung(drop, 315.0),
            ],
        }
    }

    /// Where a point of the design lands, with the cursor's size, lean and stretch.
    fn place(g: &Glide, at: (f32, f32), scale: f32) -> impl Fn((f32, f32)) -> (f32, f32) {
        let k = BASE * scale * g.press.x as f32;
        let (sin, cos) = (g.lean.x as f32).to_radians().sin_cos();
        let e = [0, 1].map(|n| (g.stretch[n].x as f32).clamp(-0.42, 0.42));
        move |(x, y)| {
            let (u, v) = ((x * cos - y * sin) * k, (x * sin + y * cos) * k);
            ((1.0 + e[0]) * u + e[1] * v + at.0, e[1] * u + (1.0 - e[0]) * v + at.1)
        }
    }

    fn edge(&self, g: &Glide, at: (f32, f32), scale: f32) -> Outline {
        let place = Self::place(g, at, scale);
        std::array::from_fn(|i| {
            let (mut x, mut y) = (0.0, 0.0);
            for (n, b) in g.blend.iter().enumerate() {
                let s = &self.shapes[if n == ALIAS { ARROW } else { n }];
                x += s[i].0 * b.x as f32;
                y += s[i].1 * b.x as f32;
            }
            place((x, y))
        })
    }

    /// The ring and the plus or minus on the magnifier, where the plus folds into a minus. Also the bar across
    /// "not allowed", the question mark on "help", and the dot and small arrows for scrolling with the wheel held.
    fn sign(out: &mut PixmapMut, g: &Glide, at: (f32, f32), look: &Look) {
        let [plus, minus, no, help, alias, column, row] =
            [ZOOM_IN, ZOOM_OUT, NO, HELP, ALIAS, COLUMN, ROW].map(|s| (g.blend[s].x as f32).clamp(0.0, 1.0));
        let zoom = (plus + minus).min(1.0);
        let pan: [f32; SHAPES - PAN] = std::array::from_fn(|n| (g.blend[PAN + n].x as f32).clamp(0.0, 1.0));
        let dot = pan.iter().sum::<f32>().min(1.0);
        if [zoom, no, help, alias, column, row, dot].iter().all(|b| *b < 0.02) {
            return;
        }
        let place = Self::place(g, at, look.scale);
        let t = g.tone.x as f32;
        let color = match look.material {
            METAL => rgba(40, 48, 60, 1.0),
            INK => mix(rgba(255, 240, 236, 1.0), rgba(53, 9, 31, 1.0), t),
            CLAY => rgba(140, 46, 42, 1.0),
            CUSTOM => shades(look.tint).line,
            CONTRAST => mix(rgba(255, 255, 255, 1.0), rgba(0, 0, 0, 1.0), t),
            _ => mix(rgba(22, 22, 26, 1.0), rgba(255, 255, 255, 1.0), t),
        };
        let halo = match look.material {
            METAL => rgba(244, 247, 250, 1.0),
            INK => mix(rgba(74, 20, 46, 1.0), rgba(255, 255, 255, 1.0), t),
            CLAY => rgba(255, 226, 207, 1.0),
            CUSTOM => {
                let s = shades(look.tint);
                if s.deep { s.shade } else { s.light }
            }
            CONTRAST => mix(rgba(0, 0, 0, 1.0), rgba(255, 255, 255, 1.0), t),
            _ => mix(rgba(255, 255, 255, 0.9), rgba(22, 22, 26, 0.8), t),
        };
        let mut draw = |points: &[(f32, f32)], width: f32, alpha: f32, color: Color| {
            if alpha < 0.02 {
                return;
            }
            let mut pb = PathBuilder::new();
            for (i, &p) in points.iter().enumerate() {
                let (x, y) = place(p);
                if i == 0 { pb.move_to(x, y) } else { pb.line_to(x, y) }
            }
            let mut color = color;
            color.apply_opacity(alpha.min(1.0));
            let stroke = Stroke { width: width * look.scale, line_cap: LineCap::Round, line_join: LineJoin::Round, ..Stroke::default() };
            if let Some(path) = pb.finish() {
                out.stroke_path(&path, &solid(color), &stroke, Transform::identity(), None);
            }
        };
        draw(&SHORTCUT, 5.0, alias, halo);
        let mut line = |points: &[(f32, f32)], width: f32, alpha: f32| draw(points, width, alpha, color);
        line(&SHORTCUT, 2.0, alias);
        line(&[(0.0, -8.0), (0.0, 8.0)], 1.5, column);
        line(&[(-8.0, 0.0), (8.0, 0.0)], 1.5, row);
        let ring: Vec<_> = (0..=48).map(|i| (i as f32 / 48.0 * std::f32::consts::TAU).sin_cos()).map(|(s, c)| (c * 7.6, s * 7.6)).collect();
        line(&ring, 0.8, 0.4 * zoom);
        let long = 3.9 * zoom;
        line(&[(-long, 0.0), (long, 0.0)], 2.1, zoom);
        let tall = long * plus / (plus + minus).max(0.01);
        if tall > 0.1 {
            line(&[(0.0, -tall), (0.0, tall)], 2.1, zoom);
        }
        let ring: Vec<_> = ring.iter().map(|p| (p.0 * 0.78, p.1 * 0.78)).collect();
        line(&ring, 2.1, no);
        line(&[(-4.0 * no, -4.0 * no), (4.0 * no, 4.0 * no)], 2.1, no);
        let (x, y) = (BUBBLE, BUBBLE - 2.2);
        let hook = (-5..=8).map(|i| (i as f32 * 0.33).sin_cos()).map(|(s, c)| (x + s * 3.0, y - c * 3.0));
        line(&hook.chain([(x, y + 3.4), (x, y + 4.0)]).collect::<Vec<_>>(), 1.9, help);
        line(&[(x, y + 7.2), (x, y + 7.3)], 2.2, help);
        line(&[(0.0, 0.0), (0.0, 0.1)], 4.2, dot);
        for way in 0..8 {
            let (s, c) = (way as f32 * 45.0).to_radians().sin_cos();
            let mut arrow = |far: f32, alpha: f32| {
                line(&[(-2.7, 2.7 - far), (0.0, -far), (2.7, 2.7 - far)].map(|(x, y)| (x * c - y * s, x * s + y * c)), 1.9, alpha);
            };
            arrow(9.0, pan[PAN_TO - PAN + way]);
            if way % 2 == 0 {
                arrow(8.6, pan[0]);
                arrow(10.8, pan[if way % 4 == 0 { PAN_NS } else { PAN_WE } - PAN]);
            }
        }
    }

    /// How far a drawing gets from the hot spot in whole pixels: left, top, right, bottom.
    pub fn reach(&mut self, g: &Glide, look: &Look) -> [i32; 4] {
        self.flow(g, look);
        let edge = self.edge(g, (0.0, 0.0), look.scale);
        // the only sign that lies beside the outline
        let sign = SHORTCUT.map(Self::place(g, (0.0, 0.0), look.scale));
        let sign = sign.iter().filter(|_| g.blend[ALIAS].x > 0.0);
        let far = edge.iter().chain(sign).fold([0.0f32; 4], |b, p| [b[0].min(p.0), b[1].min(p.1), b[2].max(p.0), b[3].max(p.1)]);
        // the lines around the outline, and below it the shadow
        let (line, drop) = (3.4 * look.scale + 2.0, if look.shadow { 4.6 * look.scale + 2.0 } else { 0.0 });
        [(far[0] - line).floor(), (far[1] - line).floor(), (far[2] + line.max(drop)).ceil(), (far[3] + line.max(drop)).ceil()]
            .map(|v| v as i32)
    }

    fn flow(&mut self, g: &Glide, look: &Look) {
        if g.blend[LOADER].x > 0.001 {
            self.shapes[LOADER] = stream(look.time, look.material);
        }
    }

    /// Draws the cursor with its hot spot at `at`, in pixels of `out`.
    pub fn draw(&mut self, out: &mut PixmapMut, g: &Glide, at: (f32, f32), look: &Look) {
        let scale = look.scale;
        self.flow(g, look);
        let edge = self.edge(g, at, scale);
        let mut pb = PathBuilder::new();
        pb.move_to(edge[0].0, edge[0].1);
        edge[1..].iter().for_each(|p| pb.line_to(p.0, p.1));
        pb.close();
        let Some(path) = pb.finish() else { return };
        let id = Transform::identity();
        let stroke = |w: f32| Stroke { width: w * scale, line_join: LineJoin::Round, ..Stroke::default() };

        let Some(mut inside) = Mask::new(out.width(), out.height()) else { return };
        inside.fill_path(&path, FillRule::Winding, true, id);
        if look.shadow {
            // the shadow stays outside, or it would show through and turn the glass grey
            let mut outside = inside.clone();
            outside.invert();
            for (d, a) in [(1.5, 0.12), (3.0, 0.09), (4.5, 0.05)] {
                let t = Transform::from_translate(d * 0.5 * scale, d * scale);
                out.fill_path(&path, &solid(rgba(0, 0, 0, a)), FillRule::Winding, t, Some(&outside));
            }
        }

        let b = path.bounds();
        let (tl, br) = ((b.left(), b.top()), (b.right(), b.bottom()));
        let (cx, cy) = ((tl.0 + br.0) / 2.0, (tl.1 + br.1) / 2.0);
        let t = g.tone.x as f32;
        // light slides across the surface against the movement
        let (vx, vy) = ((g.x.v / 130.0) as f32 / scale, (g.y.v / 130.0) as f32 / scale);
        let shine =
            |r: f32, a: f32| glow((at.0 + (6.0 - vx.clamp(-9.0, 9.0)) * scale, tl.1 + (7.0 - vy.clamp(-9.0, 9.0)) * scale), r * scale, a);

        match look.material {
            METAL => {
                let size = (br.0 - tl.0).max(br.1 - tl.1).max(1.0);
                let turn = (g.x.x * 0.006 + g.y.x * 0.004) as f32 / (scale / BASE).max(1.0) + (vx - vy) * 0.03;
                chrome(out, &edge, &inside, (cx, cy), size, turn, scale);
                out.fill_path(&path, &shine(7.0, 0.55), FillRule::Winding, id, None);
                out.stroke_path(&path, &solid(rgba(48, 56, 68, 0.9)), &stroke(0.7), id, None);
            }
            INK => {
                let body = [
                    (0.0, mix(rgba(74, 20, 46, 1.0), rgba(255, 255, 255, 1.0), t)),
                    (1.0, mix(rgba(30, 4, 17, 1.0), rgba(255, 230, 223, 1.0), t)),
                ];
                out.fill_path(&path, &gradient(tl, br, &body), FillRule::Winding, id, None);
                out.fill_path(&path, &shine(9.0, 0.25), FillRule::Winding, id, None);
                let line = mix(rgba(255, 255, 255, 0.85), rgba(53, 9, 31, 0.8), t);
                out.stroke_path(&path, &solid(line), &stroke(1.0), id, None);
            }
            CLAY | CUSTOM => {
                let c = |r, g, b| rgba(r, g, b, 1.0);
                let ([light, middle, dark], dent, line) = if look.material == CUSTOM {
                    let s = shades(look.tint);
                    ([s.light, s.body, s.shade], mix(s.body, c(0, 0, 0), 0.5), s.line)
                } else {
                    ([c(255, 226, 207), c(247, 166, 140), c(212, 104, 95)], c(150, 50, 45), c(168, 69, 63))
                };
                let mut dent = dent;
                dent.set_alpha(0.12);
                let body = [(0.0, light), (0.5, middle), (1.0, dark)];
                out.fill_path(&path, &gradient(tl, br, &body), FillRule::Winding, id, None);
                out.stroke_path(&path, &solid(dent), &stroke(6.0), id, Some(&inside));
                out.fill_path(&path, &shine(10.0, 0.4), FillRule::Winding, id, None);
                out.stroke_path(&path, &solid(line), &stroke(1.0), id, None);
            }
            CONTRAST => {
                let (black, white) = (rgba(0, 0, 0, 1.0), rgba(255, 255, 255, 1.0));
                let (body, edge) = (mix(black, white, t), mix(white, black, t));
                // around the outline and not in it, or the text cursor would be nothing but edge
                out.stroke_path(&path, &solid(body), &stroke(6.4), id, None);
                out.stroke_path(&path, &solid(edge), &stroke(4.6), id, None);
                out.fill_path(&path, &solid(body), FillRule::Winding, id, None);
            }
            _ => {
                let bent = look.behind.is_some_and(|b| glass(out, &edge, &inside, b, look.corner, scale));
                // Clear glass has no colour of its own: a breath of white, shade near the edge, light on the rim.
                // Bent glass shows its shape by itself and needs much less of it.
                let k = if bent { 0.4 } else { 1.0 };
                let white = |a: f32| rgba(255, 255, 255, a * k);
                let body = gradient(tl, br, &[(0.0, white(0.46)), (0.5, white(0.16)), (1.0, white(0.34))]);
                out.fill_path(&path, &body, FillRule::Winding, id, None);
                for w in [9.0, 7.0, 5.0, 3.0] {
                    let shade = solid(rgba(0, 0, 0, 0.035));
                    out.stroke_path(&path, &shade, &stroke(w), id, Some(&inside));
                }
                let turn = 0.86 + ((g.x.v - g.y.v) as f32 / 2600.0 / scale).clamp(-0.9, 0.9);
                let r = (br.0 - tl.0).max(br.1 - tl.1) / 2.0 + 1.0;
                let (dx, dy) = (turn.cos() * r, turn.sin() * r);
                // light gathers on the far side, opposite the highlight
                let far = glow((cx + dx * 0.45, cy + dy * 0.45), 9.0 * scale, 0.32);
                out.fill_path(&path, &far, FillRule::Winding, id, None);
                out.fill_path(&path, &shine(6.0, 0.5), FillRule::Winding, id, None);
                let w = |a| rgba(255, 255, 255, a);
                let rim = [(0.0, w(1.0)), (0.35, w(0.45)), (0.62, w(0.25)), (1.0, w(0.95))];
                let rim = gradient((cx - dx, cy - dy), (cx + dx, cy + dy), &rim);
                out.stroke_path(&path, &rim, &stroke(2.8), id, Some(&inside));
                let line = mix(rgba(22, 22, 26, 0.72), rgba(0, 0, 0, 0.45), t);
                out.stroke_path(&path, &solid(line), &stroke(0.9), id, None);
            }
        }
        Self::sign(out, g, at, look);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::glide::Spring;

    fn look(material: usize, scale: f32) -> Look<'static> {
        Look { material, tint: 0x44FF44, scale, time: 1.2, behind: None, corner: (0.0, 0.0), shadow: true }
    }

    /// Clicks land where the tip is, so the tip must not drift as the cursor grows.
    #[test]
    fn the_tip_stays_put_at_every_size() {
        let mut artist = Artist::new();
        for size in [0.5, 1.0, 1.5, 2.0, 3.0f32] {
            let px = (SIZE * size) as u32;
            let mut p = Pixmap::new(px, px).unwrap();
            let o = ORIGIN * size;
            artist.draw(&mut p.as_mut(), &Glide::new(0.0, 0.0), (o, o), &look(INK, size));
            let solid = |i: u32| p.pixel(i % px, i / px).unwrap().alpha() > 128;
            let tip = (0..px * px).filter(|&i| solid(i)).map(|i| (i % px, i / px));
            let (left, top) = tip.fold((px, px), |m, p| (m.0.min(p.0), m.1.min(p.1)));
            let off = (left as f32 - o).abs().max((top as f32 - o).abs());
            assert!(off <= 1.0 + size, "tip is {off} px off at size {size}");
        }
    }

    /// The small picture that becomes a Windows cursor has to hold everything the large window would.
    #[test]
    fn nothing_is_cut_off_by_the_reach() {
        let mut artist = Artist::new();
        for n in 0..SHAPES * 6 * 3 * 2 * 4 {
            let (s, material, scale) = (n % SHAPES, n / SHAPES % 6, [0.5, 1.0, 2.3f32][n / SHAPES / 6 % 3]);
            let (shadow, pull) = (n / SHAPES / 18 % 2 == 0, n / SHAPES / 36);
            let mut g = Glide::new(0.0, 0.0);
            g.blend = [Spring::default(); SHAPES];
            g.blend[s].x = 1.0;
            g.lean.x = [0.0, 18.0, -18.0, 9.0][pull];
            g.stretch = [[0.0, 0.0], [0.42, 0.0], [-0.42, 0.0], [0.3, -0.42]][pull].map(Spring::at);
            let look = Look { shadow, ..look(material, scale) };
            let [x, y, x1, y1] = artist.reach(&g, &look);
            let mut small = Pixmap::new((x1 - x) as u32, (y1 - y) as u32).unwrap();
            artist.draw(&mut small.as_mut(), &g, (-x as f32, -y as f32), &look);
            let (w, h) = (small.width(), small.height());
            let seen = |x: u32, y: u32| small.pixel(x, y).unwrap().alpha() > 0;
            let cut = (0..w).any(|x| seen(x, 0) || seen(x, h - 1)) || (0..h).any(|y| seen(0, y) || seen(w - 1, y));
            assert!(!cut, "shape {s} material {material} scale {scale} shadow {shadow} pull {pull}: {w} x {h}");
            assert!((0..w * h).any(|i| seen(i % w, i / w)), "shape {s} is empty");
        }
    }

    /// Glass must bend the picture near its edge, and leave it alone in the middle of a wide shape.
    #[test]
    fn glass_bends_only_near_the_edge() {
        let square: Outline = std::array::from_fn(|i| {
            let u = i as f32 / N as f32 * 4.0;
            let (side, f) = (u as i32, u.fract() * 60.0);
            [(f, 0.0), (60.0, f), (60.0 - f, 60.0), (0.0, 60.0 - f)][side as usize]
        });
        assert_eq!(bend((30.0, 30.0), &square, BEVEL), (0.0, -0.0));
        let near = bend((58.0, 30.0), &square, BEVEL);
        assert!(near.0 > 0.4 && near.1.abs() < 0.01, "{near:?}");
    }

    #[test]
    fn custom_clay_has_the_chosen_colour_and_its_signs_always_show() {
        let light = |c: Color| c.red() * 0.299 + c.green() * 0.587 + c.blue() * 0.114;
        let mut artist = Artist::new();
        for tint in [0x44FF44, 0x000000, 0xFFFFFF, 0xFF0000, 0x0000FF, 0x800080, 0x808080, 0x3A3A3A] {
            let s = shades(tint);
            assert!((light(s.line) - light(s.body)).abs() > 0.15, "the line is lost on {tint:06X}");
            let mut g = Glide::new(0.0, 0.0);
            g.blend = [Spring::default(); SHAPES];
            g.blend[ARROW].x = 1.0;
            let mut p = Pixmap::new(300, 300).unwrap();
            artist.draw(&mut p.as_mut(), &g, (130.0, 130.0), &Look { tint, ..look(CUSTOM, 2.0) });
            let near = |a: u8, shift: u32| a.abs_diff((tint >> shift) as u8) < 12;
            let same = p.pixels().iter().filter(|c| c.alpha() == 255 && near(c.red(), 16) && near(c.green(), 8) && near(c.blue(), 0));
            assert!(same.count() > 50, "there is hardly any {tint:06X} in it");
        }
    }

    /// Wherever the picture still has the cursor, two of the three places beside it show what is behind.
    #[test]
    fn a_cursor_hides_only_one_place_beside_it() {
        let mut artist = Artist::new();
        for (material, s) in (0..6).flat_map(|m| (0..SHAPES).map(move |s| (m, s))) {
            let mut g = Glide::new(0.0, 0.0);
            g.blend = [Spring::default(); SHAPES];
            g.blend[s].x = 1.0;
            let mut p = Pixmap::new(SIZE as u32, SIZE as u32).unwrap();
            artist.draw(&mut p.as_mut(), &g, (ORIGIN, ORIGIN), &look(material, 1.0));
            // a white desktop, with the cursor black on it
            let px = p.pixels().iter().map(|c| if c.alpha() > 60 { 0 } else { 0xFFFFFF }).collect();
            let shot = Behind { x: 0, y: 0, w: SIZE as i32, h: SIZE as i32, px };
            for (dx, dy) in (-6..=6).flat_map(|x| (-6..=6).map(move |y| (x as f32 * 5.0, y as f32 * 5.0))) {
                let seen = shot.beside(ORIGIN + dx, ORIGIN + dy, 1.0).unwrap();
                assert!(seen > 200, "shape {s} material {material} is in the way at {dx}, {dy}: {seen}");
            }
        }
    }

    /// Every shape in every material, on light, dark and a busy picture that glass must bend.
    /// Writes target/shapes.png to look at.
    #[test]
    fn every_shape_draws_inside_the_window() {
        let scale = 2.0;
        let px = (SIZE * scale) as u32;
        let o = ORIGIN * scale;
        let mut sheet = Pixmap::new(px * SHAPES as u32, px * 9).unwrap();
        let mut behind = Behind { x: 0, y: 0, w: px as i32, h: px as i32, px: vec![] };
        behind.px = (0..px * px)
            .map(|i| {
                let (x, y) = (i % px, i / px);
                if (y / 5) % 5 == 0 {
                    0xE8503A
                } else if (x / 5) % 6 == 0 {
                    0x7FD0D6
                } else {
                    0x20242C
                }
            })
            .collect();
        let mut artist = Artist::new();
        for row in 0..9u32 {
            let material = [GLASS, GLASS, GLASS, METAL, INK, CLAY, CONTRAST, CONTRAST, CUSTOM][row as usize];
            let dark = matches!(row, 1 | 7);
            for s in 0..SHAPES {
                let mut g = Glide::new(0.0, 0.0);
                g.blend = [Spring::default(); SHAPES];
                g.blend[s].x = 1.0;
                g.tone.x = dark as u8 as f64;
                // stretched as far as it ever gets, to prove nothing is cut off
                g.stretch[0].x = 0.42;
                let mut one = Pixmap::new(px, px).unwrap();
                artist.draw(&mut one.as_mut(), &g, (o, o), &look(material, scale));
                let seen = |x: u32, y: u32| one.pixel(x, y).unwrap().alpha() > 0;
                assert!((0..px).any(|x| (0..px).any(|y| seen(x, y))), "shape {s} is empty");
                assert!(!(0..px).any(|i| seen(i, 0) || seen(0, i) || seen(i, px - 1) || seen(px - 1, i)), "shape {s} is cut off");

                g.stretch[0].x = 0.0;
                one.fill(Color::TRANSPARENT);
                let mut l = look(material, scale);
                l.behind = (row == 2).then_some(&behind);
                artist.draw(&mut one.as_mut(), &g, (o, o), &l);
                if material == CONTRAST {
                    // both have to be there in every shape: one of them shows on any background
                    let many =
                        |v: u8| one.pixels().iter().filter(|p| p.alpha() == 255 && p.red() == v && p.green() == v && p.blue() == v).count();
                    assert!(many(0) > 80 && many(255) > 80, "shape {s}: {} black, {} white", many(0), many(255));
                }
                let mut back = Pixmap::new(px, px).unwrap();
                back.fill([rgba(255, 255, 255, 1.0), rgba(60, 12, 36, 1.0)][dark as usize]);
                if row == 2 {
                    for (p, c) in back.pixels_mut().iter_mut().zip(&behind.px) {
                        *p = PremultipliedColorU8::from_rgba((c >> 16) as u8, (c >> 8) as u8, *c as u8, 255).unwrap();
                    }
                }
                back.draw_pixmap(0, 0, one.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
                sheet.draw_pixmap(
                    (s as u32 * px) as i32,
                    (row * px) as i32,
                    back.as_ref(),
                    &PixmapPaint::default(),
                    Transform::identity(),
                    None,
                );
            }
        }
        sheet.save_png(concat!(env!("CARGO_MANIFEST_DIR"), "/target/shapes.png")).unwrap();
    }
}
