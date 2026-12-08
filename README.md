# Diskpart Manager

A Windows desktop app (WPF, .NET 11) that puts a friendlier face on `diskpart` than Windows Disk Management.
Its main jobs are **partitioning**, **formatting** and **cleaning** disks, with strong safeguards around the destructive ones.

## Requirements

- Windows 10 or 11, x64
- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) to build
- Administrator rights: the app asks for elevation (UAC) when it starts, because diskpart needs it

## Build and run

```powershell
dotnet build DiskpartManager.slnx
dotnet test DiskpartManager.slnx
dotnet run --project src/DiskpartManager
```

## Layout

| Path | What it is |
| --- | --- |
| `src/DiskpartManager.Core` | Platform-neutral logic: disk models, diskpart script builder, safety policy |
| `src/DiskpartManager` | The WPF app: disk discovery, running diskpart, UI |
| `tests/DiskpartManager.Core.Tests` | Unit tests for the script builder and safety policy |
