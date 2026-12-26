# Windows player trial

A small test, not an app. It answers one question: can [mpv](https://mpv.io) play inside a WinUI 3 window, with ordinary Windows controls over the picture, while reading through the program's own single connection?

GitHub's Windows machines build it for Intel and ARM, press its buttons with a real mouse and keyboard, and keep the screenshots and measurements (the branches `report-intel` and `report-arm`).

- `src/Player`: mpv, the picture in the window, and the one connection it reads from.
- `src/Trial`: a local server that counts connections, and the steps that drive the window.
- `code-only`: a second small window written without markup files, so a Mac or Linux can check all of its code.
- `media`: two made-up clips (FFmpeg's test pattern and tones). Nothing in here is real content.

**The answer is yes** (25 December 2026, mpv 0.42, .NET 10, on both kinds of machine):

- The window is on screen in under half a second on Intel, and the first picture follows 1 to 2 seconds later, drawn in software.
- Windows' own controls lie over the picture, see-through ones too. The picture follows the window through resizing, full screen and the small window on top.
- An HEVC 10-bit HDR film with 5.1 sound plays, changes its sound track and jumps. One title follows another in under a second.
- The program never has more than one connection open, whatever is pressed, and leaves a server that stopped answering at once.
- Worth knowing: `EnableMsixTooling` must be on even without a package, or publishing leaves out the windows' layouts. A jump in the first quarter of a second after changing the sound track can lose a picture, so wait before jumping.

What a hosted machine can't show: HDR on an HDR screen, sound passed to a receiver, and the speed of a real graphics card. It has no screen, no sound card and draws in software.

mpv is downloaded while building (its LGPL build) and is not part of this repository.
