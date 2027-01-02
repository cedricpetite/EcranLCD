//! Everything Glide says. The texts are in ui/words, one "name text" line each.

use crate::settings::{LANGUAGE, get};
use windows_sys::Win32::Globalization::GetUserDefaultUILanguage;
use windows_sys::Win32::UI::WindowsAndMessaging::{MB_RIGHT, MB_RTLREADING};

const ENGLISH: &str = include_str!("../ui/words/en.txt");

struct Language {
    /// The number Windows has for it.
    windows: u16,
    code: &'static str,
    /// What it calls itself, so that everyone finds their own.
    name: &'static str,
    right_to_left: bool,
    words: &'static str,
}

const fn left_to_right(windows: u16, code: &'static str, name: &'static str, words: &'static str) -> Language {
    Language { windows, code, name, right_to_left: false, words }
}

/// In the order of the setting, so a new one goes to the end. It also needs one more for the setting.
const LANGUAGES: [Language; 18] = [
    left_to_right(0x09, "en", "English", ENGLISH),
    Language { windows: 0x01, code: "ar", name: "العربية", right_to_left: true, words: include_str!("../ui/words/ar.txt") },
    left_to_right(0x0A, "es", "Español", include_str!("../ui/words/es.txt")),
    left_to_right(0x16, "pt", "Português", include_str!("../ui/words/pt.txt")),
    left_to_right(0x0C, "fr", "Français", include_str!("../ui/words/fr.txt")),
    left_to_right(0x07, "de", "Deutsch", include_str!("../ui/words/de.txt")),
    left_to_right(0x10, "it", "Italiano", include_str!("../ui/words/it.txt")),
    left_to_right(0x1F, "tr", "Türkçe", include_str!("../ui/words/tr.txt")),
    left_to_right(0x19, "ru", "Русский", include_str!("../ui/words/ru.txt")),
    left_to_right(0x22, "uk", "Українська", include_str!("../ui/words/uk.txt")),
    left_to_right(0x15, "pl", "Polski", include_str!("../ui/words/pl.txt")),
    left_to_right(0x21, "id", "Bahasa Indonesia", include_str!("../ui/words/id.txt")),
    left_to_right(0x2A, "vi", "Tiếng Việt", include_str!("../ui/words/vi.txt")),
    left_to_right(0x39, "hi", "हिन्दी", include_str!("../ui/words/hi.txt")),
    left_to_right(0x45, "bn", "বাংলা", include_str!("../ui/words/bn.txt")),
    left_to_right(0x04, "zh-Hans", "简体中文", include_str!("../ui/words/zh.txt")),
    left_to_right(0x11, "ja", "日本語", include_str!("../ui/words/ja.txt")),
    left_to_right(0x12, "ko", "한국어", include_str!("../ui/words/ko.txt")),
];

fn lines(file: &'static str) -> impl Iterator<Item = (&'static str, &'static str)> {
    file.lines().filter(|l| !l.starts_with('#')).filter_map(|l| l.split_once(' '))
}

fn find(file: &'static str, name: &str) -> Option<&'static str> {
    lines(file).find(|l| l.0 == name).map(|l| l.1)
}

/// What Windows speaks if Glide can, or else English.
pub fn windows_language() -> u32 {
    speaks(unsafe { GetUserDefaultUILanguage() })
}

fn speaks(windows: u16) -> u32 {
    if matches!(windows, 0x0404 | 0x0C04 | 0x1404) {
        return 0; // traditional Chinese, which Glide cannot write
    }
    LANGUAGES.iter().position(|l| l.windows == windows & 0x3FF).unwrap_or(0) as u32 // without the country
}

/// The language Glide speaks.
fn language() -> &'static Language {
    &LANGUAGES[get(LANGUAGE) as usize]
}

/// Whether it is read from right to left.
pub fn right_to_left() -> bool {
    language().right_to_left
}

/// The same for a message box.
pub fn box_side() -> u32 {
    if right_to_left() { MB_RTLREADING | MB_RIGHT } else { 0 }
}

fn text(words: &'static str, name: &'static str) -> &'static str {
    find(words, name).or_else(|| find(ENGLISH, name)).unwrap_or(name)
}

/// The text with this name, in English when the language does not have it.
pub fn word(name: &'static str) -> &'static str {
    text(language().words, name)
}

/// The same for Windows.
pub fn wide(name: &'static str) -> Vec<u16> {
    word(name).encode_utf16().chain([0]).collect()
}

/// All of them for the page, as a script.
pub fn script() -> String {
    let all: String = lines(ENGLISH).map(|(name, _)| format!("{name}:{:?},", word(name))).collect();
    let (chosen, l) = (get(LANGUAGE), language());
    let way = if l.right_to_left { "rtl" } else { "ltr" };
    let names = LANGUAGES.each_ref().map(|l| l.name);
    format!("var WORDS={{{all}}},LANGUAGES={names:?},LANGUAGE={chosen},CODE='{}',WAY='{way}'", l.code)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn every_name_has_one_text() {
        let all: Vec<_> = lines(ENGLISH).collect();
        for (i, (name, text)) in all.iter().enumerate() {
            assert!(name.chars().all(|c| c.is_ascii_lowercase() || c == '_'), "{name:?} is no name");
            assert!(!text.trim().is_empty() && !text.contains(['<', '&']), "{name} would upset the page");
            assert!(all[..i].iter().all(|a| a.0 != *name), "{name} is there twice");
        }
    }

    /// A name that is asked for needs a text, and a text that nobody asks for can go.
    #[test]
    fn the_names_in_use_are_the_names_in_the_file() {
        let page = include_str!("../ui/panel.html");
        let code = [include_str!("main.rs"), include_str!("sense.rs"), include_str!("panel.rs")].concat();
        let after = |source: &str, before: &str| -> Vec<String> {
            let starts = source.match_indices(before).filter(|(i, _)| !source.as_bytes()[i - 1].is_ascii_alphanumeric());
            starts.filter_map(|(i, _)| source[i + before.len()..].split(['"', '\'']).next()).map(String::from).collect()
        };
        let in_page = ["data-t=\"", "data-label=\"", "data-title=\"", "t('"].map(|b| after(page, b));
        let in_code = ["word(\"", "wide(\""].map(|b| after(&code, b));
        for name in in_page.iter().chain(&in_code).flatten() {
            assert!(find(ENGLISH, name).is_some(), "{name} has no text");
        }
        for (name, _) in lines(ENGLISH) {
            let used = ['"', '\''].iter().any(|q| [page, &code].iter().any(|s| s.contains(&format!("{q}{name}{q}"))));
            assert!(used, "nobody asks for {name}");
        }
    }

    /// What a language has is asked for, and keeps what Glide fills in.
    #[test]
    fn every_language_fits_the_english() {
        let braces = |text: &str| -> Vec<String> {
            let mut all: Vec<_> = text.split('{').skip(1).filter_map(|p| p.split('}').next()).map(String::from).collect();
            all.sort();
            all
        };
        for l in &LANGUAGES {
            let all: Vec<_> = lines(l.words).collect();
            for (i, (name, text)) in all.iter().enumerate() {
                let english = find(ENGLISH, name).unwrap_or_else(|| panic!("{}: nobody asks for {name}", l.code));
                assert_eq!(braces(text), braces(english), "{}: {name}", l.code);
                assert!(!text.trim().is_empty() && !text.contains(['<', '&']), "{}: {name} would upset the page", l.code);
                assert!(all[..i].iter().all(|a| a.0 != *name), "{}: {name} is there twice", l.code);
            }
        }
        assert_eq!(crate::settings::KEYS[LANGUAGE].3 as usize + 1, LANGUAGES.len());
    }

    /// Windows has only so much room for the texts of the icon near the clock, and one place of it is for the end.
    #[test]
    fn the_texts_near_the_clock_fit() {
        for l in &LANGUAGES {
            for (name, most) in [("tip", 127)] {
                let long = text(l.words, name).encode_utf16().count();
                assert!(long <= most, "{}: {name} has {long} of {most}", l.code);
            }
        }
    }

    /// The badges are drawn letter by letter, so their font needs every one of them.
    #[test]
    fn the_badges_can_be_drawn() {
        let font = ttf_parser::Face::parse(include_bytes!("../assets/Onest.ttf"), 0).unwrap();
        for l in &LANGUAGES {
            for (name, text) in lines(l.words).filter(|t| t.0.starts_with("badge_")) {
                assert!(text.chars().all(|c| font.glyph_index(c).is_some()), "{}: {name} {text}", l.code);
            }
        }
    }

    #[test]
    fn windows_chooses_the_language() {
        let code = |windows| LANGUAGES[speaks(windows) as usize].code;
        assert_eq!([0x0409, 0x0809, 0x0845, 0x0416, 0x0C01].map(code), ["en", "en", "bn", "pt", "ar"]);
        assert_eq!([0x0804, 0x0404, 0x041D].map(code), ["zh-Hans", "en", "en"]); // traditional Chinese, Swedish
    }

    #[test]
    fn a_missing_text_is_english() {
        assert_eq!(find("size Boyut\n# quit no\n", "quit"), None);
        assert_eq!(find("size Boyut", "size"), Some("Boyut"));
        assert_eq!(text("size Boyut", "size"), "Boyut");
        assert_eq!(text("size Boyut", "quit"), "Quit");
    }
}
