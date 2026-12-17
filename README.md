C# UI Framework based on Skia + Silk.NET

Main features:
 - Crossplatform, based on Silk.Net
 - Skia GPU accelerated render on Metal, Direct3D and OpenGL, and not accelerated Raster
 - DrawContent method for a widget, you can render anything in that method
 - Native Ahead-Of-Time compatible

Planned features:
- Rich text Labels and Entries
- Python ABI binds
- Client area extending on MacOS

Requirements:
- .NET 11.0.100 or newer
- See NuGet libraries in someui/someui.csproj

Tested on:
- MasOS Golden Gate 27.0.1 (should work ok on newer)
- Windows 11 (i think will be ok on 10 but idk)

You can help with testing!
- Clone repository and run someui.Sandbox project from terminal, remember to specify launch argument (Program)
- Send Issues with errors, strange behaviour, bad render etc.
