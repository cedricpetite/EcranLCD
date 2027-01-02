//! Text for the badges, drawn from the bundled Onest font.

use tiny_skia::{Path, PathBuilder};
use ttf_parser::{Face, OutlineBuilder, Tag};

pub struct Font(Face<'static>);

struct Pen {
    path: PathBuilder,
    x: f32,
    y: f32,
    k: f32,
}

impl Pen {
    fn at(&self, x: f32, y: f32) -> (f32, f32) {
        (self.x + x * self.k, self.y - y * self.k)
    }
}

impl OutlineBuilder for Pen {
    fn move_to(&mut self, x: f32, y: f32) {
        let p = self.at(x, y);
        self.path.move_to(p.0, p.1);
    }
    fn line_to(&mut self, x: f32, y: f32) {
        let p = self.at(x, y);
        self.path.line_to(p.0, p.1);
    }
    fn quad_to(&mut self, a: f32, b: f32, x: f32, y: f32) {
        let (c, p) = (self.at(a, b), self.at(x, y));
        self.path.quad_to(c.0, c.1, p.0, p.1);
    }
    fn curve_to(&mut self, a: f32, b: f32, c: f32, d: f32, x: f32, y: f32) {
        let (m, n, p) = (self.at(a, b), self.at(c, d), self.at(x, y));
        self.path.cubic_to(m.0, m.1, n.0, n.1, p.0, p.1);
    }
    fn close(&mut self) {
        self.path.close();
    }
}

impl Font {
    pub fn new() -> Self {
        let mut face = Face::parse(include_bytes!("../assets/Onest.ttf"), 0).expect("the bundled font is valid");
        face.set_variation(Tag::from_bytes(b"wght"), 650.0);
        Font(face)
    }

    fn advance(&self, c: char) -> f32 {
        self.0.glyph_index(c).and_then(|g| self.0.glyph_hor_advance(g)).unwrap_or(0) as f32
    }

    pub fn width(&self, text: &str, size: f32) -> f32 {
        text.chars().map(|c| self.advance(c)).sum::<f32>() * size / self.0.units_per_em() as f32
    }

    /// Text starting at `x`, centred on `y` by the height of its capitals.
    pub fn path(&self, text: &str, x: f32, y: f32, size: f32) -> Option<Path> {
        let k = size / self.0.units_per_em() as f32;
        let caps = self.0.capital_height().unwrap_or(700) as f32 * k;
        let mut pen = Pen { path: PathBuilder::new(), x, y: y + caps / 2.0, k };
        for c in text.chars() {
            if let Some(g) = self.0.glyph_index(c) {
                self.0.outline_glyph(g, &mut pen);
            }
            pen.x += self.advance(c) * k;
        }
        pen.path.finish()
    }
}
