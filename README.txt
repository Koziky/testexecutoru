KozyExecutor - QuorumAPI connection prototype

1. Extract ZIP.
2. Open KozyExecutor.slnx in Visual Studio 2022 with .NET 8 desktop workload.
3. Press F5.
4. Keep QuorumAPI.dll and Bin in C:\Users\Administrator\Downloads\QuorumAPI (or your own Windows user's Downloads\QuorumAPI).
5. Join Roblox, then press the existing Inject button. Attachment is attempted ONLY when you click Inject. If attached, Execute will try to send the current Monaco editor script.

This project retains the live Real Script Studio UI through WebView2, and requires internet. No setup script or extra title bar.

IMPORTANT: This is an untested integration prototype. The actual Quorum DLL is not bundled, the library may have dependencies or require files in a specific output directory, and its exact overloads may differ. Automatic DLL and dependency downloads are disabled by default. Do not assume attachment or execution works until tested on Windows. No authentication bypass, automatic elevation, or silent injection is included.
