| | Step | Result |
| --- | --- | --- |
| · | window code reached | 198 ms after the start |
| · | window on screen | 1019 ms after the start |
| · | mpv ready | 1169 ms after the start |
| · | machine | 1024x768, scale 1, 4 processors, 10.0.26200.0, Arm64 |
| · | the first picture | 2634 ms after the start; 191 MB in use, 144 MB its own |
| passed | the picture shows and moves | 93% lit, 12% changed in 2 s |
| · | the picture moves behind the controls | 0% changed |
| passed | a control is drawn over the picture | the button's colour is 76, 194, 255 |
| · | held ahead | 7621 KB; decoder no, output gpu-next, sound null |
| passed | a mouse click pauses | pause button |
| passed | a paused picture stays | 0.0% changed |
| passed | a key plays again | K |
| passed | a key goes forward 10 seconds | 5.4 to 17.4 s, 2 new connections |
| passed | fits: window 640x420 | panel 624x411, drawn 624x411, 88% lit |
| passed | fits: window 1000x700 | panel 984x691, drawn 984x691, 87% lit |
| passed | fits: window 520x700 | panel 504x691, drawn 504x691, 54% lit |
| passed | fits: window 960x600 | panel 944x591, drawn 944x591, 93% lit |
| passed | fits: after 60 sizes in a second | panel 938x627, drawn 938x627, 89% lit |
| passed | a key opens full screen | FullScreen |
| passed | fits: full screen | panel 1024x767, drawn 1024x767, 84% lit |
| passed | a click leaves full screen | Overlapped |
| passed | fits: small window on top | panel 240x183, drawn 240x183, 74% lit |
| FAILED | the film's picture | yuv420p10, pq, decoder no, 49 frames dropped |
| passed | the film's sound | eac3, 6 channels, 3 tracks |
| · | the screen's colours | StandardDynamicRange, 0.5 to 270 nits, white at 80; HDR possible: False |
| · | drawn in | gamma2.2, bt.709, up to 203.000000 nits, rgb10a2 |
| FAILED | the picture changes to HDR | pq, bt.2020, up to 800.000000 nits, rgb10a2 |
| FAILED | an ordinary title is ordinary there | bt.1886, bt.709, up to 203.000000 nits, rgb10a2 |
| FAILED | and back | gamma2.2, bt.709, up to 203.000000 nits, rgb10a2 |
| · | the film: copying | each 400 to 1466 ms; dropped 107 without and 136 with, late 0 without and 0 with; 5.0 and 5.4 s played |
| passed | the film: the copy | 1920x1080, bgr0, 7680 bytes a row, 8100 KB; its mean colour 121, 105, 120, on the screen 19, 19, 19 |
| passed | the sound alone, from 0 s | 59.97 s of sound in 862 ms, 285 ms to the first; loudest 0.13; no problem |
| passed | the sound alone, from 20 s | 39.97 s of sound in 462 ms, 187 ms to the first; loudest 0.15; no problem |
| passed | the second sound track | ara |
| passed | a jump far ahead | at 54.2 s |
| passed | jumps in the film | 16 jumps, each 278 to 1057 ms; all landed |
| passed | jumps half a second after changing the sound | 16 jumps, each 244 to 757 ms; all landed |
| · | jumps right after changing the sound | 16 jumps, each 187 to 803 ms; 2 landed at 4.5, 26 landed at 28.5, 22 landed at 24.5 |
| FAILED | plays av1-opus.webm | av1, yuv420p10, opus, 2 tracks, at 1.2 s |
| FAILED | plays h264-aac.flv | h264, yuv420p, aac, 2 tracks, at 1.3 s |
| FAILED | plays h264-aac.mp4 | h264, yuv420p, aac, 2 tracks, at 1.2 s |
| FAILED | plays h264-ac3.ts | h264, yuv420p, ac3, 2 tracks, at 1.2 s |
| FAILED | plays h264-alac.mov | h264, yuv420p, alac, 2 tracks, at 1.2 s |
| FAILED | plays h264-dts.mkv | h264, yuv420p, dts, 2 tracks, at 1.2 s |
| FAILED | plays h264-flac.mkv | h264, yuv420p, flac, 2 tracks, at 1.2 s |
| FAILED | plays h264-truehd.mkv | h264, yuv420p, truehd, 2 tracks, at 1.2 s |
| FAILED | plays hevc10-eac3.mkv | hevc, yuv420p10, eac3, 2 tracks, at 1.2 s |
| FAILED | plays mpeg2-mp2.ts | mpeg2video, yuv420p, mp2, 2 tracks, at 1.2 s |
| FAILED | plays mpeg4-mp3.avi | mpeg4, yuv420p, mp3, 2 tracks, at 1.2 s |
| FAILED | plays vp9-vorbis.webm | vp9, yuv420p, vorbis, 2 tracks, at 1.2 s |
| FAILED | plays wmv2-wma.wmv | wmv2, yuv420p, wmav2, 2 tracks, at 1.3 s |
| FAILED | plays words.mkv | h264, yuv420p, aac, 5 tracks, at 1.2 s |
| passed | a stream in pieces over HTTPS | at 1.1 s after 1433 ms, hls |
| · | the library | mpv v0.42.0, n9.1, 25 MB |
| · | no decoder for | ac4 |
| FAILED | an interlaced channel is smoothed | gpu-next, 50.000000 pictures a second |
| passed | and only that one | a plain channel after it |
| · | 16 titles in a row | each started in 135 to 985 ms; before 228 MB in use, 240 MB its own; after 427 MB in use, 409 MB its own |
| passed | leaving a server that stopped answering | the next title showed after 117 ms |
| passed | an address that doesn't exist | loading failed |
| passed | one connection at a time | at most 1 open at once, 135 in all |
| passed | closes | mpv closed in 221 ms |
| · | finished | 19 failed |
