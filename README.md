# Windows player trial

A small test, not an app. It answers one question: can [mpv](https://mpv.io) play inside a WinUI 3 window, with ordinary Windows controls over the picture, while reading through the program's own single connection?

GitHub's Windows machines build it for Intel and ARM, press its buttons with a real mouse and keyboard, and keep the screenshots and measurements (the branches `report-intel` and `report-arm`).

- `src/Player`: mpv, the picture in the window, and the one connection it reads from.
- `src/Trial`: a local server that counts connections, and the steps that drive the window.
- `media`: two made-up clips (FFmpeg's test pattern and tones). Nothing in here is real content.

What a hosted machine can't show: HDR on an HDR screen, sound passed to a receiver, and the speed of a real graphics card. It has no screen, no sound card and draws in software.

mpv is downloaded while building (its LGPL build) and is not part of this repository.
