# RemoteDesktopSolution (SignalR prototype) - .NET 8

## Overview
This is a simple prototype Remote Desktop solution using ASP.NET Core SignalR for signaling/relay and two WPF apps (Host and Client).  
- **RemoteDesktop.Server**: ASP.NET Core app hosting a SignalR hub at `/remoteHub` (https://localhost:5001/remoteHub)
- **RemoteDesktop.Host**: WPF app that captures the primary screen (using `Graphics.CopyFromScreen`) and streams JPEG frames to the server.
- **RemoteDesktop.Client**: WPF app that receives frames and displays them; clicking on the image sends a simple mouse-down event back to the host which injects using `SendInput`.

## Notes
- XAML uses only `Grid` and `Border` (no DockPanel/StackPanel).
- No MVVM pattern; code-behind is used.
- For local testing, run the Server project first (it listens on https://localhost:5001 by default), then run Host and Client.
- VS may prompt to restore NuGet packages. Restore and build in Visual Studio 2022 or `dotnet` CLI.
- This is a prototype: production needs include encryption/auth, better encoding (hardware), delta updates, and NAT traversal.

## How to open
Open the `RemoteDesktopSolution` folder in Visual Studio or extract the ZIP and open `RemoteDesktopSolution.sln`.

