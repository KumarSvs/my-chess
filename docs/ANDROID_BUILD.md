# Install Chess Kingdom on your Samsung tablet and Nothing phone

This builds a personal APK and installs it on your own devices. It is not for the Play Store. Do the one-time setup (steps 1 to 3) once; after that, each new build is steps 4 and 5.

Versions below come from Godot's official guide for 4.5: <https://docs.godotengine.org/en/4.5/tutorials/export/exporting_for_android.html>. C# export to Android is supported but still marked experimental.

## 1. Install the Android tools (one time)

1. **JDK 17** (OpenJDK 17 or newer), for example Temurin: <https://adoptium.net>. Note the install folder, for example `C:\Program Files\Eclipse Adoptium\jdk-17...`.
2. **Android SDK.** Easiest is Android Studio: <https://developer.android.com/studio>. Open it once, then **More Actions > SDK Manager**:
   - **SDK Platforms:** tick **Android 15 (API 35)**.
   - **SDK Tools** (tick "Show Package Details" to pick versions): **Android SDK Build-Tools 35.0.0**, **Android SDK Command-line Tools (latest)**, **Android SDK Platform-Tools**, **CMake 3.10.2.4988404**, **NDK (Side by side) 28.1.13356709**.
   - Note the **Android SDK Location** at the top (usually `C:\Users\<you>\AppData\Local\Android\Sdk`).
3. Command-line alternative to the SDK Manager step, run in a terminal:
   `sdkmanager --sdk_root=<android_sdk_path> "platform-tools" "build-tools;35.0.0" "platforms;android-35" "cmdline-tools;latest" "cmake;3.10.2.4988404" "ndk;28.1.13356709"`

## 2. Create a debug keystore (one time)

Android requires every APK to be signed. For personal installs a debug key is fine. In a terminal (use the JDK's `bin` folder if `keytool` isn't found):

    keytool -keyalg RSA -genkeypair -alias androiddebugkey -keypass android -keystore debug.keystore -storepass android -dname "CN=Android Debug,O=Android,C=US" -validity 9999 -deststoretype pkcs12

Keep `debug.keystore` somewhere permanent, for example `C:\Users\<you>\.android\debug.keystore`. Do not put it in the repository.

## 3. Tell Godot where things are (one time)

1. Open the project in Godot (`game/project.godot`).
2. **Editor > Editor Settings**, then scroll to **Export > Android**.
3. Set **Java SDK Path** (the JDK folder), **Android SDK Path** (the SDK location), **Debug Keystore** (the file from step 2), **Debug Keystore User** = `androiddebugkey` and **Debug Keystore Pass** = `android`.
4. Godot may offer to download Android export templates the first time: **Project > Export** shows a prompt, or use **Editor > Manage Export Templates > Download and Install**.

## 4. Export the APK

1. **Project > Export... > Add... > Android**.
2. In the preset on the right:
   - **Unique Name**: something like `com.chesskingdom.game` (letters and dots only).
   - **Architectures**: tick **arm64-v8a** only (your tablet and phone are 64-bit ARM); untick the others to keep the APK small.
   - Leave **Use Gradle Build** off first. If Godot's checklist at the bottom of the window says a build template is needed, use **Project > Install Android Build Template**, then tick it.
   - Keep **Export With Debug** ticked.
3. Fix anything the red messages at the bottom of the window ask for, then click **Export Project**, choose a folder outside the repository (for example `D:\LEE\builds\chesskingdom-debug.apk`) and save.

## 5. Install on the devices

On each device (Samsung tablet and Nothing Phone):

1. Open **Settings > About phone/tablet**, tap **Build number** seven times to enable Developer options.
2. Turn on **Developer options > USB debugging**.

Then pick one way to install:

- **USB, one click (best while testing):** plug the device in, allow the debugging prompt on screen. In Godot's top-right corner a small Android icon appears (**One-click Deploy**). Click it and the game installs and starts.
- **Copy the file:** copy the `.apk` to the device (USB cable, Google Drive, or email to yourself), open it from the **Files** app, and allow **Install unknown apps** for that app when Android asks.

## If something goes wrong

- Godot's red export errors usually name the missing item (JDK path, SDK path, keystore, NDK). Fix the item and export again.
- If the game installs but shows a black screen or closes, run it with USB debugging and send Claude the error text. In Godot, run it with one-click deploy, then copy the red lines from the **Debugger > Errors** tab.
- Tap targets, the 3D board and voice all need checking on the real device. Please note anything that feels slow or too small.

## What to check on the device

1. Does the board fit the whole screen, with the letters and numbers visible, on both the tablet and the phone?
2. Do taps and drags pick the right square?
3. Does Hoot speak, and is the voice acceptable? (Use **Change Hoot's voice**.)
4. Is animation smooth? If it stutters, use the **View** button for the flat 2D view and tell Claude, since the 3D shadows can be turned down.
