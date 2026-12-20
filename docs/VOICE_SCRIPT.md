# Hoot's voice recordings

The game plays a recording when the file for a line exists in `game/audio/voice/`, and otherwise reads the line with the device's text-to-speech. You can record a few lines now and add the rest later.

## How to record

1. Use your phone's voice recorder app in a quiet room, holding the phone about 20 cm from your mouth. A child, or an adult using a bright, playful "storybook" voice, both work well.
2. Record each line below as its own clip. Leave about half a second of silence before and after, and trim the rest.
3. Save each clip as `.ogg`, `.mp3` or `.wav` (most phone recorders save `.m4a`; convert it with a free tool such as Audacity or an online converter).
4. Name the file exactly as in the **File name** column, for example `step1.mp3`, and copy it into `game/audio/voice/`.
5. Open the project in Godot, wait for the import, then press F5.

## Lines

| File name (no extension) | Say this |
| --- | --- |
| `step1` | Hi, I'm Hoot! This is Pip, a brave little pawn. Pawns walk forward. Tap Pip, then tap a glowing square. |
| `step2` | Pip can't capture straight ahead. Pawns capture on the diagonal! Help Pip chase the fog creature on d5. |
| `step3` | Almost there! When a pawn reaches the far side it turns into a queen. Walk Pip to the top! |
| `hooray` | Hooray! |
| `retry` | Nice move, but let's try the lesson again. |
| `pawn_village_saved` | Pawn Village saved! You taught Pip everything. Now play a real game: take turns moving. |
| `free_play_start` | Free play! Take turns moving. White goes first. |
| `check_white` | Check! White must protect the king. |
| `check_black` | Check! Black must protect the king. |
| `checkmate_white` | Checkmate! White's king is trapped. Great game! |
| `checkmate_black` | Checkmate! Black's king is trapped. Great game! |
| `stalemate` | Stalemate: no moves, but no check. It's a draw! |
| `draw` | It's a draw. Well played! |

`hooray` and `retry` play right before the step line, so keep them short. If any clip for a spoken line is missing, the game reads that whole line with the device voice instead.
