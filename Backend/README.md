# Local VR backend

## Setup

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python server.py
```

The server exposes:

- `GET /api/cassetta/{id}` for the complete data of a cassette
- `POST /api/chat/notizia` for contextual questions about a news item

At startup the backend scans `Backend/static/fonti`. When it finds documents
without a preprocessed cache, it uses Ollama to generate the text and Edge TTS
to save the audio in `Backend/static/generated_tts`.

The AI features require Ollama with the `gemma4:e2b` and `embeddinggemma`
models:

```powershell
ollama pull gemma4:e2b
ollama pull embeddinggemma
```

With Quest Link, Unity and the backend run on the same PC and `serverIP` stays
`127.0.0.1`. For a build installed on the headset, set `serverIP` in Unity to
the LAN IP of the PC running the backend. Asset URLs are generated
automatically using the same host as the request.

## Wit.ai training

Copy `.env.example` to `.env`, enter `WIT_SERVER_TOKEN` and run:

```powershell
python training_witai.py
```
