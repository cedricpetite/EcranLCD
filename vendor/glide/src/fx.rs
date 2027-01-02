//! Everything that hangs off the cursor: the badge, the focus orb, the tail and the click effects.
//! All of it takes its look from the chosen material. Positions are in screen pixels.

use crate::glide::{Spring, substeps};
use crate::shape::{Behind, CLAY, CONTRAST, CUSTOM, GLASS, INK, METAL, glass, gradient, mix, rgba, shades, solid};
use crate::text::Font;
use std::f32::consts::TAU;
use tiny_skia::*;

struct Skin {
    /// Tail and clicks.
    accent: Color,
    badge: Vec<Color>,
    text: Color,
    mic: Color,
    orb: [Color; 2],
    liquid: [Color; 2],
    /// Digits above and inside the liquid.
    digits: [Color; 2],
    rim: Color,
    shine: f32,
    wave: f32,
}

fn hex(c: u32, a: f32) -> Color {
    rgba((c >> 16) as u8, (c >> 8) as u8, c as u8, a)
}

/// `t` is 1 over dark things and 0 over light ones.
fn skin(material: usize, tint: u32, t: f32) -> Skin {
    let dark = t > 0.5;
    let pick = |a: u32, b: u32| hex(if dark { a } else { b }, 1.0);
    let all = |c: &[u32]| c.iter().map(|&c| hex(c, 1.0)).collect::<Vec<_>>();
    let two = |a: u32, b: u32| [hex(a, 1.0), hex(b, 1.0)];
    match material {
        METAL => Skin {
            accent: pick(0xDEE6EB, 0x4B5661),
            badge: all(&[0xFFFFFF, 0xE6EBEF, 0xC3CCD4, 0xEEF2F5]),
            text: hex(0x151B20, 1.0),
            mic: hex(0x8C0F32, 1.0),
            orb: two(0xF7F9FA, 0xD3DADE),
            liquid: two(0xA9B4BD, 0x7B8792),
            digits: two(0x151B20, 0x151B20),
            rim: hex(0x7C8895, 1.0),
            shine: 0.95,
            wave: 0.55,
        },
        INK => Skin {
            accent: pick(0xFFFFFF, 0x35091F),
            badge: if dark { all(&[0xFFFFFF, 0xFFEEE9]) } else { all(&[0x46102A, 0x2A0617]) },
            text: pick(0x35091F, 0xFFF3EE),
            mic: pick(0xC4244F, 0xFF9FB0),
            orb: two(0xFFFAF8, 0xFFF0EB),
            liquid: two(0x4F1130, 0x2A0617),
            digits: two(0x35091F, 0xFFF3EE),
            rim: pick(0xFFFFFF, 0x35091F),
            shine: 0.0,
            wave: 1.5,
        },
        CLAY => Skin {
            accent: pick(0xFAB298, 0xBE584C),
            badge: all(&[0xFFE6D6, 0xF9BFA6]),
            text: hex(0x3D0C07, 1.0),
            mic: hex(0x8F1A1A, 1.0),
            orb: two(0xFFEADE, 0xFFD8C4),
            liquid: two(0xF5A088, 0xE07F6E),
            digits: two(0x3D0C07, 0x3D0C07),
            rim: hex(0xE9957F, 1.0),
            shine: 0.3,
            wave: 0.5,
        },
        CUSTOM => {
            let s = shades(tint);
            let (black, white) = (hex(0x000000, 1.0), hex(0xFFFFFF, 1.0));
            let pale = |t: f32| mix(s.body, white, t);
            let text = mix(s.body, black, 0.8);
            Skin {
                accent: match (dark, s.deep) {
                    (true, true) => s.light,
                    (true, false) => s.body,
                    _ => s.shade,
                },
                badge: vec![pale(0.8), pale(0.6)],
                text,
                mic: hex(0x8F1A1A, 1.0),
                orb: [pale(0.85), pale(0.72)],
                liquid: [pale(0.2), s.shade],
                digits: [text, if s.deep { white } else { text }],
                rim: s.shade,
                shine: 0.3,
                wave: 0.5,
            }
        }
        CONTRAST => Skin {
            accent: pick(0xFFFFFF, 0x000000),
            badge: vec![pick(0xFFFFFF, 0x000000)],
            text: pick(0x000000, 0xFFFFFF),
            mic: pick(0xA00020, 0xFFC2CC),
            orb: two(0xFFFFFF, 0xFFFFFF),
            liquid: two(0xB8B8B8, 0xB8B8B8),
            digits: two(0x000000, 0x000000),
            rim: hex(0x000000, 1.0),
            shine: 0.0,
            wave: 0.5,
        },
        _ => Skin {
            accent: pick(0xFFFFFF, 0x1E1E24),
            badge: vec![hex(0xFFFFFF, 0.86), hex(0xF4F8F9, 0.74)],
            text: hex(0x1A1418, 1.0),
            mic: hex(0x8A0F30, 1.0),
            orb: [hex(0xFFFFFF, 0.5), hex(0xF4F8F9, 0.36)],
            liquid: [hex(0x8BE6EA, 0.92), hex(0x3FB9C6, 0.92)],
            digits: two(0x1A1418, 0x1A1418),
            rim: if dark { hex(0xFFFFFF, 0.95) } else { hex(0x16161A, 0.45) },
            shine: 0.85,
            wave: 1.0,
        },
    }
}

fn faded(c: Color, a: f32) -> Color {
    let mut c = c;
    c.apply_opacity(a.clamp(0.0, 1.0));
    c
}

fn fill(out: &mut PixmapMut, path: Option<Path>, paint: &Paint, mask: Option<&Mask>) {
    if let Some(p) = path {
        out.fill_path(&p, paint, FillRule::Winding, Transform::identity(), mask);
    }
}

fn ring(out: &mut PixmapMut, x: f32, y: f32, r: f32, width: f32, c: Color) {
    if let Some(p) = PathBuilder::from_circle(x, y, r.max(0.1)) {
        out.stroke_path(&p, &solid(c), &Stroke { width, ..Stroke::default() }, Transform::identity(), None);
    }
}

fn disc(out: &mut PixmapMut, x: f32, y: f32, r: f32, c: Color) {
    if r > 0.05 {
        fill(out, PathBuilder::from_circle(x, y, r), &solid(c), None);
    }
}

/// Round in front and drawn out behind, more so when it is fast.
fn droplet(out: &mut PixmapMut, k: &Skin, s: &Scene, (x, y): (f32, f32), v: (f32, f32), r: f32) {
    let speed = v.0.hypot(v.1).max(0.01);
    let (cos, sin) = (v.0 / speed, v.1 / speed);
    let (long, sharp) = (1.0 + (speed / 420.0).min(0.7), (speed / 240.0).min(0.9));
    let edge: Vec<_> = (0..28)
        .map(|i| {
            let a = TAU * i as f32 / 28.0;
            let (px, py) = (-a.cos() * r * if a.cos() > 0.0 { long } else { 1.0 }, a.sin() * (a / 2.0).sin().powf(sharp) * r);
            (x + px * cos - py * sin, y + px * sin + py * cos)
        })
        .collect();
    if s.material == GLASS {
        return bubble(out, s, (x, y), &edge, r);
    }
    let [top, bottom, rim] = match s.material {
        METAL => [k.badge[0], k.badge[2], k.rim],
        CUSTOM => [k.liquid[0], shades(s.tint).body, shades(s.tint).line],
        CONTRAST => [k.badge[0], k.badge[0], k.text],
        INK => [k.accent, k.accent, k.badge[1]],
        _ => [k.liquid[0], k.liquid[1], hex(0xA8453F, 1.0)],
    };
    let path = polygon(&edge);
    if let Some(p) = &path {
        let stroke =
            Stroke { width: s.u * if s.material == CONTRAST { 1.6 } else { 0.9 }, line_join: LineJoin::Round, ..Stroke::default() };
        fill(out, path.clone(), &gradient((x, y - r), (x, y + r), &[(0.0, top), (1.0, bottom)]), None);
        out.stroke_path(p, &solid(rim), &stroke, Transform::identity(), None);
    }
    if k.shine > 0.0 {
        disc(out, x - 0.28 * r, y - 0.3 * r, 0.24 * r, rgba(255, 255, 255, 0.4 + 0.5 * k.shine));
    }
}

/// A drop of the same glass as the cursor, see `Artist::draw`. So small that all of it is a lens.
/// Made on a small canvas of its own, so the time it takes does not grow with the window.
fn bubble(onto: &mut PixmapMut, s: &Scene, (x, y): (f32, f32), edge: &[(f32, f32)], r: f32) {
    let half = edge.iter().fold(r, |far, p| far.max((p.0 - x).hypot(p.1 - y))).ceil() + 2.0 + s.u;
    let (left, top, size) = ((x - half).floor(), (y - half).floor(), half as u32 * 2 + 2);
    let (x, y) = (x - left, y - top);
    let edge: Vec<_> = edge.iter().map(|p| (p.0 - left, p.1 - top)).collect();
    let (Some(path), Some(mut inside), Some(mut small)) = (polygon(&edge), Mask::new(size, size), Pixmap::new(size, size)) else {
        return;
    };
    let out = &mut small.as_mut();
    let id = Transform::identity();
    inside.fill_path(&path, FillRule::Winding, true, id);
    let rough: Vec<_> = edge.iter().step_by(2).copied().collect(); // enough to bend by
    let corner = (s.corner.0 + left, s.corner.1 + top);
    let bent = s.behind.is_some_and(|b| glass(out, &rough, &inside, b, corner, r / 6.0));
    let k = if bent { 0.4 } else { 1.0 };
    let white = |a: f32| rgba(255, 255, 255, a);
    let (from, to) = ((x - r, y - r), (x + r, y + r));
    fill(out, Some(path.clone()), &gradient(from, to, &[(0.0, white(0.46 * k)), (0.5, white(0.16 * k)), (1.0, white(0.34 * k))]), None);
    let line = |w: f32| Stroke { width: w, line_join: LineJoin::Round, ..Stroke::default() };
    let rim = gradient(from, to, &[(0.0, white(1.0)), (0.35, white(0.45)), (0.62, white(0.25)), (1.0, white(0.95))]);
    // a little smaller, so it stays inside without the slow mask
    if let Some(within) = polygon(&edge.iter().map(|p| (x + (p.0 - x) * 0.9, y + (p.1 - y) * 0.9)).collect::<Vec<_>>()) {
        out.stroke_path(&within, &rim, &line(0.21 * r), id, None);
    }
    out.stroke_path(&path, &solid(mix(rgba(22, 22, 26, 0.72), rgba(0, 0, 0, 0.45), s.tone)), &line(0.8 * s.u), id, None);
    disc(out, x - 0.3 * r, y - 0.32 * r, 0.2 * r, white(0.9));
    onto.draw_pixmap(left as i32, top as i32, small.as_ref(), &PixmapPaint::default(), id, None);
}

fn polygon(points: &[(f32, f32)]) -> Option<Path> {
    let mut pb = PathBuilder::new();
    pb.move_to(points.first()?.0, points[0].1);
    points[1..].iter().for_each(|p| pb.line_to(p.0, p.1));
    pb.close();
    pb.finish()
}

/// Outline of a pill (or a circle, when it is as wide as it is tall).
fn pill(x: f32, y: f32, w: f32, r: f32) -> Vec<(f32, f32)> {
    let n = 48;
    let arc = |i: usize| {
        let a = -TAU / 4.0 + TAU * i as f32 / n as f32 + TAU / n as f32 / 2.0;
        let cx = if i < n / 2 { x + w - r } else { x + r };
        (cx + a.cos() * r, y + a.sin() * r)
    };
    (0..n).map(arc).collect()
}

/// Liquid between two drops, gone once it is thin enough to pinch off.
fn pour(out: &mut PixmapMut, a: (f32, f32, f32), b: (f32, f32, f32), neck: f32, c: Color, u: f32) {
    if neck < 0.3 * u {
        return;
    }
    let (dx, dy) = (b.0 - a.0, b.1 - a.1);
    let m = dx.hypot(dy).max(0.01);
    let (nx, ny) = (-dy / m, dx / m);
    let (mx, my) = ((a.0 + b.0) / 2.0, (a.1 + b.1) / 2.0);
    let ra = a.2.max(0.0);
    let w = (2.0 * neck - (ra + b.2) / 2.0).max(0.0);
    let mut pb = PathBuilder::new();
    pb.move_to(a.0 + nx * ra, a.1 + ny * ra);
    pb.quad_to(mx + nx * w, my + ny * w, b.0 + nx * b.2, b.1 + ny * b.2);
    pb.line_to(b.0 - nx * b.2, b.1 - ny * b.2);
    pb.quad_to(mx - nx * w, my - ny * w, a.0 - nx * ra, a.1 - ny * ra);
    pb.close();
    fill(out, pb.finish(), &solid(c), None);
    disc(out, a.0, a.1, ra, c);
}

/// One drop or pill: shadow, bent glass when there is any, body and rim.
struct Body<'a> {
    x: f32,
    y: f32,
    w: f32,
    r: f32,
    /// Standing up: x and w then run downwards, and y across.
    upright: bool,
    colors: &'a [Color],
    rim: Color,
    rim_width: f32,
}

fn body(out: &mut PixmapMut, b: &Body, s: &Scene) -> Option<Mask> {
    let turn = |p: (f32, f32)| if b.upright { (p.1, p.0) } else { p };
    let shape = |x, y, w, r| pill(x, y, w, r).into_iter().map(turn).collect::<Vec<_>>();
    let edge = shape(b.x, b.y, b.w, b.r);
    let path = polygon(&edge)?;
    let mut inside = Mask::new(out.width(), out.height())?;
    inside.fill_path(&path, FillRule::Winding, true, Transform::identity());
    let mut outside = inside.clone();
    outside.invert();
    for (d, a) in [(2.0, 0.09), (4.0, 0.06), (6.5, 0.035)] {
        let shadow = polygon(&shape(b.x - d * 0.4 * s.u, b.y + d * 0.8 * s.u, b.w + d * 0.8 * s.u, b.r + d * 0.4 * s.u));
        fill(out, shadow, &solid(rgba(0, 0, 0, a)), Some(&outside));
    }
    if s.material == GLASS
        && let Some(behind) = s.behind
    {
        glass(out, &edge, &inside, behind, s.corner, s.u);
    }
    let last = (b.colors.len() - 1).max(1) as f32;
    let stops: Vec<_> = b.colors.iter().enumerate().map(|(i, c)| (i as f32 / last, *c)).collect();
    fill(out, Some(path.clone()), &gradient(turn((b.x, b.y - b.r)), turn((b.x, b.y + b.r)), &stops), None);
    if b.rim_width > 0.0 {
        let line = Stroke { width: b.rim_width * 2.0 * s.u, ..Stroke::default() };
        out.stroke_path(&path, &solid(b.rim), &line, Transform::identity(), Some(&inside));
    }
    Some(inside)
}

/// What the drawing needs to know about its surroundings.
pub struct Scene<'a> {
    pub material: usize,
    /// The colour of the custom material, as 0xRRGGBB.
    pub tint: u32,
    pub tone: f32,
    /// Pixels per design pixel for badges and effects.
    pub u: f32,
    /// Pixels per design pixel for the cursor itself.
    pub c: f32,
    pub behind: Option<&'a Behind>,
    /// Where the canvas's top left corner is on the screen.
    pub corner: (f32, f32),
}

#[derive(Clone, Copy, PartialEq, Debug)]
pub struct Rect {
    pub x: f32,
    pub y: f32,
    pub w: f32,
    pub h: f32,
}

fn around(points: impl Iterator<Item = (f32, f32, f32)>) -> Option<Rect> {
    let far = (f32::MAX, f32::MAX, f32::MIN, f32::MIN);
    let b = points.fold(far, |b, (x, y, r)| (b.0.min(x - r), b.1.min(y - r), b.2.max(x + r), b.3.max(y + r)));
    (b.0 < b.2).then(|| Rect { x: b.0.floor(), y: b.1.floor(), w: (b.2 - b.0).ceil() + 1.0, h: (b.3 - b.1).ceil() + 1.0 })
}

/// One word on the badge, and the microphone before it: muted or live.
pub type Part = (Option<bool>, String);

pub struct Tag {
    font: Font,
    x: Spring,
    y: Spring,
    pop: Spring,
    orb: Spring,
    slosh: Spring,
    width: Spring,
    /// 0 right of the cursor, 1 left of it; and the same for below and above.
    side: Spring,
    up: Spring,
    to: [f64; 6],
    parts: Vec<Part>,
    /// How much focus time is left, 0 to 1, and what the orb says.
    left: f32,
    digits: String,
    ending: bool,
    phase: f32,
}

pub struct TagInput<'a> {
    pub x: f64,
    pub y: f64,
    pub vx: f64,
    pub parts: &'a [Part],
    /// Part left (0 to 1) and seconds left.
    pub focus: Option<(f32, u32)>,
    pub side: bool,
    pub up: bool,
    pub calm: bool,
}

struct Layout {
    from: (f32, f32),
    orb: (f32, f32, f32),
    drop: (f32, f32, f32),
    /// left, width
    pill: (f32, f32),
}

const GAP: f32 = 10.0;
const TEXT: f32 = 13.0;

impl Tag {
    pub fn new(x: f64, y: f64) -> Self {
        let z = Spring::default();
        Tag {
            font: Font::new(),
            x: Spring::at(x),
            y: Spring::at(y),
            pop: z,
            orb: z,
            slosh: z,
            width: Spring::at(60.0),
            side: z,
            up: z,
            to: [0.0; 6],
            parts: vec![],
            left: 1.0,
            digits: String::new(),
            ending: false,
            phase: 0.0,
        }
    }

    pub fn jump(&mut self, x: f64, y: f64) {
        (self.x, self.y) = (Spring::at(x), Spring::at(y));
    }

    /// How far it still has to go to catch up with the cursor.
    pub fn behind(&self, x: f64, y: f64) -> (f32, f32) {
        ((x - self.x.x) as f32, (y - self.y.x) as f32)
    }

    /// Widest the badge will get, in design pixels, for deciding which side it fits on.
    pub fn reach(&self) -> f32 {
        74.0 + self.to[3] as f32
    }

    pub fn step(&mut self, i: &TagInput, dt: f64) {
        // the old words stay readable while the badge shrinks away
        if !i.parts.is_empty() && self.parts != i.parts {
            self.parts = i.parts.to_vec();
            let words: f32 = self.parts.iter().map(|p| self.font.width(&p.1, TEXT) + if p.0.is_some() { 20.0 } else { 0.0 }).sum();
            self.to[3] = (28.0 + words + GAP * (self.parts.len() - 1) as f32) as f64;
            if self.pop.x < 0.3 {
                self.width = Spring::at(self.to[3]);
            }
        }
        if let Some((left, secs)) = i.focus {
            self.left = left;
            self.digits = if secs > 60 { secs.div_ceil(60) } else { secs }.to_string();
            self.ending = secs <= 5;
        }
        self.to[0] = !i.parts.is_empty() as u8 as f64;
        self.to[1] = i.focus.is_some() as u8 as f64;
        self.to[2] = if i.calm { 0.0 } else { (-i.vx / 1100.0).clamp(-0.7, 0.7) };
        (self.to[4], self.to[5]) = (i.side as u8 as f64, i.up as u8 as f64);
        let (n, h) = substeps(dt);
        let (fast, soft) = if i.calm { (40.0, 1.0) } else { (13.0, 0.66) };
        for _ in 0..n {
            self.x.to(i.x, if i.calm { 90.0 } else { 26.0 }, 0.85, h);
            self.y.to(i.y, if i.calm { 90.0 } else { 26.0 }, 0.85, h);
            self.pop.to(self.to[0], fast, soft, h);
            self.orb.to(self.to[1], fast * 0.85, soft, h);
            self.slosh.to(self.to[2], 10.0, 0.16, h);
            self.width.to(self.to[3], 18.0, 0.8, h);
            self.side.to(self.to[4], 14.0, 0.85, h);
            self.up.to(self.to[5], 14.0, 0.85, h);
        }
        if !i.calm {
            self.phase += dt.min(0.04) as f32;
        }
    }

    pub fn visible(&self) -> bool {
        self.pop.x > 0.02 || self.orb.x > 0.02 || self.to[0] + self.to[1] > 0.0
    }

    pub fn at_rest(&self, x: f64, y: f64) -> bool {
        // in the last seconds the digits beat, so keep drawing
        let beating = self.ending && self.to[1] > 0.0;
        let all = [(self.pop, 0), (self.orb, 1), (self.slosh, 2), (self.side, 4), (self.up, 5)];
        !self.visible()
            || !beating
                && self.x.still(x, 0.1)
                && self.y.still(y, 0.1)
                && self.width.still(self.to[3], 0.1)
                && all.iter().all(|(s, n)| s.still(self.to[*n], 0.01))
    }

    fn layout(&self, u: f32, c: f32) -> Layout {
        let (x, y) = (self.x.x as f32, self.y.x as f32);
        let from = (x + 9.0 * c, y + 13.0 * c);
        let mix = |a: f32, b: f32, t: f64| a + (b - a) * t as f32;
        let (p, g) = (self.pop.x.max(0.0) as f32, self.orb.x.max(0.0) as f32);
        let cy = y + mix(20.0 * c + 22.0 * u, -(4.0 * c + 20.0 * u), self.up.x);
        let near = mix(18.0 * c + 26.0 * u, -(6.0 * c + 24.0 * u), self.side.x);
        let beside = mix(48.0 * u, -48.0 * u, self.side.x) * g.min(1.0);
        let go = |k: f32, to: f32| (from.0 + (x + to - from.0) * k, from.1 + (cy - from.1) * k);
        let o = go((g / 0.75).min(1.15), near);
        let d = go((p / 0.72).min(1.15), near + beside);
        let r = (6.0 + 10.0 * (p / 0.72).min(1.0)) * u;
        let wide = ((p - 0.62) / 0.38).clamp(0.0, 1.04);
        let w = 2.0 * r + (self.width.x as f32 * u - 2.0 * r).max(0.0) * wide;
        Layout {
            from,
            orb: (o.0, o.1, (7.0 + 15.0 * g.min(1.08)) * u),
            drop: (d.0, d.1, r),
            pill: (d.0 - r + (2.0 * r - w) * (self.side.x as f32).clamp(0.0, 1.0), w),
        }
    }

    pub fn orb_at(&self, u: f32, c: f32) -> (f64, f64) {
        let l = self.layout(u, c);
        (l.orb.0 as f64, l.orb.1 as f64)
    }

    /// The part of the screen it covers right now.
    pub fn bounds(&self, u: f32, c: f32) -> Option<Rect> {
        let l = self.layout(u, c);
        let m = 13.0 * u;
        let mut spots = vec![(l.from.0, l.from.1, 8.0 * c)];
        if self.pop.x > 0.02 {
            spots.extend([(l.pill.0 + l.drop.2, l.drop.1, l.drop.2 + m), (l.pill.0 + l.pill.1 - l.drop.2, l.drop.1, l.drop.2 + m)]);
        }
        if self.orb.x > 0.02 {
            spots.push((l.orb.0, l.orb.1, l.orb.2 + m));
        }
        around(spots.into_iter()).filter(|_| self.visible())
    }

    pub fn draw(&self, out: &mut PixmapMut, s: &Scene) {
        let k = skin(s.material, s.tint, s.tone);
        let l = self.layout(s.u, s.c);
        let at = |x: f32, y: f32| (x - s.corner.0, y - s.corner.1);
        let from = at(l.from.0, l.from.1);
        if self.orb.x > 0.02 {
            let (x, y) = at(l.orb.0, l.orb.1);
            self.orb(out, &k, s, from, (x, y, l.orb.2));
        }
        if self.pop.x > 0.02 {
            let (x, y) = at(l.drop.0, l.drop.1);
            self.badge(out, &k, s, from, (x, y, l.drop.2), (l.pill.0 - s.corner.0, l.pill.1));
        }
    }

    /// Focus time: liquid that drains as time passes and sloshes against your movement.
    fn orb(&self, out: &mut PixmapMut, k: &Skin, s: &Scene, from: (f32, f32), o: (f32, f32, f32)) {
        let g = self.orb.x.max(0.0) as f32;
        let ((x, y, r), u) = (o, s.u);
        pour(out, (from.0, from.1, 7.0 * (1.0 - g) * u), (x, y, r * 0.9), 8.0 * (1.0 - g / 0.7) * u, k.orb[0], u);
        let width = if matches!(s.material, CLAY | CUSTOM) { 1.6 } else { 1.0 };
        let b = Body { x: x - r, y, w: 2.0 * r, r, upright: false, colors: &k.orb, rim: k.rim, rim_width: 0.0 };
        let Some(inside) = body(out, &b, s) else { return };

        let digits = |out: &mut PixmapMut, color: Color, mask: Option<&Mask>| {
            let beat = if self.ending { 1.0 + 0.14 * (self.phase * TAU).sin().max(0.0) } else { 1.0 };
            let size = if self.digits.len() > 2 { 13.0 } else { 16.0 } * beat * u;
            let w = self.font.width(&self.digits, size);
            let show = faded(color, (g - 0.8) / 0.15);
            fill(out, self.font.path(&self.digits, x - w / 2.0, y, size), &solid(show), mask);
        };
        let (level, tilt) = (y + r - 2.0 * r * (0.06 + 0.88 * self.left), self.slosh.x as f32);
        let mut water = None;
        for (phase, height, back) in [(2.0, 1.9, true), (0.0, 1.5, false)] {
            let mut pts = vec![(x + r, y + r), (x - r, y + r)];
            pts.extend((0..=24).map(|i| {
                let d = r * (i as f32 / 12.0 - 1.0);
                let wave = (d / u * 0.2 + self.phase * 3.2 + phase).sin() * (height + tilt.abs() * 3.0) * k.wave * u;
                (x + d, level + d * tilt * 0.7 + wave)
            }));
            let path = polygon(&pts);
            if back {
                fill(out, path, &solid(faded(k.liquid[0], if matches!(s.material, INK | CONTRAST) { 0.16 } else { 0.45 })), Some(&inside));
                digits(out, k.digits[0], None);
            } else {
                water = path.clone();
                let paint = gradient((0.0, level), (0.0, y + r), &[(0.0, k.liquid[0]), (1.0, k.liquid[1])]);
                fill(out, path, &paint, Some(&inside));
            }
        }
        // the digits change colour where the liquid covers them
        if let Some(path) = water
            && let Some(mut wet) = Mask::new(out.width(), out.height())
        {
            wet.fill_path(&path, FillRule::Winding, true, Transform::identity());
            digits(out, k.digits[1], Some(&wet));
        }
        if k.shine > 0.0 {
            let shine = gradient(
                (x - r, y - r),
                (x + r * 0.4, y + r * 0.4),
                &[(0.0, rgba(255, 255, 255, k.shine * 0.8)), (0.5, rgba(255, 255, 255, 0.0))],
            );
            let oval = tiny_skia::Rect::from_xywh(x - r * 0.82, y - r * 0.84, r * 1.24, r * 0.68).and_then(PathBuilder::from_oval);
            if let Some(oval) = oval {
                out.fill_path(&oval, &shine, FillRule::Winding, Transform::from_rotate_at(-28.0, x - r * 0.2, y - r * 0.5), Some(&inside));
            }
        }
        ring(out, x, y, r - 0.7 * u, width * 1.3 * u, k.rim);
        if s.material <= METAL {
            ring(out, x, y, r - 2.0 * u, 0.8 * u, rgba(16, 16, 20, 0.16));
        }
    }

    /// A drop leaves the cursor, the neck thins and pinches off, then the drop widens into a pill.
    fn badge(&self, out: &mut PixmapMut, k: &Skin, s: &Scene, from: (f32, f32), d: (f32, f32, f32), pill: (f32, f32)) {
        let (p, u) = (self.pop.x.max(0.0) as f32, s.u);
        pour(out, (from.0, from.1, 7.0 * (1.0 - p) * u), (d.0, d.1, d.2 * 0.9), 8.0 * (1.0 - p / 0.66) * u, k.badge[0], u);
        let rim_width = [1.0, 1.0, 0.0, 1.5, 1.5, 0.0][s.material];
        let Some(inside) =
            body(out, &Body { x: pill.0, y: d.1, w: pill.1, r: d.2, upright: false, colors: &k.badge, rim: k.rim, rim_width }, s)
        else {
            return;
        };
        let show = (p - 0.86) / 0.12;
        if show <= 0.0 {
            return;
        }
        let mut x = pill.0 + 14.0 * u;
        for (mic, text) in &self.parts {
            let color = faded(if *mic == Some(true) { k.mic } else { k.text }, show);
            if let Some(muted) = mic {
                microphone(out, x, d.1 - 7.5 * u, u, color, &inside, *muted);
                x += 20.0 * u;
            }
            fill(out, self.font.path(text, x, d.1, TEXT * u), &solid(color), Some(&inside));
            x += self.font.width(text, TEXT * u) + GAP * u;
        }
    }
}

fn microphone(out: &mut PixmapMut, x: f32, y: f32, u: f32, c: Color, inside: &Mask, muted: bool) {
    let mut pb = PathBuilder::new();
    // capsule, cradle, stand, and a line through it when it is muted
    pb.move_to(5.5, 4.0);
    pb.quad_to(5.5, 1.5, 8.0, 1.5);
    pb.quad_to(10.5, 1.5, 10.5, 4.0);
    pb.line_to(10.5, 7.0);
    pb.quad_to(10.5, 9.5, 8.0, 9.5);
    pb.quad_to(5.5, 9.5, 5.5, 7.0);
    pb.close();
    pb.move_to(3.0, 8.0);
    pb.quad_to(3.4, 12.8, 8.0, 13.0);
    pb.quad_to(12.6, 12.8, 13.0, 8.0);
    pb.move_to(8.0, 13.0);
    pb.line_to(8.0, 15.0);
    if muted {
        pb.move_to(2.0, 2.0);
        pb.line_to(14.0, 14.0);
    }
    if let Some(p) = pb.finish() {
        let line = Stroke { width: 1.7, line_cap: LineCap::Round, ..Stroke::default() };
        let k = u * 15.0 / 16.0;
        out.stroke_path(&p, &solid(c), &line, Transform::from_row(k, 0.0, 0.0, k, x, y), Some(inside));
    }
}

/// How clearly the dot at the real mouse position shows, when the cursor is this many design pixels behind.
pub fn dot_strength(behind: f32) -> f32 {
    ((behind - 3.0) / 7.0).clamp(0.0, 1.0)
}

/// White with a dark edge, so that it shows on anything.
pub fn dot(out: &mut PixmapMut, x: f32, y: f32, r: f32) {
    disc(out, x, y, r, rgba(0, 0, 0, 0.85));
    disc(out, x, y, r * 0.66, rgba(255, 255, 255, 1.0));
}

struct Ripple {
    x: f64,
    y: f64,
    t: f64,
    turn: f32,
    burst: bool,
}

/// A bit of the cursor's material that came off while it moved.
struct Drop {
    from: (f64, f64),
    v: (f64, f64),
    t: f64,
    r: f32,
    /// Pixels per design pixel.
    u: f32,
}

impl Drop {
    /// Where it is, which way it goes, and how large it still is.
    fn at(&self, now: f64, home: (f64, f64)) -> ((f32, f32), (f32, f32), f32) {
        let t = (now - self.t).clamp(0.0, FALL);
        let pull = 420.0 * self.u as f64;
        let (x, y) = (self.from.0 + self.v.0 * t, self.from.1 + self.v.1 * t + pull * t * t / 2.0);
        // gone before it is far away: a window across two screens takes too long to draw
        let near = 1.0 - (x - home.0).hypot(y - home.1) / (FAR * self.u as f64);
        let left = (1.0 - (t / FALL).powi(3)) * (near * 3.0).clamp(0.0, 1.0);
        ((x as f32, y as f32), (self.v.0 as f32, (self.v.1 + pull * t) as f32), self.r * left as f32)
    }
}

/// The tail left while dragging, what comes off while moving, and what happens on a click.
#[derive(Default)]
pub struct Effects {
    trail: Vec<(f64, f64, f64)>,
    ripples: Vec<Ripple>,
    scroll: Scroll,
    drops: Vec<Drop>,
    /// How many there were, and where the cursor was at the last one.
    shed: (u32, (f64, f64)),
    home: (f64, f64),
}

/// A bead in a small tube beside the cursor that slides the way you scroll.
#[derive(Default)]
struct Scroll {
    x: f64,
    y: f64,
    show: Spring,
    /// Where the bead is, -1 (top) to 1, and how hard the wheel is pulling it there.
    bead: Spring,
    pull: f64,
    hold: f64,
}

const RIPPLE: f64 = 0.56;
const TRAIL: f64 = 0.3;
/// How long a drop lasts, and how far from the cursor it gets in design pixels.
const FALL: f64 = 0.6;
const FAR: f64 = 380.0;

impl Effects {
    pub fn click(&mut self, x: f64, y: f64, now: f64) {
        // no randomness needed: the clock turns each splash differently
        self.ripples.push(Ripple { x, y, t: now, turn: (now * 7.3 % 6.0) as f32, burst: false });
    }

    pub fn burst(&mut self, at: (f64, f64), now: f64) {
        self.ripples.push(Ripple { x: at.0, y: at.1, t: now, turn: 0.2, burst: true });
    }

    pub fn drag(&mut self, x: f64, y: f64, now: f64) {
        self.trail.push((x, y, now));
    }

    /// Lets go of a drop every so often on the way. `v` is the cursor's speed, `c` its size.
    pub fn shed(&mut self, at: (f64, f64), v: (f64, f64), c: f32, u: f32, now: f64) {
        self.home = at;
        let (n, last) = self.shed;
        let speed = v.0.hypot(v.1) / u as f64;
        // further apart when fast, so there are never more than about forty
        let gap = (speed * 0.016).max(20.0) * u as f64;
        if speed < 220.0 || (at.0 - last.0).hypot(at.1 - last.1) < gap {
            return;
        }
        // steps of the golden ratio look random and never clump
        let [side, big] = [0.618, 0.382].map(|k| (n as f64 * k).fract());
        let (away, keep) = ((side - 0.5) * 190.0 * u as f64, (120.0 / speed).min(0.14));
        let along = 1.0 / speed / u as f64;
        self.drops.push(Drop {
            from: at,
            v: (v.0 * keep - v.1 * along * away, v.1 * keep + v.0 * along * away - 40.0 * u as f64),
            t: now,
            r: (3.0 + 4.6 * (big * big) as f32) * c,
            u,
        });
        self.shed = (n.wrapping_add(1), at);
    }

    /// `wheel` is 120 for one notch away from you.
    pub fn scroll(&mut self, wheel: i32) {
        let s = &mut self.scroll;
        s.pull = (s.pull - wheel as f64 / 120.0 * 0.7).clamp(-1.0, 1.0);
        s.hold = 0.5;
    }

    /// `beside` is where the scroll tube belongs right now.
    pub fn step(&mut self, now: f64, dt: f64, beside: (f64, f64)) {
        self.trail.retain(|p| now - p.2 < TRAIL);
        self.ripples.retain(|r| now - r.t < RIPPLE);
        let home = self.home;
        self.drops.retain(|d| now - d.t < FALL && d.at(now, home).2 > 0.0);
        let s = &mut self.scroll;
        (s.x, s.y) = beside;
        s.hold -= dt;
        s.pull *= (-dt * 5.0).exp();
        let (n, h) = substeps(dt);
        for _ in 0..n {
            s.show.to((s.hold > 0.0) as u8 as f64, 17.0, 0.7, h);
            s.bead.to(s.pull, 24.0, 0.5, h);
        }
    }

    pub fn clear(&mut self) {
        *self = Effects::default();
    }

    fn scrolling(&self) -> bool {
        self.scroll.hold > 0.0 || self.scroll.show.x > 0.02
    }

    pub fn active(&self) -> bool {
        self.trail.len() > 2 || !self.ripples.is_empty() || !self.drops.is_empty() || self.scrolling()
    }

    pub fn bounds(&self, u: f32, now: f64) -> Option<Rect> {
        let r = self.ripples.iter().map(|r| (r.x as f32, r.y as f32, 60.0 * u));
        let t = self.trail.iter().map(|p| (p.0 as f32, p.1 as f32, 8.0 * u));
        let s = self.scrolling().then_some((self.scroll.x as f32, self.scroll.y as f32, 30.0 * u));
        let d = self.drops.iter().map(|d| d.at(now, self.home)).map(|((x, y), _, r)| (x, y, 2.0 * r + 2.0 * u));
        around(r.chain(t).chain(s).chain(d)).filter(|_| self.active())
    }

    fn draw_scroll(&self, out: &mut PixmapMut, k: &Skin, s: &Scene) {
        let (u, show) = (s.u, (self.scroll.show.x as f32).clamp(0.0, 1.15));
        if show < 0.05 {
            return;
        }
        let (x, y) = (self.scroll.x as f32 - s.corner.0, self.scroll.y as f32 - s.corner.1);
        let (r, tall) = (5.5 * u * show, 30.0 * u * show);
        let rim_width = [0.9, 0.9, 0.0, 1.2, 1.2, 0.0][s.material];
        let tube = Body { x: y - tall / 2.0, y: x, w: tall, r, upright: true, colors: &k.badge, rim: k.rim, rim_width };
        let Some(inside) = body(out, &tube, s) else { return };
        let bead = self.scroll.bead;
        // it stretches with its own speed, like everything else here
        let long = 3.2 * u * show * (1.0 + (bead.v.abs() as f32 * 0.07).min(0.9));
        let at = y + bead.x.clamp(-1.1, 1.1) as f32 * (tall / 2.0 - 5.5 * u * show);
        let wide = 3.2 * u * show;
        let color = if matches!(s.material, GLASS | CLAY | CUSTOM) { k.liquid[1] } else { k.text };
        let oval = tiny_skia::Rect::from_xywh(x - wide, at - long, wide * 2.0, long * 2.0).and_then(PathBuilder::from_oval);
        fill(out, oval, &solid(color), Some(&inside));
    }

    pub fn draw(&self, out: &mut PixmapMut, s: &Scene, now: f64) {
        let k = skin(s.material, s.tint, s.tone);
        let u = s.u;
        let at = |x: f64, y: f64| (x as f32 - s.corner.0, y as f32 - s.corner.1);
        let n = self.trail.len();
        if n > 2 {
            // one tapered ribbon
            let (mut left, mut right) = (vec![], vec![]);
            for (i, p) in self.trail.iter().enumerate() {
                let (a, b) = (self.trail[i.saturating_sub(1)], self.trail[(i + 1).min(n - 1)]);
                let (dx, dy) = ((b.0 - a.0) as f32, (b.1 - a.1) as f32);
                let m = dx.hypot(dy).max(0.01);
                let h = 3.2 * u * (1.0 - ((now - p.2) / TRAIL) as f32) * (i as f32 / n as f32);
                let (x, y) = at(p.0, p.1);
                left.push((x - dy / m * h, y + dx / m * h));
                right.push((x + dy / m * h, y - dx / m * h));
            }
            left.extend(right.into_iter().rev());
            let a = if s.material == INK { 0.95 } else { 0.7 };
            fill(out, polygon(&left), &solid(faded(k.accent, a)), None);
        }
        for d in &self.drops {
            let ((x, y), (vx, vy), r) = d.at(now, self.home);
            if r > 0.3 {
                droplet(out, &k, s, (x - s.corner.0, y - s.corner.1), (vx / d.u, vy / d.u), r);
            }
        }
        self.draw_scroll(out, &k, s);
        for r in &self.ripples {
            let q = ((now - r.t) / RIPPLE).clamp(0.0, 1.0) as f32;
            let (e, f) = (1.0 - (1.0 - q).powi(3), 1.0 - q);
            let (x, y) = at(r.x, r.y);
            let spray = |out: &mut PixmapMut, n: usize, gap: f32, near: usize, spread: usize, size: f32, c: Color| {
                for i in 0..n {
                    let a = r.turn + i as f32 * gap;
                    let d = (near + i * 7 % spread) as f32 * e * u;
                    disc(out, x + a.cos() * d, y + a.sin() * d + 11.0 * q * q * u, (size + (i % 3) as f32) * f * u, c);
                }
            };
            match (r.burst, s.material) {
                (true, _) => spray(out, 12, 0.524, 24, 20, 2.5, k.liquid[0]),
                (_, CONTRAST) => {
                    let r = (5.0 + 26.0 * e) * u;
                    ring(out, x, y, r, 5.0 * f * u, k.badge[0]);
                    ring(out, x, y, r, 2.0 * f * u, k.text);
                }
                (_, METAL) => {
                    ring(out, x, y, (5.0 + 30.0 * e) * u, u, faded(k.accent, f));
                    ring(out, x, y, (3.0 + 17.0 * e) * u, u, faded(k.accent, f * 0.7));
                }
                (_, INK) => spray(out, 7, 0.9, 14, 17, 2.0, k.accent),
                (_, CLAY | CUSTOM) => {
                    let puff = if s.material == CLAY { hex(0xF7A68C, 1.0) } else { k.accent };
                    for i in 0..6 {
                        let (a, d) = (r.turn + i as f32 * 1.05, (8.0 + 18.0 * e) * u);
                        disc(out, x + a.cos() * d, y + a.sin() * d, (3.0 + 6.0 * e) * u, faded(puff, 0.55 * f));
                    }
                }
                _ => {
                    // a soft ripple, light with a darker line beside it so it shows on anything
                    ring(
                        out,
                        x,
                        y,
                        (6.0 + 26.0 * e) * u,
                        (2.4 * f + 0.4) * u,
                        faded(mix(k.accent, rgba(255, 255, 255, 1.0), 0.35), 0.8 * f),
                    );
                    ring(out, x, y, (3.0 + 15.0 * e) * u, (1.2 * f + 0.2) * u, faded(k.accent, 0.4 * f));
                }
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn scene(material: usize, tone: f32, corner: (f32, f32)) -> Scene<'static> {
        Scene { material, tint: 0x44FF44, tone, u: 1.0, c: 1.0, behind: None, corner }
    }

    /// Nothing may be drawn outside the area it says it covers, at any moment of its animation.
    /// Writes target/fx.png to look at.
    #[test]
    fn badges_and_effects_stay_inside_their_bounds() {
        let mut sheet = Pixmap::new(330 * 6, 150 * 8).unwrap();
        for m in 0..6 {
            for (row, dark) in [false, true, false, true, false, true, false, true].into_iter().enumerate() {
                let mut tag = Tag::new(100.0, 60.0);
                let mut fx = Effects::default();
                let parts = [(Some(!dark), if dark { "Live" } else { "Muted" }.to_string()), (None, "Caps".to_string())];
                let i =
                    TagInput { x: 100.0, y: 60.0, vx: 900.0, parts: &parts, focus: Some((0.55, 840)), side: false, up: false, calm: false };
                let steps = [6, 12, 24, 160][row / 2];
                for n in 0..steps {
                    tag.step(&i, 0.016);
                    fx.drag(20.0 + n as f64 * 3.0 % 70.0, 100.0 + (n as f64 * 0.3).sin() * 12.0, n as f64 * 0.016);
                    fx.scroll(-120);
                    fx.step(n as f64 * 0.016, 0.016, (300.0, 50.0));
                }
                let now = steps as f64 * 0.016;
                fx.click(60.0, 60.0, now - 0.18);
                let r = [tag.bounds(1.0, 1.0).unwrap(), fx.bounds(1.0, now).unwrap()];
                let mut back = Pixmap::new(330, 150).unwrap();
                back.fill(if dark { hex(0x4F0C2F, 1.0) } else { hex(0xFFF6F2, 1.0) });
                for (n, r) in r.iter().enumerate() {
                    let mut p = Pixmap::new(r.w as u32 + 2, r.h as u32 + 2).unwrap();
                    let s = scene(m, dark as u8 as f32, (r.x - 1.0, r.y - 1.0));
                    if n == 0 {
                        tag.draw(&mut p.as_mut(), &s)
                    } else {
                        fx.draw(&mut p.as_mut(), &s, now)
                    }
                    let (w, h) = (p.width(), p.height());
                    let seen = |x: u32, y: u32| p.pixel(x, y).unwrap().alpha() > 0;
                    let leak = (0..w).any(|x| seen(x, 0) || seen(x, h - 1)) || (0..h).any(|y| seen(0, y) || seen(w - 1, y));
                    assert!(!leak, "part {n} of material {m} leaks at step {steps}");
                    back.draw_pixmap(r.x as i32 - 1, r.y as i32 - 1, p.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
                }
                sheet.draw_pixmap(m as i32 * 330, row as i32 * 150, back.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
            }
        }
        sheet.save_png(concat!(env!("CARGO_MANIFEST_DIR"), "/target/fx.png")).unwrap();
    }

    /// However fast the mouse goes, and then nothing once it stops. Writes target/drops.png to look at.
    #[test]
    fn drops_stay_few_and_near_and_then_let_the_app_sleep() {
        let mut sheet = Pixmap::new(460 * 6, 300 * 2).unwrap();
        for (m, speed) in (0..24).map(|n| (n % 6, [900.0, 2500.0, 8000.0, 30000.0][n / 6])) {
            for u in [1.0, 2.0f32] {
                let (mut fx, mut now, mut x, mut kept) = (Effects::default(), 0.0, 0.0, 0);
                while x < 2600.0 * u as f64 {
                    now += 1.0 / 144.0;
                    x += speed * u as f64 / 144.0;
                    fx.shed((x, 100.0), (speed * u as f64, 0.0), u, u, now);
                    fx.step(now, 1.0 / 144.0, (x, 100.0));
                    kept = kept.max(fx.drops.len());
                    let Some(r) = fx.bounds(u, now) else { continue };
                    assert!(r.w <= 420.0 * u && r.h <= 420.0 * u, "{speed} at {u}: {r:?}");
                }
                assert!((1..=45).contains(&kept), "{kept} drops at {speed}");
                let r = fx.bounds(u, now).unwrap();
                let mut p = Pixmap::new(r.w as u32 + 2, r.h as u32 + 2).unwrap();
                let dark = speed > 1000.0;
                // something for the glass to bend
                let (left, top) = ((r.x - 1.0) as i32, (r.y - 1.0) as i32);
                let mut behind = Behind { x: left - 20, y: top - 40, w: 460, h: 300, px: vec![] };
                behind.px = (0..460 * 300)
                    .map(|i| match (i % 460 / 5 % 6, i / 460 / 5 % 5) {
                        (_, 0) => 0xE8503A,
                        (0, _) => 0x7FD0D6,
                        _ => [0xFFF6F2, 0x20242C][dark as usize],
                    })
                    .collect();
                let s = Scene { u, c: u, behind: Some(&behind), ..scene(m, dark as u8 as f32, (r.x - 1.0, r.y - 1.0)) };
                fx.draw(&mut p.as_mut(), &s, now);
                let (w, h) = (p.width(), p.height());
                let seen = |x: u32, y: u32| p.pixel(x, y).unwrap().alpha() > 0;
                assert!(!(0..w).any(|x| seen(x, 0) || seen(x, h - 1)) && !(0..h).any(|y| seen(0, y) || seen(w - 1, y)), "{m} leaks");
                if u == 1.0 && speed < 3000.0 {
                    let (left, top) = (m as i32 * 460, dark as i32 * 300);
                    let mut back = Pixmap::new(460, 300).unwrap();
                    for (to, c) in back.pixels_mut().iter_mut().zip(&behind.px) {
                        *to = PremultipliedColorU8::from_rgba((c >> 16) as u8, (c >> 8) as u8, *c as u8, 255).unwrap();
                    }
                    let mut cursor = Pixmap::new(460, 300).unwrap();
                    let look = crate::shape::Look {
                        material: m,
                        tint: 0x44FF44,
                        scale: 1.0,
                        time: 0.0,
                        behind: Some(&behind),
                        corner: (behind.x as f32, behind.y as f32),
                        shadow: true,
                    };
                    crate::shape::Artist::new().draw(&mut cursor.as_mut(), &crate::glide::Glide::new(0.0, 0.0), (400.0, 60.0), &look);
                    back.draw_pixmap(0, 0, cursor.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
                    back.draw_pixmap(20, 40, p.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
                    sheet.draw_pixmap(left, top, back.as_ref(), &PixmapPaint::default(), Transform::identity(), None);
                }
                for _ in 0..120 {
                    now += 1.0 / 144.0;
                    fx.shed((x, 100.0), (0.0, 0.0), u, u, now);
                    fx.step(now, 1.0 / 144.0, (x, 100.0));
                }
                assert!(!fx.active());
            }
        }
        sheet.save_png(concat!(env!("CARGO_MANIFEST_DIR"), "/target/drops.png")).unwrap();
    }

    #[test]
    fn the_dot_is_gone_once_the_cursor_has_arrived() {
        assert_eq!((dot_strength(0.0), dot_strength(3.0), dot_strength(40.0)), (0.0, 0.0, 1.0));
        let mut p = Pixmap::new(12, 12).unwrap();
        dot(&mut p.as_mut(), 6.0, 6.0, 4.0);
        assert_eq!(p.pixel(6, 6).unwrap().red(), 255);
        assert!((0..12).all(|i| [(i, 0), (0, i), (i, 11), (11, i)].iter().all(|&(x, y)| p.pixel(x, y).unwrap().alpha() == 0)));
    }

    #[test]
    fn badges_come_and_go_and_then_let_the_app_sleep() {
        let mut tag = Tag::new(0.0, 0.0);
        let parts = [(None, "Copied".to_string())];
        let mut i = TagInput { x: 0.0, y: 0.0, vx: 0.0, parts: &parts, focus: Some((0.5, 700)), side: false, up: false, calm: false };
        for _ in 0..500 {
            tag.step(&i, 0.016);
        }
        assert!(tag.visible() && tag.at_rest(0.0, 0.0));
        (i.parts, i.focus) = (&[], None);
        for _ in 0..200 {
            tag.step(&i, 0.016);
        }
        assert!(!tag.visible() && tag.bounds(1.0, 1.0).is_none());
    }
}
