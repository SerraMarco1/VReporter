# VReporter

A virtual reality and generative AI system for local immersive journalism,
developed during an internship as part of the iStream project.

The repository contains:

- `MetaQuest_Setup`: the VR application, built with Unity and Meta XR;
- `Backend`: the FastAPI server, the AI pipeline and the cassette contents;
- `Progettazione`: design documents and materials.

The design documents in `Progettazione`, the code comments and the
identifiers are in Italian.

The system was tested by running the app from the Unity editor on a Windows
PC, with the headset connected through Quest Link and the backend running on
the same PC.

## Requirements

- Windows PC;
- a Meta Quest headset and the Meta Quest Link PC app (Meta Horizon Link in
  recent versions), set as the active OpenXR runtime in the app's general
  settings;
- Unity Hub with **Unity 6000.3.8f1**;
- Python 3.12;
- [Ollama](https://ollama.com), with the `gemma4:e2b` and `embeddinggemma`
  models;
- an Internet connection, for Edge TTS, voice commands (Wit.ai) and web
  sources.

## Download

The easiest way is to download `VReporter.zip` from the repository's
**Releases** section (<https://github.com/SerraMarco1/VReporter/releases/latest>)
and extract it.

Do not use the **Code > Download ZIP** button: in that ZIP, videos, audio,
images, 3D models and fonts, which are managed with Git LFS, are replaced by
small text files and the project does not work.

Alternatively, you can clone the repository with GitHub Desktop, which
installs and manages Git LFS automatically, or from a terminal with Git and
Git LFS:

```powershell
git lfs install
git clone https://github.com/SerraMarco1/VReporter.git
```

## Backend

From the repository folder:

```powershell
ollama pull gemma4:e2b
ollama pull embeddinggemma
cd Backend
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
python server.py
```

The server listens on `0.0.0.0:5000` and must be left running while the app
is in use. The first chat response may take a few minutes, the time Ollama
needs to load the models.

## Unity

1. In Unity Hub, choose **Add > Add project from disk** and select the
   `MetaQuest_Setup` folder. The first opening takes several minutes: the
   `Library`, `Temp`, `Logs`, `obj` and `UserSettings` folders are not
   versioned and Unity rebuilds them, also downloading the Meta XR packages.
2. Open the scene `Assets/Assets/Scenes/00_StartingScene.unity`.
3. Connect the headset to the PC with Quest Link and press **Play**.

The `CassetteManager` component holds the backend address in the `serverIP`
field. The value `127.0.0.1` works when Unity and the backend run on the same
PC, as with Quest Link. For a build installed directly on the headset, use
the LAN IPv4 address of the PC running the backend instead; Unity also needs
the Android Build Support module.

## Contents

Cassettes are read from `Backend/static/fonti`, with one folder per
municipality, one per category and one numbered folder per news item
(for example `Bolognola/Ambiente e Salute/001`). Assets are served under
`/static`.

The repository contains only the folder structure, with no news items: each
category folder contains an empty `.gitkeep` file, which keeps it in the
repository, and the server treats it as a category with no news. The script
`Backend/crea_struttura.py` adds an empty `001` folder to each category, where
the files of a new news item can be placed.

The server recognizes the files of a news item by type and name:

- `.txt`, `.pdf` and `.docx` documents: text sources;
- `.jpg`/`.png` with `360` in the name: 360° environment; with `180` or
  `panoram` in the name: panoramic image; all others: 2D images;
- `.mp4`/`.avi`/`.mov` with `360`, `vr`, `stitched` or `3d` in the name:
  immersive video; all others: 2D videos;
- `.glb`/`.gltf`: 3D models.

At startup the server generates the text and audio of each new news item
with Ollama and Edge TTS and saves them in `Backend/static/generated_tts`;
later runs reuse them.

If a news item has no 360° image, the app shows its own neutral environment
(`MetaQuest_Setup/Assets/Assets/AmbienteNeutro360.png`).

The app's interface and the generated content are in Italian.

### SNAI project materials

The municipality materials used during development (sources, images, videos
and documents), acquired as part of the SNAI project, are not included in the
repository because they derive from a contract. They are available on
request, subject to agreement with and evaluation by the authors.

## Wit.ai

The Client Access Token used by the Unity app is stored in the Meta Voice SDK
configuration (`MetaQuest_Setup/Assets/MetaVoiceSDK_Assets.asset`) and is
required for voice commands to work.

The `MetaQuest_Setup/ProjectSettings/WitConfigExports` folder contains the
export of the Wit.ai app (intents and example utterances), useful for
recreating it.

The Server Access Token, which is more sensitive, is not versioned. To use the
training script:

```powershell
cd Backend
Copy-Item .env.example .env
# Put the token in .env
python training_witai.py
```
