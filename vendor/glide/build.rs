//! Puts the icon and version into both programs.

use std::path::{Path, PathBuf};
use std::{env, fs, process::Command};

fn main() {
    println!("cargo:rerun-if-changed=assets/glide.ico");
    let out = env::var("OUT_DIR").unwrap();
    let version = env::var("CARGO_PKG_VERSION").unwrap();
    let numbers = version.replace('.', ",");
    let texts = [("ProductName", "Glide"), ("FileDescription", "Glide"), ("LegalCopyright", "MIT licence"), ("ProductVersion", &version)];
    let texts: String = texts.iter().map(|(k, v)| format!("VALUE \"{k}\", \"{v}\"\n")).collect();
    let rc = format!(
        "1 ICON \"glide.ico\"\n1 VERSIONINFO\nFILEVERSION {numbers},0\nPRODUCTVERSION {numbers},0\nBEGIN\n\
         BLOCK \"StringFileInfo\"\nBEGIN\nBLOCK \"040904b0\"\nBEGIN\n{texts}END\nEND\n\
         BLOCK \"VarFileInfo\"\nBEGIN\nVALUE \"Translation\", 0x409, 1200\nEND\nEND\n"
    );
    fs::copy("assets/glide.ico", Path::new(&out).join("glide.ico")).unwrap();
    fs::write(Path::new(&out).join("glide.rc"), rc).unwrap();
    // run inside the folder with bare names: windres breaks on spaces in paths
    if env::var("CARGO_CFG_TARGET_ENV").is_ok_and(|e| e == "msvc") {
        let done = Command::new(sdk_rc()).args(["/nologo", "/fo", "glide.res", "glide.rc"]).current_dir(&out).status();
        assert!(done.is_ok_and(|s| s.success()), "rc.exe (part of the Windows SDK) is needed");
        println!("cargo:rustc-link-arg-bins={out}/glide.res");
    } else {
        let done = Command::new("windres").args(["glide.rc", "glide.o"]).current_dir(&out).status();
        assert!(done.is_ok_and(|s| s.success()), "windres (part of MinGW) must be on the PATH");
        println!("cargo:rustc-link-arg-bins={out}/glide.o");
    }
}

/// The newest resource compiler of the Windows SDK, or whichever is on the PATH.
fn sdk_rc() -> PathBuf {
    let kits = env::var("ProgramFiles(x86)").map(|p| Path::new(&p).join("Windows Kits/10/bin")).unwrap_or_default();
    let versions = fs::read_dir(kits).into_iter().flatten().flatten().map(|d| d.path().join("x64/rc.exe"));
    versions.filter(|p| p.is_file()).max().unwrap_or_else(|| "rc.exe".into())
}
