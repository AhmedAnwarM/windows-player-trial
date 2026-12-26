
Version 1: 26.9 MB
installed in 2922 ms

| | Step | Result |
| --- | --- | --- |
| · | window code reached | 216 ms after the start |
| · | the package | CodeOnlyTrial_h7s2met4hft4c 1.0.1; Trial app; X64 |
| · | its folder | C:\Program Files\WindowsApps\CodeOnlyTrial_1.0.1.0_x64__h7s2met4hft4c\; now in D:\a\windows-player-trial\windows-player-trial |
| passed | files beside the program | 68 files |
| · | its own files | start 1; asked for C:\Users\runneradmin\AppData\Local\CodeOnlyTrial\count.txt; in the package's folder: True (C:\Users\runneradmin\AppData\Local\Packages\CodeOnlyTrial_h7s2met4hft4c\LocalCache\Local\CodeOnlyTrial\count.txt) |
| passed | an update keeps them | start 1 of version 1 |
| · | signed by | Developer |
| · | the store | is there |
| · | licences | 0 after 128 ms |
| · | bought | 0, error COMException 0x803F6107 after 3 ms |
| · | for sale | 0, error COMException 0x803F6107 after 0 ms |
| · | a purchase key | System.ArgumentException 0x80070057 after 2 ms |
| · | a collections key | System.ArgumentException 0x80070057 after 0 ms |

Version 2: 26.9 MB
installed in 1265 ms

| | Step | Result |
| --- | --- | --- |
| · | window code reached | 181 ms after the start |
| · | the package | CodeOnlyTrial_h7s2met4hft4c 1.0.2; Trial app; X64 |
| · | its folder | C:\Program Files\WindowsApps\CodeOnlyTrial_1.0.2.0_x64__h7s2met4hft4c\; now in D:\a\windows-player-trial\windows-player-trial |
| passed | files beside the program | 68 files |
| · | its own files | start 2; asked for C:\Users\runneradmin\AppData\Local\CodeOnlyTrial\count.txt; in the package's folder: True (C:\Users\runneradmin\AppData\Local\Packages\CodeOnlyTrial_h7s2met4hft4c\LocalCache\Local\CodeOnlyTrial\count.txt) |
| passed | an update keeps them | start 2 of version 2 |
| · | signed by | Developer |
| · | the store | is there |
| · | licences | 0 after 95 ms |
| · | bought | 0, error COMException 0x803F6107 after 1 ms |
| · | for sale | 0, error COMException 0x803F6107 after 0 ms |
| · | a purchase key | System.ArgumentException 0x80070057 after 0 ms |
| · | a collections key | System.ArgumentException 0x80070057 after 0 ms |

After removing it: its folder is there: False; outside: False

Certification: PASS

- General metadata correctness: FAIL (optional: TRUE)
  - The type Microsoft.UI.Xaml.Interop.IBindableIterable in file Microsoft.UI.Xaml.winmd has the same GUID as the following types: Windows.UI.Xaml.Interop.IBindableIterable. All GUIDs must be unique.
  - The type Microsoft.UI.Xaml.Data.ICustomProperty in file Microsoft.UI.Xaml.winmd has the same GUID as the following types: Windows.UI.Xaml.Data.ICustomProperty. All GUIDs must be unique.
  - The type Microsoft.UI.Xaml.Interop.IBindableVectorView in file Microsoft.UI.Xaml.winmd has the same GUID as the following types: Windows.UI.Xaml.Interop.IBindableVectorView. All GUIDs must be unique.
  - The type Microsoft.UI.Xaml.Interop.IBindableVector in file Microsoft.UI.Xaml.winmd has the same GUID as the following types: Windows.UI.Xaml.Interop.IBindableVector. All GUIDs must be unique.
  - The type Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop in file Microsoft.UI.winmd has the same GUID as the following types: Windows.UI.Composition.ICompositionSupportsSystemBackdrop. All GUIDs must be unique.
  - The type Microsoft.UI.Xaml.Interop.BindableVectorChangedEventHandler in file Microsoft.UI.Xaml.winmd has the same GUID as the following types: Windows.UI.Xaml.Interop.BindableVectorChangedEventHandler. All GUIDs must be unique.
- Blocked executables: FAIL (optional: TRUE)
  - File Microsoft.WindowsAppRuntime.dll contains a reference to a "Launch Process" related API kernel32.dll!CreateProcessW
  - File CodeOnly.exe contains a reference to a "Launch Process" related API kernel32.dll!CreateProcessW
  - File CodeOnly.exe contains a reference to a "Launch Process" related API shell32.dll!ShellExecuteExW
  - File Microsoft.WindowsAppRuntime.Bootstrap.dll contains a reference to a "Launch Process" related API shell32.dll!ShellExecuteExW
  - File RestartAgent.exe contains a reference to a "Launch Process" related API kernel32.dll!CreateProcessW
  - File CodeOnly.exe contains a blocked executable reference to "cMD".
