# Running the prototype (Pop!_OS / Linux → Editor + Web)

This repo is **C# scripts only**. To run anything you need Unity installed locally. The
`PrototypeBootstrap` script builds a playable scene from primitives (no art/prefabs), so you can
see the core runner working and ship a **WebGL (browser) build**.

> **iOS is NOT possible from this Linux machine.** Building for iPhone requires a Mac + Xcode
> (Apple restriction). From Pop!_OS your device options are **Android** or **Web**. See the bottom.

---

## 1. Install Unity (one time, ~10 GB)

```bash
# Unity Hub on Pop!_OS (Ubuntu 22.04 base):
wget -qO - https://hub.unity3d.com/linux/keys/public | gpg --dearmor | sudo tee /usr/share/keyrings/Unity_Technologies_ApS.gpg > /dev/null
sudo sh -c 'echo "deb [signed-by=/usr/share/keyrings/Unity_Technologies_ApS.gpg] https://hub.unity3d.com/linux/repository/deb stable main" > /etc/apt/sources.list.d/unityhub.list'
sudo apt update && sudo apt install unityhub
```

Open **Unity Hub** → sign in (free personal license is fine) → **Installs → Install Editor →
Unity 2023 LTS (2023.2.x or newer)**. In the modules step, tick **WebGL Build Support** (and
**Android Build Support** if you want to sideload to a phone).

## 2. Create the project and add the code

1. Unity Hub → **New project → "3D (Built-In Render Pipeline)"** (the prototype doesn't need URP;
   you can switch to URP later for the HD visuals). Name it `SubwaySurfer`.
2. Quit Unity. In a terminal, copy this repo's code into the new project:

   ```bash
   cp -r /home/silver/Jeevan-Projects/subwaysurfer/Assets/_Game  /path/to/SubwaySurfer/Assets/
   ```
3. Reopen the project. Unity compiles the scripts (watch the **Console**; it should be clean).
   - If you see errors about `UnityEngine.TestRunner` / NUnit, your project is missing the Test
     Framework package — either install **Window → Package Manager → Unity Test Framework**, or
     just delete `Assets/_Game/Tests/` (the game doesn't need it to run).

## 3. Press Play

1. Create an empty scene (**File → New Scene → Basic / Empty**), save it as `Prototype.unity`.
2. In the Hierarchy: **right-click → Create Empty**, name it `Bootstrap`.
3. With `Bootstrap` selected, **Add Component → Prototype Bootstrap**.
4. Press **▶ Play**.

You should see a blue capsule running forward over a grey track, dodging red cubes, with a
SCORE / distance / coins / hits HUD (IMGUI). **Controls:** `← →` change lane, `↑` or `Space`
jump, `↓` slide. Run into 3 cubes → GAME OVER.

> Can't compile here on my end (no Unity on this box), so if the first compile flags a stray
> error, paste the Console text and I'll fix it — the logic is wired, it'd be a mechanical fix.

## 4. Build for Web (your viable "device" target on Linux)

1. **File → Build Settings → WebGL → Switch Platform** (first switch takes a while).
2. **Add Open Scenes** so `Prototype` is in the list.
3. **Build**, pick an output folder, e.g. `~/subwaysurfer-web`.
4. Serve it (WebGL won't run from `file://`):

   ```bash
   cd ~/subwaysurfer-web && python3 -m http.server 8080
   # open http://localhost:8080 in Chrome/Firefox
   ```

Keyboard controls work in the desktop browser; touch swipes work on a touchscreen.

---

## Android (optional, works from Linux)

With **Android Build Support** + SDK/NDK installed via Hub: **Build Settings → Android → Switch
Platform**, enable **USB debugging** on the phone, plug in, then **Build And Run**.

## iOS (requires a Mac — cannot be done here)

You'd need: a macOS machine, Unity with **iOS Build Support**, and Xcode. Flow there is: Build
Settings → iOS → Build → open the generated Xcode project → set your Apple signing team → Run on a
connected iPhone. None of this is possible from Pop!_OS. If you only have this Linux box, ship to
**Web or Android**, or use a Mac / a macOS cloud-CI (e.g. Unity Cloud Build, Codemagic) for iOS.

## What the prototype does NOT include (by design)

It exercises the real `PlayerController`, track spawner, collision, camera, and scoring with
primitives. The avatar creator, UI Toolkit screens, powerup/coin spawning, FMOD, Firebase, and
IAP are all coded but need authored assets/scenes to come alive — that's the editor work described
in `README.md`.
