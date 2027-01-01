# Streamradio 0.6.5.999 for MediaPortal 1.39

## Original project

- Original repository: https://svn.code.sf.net/p/mp-plugins/code/trunk/plugins/MyStreamradioV2/
- Original author(s): Mark Koenig (kroko)
- Licence: Original upstream source and plugin licensing apply (see the original source headers).
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

Port of MyStreamRadio (Streamradio) from SourceForge `mp-plugins` `MyStreamradioV2` to MediaPortal 1.39 / .NET Framework 4.7.2.

## Status

| Item | Value |
|---|---|
| Version | 0.6.5.999 (repository version 0.6.5.1) |
| Package | `Streamradio-0.6.5.999.mpe1` (238 files) |
| Target | AnyCPU, .NET 4.7.2, MediaPortal 1.39 |
| Build | 0 errors (MSB3270 reference architecture note; 3 unused-variable warnings) |
| Runtime | MediaPortal 1.39 x64 loads `MyStreamRadio.dll` 0.6.5.999, initializes window `15634330` on Titan |
| MPE1 probe | Preflight PASS; install 238 / remove 238 / 0 leftovers |
| Extension GUID | `98e3e22c-1c11-420a-9716-25fdf5212128` |

## Changes from upstream

- Clean MSBuild 15 project retargeted to .NET 4.7.2; MediaPortal references point at 1.39; `CompatibleVersion` set to `1.39.0.0`; version `0.6.5.999`.
- No source-code changes were required for 1.39.
- Package uses the upstream 0.6.5.1 MPE1 data: station XML lists, country flag thumbs, `bassenc.dll`, `lame.exe`, and Blue3/Blue3Wide skins; adds scaled Titan skin copies (`mystreamradio.xml`, `mystreamradio_recs.xml` and media) for 1920x1080 skins.
- `MyStreamRadio.dll` is rebuilt from source; package manifest version is `0.6.5.999`.

## Build

Use MSBuild 15 with `/p:FrameworkPathOverride` under .NET 4.7.2 reference assemblies, then run `tools/mkcfg.py` against the extracted upstream MPE1 and `tools/build_mpe1.py`.
