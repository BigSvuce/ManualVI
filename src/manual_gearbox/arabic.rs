//! Arabic in the game's own text (the garage's rows): the game draws each character as it comes, left to
//! right, and joins none, so an Arabic text is given as the letters' joined shapes (Unicode's presentation
//! forms) in the order they are seen, right to left; runs of Latin letters and digits inside it keep their own
//! order. The game's font has these letters only while an Arabic translation mod is in (its own font).
//!
//! On or off from the menu (menu.ini `garagear=1`): the rows' names, the sticker rows' and the stickers'.

use std::sync::atomic::{AtomicBool, Ordering::Relaxed};

static ON: AtomicBool = AtomicBool::new(false);

pub(crate) fn set_on(on: bool) {
    ON.store(on, Relaxed);
}

pub(crate) fn on() -> bool {
    ON.load(Relaxed)
}

/// A letter's shapes: alone, at the end of a word, at its start, in its middle (0: none, for letters that
/// join only the one before them).
fn forms(c: char) -> Option<[u32; 4]> {
    let f = |iso: u32, joins_next: bool| if joins_next { [iso, iso + 1, iso + 2, iso + 3] } else { [iso, iso + 1, 0, 0] };
    Some(match c {
        '\u{0621}' => [0xFE80, 0, 0, 0],
        '\u{0622}' => f(0xFE81, false),
        '\u{0623}' => f(0xFE83, false),
        '\u{0624}' => f(0xFE85, false),
        '\u{0625}' => f(0xFE87, false),
        '\u{0626}' => f(0xFE89, true),
        '\u{0627}' => f(0xFE8D, false),
        '\u{0628}' => f(0xFE8F, true),
        '\u{0629}' => f(0xFE93, false),
        '\u{062A}' => f(0xFE95, true),
        '\u{062B}' => f(0xFE99, true),
        '\u{062C}' => f(0xFE9D, true),
        '\u{062D}' => f(0xFEA1, true),
        '\u{062E}' => f(0xFEA5, true),
        '\u{062F}' => f(0xFEA9, false),
        '\u{0630}' => f(0xFEAB, false),
        '\u{0631}' => f(0xFEAD, false),
        '\u{0632}' => f(0xFEAF, false),
        '\u{0633}' => f(0xFEB1, true),
        '\u{0634}' => f(0xFEB5, true),
        '\u{0635}' => f(0xFEB9, true),
        '\u{0636}' => f(0xFEBD, true),
        '\u{0637}' => f(0xFEC1, true),
        '\u{0638}' => f(0xFEC5, true),
        '\u{0639}' => f(0xFEC9, true),
        '\u{063A}' => f(0xFECD, true),
        '\u{0641}' => f(0xFED1, true),
        '\u{0642}' => f(0xFED5, true),
        '\u{0643}' => f(0xFED9, true),
        '\u{0644}' => f(0xFEDD, true),
        '\u{0645}' => f(0xFEE1, true),
        '\u{0646}' => f(0xFEE5, true),
        '\u{0647}' => f(0xFEE9, true),
        '\u{0648}' => f(0xFEED, false),
        '\u{0649}' => f(0xFEEF, false),
        '\u{064A}' => f(0xFEF1, true),
        '\u{067E}' => f(0xFB56, true),
        '\u{0686}' => f(0xFB7A, true),
        '\u{0698}' => f(0xFB8A, false),
        '\u{06A9}' => f(0xFB8E, true),
        '\u{06AF}' => f(0xFB92, true),
        '\u{06CC}' => f(0xFBFC, true),
        _ => return None,
    })
}

/// Lam with an alef after it: one shape (alone, at the end).
fn lam_alef(alef: char) -> Option<[u32; 2]> {
    Some(match alef {
        '\u{0622}' => [0xFEF5, 0xFEF6],
        '\u{0623}' => [0xFEF7, 0xFEF8],
        '\u{0625}' => [0xFEF9, 0xFEFA],
        '\u{0627}' => [0xFEFB, 0xFEFC],
        _ => return None,
    })
}

/// Marks over and under the letters: left out (the font may not have them, and they do not join).
fn is_mark(c: char) -> bool {
    matches!(c, '\u{064B}'..='\u{0652}' | '\u{0670}')
}

fn joins_next(c: char) -> bool {
    c == '\u{0640}' || forms(c).is_some_and(|f| f[2] != 0)
}

fn joins_prev(c: char) -> bool {
    c == '\u{0640}' || forms(c).is_some_and(|f| f[1] != 0)
}

fn is_arabic(c: char) -> bool {
    matches!(c, '\u{0600}'..='\u{06FF}' | '\u{FB50}'..='\u{FDFF}' | '\u{FE70}'..='\u{FEFF}')
}

/// The letters in their joined shapes, still in reading order.
fn join(text: &str) -> Vec<char> {
    let cs: Vec<char> = text.chars().filter(|&c| !is_mark(c)).collect();
    let mut out = Vec::with_capacity(cs.len());
    let mut i = 0;
    while i < cs.len() {
        let c = cs[i];
        let before = i > 0 && joins_next(cs[i - 1]);
        if c == '\u{0644}'
            && let Some(la) = cs.get(i + 1).and_then(|&a| lam_alef(a))
        {
            out.push(char::from_u32(la[usize::from(before)]).unwrap_or(c));
            i += 2;
            continue;
        }
        let Some(f) = forms(c) else {
            out.push(c);
            i += 1;
            continue;
        };
        let after = f[2] != 0 && cs.get(i + 1).is_some_and(|&n| joins_prev(n));
        let shape = match (before && f[1] != 0, after) {
            (false, false) => f[0],
            (true, false) => f[1],
            (false, true) => f[2],
            (true, true) => f[3],
        };
        out.push(char::from_u32(shape).unwrap_or(c));
        i += 1;
    }
    out
}

/// What a bracket is when read the other way.
fn mirror(c: char) -> char {
    match c {
        '(' => ')',
        ')' => '(',
        '[' => ']',
        ']' => '[',
        '<' => '>',
        '>' => '<',
        '{' => '}',
        '}' => '{',
        _ => c,
    }
}

/// `text` as the game must be given it: unchanged when it has no Arabic, else joined and in seen order.
pub(crate) fn shape(text: &str) -> String {
    if !text.chars().any(is_arabic) {
        return text.to_string();
    }
    let cs = join(text);
    // Each character's side: Latin letters and digits left to right, Arabic right to left; spaces and marks
    // between two left-to-right ones go with them, any other with the Arabic.
    let strong_ltr = |c: char| c.is_ascii_alphanumeric() || (c.is_alphanumeric() && !is_arabic(c));
    let n = cs.len();
    let mut ltr = vec![false; n];
    for i in 0..n {
        ltr[i] = if strong_ltr(cs[i]) {
            true
        } else if is_arabic(cs[i]) {
            false
        } else {
            let prev = cs[..i].iter().rev().find(|&&c| strong_ltr(c) || is_arabic(c)).is_some_and(|&c| strong_ltr(c));
            let next = cs[i + 1..].iter().find(|&&c| strong_ltr(c) || is_arabic(c)).is_some_and(|&c| strong_ltr(c));
            prev && next
        };
    }
    // Runs, last first; an Arabic run's characters backwards, a Latin run's as they are.
    let mut runs: Vec<(bool, Vec<char>)> = Vec::new();
    for (i, &c) in cs.iter().enumerate() {
        match runs.last_mut() {
            Some((l, run)) if *l == ltr[i] => run.push(c),
            _ => runs.push((ltr[i], vec![c])),
        }
    }
    let mut out = String::with_capacity(text.len() * 2);
    for (l, run) in runs.into_iter().rev() {
        if l {
            out.extend(run);
        } else {
            out.extend(run.into_iter().rev().map(mirror));
        }
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn latin_text_is_left_alone() {
        assert_eq!(shape("Front Window Custom"), "Front Window Custom");
    }

    #[test]
    fn a_word_is_joined_and_turned() {
        // "باب": beh initial, alef final (joins only back), beh alone; seen right to left.
        assert_eq!(shape("باب"), "\u{FE8F}\u{FE8E}\u{FE91}");
    }

    #[test]
    fn lam_alef_is_one_shape() {
        // "سلام": seen as meem alone (the alef before it joins nothing after), lam-alef final, seen initial.
        assert_eq!(shape("سلام"), "\u{FEE1}\u{FEFC}\u{FEB3}");
    }

    #[test]
    fn latin_inside_arabic_keeps_its_order() {
        let s = shape("ملصق GT 6");
        assert!(s.starts_with("GT 6 "), "{s}");
    }
}
