TrackpadPlus 1.0.0
Companion app for the Apple Magic Trackpad on Windows
=====================================================

Features
- Three finger drag, like on a Mac
- Custom 3- and 4-finger swipe and tap gestures (hotkeys, mouse clicks, launch programs)
- Battery level in the tray icon, with a low-battery alert
- Live finger view
- Cursor speed and scrolling settings

It also works with laptop Precision Touchpads (ASUS, Dell, Lenovo and others).
For a laptop touchpad alone, skip the driver. Battery display is Magic Trackpad only.

Requirements
1. Windows 10 or 11, 64-bit
2. Apple Magic Trackpad 2 or the USB-C model, over Bluetooth or USB,
   or a laptop Precision Touchpad
3. (Magic Trackpad only) The free MagicTrackpad2ForWindows driver:
   https://github.com/vitoplantamura/MagicTrackpad2ForWindows
4. (Magic Trackpad only) Magic Utilities must NOT be installed (they conflict). Uninstall it and reboot first.

Install
1. (Magic Trackpad only) Install the driver and check that the cursor, tap and two-finger scroll work.
2. Run TrackpadPlus-Setup-1.0.0.exe. No admin rights needed.
   If SmartScreen says "Windows protected your PC", click "More info", then "Run anyway".
   The file is not code-signed; you can check it against SHA256SUMS.txt.
3. In Settings > Bluetooth & devices > Touchpad, set the three- and four-finger
   Swipes and Taps to "Nothing" so Windows gestures do not fire as well.

Use
Right-click the TrackpadPlus tray icon for Settings, Live view and the
three-finger-drag toggle. Three finger drag: put three fingers down and move.
After lifting, the drag stays held for 0.5 s so you can continue; click to release at once.

Uninstall
Settings > Apps > Installed apps > TrackpadPlus > Uninstall.

Reporting problems
Attach trackpadplus.log from %APPDATA%\TrackpadPlus.

Privacy
TrackpadPlus sends nothing off your computer and makes no network connections.
It stores only its settings and a log in %APPDATA%\TrackpadPlus.

License
MIT License (see LICENSE.txt). No warranty.
TrackpadPlus is not affiliated with, endorsed by, or sponsored by Apple Inc.
"Apple" and "Magic Trackpad" are trademarks of Apple Inc.
The MagicTrackpad2ForWindows driver is a separate project by Vito Plantamura.
