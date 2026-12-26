| | Step | Result |
| --- | --- | --- |
| · | window code reached | 686 ms after the start |
| passed | PNG to show | 80 by 40 |
| passed | PNG: made smaller, then cut | 800 bytes, 0 255 0 255 |
| · | PNG: red first | 255 0 0 255, nothing 0 |
| passed | PNG: blue first, Straight | red 0 0 255 255, blue 255 0 0, nothing 0 |
| passed | PNG: blue first, Premultiplied | red 0 0 255 255, blue 255 0 0, nothing 0 |
| passed | PNG: a picture from pixels | 20 by 10 |
| passed | WebP to show | 80 by 40 |
| passed | WebP: made smaller, then cut | 800 bytes, 0 255 0 255 |
| · | WebP: red first | 0 0 255 255, nothing 0 |
| passed | WebP: blue first, Straight | red 0 0 255 255, blue 255 0 0, nothing 0 |
| passed | WebP: blue first, Premultiplied | red 0 0 255 255, blue 255 0 0, nothing 0 |
| passed | WebP: a picture from pixels | 20 by 10 |
| passed | WebP with loss to show | 80 by 40 |
| passed | WebP with loss: made smaller, then cut | 800 bytes, 3 255 0 255 |
| · | WebP with loss: red first | 2 0 255 255, nothing 0 |
| passed | WebP with loss: blue first, Straight | red 2 0 255 255, blue 255 0 0, nothing 0 |
| passed | WebP with loss: blue first, Premultiplied | red 2 0 255 255, blue 255 0 0, nothing 0 |
| passed | WebP with loss: a picture from pixels | 20 by 10 |
| passed | dark theme | #FF141E28 |
| passed | light theme | #FFF0E6DC |
| passed | the button's own look | #FFC83C3C |
| passed | a real click | 1 press |
| passed | its look under the pointer | #FF3CA050 |
| passed | a row of 20,000 cards | 12 cards made for a full window |
| passed | scrolling it reuses cards | 20 cards made after 24,000 pixels, 2048 ms |
| passed | right to left | the button moved from 108 to 892 |
| passed | Tab moves on | Button |
| passed | encrypted for this user | 246 bytes |
| passed | read back | also an empty one |
| passed | a damaged one is refused | 0000000D |
| passed | the sidebar's own colour | #FF3C145A |
| passed | changing the brush repaints it | #FF145A28 |
| passed | the same brush in the light theme | #FF145A28 |
| passed | the packed font | 285 and 305 wide |
| passed | nothing opens under the pointer | 0 changes |
| passed | a click opens it | 1 changes |
| FAILED | an arrow key only moves | 1 changes, on Second |
| · | a narrow window | Compact |
| passed | a contrast theme is noticed | 1 times, text #FFFFFFFF |
| passed | and its end | 2 times |
| · | right to left | title bar insets 138 and 0 |
| passed | a click there | 1 changes |
| passed | items found by their class | Second, 2 buttons, selected Second |
| passed | choosing by code tells nobody | 0 |
| passed | a field's own colour | #FF46143C |
| passed | a button's own colours | #FF145A6E, then #FF6E5A14 |
| passed | the column is in the middle | 198 from the side, 500 of 895 wide |
| · | an arrow, left to right | left 552, right 0 |
| passed | keys from a field | Alt+Menu, Alt+Left, Ctrl+Control, Ctrl+Number1, Escape |
| passed | Enter goes on to the next field | 1 |
| passed | keys from a button | Alt+Menu, Alt+Left, Ctrl+Control, Ctrl+Number1 |
| passed | the mouse's side button | 1 |
| passed | back on the same button | meanwhile on TitleBar |
| passed | a click on the open place counts too | 1, 1 |
| passed | Enter there | 3 times, on NavigationViewItem |
| passed | the title bar's back button | 1 |
| passed | a button's menu | Two |
| passed | a question's own colour | #FF1E4628 |
| passed | its buttons' colours | seen in the picture |
| passed | typing goes into it | Keyboard |
| passed | Enter closes it | "a", None, then on the button before |
| passed | said to a screen reader | no crash |
| · | the same arrow, right to left | left 0, right 576 |
| · | told not to turn | left 552, right 0 |
| passed | a hidden part leaves no room | 80 |
| passed | the next part lies over it | #FFC82828 |
| passed | and it goes on beside | #FF28A03C |
| passed | a drawing with lines | opened, 50 by 100, #FFFF0000 #FF0A0A94 |
| · | a picture that fades | #FF1F1326 #FF8A0A14 #FFF50102 |
| passed | a part in a text | 26 by 18 in a line of 24 |
| passed | a half see-through colour | #FF6E1E28 |
| · | the web view's version | 159.0.4402.55 |
| passed | its files are where they were asked to be | 3315 ms to start |
| passed | a page | loaded True 200 Unknown |
| passed | asked with its own Referer | /good http://a.made.up.app/, /favicon.ico http://127.0.0.1:18652/good |
| passed | sound without a click | "running" |
| passed | a link to a new window | new window http://127.0.0.1:18652/elsewhere True |
| passed | a link in the page | link http://127.0.0.1:18652/elsewhere, loaded False 0 OperationCanceled; asked /good http://a.made.up.app/, /favicon.ico http://127.0.0.1:18652/good, /elsewhere http://127.0.0.1:18652/good |
| · | the keyboard is on | WebView2 |
| · | Escape in the page | the window: message "escape"; the page: ["Escape"] |
| passed | full screen | full screen True; the page is 1024 by 768 |
| passed | Escape leaves it | full screen True, full screen False |
| · | Escape outside the page | key Escape, any key Escape |
| · | Tab from the button | WebView2, in the page "new" |
| passed | a page that isn't there | loaded False 404 Unknown |
| passed | a server that doesn't answer | loaded False 0 Unknown |
| · | a video | loaded True 200 Unknown, message "escape"; named ""; it says "no error, at 0, paused true" |
| passed | the stage takes the keyboard | Keyboard |
| passed | a click on the stage | tap |
| passed | two clicks | tap, double |
| FAILED | a click on a button is only the button's |  |
| · | the keyboard is then on | ScrollViewer |
| passed | the stage takes the keyboard back | Ground |
| passed | a key goes to the stage | Space down, Space up |
| passed | a line is dragged | 0.755 of 0.755 |
| passed | held and let go, and no click | held, let go |
| passed | the wheel | wheel 120 |
| · | a pointer that rests | moved 0 times |
| · | the pointer, a cross | at rest 92, moved 92 |
| · | the pointer, a closed one | at rest 144, moved 0 |
| · | the pointer, an empty one | at rest 0, moved 0 |
| · | the pointer, none asked | at rest 144, moved 144 |
| passed | the pointer goes and comes back | there True, gone at rest True, gone when moved True, back at rest True, back when moved True |
| · | the media key | 179 down, 179 up, media Pause |
| passed | Windows' media panel takes a title | A clip |
| passed | Windows will say when it sleeps | 0, 0 |
| passed | the screen can be kept on | 80000000 |
| · | on its way | 28 |
| passed | it slides up, changing its mind twice | 0, slid, slid, slid |
| passed | and is seen there | #FFDC7828 |
| passed | and can be put elsewhere | 80 |
| · | a small window, Small | 256 by 192 |
| · | a small window, Medium | 276 by 207 |
| · | a small window, Large | 307 by 230 |
| passed | shape CompactOverlay | CompactOverlay, 256 by 192, the stage 240 by 153 |
| passed | a key still arrives | Space down, Space up |
| passed | shape FullScreen | FullScreen, 1024 by 768, the stage 1024 by 768 |
| passed | a key still arrives | Space down, Space up |
| passed | shape Default | Overlapped, 960 by 600, the stage 944 by 561 |
| passed | a key still arrives | Space down, Space up |
| · | left to right: cut off, 5 letters | False (at once False), one line of 38.0, drawn 38.0 |
| · | left to right: cut off, 27 letters | False (at once False), one line of 193.0, drawn 192.4 |
| · | left to right: cut off, 80 letters | True (at once False), one line of 563.0, drawn 562.2 |
| · | left to right: cut off, 66 letters | True (at once True), one line of 486.0, drawn 485.3 |
| passed | left to right: rolls by 60 | moved 41.0, from 754,518,20,20 to 795,518,19,20 |
| passed | left to right: rolls by -60 | moved -40.0, from 754,518,20,20 to 714,518,19,20 |
| passed | left to right: a place in the layer is the place on the screen | 40.0,511.0 100.0×50.0, on the screen 40.0,511.0 100.0×50.0 |
| · | left to right: the place was known | after 1 layouts; at rest 300.0,60.0 160.0×80.0, drawn then at 314.2,84.1 144.0×72.0 |
| passed | left to right: half of the way | 169.0,289.0 128.0×64.0 |
| passed | left to right: lands on the page's own | 300.0,60.0 160.0×80.0, its own 300.0,60.0 160.0×80.0 |
| passed | left to right: rises behind a wave | 400.0,260.0 160.0×100.0 |
| passed | left to right: and is whole at the end | 400.0,200.0 160.0×160.0 |
| · | right to left: cut off, 5 letters | False (at once False), one line of 38.0, drawn 38.0 |
| · | right to left: cut off, 27 letters | False (at once False), one line of 193.0, drawn 192.4 |
| · | right to left: cut off, 80 letters | True (at once False), one line of 563.0, drawn 562.2 |
| · | right to left: cut off, 66 letters | True (at once True), one line of 486.0, drawn 485.3 |
| passed | right to left: rolls by 60 | moved 41.0, from 110,518,20,20 to 151,518,19,20 |
| passed | right to left: rolls by -60 | moved -40.0, from 110,518,20,20 to 70,518,19,20 |
| passed | right to left: a place in the layer is the place on the screen | 744.0,511.0 100.0×50.0, on the screen 744.0,511.0 100.0×50.0 |
| · | right to left: the place was known | after 1 layouts; at rest 424.0,60.0 160.0×80.0, drawn then at 425.8,84.1 144.0×72.0 |
| passed | right to left: half of the way | 587.0,289.0 128.0×64.0 |
| passed | right to left: lands on the page's own | 424.0,60.0 160.0×80.0, its own 424.0,60.0 160.0×80.0 |
| passed | right to left: rises behind a wave | 400.0,261.0 160.0×99.0 |
| passed | right to left: and is whole at the end | 400.0,200.0 160.0×160.0 |
| passed | as high as the window | 561 of 561 |
| passed | its picture reaches the edges | #FFD29628, #FFD29628 |
| passed | and fades into the page | #FF0E121C |
| passed | a poster's shape | 160 by 240 |
| passed | two lines and no more | 44 in room for 44 |
| passed | a click opens it | opened |
| · | while it changes | 2 slides |
| passed | its arrow only steps | at 1, 1 slides,  |
| passed | a key steps | at 2, on Button |
| passed | Enter opens the picture | opened |
| passed | down goes to what is under it | on Button, page at 52 |
| · | a finger | not possible on this machine (0) |
| passed | a low window | 381 high, poster Visible 138 |
| passed | only the rows near the screen | 8 rows, 55 cards made |
| passed | a wide picture fills a poster | #FFD29628 |
| FAILED | arrows show under the pointer | Collapsed |
| passed | the wheel over a row scrolls the page | page 84, row 0 |
| passed | Shift and the wheel moves the row | page 0, row 120 |
| passed | a wheel that tilts | row 120, then 240 |
| FAILED | the arrow moves it | row 240, then 240, 0 clicks, in in out(80,-6 of 944,252 from Grid), 944 of 3460 |
| passed | as far without the mouse | row 240, then 928 |
| · | the arrow once more | row 1685, 1 clicks, in in out(80,-6 of 944,252 from Grid) in out(80,-6 of 944,252 from Grid) in out(80,-6 of 944,252 from Grid) in out(80,-6 of 944,252 from Grid) in pressed released out(80,-6 of 944,252 from Grid) |
| FAILED | far down | row 0 left at 0 |
| FAILED | a row comes back where it was | 1689, then 1695 |
| passed | the right arrow | 0.1 |
| passed | down goes to the next row | 1.1 |
| passed | Tab goes to the row after | 2.0 |
| · | and Tab again | 3.0 |
| passed | to the last card, and no further | 3.19, row at 2496 of 2516, page at 675 |
| passed | Enter opens it | opened 3.19 |
| passed | the menu key | menu 3.19 |
| passed | a menu's own colour | seen in the picture |
| · | after the menu | 3.19 |
| passed | a right click | menu 0.1 at a place |
| passed | to the end | 9 rows, 126 cards made |
| passed | a grid of 20,000 | 31 made, 5 in a line, 172 wide |
| passed | arrows in a grid | 6 |
| passed | a narrower window | 4 in a line, 156 wide |
| passed | its end | 31 made, 1364419 high |
| passed | another list | at 0 |
| passed | right to left: the left arrow goes on | 0.1 |
| passed | right to left: the arrow moves it | 0, then 746 |
| passed | the edges, at the start | 0 across, 0 down; 5 marks, 3 cells, 7 names, 7 rows |
| passed | the edges, moved at once | 0 across, 0 down; 6 marks, 4 cells, 8 names, 8 rows |
| FAILED | the edges, on its way | 0/0 at 1414, 0/28 at 2161, 0/0 at 2426, 0/0 at 2548, 4/0 at 2591, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600 |
| FAILED | the edges, at the end of its way | 0 across, 28 down; 5 marks, 4 cells, 8 names, 15 rows |
| FAILED | the edges, the wheel | 0/0 at 2600, 0/28 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600, 0/0 at 2600 |
| passed | the wheel goes down | 1900 to 2106 |
| · | Shift and the wheel | 2600 to 2600 |
| · | a wheel that tilts to the right | 2600 to 2847 |
| passed | a click on a name | 41 of 41 |
| passed | Tab comes to the cell it was on | 3, 2 |
| passed | down | 5, 2 |
| passed | on | 5, 3 |
| passed | far down | 17, 3 |
| passed | the edges, after the keys | 0 across, 0 down; 6 marks, 4 cells, 8 names, 8 rows |
| passed | the keyboard stays on a cell that scrolled away | 17, 3 |
| passed | and goes on from it | 18, 3 |
| passed | Tab leaves the board | Below |
| passed | the edges, far away | 0 across, 0 down; 6 marks, 4 cells, 22 names, 10 rows |
| passed | only the cells on screen | 77 made, 60 there, 107 moves |
| passed | the edges, at the start, right to left | 0 across, 0 down; 5 marks, 3 cells, 7 names, 7 rows |
| passed | the edges, moved at once, right to left | 0 across, 0 down; 6 marks, 4 cells, 8 names, 12 rows |
| FAILED | the edges, on its way, right to left | 0/0 at 1414, 0/0 at 2157, 0/0 at 2395, 0/0 at 2517, 2/0 at 2578, 0/0 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600 |
| FAILED | the edges, at the end of its way, right to left | 0 across, 28 down; 5 marks, 4 cells, 8 names, 15 rows |
| FAILED | the edges, the wheel, right to left | 0/28 at 2600, 0/0 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600, 0/28 at 2600 |
| passed | the wheel goes down, right to left | 1900 to 2106 |
| · | Shift and the wheel, right to left | 2600 to 2600 |
| · | a wheel that tilts to the right, right to left | 2600 to 2847 |
| passed | a click on a name, right to left | 41 of 41 |
| passed | Tab comes to the cell it was on, right to left | 3, 2 |
| passed | down, right to left | 5, 2 |
| passed | on, right to left | 5, 3 |
| passed | far down, right to left | 17, 3 |
| passed | the edges, after the keys, right to left | 0 across, 0 down; 6 marks, 4 cells, 8 names, 8 rows |
| passed | the keyboard stays on a cell that scrolled away, right to left | 17, 3 |
| passed | and goes on from it, right to left | 18, 3 |
| passed | Tab leaves the board, right to left | Below |
| passed | the edges, far away, right to left | 0 across, 0 down; 6 marks, 4 cells, 16 names, 13 rows |
| passed | only the cells on screen, right to left | 77 made, 60 there, 110 moves |
| · | asked for the keyboard: Next, first time | not there; asked False, loaded |
| · | asked for the keyboard: Next, second time | not there; asked False, loaded |
| · | asked for the keyboard: NextAndLow, first time | in the field; loaded, asked True, has it |
| · | asked for the keyboard: NextAndLow, second time | in the field; loaded, asked True, has it |
| · | asked for the keyboard: Loaded, first time | in the field; loaded, asked True, has it |
| · | asked for the keyboard: Loaded, second time | in the field; loaded, asked True, has it |
| · | asked for the keyboard: LoadedAndLow, first time | in the field; loaded, asked True, has it |
| · | asked for the keyboard: LoadedAndLow, second time | in the field; loaded, asked True, has it |
| passed | a click in the sidebar, and the field has the keyboard | the field |
| passed | typing goes into it | "abc", 3 changes |
| passed | Escape empties it first | "", outside:  |
| passed | and then goes on | Escape |
| passed | tiles fill the page | 4 columns, the last ends at 692 of 695 |
| passed | the end of the page is after them | 1367 |
| · | down from the field | the field |
| passed | Tab goes to the first list | the list Kind |
| passed | a list that is long | 3 |
| passed | the new button has the keyboard | the list 3 |
| · | down from there | the tile 0 |
| · | and again | the tile 4 |
| passed | a narrower window has fewer | 2 columns, the last ends at 354 of 355 |
| passed | a click in the sidebar, and the field has the keyboard, right to left | the field |
| passed | typing goes into it, right to left | "abc", 3 changes |
| passed | Escape empties it first, right to left | "", outside:  |
| passed | and then goes on, right to left | Escape |
| passed | tiles fill the page, right to left | 4 columns, the last ends at 692 of 695 |
| passed | the end of the page is after them, right to left | 1367 |
| · | down from the field, right to left | the field |
| passed | Tab goes to the first list, right to left | the list Kind |
| passed | a list that is long, right to left | 3 |
| passed | the new button has the keyboard, right to left | the list 3 |
| · | down from there, right to left | the tile 0 |
| · | and again, right to left | the tile 4 |
| passed | a narrower window has fewer, right to left | 2 columns, the last ends at 354 of 355 |
| passed | the switch ends where the row does | 52 wide, ends at 500 of 500 |
| passed | the row is no higher for it | 44.0 |
| passed | a click turns it on | True, 1 |
| passed | Space turns it off | False, 2 |
| passed | Tab goes on | Button |
| passed | four digits are taken as they are typed | 1234; "Once more" |
| passed | the same again closes it | 1234, 1234; None |
| passed | the keyboard is back where it was | Button |
| passed | the switch ends where the row does, right to left | 52 wide, ends at 500 of 500 |
| passed | the row is no higher for it, right to left | 44.0 |
| FAILED | a click turns it on, right to left | False, 2 |
| FAILED | Space turns it off, right to left | True, 3 |
| passed | Tab goes on, right to left | Button |
| passed | four digits are taken as they are typed, right to left | 1234; "Once more" |
| passed | the same again closes it, right to left | 1234, 1234; None |
| passed | the keyboard is back where it was, right to left | Button |
| · | what opens mailto | Available |
| · | what opens https | Available |
| · | a window's first colours, as it is | asked at 311 ms: 18 ms #FFFFFFFF, 84 ms #FFFEFDFD, 115 ms #FFFDFCFB, 147 ms #FFFCFAF9, 179 ms #FFFCF9F6, 211 ms #FFFBF8F5, 400 ms #FFF4F1EE, 448 ms #FF71737D, 495 ms #FF101428 |
| · | a window's first colours, a dark class | asked at 307 ms: 32 ms #FFFBF8F5, 428 ms #FFF7F4F2, 461 ms #FF474959, 493 ms #FF101428 |
| · | a window's first colours, cloaked until it is drawn | asked at 310 ms: 17 ms #FFFBF8F5, cloaking says 0, 325 ms shown, 351 ms #FFFBF8F5, 398 ms #FF101428 |
| · | the pen's pieces | 240 |
| · | at the start, Strokes | 0 points |
| · | at the start, StrokesOnSurface | 0 points |
| · | at the start, Paint | 8737 points |
| · | at the start, Masked | 0 points |
| · | at the start, MaskedTwiceAsFine | 0 points |
| · | a quarter of the box from 0 | top, top right |
| · | a quarter of the box from 0.25 | right, bottom right |
| · | a quarter of the box from 0.5 | bottom, bottom left |
| · | a quarter of the box from 0.9 | top, top left |
| · | a quarter of the box from 1.4 | bottom right, bottom |
| · | a quarter of the box from 29.4 | bottom right, bottom |
| passed | the drawing goes on while the program is busy | 10584 points, then 14761 |
| passed | its end is told |  |
| passed | uncovered, it is the drawing itself: Paint | 0 points of 40000 differ, at most by 0 |
| passed | uncovered, it is the drawing itself: Masked | 0 points of 40000 differ, at most by 0 |
| passed | uncovered, it is the drawing itself: MaskedTwiceAsFine | 105 points of 40000 differ, at most by 37 |
| passed | dots fall |  |
| passed | and are cut off at the box's corner | #FF101428 |
| passed | a part moved up and what is in it leans | #FF5078FF |
| passed | a mark grew |  |
| · | a round glow, its middle and near its edge | #FFFB7650, #FF261D2B |
| passed | a sound is taken | error 0, 0 speakers |
| passed | and stopped |  |
| · | the language | ; ; en-US; en-US |
| · | the controls' own words | Back | Toggle Navigation | Life | Off | On | Show Password | Delete |  | Increase |  | Decrease |  |
| FAILED | the controls speak it | On |
| FAILED | the older ones too |  |
| · | heard at the start | visible |
| passed | minimised, the window says it is hidden | hidden; False |
| passed | restored, it is visible again | visible; True |
| passed | it can listen to Windows' messages |  |
| passed | nothing stands in the way of shutting down |  |
| passed | it hears that Windows shuts down | visible, ends |
| passed | and goes on until it is closed |  |

Afterwards the screen is 1024x768 at 1.
