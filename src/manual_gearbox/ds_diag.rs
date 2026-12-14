//! Test only (feature `shop-diag`): every DirectStorage read the game asks for, logged to
//! `logs\manual6-ds.txt` (offset, sizes, options, destination), as [`super::stickers`] sees them.

use std::io::Write;
use std::sync::Mutex;

static LOG: Mutex<Option<std::fs::File>> = Mutex::new(None);

pub(crate) fn request(req: *const u8) {
    // SAFETY: the game's 0x48-byte request, as the caller has it.
    let (options, dest, dsize, source, offset, ssize) = unsafe {
        (
            (req as *const u64).read_unaligned(),
            (req.add(8) as *const u64).read_unaligned(),
            (req.add(0x18) as *const u32).read_unaligned(),
            (req.add(0x20) as *const u64).read_unaligned(),
            (req.add(0x28) as *const u64).read_unaligned(),
            (req.add(0x30) as *const u32).read_unaligned(),
        )
    };
    let ms = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map_or(0, |d| d.as_millis());
    let mut g = LOG.lock().unwrap_or_else(|e| e.into_inner());
    if g.is_none() {
        *g = std::fs::File::create(super::shop_diag::logs().join("manual6-ds.txt")).ok();
    }
    if let Some(f) = g.as_mut() {
        let _ = writeln!(f, "{ms} src={source:x} off={offset:x} ssize={ssize:x} dst={dest:x}+{dsize:x} opt={options:x}");
    }
}
