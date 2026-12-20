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
| `pawn_village_saved` | Pawn Village saved! Pip is a hero. Next stop: Rook Tower! |
| `rook1` | Welcome to Rook Tower! This is Sir Rocco the Rook. He moves in straight lines: up, down, left or right. Tap him, then tap a glowing square. |
| `rook2` | Sir Rocco can slide as far as he likes! Send him all the way across the board to h4. |
| `rook3` | Oh no, Sir Rocco's own pawn is in the way! Rooks can't jump over friends. Slide him along the bottom row to d1. |
| `rook4` | A fog creature is on d5! A rook captures by landing on an enemy in his path. Sir Rocco, capture it! |
| `rook_done` | Rook Tower is clear! Sir Rocco is proud of you. Next stop: Bishop Gardens! |
| `bishop1` | Welcome to Bishop Gardens! This is Bea the Bishop. She glides along diagonals, slanted lines. Tap Bea, then tap a glowing square. |
| `bishop2` | Bea can glide far! And she always stays on her own colour of square. Slide her all the way to h6. |
| `bishop3` | Bea's friend the pawn blocks one way. Bishops can't jump over friends. Glide the other way, to a3. |
| `bishop4` | A fog creature is hiding on g5! Bishops capture along their diagonals too. Help Bea capture it! |
| `bishop_done` | Bishop Gardens are blooming! Bea is dancing. Next stop: Knight Forest! |
| `knight1` | Welcome to Knight Forest! This is Captain Neigh the Knight. He hops in an L shape: two squares one way, then one to the side. Tap him, then tap a glowing square. |
| `knight2` | Captain Neigh is surrounded by pawns, but knights can jump over anyone! Hop him out to c3. |
| `knight3` | A fog creature is on e6! Knights capture by landing on them with an L-shaped hop. Capture it! |
| `knight4` | One last hop! Find the L shape that takes Captain Neigh to f3. |
| `knight_done` | Knight Forest is free! You've met every piece. Now play a real game: take turns moving. |
| `hooray` | Hooray! |
| `retry` | Nice move, but let's try the lesson again. |
| `free_play_start` | Free play! Take turns moving. White goes first. |
| `check_white` | Check! White must protect the king. |
| `check_black` | Check! Black must protect the king. |
| `checkmate_white` | Checkmate! White's king is trapped. Great game! |
| `checkmate_black` | Checkmate! Black's king is trapped. Great game! |
| `stalemate` | Stalemate: no moves, but no check. It's a draw! |
| `draw` | It's a draw. Well played! |

`hooray` and `retry` play right before a step line, and each `..._done` line plays right before the next chapter's first step, so keep them short. If any clip for a spoken line is missing, the game reads that whole line with the device voice instead.
