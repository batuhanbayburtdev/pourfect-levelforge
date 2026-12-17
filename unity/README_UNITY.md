# Unity setup

1. New project -> **2D (Built-In Render Pipeline)**.
2. Copy `Assets/Scripts` and `Assets/Resources` into the project's `Assets/` (overwrite old files; delete any old `GameController.cs` duplicates).
3. Open a scene, press **Play**. Everything (camera, board, UI, sounds, art) is created in code.

Features: 3 themes, colour-blind symbols, sound, pour animation, win particles, fog (hidden balls) levels, saved progress (PlayerPrefs).
Reset progress: Edit -> Clear All PlayerPrefs.

Android: File -> Build Profiles -> Android -> Switch Platform -> Build. Player Settings -> Default Orientation = Portrait.
