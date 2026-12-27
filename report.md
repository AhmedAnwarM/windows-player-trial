| | Step | Result |
| --- | --- | --- |
| · | window code reached | 631 ms after the start |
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
| FAILED | dark theme | #FF0C0C0C |
| FAILED | light theme | #FF0C0C0C |
| FAILED | the button's own look | #FF0C0C0C |
| FAILED | a real click | 0 press |
| FAILED | its look under the pointer | #FF0C0C0C |
| passed | a row of 20,000 cards | 12 cards made for a full window |
| passed | scrolling it reuses cards | 20 cards made after 24,000 pixels, 2060 ms |
| passed | right to left | the button moved from 108 to 892 |
| FAILED | Tab moves on | Button |
| passed | encrypted for this user | 246 bytes |
| passed | read back | also an empty one |
| passed | a damaged one is refused | 0000000D |
| passed | the sidebar's own colour | #FF3C145A |
| passed | changing the brush repaints it | #FF145A28 |
| passed | the same brush in the light theme | #FF145A28 |
| passed | the packed font | 285 and 305 wide |
| passed | nothing opens under the pointer | 0 changes |
| passed | a click opens it | 1 changes |
| passed | an arrow key only moves | 1 changes, on Third |
| · | a narrow window | Compact |

Afterwards the screen is 1024x768 at 1.
