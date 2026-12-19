# The Dead Hour

**A first-person forensic murder mystery made in Unity (URP) with every 3D model generated in Blender from Python.**
EC-301 Computer Graphics semester project, College of E&ME, NUST (Class 46 CE, December 2026).

> At 00:30 Director Dr. Idris Vale is found dead in the cold room of the Meridian Forensic Institute.
> You have 45 in-game minutes to collect evidence without contaminating it, interrogate four suspects,
> and prove **WHO, HOW, WHEN and WHY** on an evidence board. The friendly voice on the intercom is not
> as helpful as he sounds.

## Download and play

Windows build: see **[Releases](../../releases)** and download `TheDeadHour_Windows.zip`, unzip it, then run the .exe inside.
(Windows may show "Windows protected your PC": click More info > Run anyway.)

| Key | Action |
|-----|--------|
| W A S D / mouse | Move / look (Shift = run) |
| E | Interact, collect evidence, use terminals, talk |
| Tab | Notebook (evidence, chain of custody, timeline) |
| F | Flashlight |
| Q | Close terminal |
| Esc | Pause |

## Features

- **Evidence handling:** gloves or the evidence is contaminated, 8-slot evidence bag, chain-of-custody log.
- **Digital forensics terminals:** compare a cloud access log with the local door-controller log, fix a CCTV camera clock that runs 17 minutes fast, and read an admin console.
- **CCTV height measurement:** click four points on a CCTV frame rendered at runtime; height = (figure px / door px) x 2.10 m. Works because the camera is perpendicular to the door (perspective projection).
- **Interrogations:** 3 pressure points per suspect; wrong evidence costs credibility, 3 strikes = Wrong Man ending.
- **Evidence board:** WHO / HOW / WHEN / WHY with red LineRenderer strings, three endings, score and S/A/B/C rank.
- **Realism:** PBR materials, real-time lights at Blender markers, flickering corridor tubes, red emergency light, flashlight, reflection probes, fog, bloom, vignette, colour grading, film grain, depth of field.

## How it was built

| Part | Tools |
|------|-------|
| Level + ~30 props (about 108k triangles) | Blender 5.2, one Python script `Blender/build_dead_hour.py` (bmesh primitives, bevels, cube UVs at 1 UV unit = 1 m, FBX export) |
| Game | Unity 6.3 LTS (6000.3.29f1), Universal Render Pipeline, 27 C# scripts |
| Audio | Pixabay sound effects, intercom voice generated with ElevenLabs |

Open the project: Unity Hub > Add > select this folder > open with **Unity 6000.3.29f1**. Scene: `Assets/_Project/Scenes/Main.unity`.
Rebuild the 3D assets: in Blender, save a .blend, open `build_dead_hour.py` in the Scripting tab, Text > Run Script.

## Team

- **Rujman** - Unity programming, gameplay systems, lighting, build
- **Shamin** - 3D modelling (Blender scripts), materials, audio, report, demo video

Instructor: Dr. Mehwish Naseer. Lab instructor: LE Umair Khalil.

## Credits and licences

- All 3D models and code: original work by the team (written with help from the AI assistant Claude).
- Sound effects from [Pixabay](https://pixabay.com/service/license-summary/) (Pixabay Content License): DRAGON-STUDIO (lab hum), Kuzu420 (tension loop), freesound_community (door, footsteps, glove snap, camera shutter, intercom crackle).
- Intercom voice generated with [ElevenLabs](https://elevenlabs.io).
- Full list: `Docs/assets_used.txt`. The project report is in `Docs/`.
