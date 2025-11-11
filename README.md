# SolidWorks Taskpane Calculator Add-In

A minimal SolidWorks taskpane add-in that hosts a WinForms calculator.

## Build
- Open `SolidWorks.TaskpaneCalculator.sln` in Visual Studio (or build with MSBuild).
- Requires Visual Studio with .NET Framework 4.7.2 targeting pack and SolidWorks Interop assemblies (already referenced in `References/`).
- Project targets x64 and embeds interop types.

## Register (Admin)
1. Build Debug.
2. Right-click `Register_Addin_Debug.bat` > Run as administrator.
3. Start SolidWorks; the add-in should load and show a taskpane named "Calculator".

## Unregister (Admin)
- Run `Unregister_Addin_Debug.bat` as administrator.

- `README.md` with usage notes.
	- Added `Clean.bat` to remove bin/obj/.vs in one go.
