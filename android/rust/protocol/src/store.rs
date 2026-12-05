use std::path::PathBuf;
use std::sync::OnceLock;

const APP_DIR: &str = "HiShare";

fn local_appdata() -> Option<PathBuf> {
    std::env::var_os("LOCALAPPDATA").map(|b| PathBuf::from(b).join(APP_DIR))
}

fn exe_dir() -> Option<PathBuf> {
    let exe = std::env::current_exe().ok()?;
    exe.parent().map(|p| p.to_path_buf())
}

#[cfg(not(windows))]
static ANDROID_HOME: std::sync::Mutex<Option<PathBuf>> = std::sync::Mutex::new(None);

/// Android 上 `LOCALAPPDATA` 与 `current_exe()` 都不可写，应用私有目录由 JNI 层注入。
#[cfg(not(windows))]
pub fn set_home(dir: PathBuf) {
    let _ = std::fs::create_dir_all(&dir);
    if let Ok(mut slot) = ANDROID_HOME.lock() {
        *slot = Some(dir);
    }
}

#[cfg(not(windows))]
fn android_home() -> Option<PathBuf> {
    ANDROID_HOME.lock().ok().and_then(|slot| slot.clone())
}

pub fn home() -> PathBuf {
    static HOME: OnceLock<PathBuf> = OnceLock::new();
    HOME.get_or_init(|| {
        let dir = {
            #[cfg(not(windows))]
            {
                android_home()
            }
            #[cfg(windows)]
            {
                None::<PathBuf>
            }
        }
        .or_else(local_appdata)
        .or_else(exe_dir)
        .unwrap_or_else(|| PathBuf::from("."));
        let _ = std::fs::create_dir_all(&dir);
        dir
    })
    .clone()
}

pub fn path(name: &str) -> PathBuf {
    home().join(name)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn home_is_absolute_and_reused() {
        let a = home();
        let b = home();
        assert_eq!(a, b, "同一次运行必须固定");
        assert!(a.is_absolute(), "{}", a.display());
        assert!(a.exists(), "{}", a.display());
    }

    #[test]
    fn path_joins_under_home() {
        assert_eq!(path("a.log"), home().join("a.log"));
    }

    #[test]
    fn home_prefers_local_appdata() {
        let Some(expected) = local_appdata() else {
            return;
        };
        assert_eq!(home(), expected);
    }
}
