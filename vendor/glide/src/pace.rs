//! When to draw. Windows puts a frame together once per refresh, so a mouse position read right after one waits
//! almost a whole refresh until it is seen. This waits first, and reads it just in time for the next one.

use std::ptr::{null, null_mut};
use windows_sys::Win32::Foundation::HANDLE;
use windows_sys::Win32::Graphics::Dwm::*;
use windows_sys::Win32::System::Performance::*;
use windows_sys::Win32::System::Threading::*;

/// Kept free before the next frame, in seconds: waking up is not exact, and Windows needs a moment as well.
const SPARE: f64 = 0.0025;

pub struct Pace {
    timer: HANDLE,
    /// How long the slowest of the recent frames took to draw, in seconds.
    work: f64,
    ticks: f64,
    /// The last frame was shown just now, so the next one is not due yet.
    flowing: bool,
}

impl Pace {
    pub fn new() -> Self {
        let mut ticks = 1;
        // without this kind of timer (before Windows 10 1803) waiting is too coarse, so then nothing waits
        let timer = unsafe {
            QueryPerformanceFrequency(&mut ticks);
            CreateWaitableTimerExW(null(), null(), CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, TIMER_ALL_ACCESS)
        };
        Pace { timer, work: 0.002, ticks: ticks as f64, flowing: false }
    }

    /// Lets Windows show what was just drawn, which took `work` seconds.
    pub fn show(&mut self, work: f64) {
        self.work = slowest(self.work, work);
        unsafe {
            if DwmFlush() == 0 {
                self.flowing = true;
            } else {
                Sleep(8);
            }
        }
    }

    /// Returns when it is time to draw again. At once after a rest: then the mouse has only just begun to move.
    pub fn wait(&mut self) {
        if !std::mem::take(&mut self.flowing) || self.timer.is_null() {
            return;
        }
        unsafe {
            let mut t: DWM_TIMING_INFO = std::mem::zeroed();
            t.cbSize = size_of::<DWM_TIMING_INFO>() as u32;
            let mut now = 0;
            if DwmGetCompositionTimingInfo(null_mut(), &mut t) != 0 || QueryPerformanceCounter(&mut now) == 0 {
                return;
            }
            let since = (now - t.qpcVBlank as i64) as f64 / self.ticks;
            let Some(pause) = pause(since, t.qpcRefreshPeriod as f64 / self.ticks, self.work) else { return };
            // negative: from now on, in steps of 100 ns
            let due = -(pause * 1e7) as i64;
            if SetWaitableTimer(self.timer, &due, 0, None, null(), 0) != 0 {
                WaitForSingleObject(self.timer, 50);
            }
        }
    }
}

/// One slow frame is remembered for a while, so that the next one like it is not late.
fn slowest(before: f64, now: f64) -> f64 {
    now.max(before * 0.985).min(0.05)
}

/// How long to wait, `since` seconds after a refresh (or before one, when negative). None when there is no time to.
fn pause(since: f64, period: f64, work: f64) -> Option<f64> {
    if !(0.001..0.1).contains(&period) {
        return None;
    }
    let left = period - since.rem_euclid(period);
    // above 160 Hz that would eat most of the frame, and nothing would wait at all
    let spare = SPARE.min(period * 0.4);
    Some(left - work - spare).filter(|p| *p > 0.0003)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn drawing_starts_as_late_as_it_can_and_never_too_late() {
        for hz in [30.0, 60.0, 144.0, 165.0, 360.0] {
            let period = 1.0 / hz;
            for work in [0.0002, 0.001, 0.004, 0.02] {
                // Windows sometimes names a refresh that is long over or still to come
                for since in [0.0f64, 0.0002, period * 0.9, period * 7.3, -period * 0.4] {
                    let left = period - since.rem_euclid(period);
                    let spare = SPARE.min(period * 0.4);
                    match pause(since, period, work) {
                        Some(p) => assert!(p > 0.0 && (left - p - work - spare).abs() < 1e-9),
                        None => assert!(left - work - spare <= 0.0003 + 1e-9),
                    }
                }
            }
        }
        assert_eq!(pause(0.0, 0.0, 0.001), None, "no refresh rate known");
        assert_eq!(pause(0.0, f64::NAN, 0.001), None);
    }

    #[test]
    fn a_slow_frame_is_remembered_and_forgotten() {
        let mut work = slowest(0.001, 0.004);
        assert_eq!(work, 0.004);
        (0..20).for_each(|_| work = slowest(work, 0.001));
        assert!(work > 0.0025);
        (0..200).for_each(|_| work = slowest(work, 0.001));
        assert_eq!(work, 0.001);
        assert_eq!(slowest(0.001, 9.0), 0.05);
    }
}
