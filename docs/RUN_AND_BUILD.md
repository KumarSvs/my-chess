# Run on PC and build the Android APK

The game is a Godot 4.5 (.NET edition) project in `game/`. It uses the rules engine in `src/Chess.Core`.

## 1. Install the tools (one time)

1. **Godot 4.5.x, .NET edition** (the download labelled ".NET", not the standard one): <https://godotengine.org/download/archive/4.5-stable/>
2. **.NET SDK 8.0 or newer**: <https://dotnet.microsoft.com/download>
3. Optional but recommended: Visual Studio Code or JetBrains Rider for editing C#.

## 2. Run it on your PC

1. Start Godot, choose **Import**, and select `game/project.godot`.
2. Wait for the first build to finish (the bottom panel shows "Build" output).
3. Press **F5** (Play). You should see the board and Hoot's first lesson text on the right.

If the build fails, copy the red error text from Godot's **Output** or **.NET build** panel and send it to Claude.

## 3. Run the rules tests (optional)

From the repository root: `dotnet test`

## 4. Build the Android APK (full steps in docs/ANDROID_BUILD.md)

Godot's official guide covers each step and the exact tool versions it needs: <https://docs.godotengine.org/en/4.5/tutorials/export/exporting_for_android.html>. In short:

1. Install a JDK and the Android SDK (platform-tools, build-tools, cmdline-tools, a platform, and the NDK as the guide lists).
2. In Godot: **Editor > Editor Settings > Export > Android**, set the Java SDK path, Android SDK path and a debug keystore (the guide shows how to generate one).
3. **Project > Export > Add... > Android**. Enable **Gradle build** if the editor asks for it for .NET projects.
4. Export with **Export Project** (debug is fine for personal use) to a `.apk`.
5. Install on the Samsung tablet or Nothing phone: turn on USB debugging and use the **one-click deploy** button, or copy the APK to the device and open it (allow "install unknown apps" for your file manager).

C# export to Android is still marked experimental in Godot. If the export fails, send Claude the error text.
