# Backend locale VR

## Setup

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
python server.py
```

Il server espone:

- `GET /api/cassetta/{id}` per i dati completi di una cassetta
- `POST /api/chat/notizia` per le domande contestuali su una notizia

All'avvio il backend scansiona `Backend/static/fonti`. Quando trova documenti
senza cache pre-elaborata, usa Ollama per generare il testo ed Edge TTS per
salvare l'audio in `Backend/static/generated_tts`.

Le funzioni AI richiedono Ollama con i modelli `gemma4:e2b` e
`embeddinggemma`:

```powershell
ollama pull gemma4:e2b
ollama pull embeddinggemma
```

Con Quest Link, Unity e il backend sono sullo stesso PC e `serverIP` resta
`127.0.0.1`. Per una build installata sul visore, in Unity imposta `serverIP`
sull'IP LAN del PC che esegue il backend. Gli URL degli asset vengono generati
automaticamente usando lo stesso host della richiesta.

## Addestramento Wit.ai

Copia `.env.example` in `.env`, inserisci `WIT_SERVER_TOKEN` e avvia:

```powershell
python training_witai.py
```
