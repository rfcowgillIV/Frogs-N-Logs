"""Release notes for the App builds workflow (added Nov 2026): how to install on each device."""
import sys

version = sys.argv[1] if len(sys.argv) > 1 else "1.0.0"
failed = (sys.argv[2] if len(sys.argv) > 2 else "").split()

# What's new, by version (leave a version out and the section doesn't show).
NEW = {
    "1.8.0": """
## What's new

- **Chapter 2, The Long Way Home:** eight new places, from River Run to the County Fair, and a second boss
- **Play together:** 2 to 4 frogs on one screen, as a team or against each other, with robot frogs to fill in
- **Fair games:** Tongue Targets, Roll With It and Moon Bounce
- **Critter scrapbook:** 42 creatures and treasures to find
- **Endless Hop,** and playing as Biscuit, Marmalade or Shadow
- **Ten patterned frogs,** hats that look like hats, and a picture of everything in the shop
- **Photo mode:** pause, pick a pose, a look and a border, and take the frog's picture
- **An original soundtrack** and all new sounds
- Later pond levels have more flies you can actually reach
""",
}

print(f"""# Frogs-N-Logs {version}

Play in your browser any time: https://rfcowgilliv.github.io/Frogs-N-Logs/
{NEW.get(version, "")}
These are free test builds. They aren't in any app store yet, so your device will ask you to
confirm the first time you open them.

| Device | Download | How to install |
|---|---|---|
| **Android** phone or tablet | `Frogs-N-Logs-Android.apk` | Open the file on the device. If asked, allow your browser or Files app to "install unknown apps", then tap Install. |
| **Windows** PC | `Frogs-N-Logs-Windows.zip` | Unzip, then run `Frogs-N-Logs.exe`. If Windows shows "Windows protected your PC", click **More info > Run anyway**. |
| **Mac** (Apple silicon or Intel) | `Frogs-N-Logs-Mac.zip` | Unzip, drag the app to Applications, then **right-click > Open** the first time (or System Settings > Privacy & Security > Open Anyway). |
| **Linux** | `Frogs-N-Logs-Linux.tar.gz` | Extract, then run `./Frogs-N-Logs.x86_64`. |
| **iPhone / iPad** | `Frogs-N-Logs-iOS-Xcode.zip` | An Xcode project, for signing with an Apple Developer account (TestFlight / App Store). |
| **Apple TV** | `Frogs-N-Logs-AppleTV-Xcode.zip` | An Xcode project, for signing with an Apple Developer account (TestFlight / App Store). Plays with the Siri Remote or a game controller. |
| Apple TV simulator (Mac) | `Frogs-N-Logs-AppleTV-Simulator.zip` | Try it on a Mac without an Apple TV: unzip, open Xcode's Simulator with an Apple TV, and drag the app onto it. |

Apps can run faster than the web version: in Pause > Graphics, choose **Frame rate > Match screen**
for 120 FPS on 120 Hz screens (or 144/240 on fast monitors).

Credits for the art, music and sounds: see CREDITS.md, or Credits on the title screen.
""")
if failed:
    print(f"\n> Not in this release (build failed): {', '.join(failed)}")
