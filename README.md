# VReporter

Sistema di realtà virtuale e AI generativa per il giornalismo immersivo locale,
sviluppato durante il tirocinio nell'ambito del progetto iStream.

Il repository contiene:

- `MetaQuest_Setup`: applicazione VR realizzata con Unity e Meta XR;
- `Backend`: server FastAPI, pipeline AI e contenuti delle cassette;
- `Progettazione`: documentazione e materiali di progetto.

Il sistema è stato provato eseguendo l'app dall'editor di Unity su PC Windows,
con il visore collegato tramite Quest Link e il backend sullo stesso PC.

## Requisiti

- PC Windows;
- visore Meta Quest e app per PC Meta Quest Link (Meta Horizon Link nelle
  versioni più recenti), impostata come runtime OpenXR attivo nelle
  impostazioni generali dell'app;
- Unity Hub con **Unity 6000.3.8f1**;
- Python 3.12;
- [Ollama](https://ollama.com), con i modelli `gemma4:e2b` e `embeddinggemma`;
- connessione a Internet, per Edge TTS, per i comandi vocali (Wit.ai) e per
  le fonti web.

## Download

Il modo più semplice è scaricare `VReporter.zip` dalla sezione **Releases**
del repository (<https://github.com/SerraMarco1/VReporter/releases/latest>)
ed estrarlo.

Il pulsante **Code > Download ZIP** non va usato: in quello ZIP video, audio,
immagini, modelli 3D e font, gestiti con Git LFS, sono sostituiti da piccoli
file di testo e il progetto non funziona.

In alternativa si può clonare il repository con GitHub Desktop, che installa e
gestisce Git LFS automaticamente, oppure da terminale con Git e Git LFS:

```powershell
git lfs install
git clone https://github.com/SerraMarco1/VReporter.git
```

## Backend

Dalla cartella del repository:

```powershell
ollama pull gemma4:e2b
ollama pull embeddinggemma
cd Backend
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
python server.py
```

Il server ascolta su `0.0.0.0:5000` e va lasciato in esecuzione mentre si usa
l'app. La prima risposta della chat può richiedere alcuni minuti, il tempo
necessario a Ollama per caricare i modelli.

## Unity

1. In Unity Hub scegliere **Add > Add project from disk** e selezionare la
   cartella `MetaQuest_Setup`. La prima apertura richiede vari minuti: le
   cartelle `Library`, `Temp`, `Logs`, `obj` e `UserSettings` non sono
   versionate e Unity le ricostruisce, scaricando anche i pacchetti Meta XR.
2. Aprire la scena `Assets/Assets/Scenes/00_StartingScene.unity`.
3. Collegare il visore al PC con Quest Link e premere **Play**.

Il componente `CassetteManager` contiene l'indirizzo del backend nel campo
`serverIP`. Il valore `127.0.0.1` funziona quando Unity e il backend sono in
esecuzione sullo stesso PC, come con Quest Link. Per una build installata
direttamente sul visore occorre invece l'indirizzo IPv4 LAN del PC che esegue
il backend, e in Unity serve il modulo Android Build Support.

## Contenuti

Le cassette vengono lette da `Backend/static/fonti`, con una cartella per
Comune, una per categoria e una cartella numerata per ogni notizia
(per esempio `Bolognola/Ambiente e Salute/001`). Gli asset sono pubblicati
sotto `/static`.

Il repository contiene solo la struttura delle cartelle, senza notizie: ogni
cartella di categoria contiene un file vuoto `.gitkeep`, che serve a
conservarla nel repository, e per il server è una categoria senza notizie. Lo
script `Backend/crea_struttura.py` aggiunge in ogni categoria la cartella vuota
`001`, in cui inserire i file di una nuova notizia.

Il server riconosce i file di una notizia dal tipo e dal nome:

- documenti `.txt`, `.pdf` e `.docx`: fonti del testo;
- `.jpg`/`.png` con `360` nel nome: ambiente a 360°; con `180` o `panoram`
  nel nome: immagine panoramica; gli altri: immagini 2D;
- `.mp4`/`.avi`/`.mov` con `360`, `vr`, `stitched` o `3d` nel nome: video
  immersivo; gli altri: video 2D;
- `.glb`/`.gltf`: modelli 3D.

All'avvio il server genera il testo e l'audio di ogni notizia nuova con Ollama
ed Edge TTS e li salva in `Backend/static/generated_tts`; alle esecuzioni
successive li riusa.

Se una notizia non ha un'immagine a 360°, l'app mostra il proprio ambiente
neutro (`MetaQuest_Setup/Assets/Assets/AmbienteNeutro360.png`).

### Materiali del progetto SNAI

I materiali relativi ai Comuni usati durante lo sviluppo (fonti, immagini,
video e documenti), acquisiti nell'ambito del progetto SNAI, non sono inclusi
nel repository perché derivano da un contratto. Sono disponibili su richiesta,
previo accordo e valutazione da parte degli autori.

## Wit.ai

Il Client Access Token usato dall'app Unity si trova nella configurazione
Meta Voice SDK (`MetaQuest_Setup/Assets/MetaVoiceSDK_Assets.asset`) ed è
necessario al funzionamento dei comandi vocali.

La cartella `MetaQuest_Setup/ProjectSettings/WitConfigExports` contiene
l'esportazione dell'app Wit.ai (intenti ed esempi di frasi), utile per
ricrearla.

Il Server Access Token, più sensibile, non viene versionato. Per usare lo
script di addestramento:

```powershell
cd Backend
Copy-Item .env.example .env
# Inserire il token in .env
python training_witai.py
```
