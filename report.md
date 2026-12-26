| | Step | Result |
| --- | --- | --- |
| · | window code reached | 197 ms after the start |
| · | window on screen | 394 ms after the start |
| · | mpv ready | 1065 ms after the start |
| · | machine | 1024x768, scale 1, 4 processors, 10.0.26100.0, X64 |
| · | the first picture | 1543 ms after the start; 153 MB in use, 122 MB its own |
| passed | the picture shows and moves | 93% lit, 8% changed in 2 s |
| · | the picture moves behind the controls | 0% changed |
| passed | a control is drawn over the picture | the button's colour is 76, 194, 255 |
| · | held ahead | 7621 KB; decoder no, output gpu-next, sound null |
| passed | a mouse click pauses | pause button |
| passed | a paused picture stays | 0.0% changed |
| passed | a key plays again | K |
| passed | a key goes forward 10 seconds | 5.4 to 17.5 s, 2 new connections |
| passed | fits: window 640x420 | panel 624x411, drawn 624x411, 88% lit |
| passed | fits: window 1000x700 | panel 984x691, drawn 984x691, 87% lit |
| passed | fits: window 520x700 | panel 504x691, drawn 504x691, 54% lit |
| passed | fits: window 960x600 | panel 944x591, drawn 944x591, 93% lit |
| passed | fits: after 60 sizes in a second | panel 938x627, drawn 938x627, 89% lit |
| passed | a key opens full screen | FullScreen |
| passed | fits: full screen | panel 1024x767, drawn 1024x767, 84% lit |
| passed | a click leaves full screen | Overlapped |
| passed | fits: small window on top | panel 240x183, drawn 240x183, 74% lit |
| passed | the film's picture | yuv420p10, pq, decoder no, 53 frames dropped |
| passed | the film's sound | eac3, 6 channels, 3 tracks |
| · | the film: copying | each 593 to 734 ms; dropped 81 without and 106 with, late 0 without and 0 with; 4.3 and 4.6 s played |
| passed | the film: the copy | 1920x1080, bgr0, 7680 bytes a row, 8100 KB; its mean colour 122, 102, 121, on the screen 115, 97, 114 |
| passed | the sound alone, from 0 s | 59.97 s of sound in 497 ms, 46 ms to the first; loudest 0.13; no problem |
| passed | the sound alone, from 20 s | 39.97 s of sound in 545 ms, 120 ms to the first; loudest 0.15; no problem |
| passed | the second sound track | ara |
| passed | a jump far ahead | at 54.1 s |
| passed | jumps in the film | 16 jumps, each 302 to 522 ms; all landed |
| passed | jumps half a second after changing the sound | 16 jumps, each 299 to 942 ms; all landed |
| · | jumps right after changing the sound | 16 jumps, each 67 to 537 ms; 2 landed at 4.0, 12 landed at 14.1 |
| passed | plays av1-opus.webm | av1, yuv420p10, opus, 2 tracks, at 1.2 s |
| passed | plays h264-aac.flv | h264, yuv420p, aac, 2 tracks, at 1.3 s |
| passed | plays h264-aac.mp4 | h264, yuv420p, aac, 2 tracks, at 1.2 s |
| passed | plays h264-ac3.ts | h264, yuv420p, ac3, 2 tracks, at 1.2 s |
| passed | plays h264-alac.mov | h264, yuv420p, alac, 2 tracks, at 1.2 s |
| passed | plays h264-dts.mkv | h264, yuv420p, dts, 2 tracks, at 1.2 s |
| passed | plays h264-flac.mkv | h264, yuv420p, flac, 2 tracks, at 1.2 s |
| passed | plays h264-truehd.mkv | h264, yuv420p, truehd, 2 tracks, at 1.2 s |
| passed | plays hevc10-eac3.mkv | hevc, yuv420p10, eac3, 2 tracks, at 1.2 s |
| passed | plays mpeg2-mp2.ts | mpeg2video, yuv420p, mp2, 2 tracks, at 1.2 s |
| passed | plays mpeg4-mp3.avi | mpeg4, yuv420p, mp3, 2 tracks, at 1.2 s |
| passed | plays vp9-vorbis.webm | vp9, yuv420p, vorbis, 2 tracks, at 1.2 s |
| passed | plays wmv2-wma.wmv | wmv2, yuv420p, wmav2, 2 tracks, at 1.3 s |
| passed | plays words.mkv | h264, yuv420p, aac, 5 tracks, at 1.2 s |
| FAILED | a stream in pieces over HTTPS | at -1.0 s after 15007 ms,  |
| · | the library | mpv v0.42.0, n9.1, 32 MB |
| · | no decoder for | ac4 |
| passed | an interlaced channel is smoothed | gpu-next, 50.000000 pictures a second |
| passed | and only that one | a plain channel after it |
| · | 16 titles in a row | each started in 203 to 655 ms; before 279 MB in use, 260 MB its own; after 457 MB in use, 419 MB its own |
| passed | leaving a server that stopped answering | the next title showed after 171 ms |
| passed | an address that doesn't exist | loading failed |
| passed | one connection at a time | at most 1 open at once, 143 in all |
| passed | closes | mpv closed in 178 ms |
| · | finished | 1 failed |
