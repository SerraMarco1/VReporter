import copy
import logging
import os
from pathlib import Path
from fastapi import FastAPI, HTTPException, Request
from fastapi.staticfiles import StaticFiles
import uvicorn
import time  
from pydantic import BaseModel

# Importazione delle funzioni ottimizzate dal modulo AI builder
from ai_builder import (
    estrai_testo_da_file, 
    estrai_e_leggi_link, 
    genera_notizia_con_llm, 
    genera_audio_neurale, 
    genera_risposta_conversazionale
)

# Configurazione rigorosa del Logging Strutturato
logging.basicConfig(
    level=logging.INFO, 
    format="%(asctime)s - %(levelname)s - [%(name)s] %(message)s"
)
logger = logging.getLogger("VR_FastAPI_Backend")

BASE_DIR = Path(__file__).resolve().parent
STATIC_DIR = BASE_DIR / "static"
STATIC_DIR.mkdir(exist_ok=True)

TTS_DIR = STATIC_DIR / "generated_tts"
TTS_DIR.mkdir(exist_ok=True)

FONTI_DIR = STATIC_DIR / "fonti"
FONTI_DIR.mkdir(exist_ok=True)

class ChatRequest(BaseModel):
    cassette_id: str
    categoria_nome: str
    news_id: str
    domanda_utente: str

app = FastAPI(title="VR Immersive Journalism Backend - Panorama & 3D Video Expansion")
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")

DATABASE_CASSETTE = {}

@app.on_event("startup")
async def scansiona_e_compila_libreria_fonti():
    logger.info("=== AVVIO SCANSIONE STRUTTURALE FONTI (EXPANDED PANORAMA & 3D MULTIMEDIA) ===")
    
    if not FONTI_DIR.exists():
        logger.error(f"[Startup Errore] Radice fonti '{FONTI_DIR}' non trovata.")
        return

    for comune_dir in FONTI_DIR.iterdir():
        if not comune_dir.is_dir():
            continue
            
        cassette_id = comune_dir.name
        
        # Stemma di ripiego solo se presente: senza stemma l'app nasconde il pannello
        stemma_nome = "stemma_verticale.png" if (STATIC_DIR / "stemma_verticale.png").exists() else None
        for ext in ['.png', '.jpg', '.jpeg']:
            potential_stemma = comune_dir / f"stemma{ext}"
            if potential_stemma.exists():
                stemma_nome = f"fonti/{cassette_id}/{potential_stemma.name}"
                break

        DATABASE_CASSETTE[cassette_id] = {
            "comune": cassette_id.replace("_", " ").title(),
            "language": "IT",
            "stemma_comune_url": stemma_nome,
            "categorie": []
        }

        for cat_dir in comune_dir.iterdir():
            if not cat_dir.is_dir():
                continue
                
            cat_nome = cat_dir.name
            struttura_categoria = {
                "nome": cat_nome,
                "notizie": []
            }

            for news_dir in cat_dir.iterdir():
                if not news_dir.is_dir():
                    continue
                    
                news_id = news_dir.name
                files_nella_notizia = [f for f in news_dir.iterdir() if f.is_file()]
                if not files_nella_notizia:
                    continue

                immagini_2d = []
                video_2d = []
                modelli_3d = []
                # Ambiente di ripiego solo se presente: senza, l'app usa il suo ambiente neutro
                ambiente_360 = "piazza_360.jpg" if (STATIC_DIR / "piazza_360.jpg").exists() else None
                immagine_panoramica_180 = None
                video_360 = None

                for file in files_nella_notizia:
                    ext = file.suffix.lower()
                    rel_path = f"fonti/{cassette_id}/{cat_nome}/{news_id}/{file.name}"
                    fname_lower = file.name.lower()
                    
                    if ext in ['.glb', '.gltf']:
                        modelli_3d.append(rel_path)
                    elif ext in ['.mp4', '.avi', '.mov']:
                        if "360" in fname_lower or "vr" in fname_lower or "stitched" in fname_lower or "3d" in fname_lower:
                            video_360 = rel_path
                            logger.info(f"    [Media Routing] Rilevato Video 360/3D Immersivo: {file.name}")
                        else:
                            video_2d.append(rel_path)
                    elif ext in ['.jpg', '.jpeg', '.png']:
                        if "360" in fname_lower:
                            ambiente_360 = rel_path
                        elif "180" in fname_lower or "panoram" in fname_lower:
                            immagine_panoramica_180 = rel_path
                            logger.info(f"    [Media Routing] Rilevata Immagine Panoramica 180°: {file.name}")
                        else:
                            immagini_2d.append(rel_path)

                audio_filename = f"tts_{cassette_id}_{cat_nome}_{news_id}.mp3".replace(" ", "_").lower()
                audio_path = TTS_DIR / audio_filename
                txt_filename = f"text_{cassette_id}_{cat_nome}_{news_id}.txt".replace(" ", "_").lower()
                txt_path = TTS_DIR / txt_filename

                testo_notizia_generato = ""

                # VISUALIZZAZIONE LOG STATO CACHE NEL CMD
                if txt_path.exists() and audio_path.exists():
                    try:
                        testo_notizia_generato = txt_path.read_text(encoding='utf-8')
                        logger.info(f"    [Cache Hit] Notizia '{news_id}' scaricata da file locali pre-elaborati (LLM + TTS pronti).")
                    except Exception as e:
                        logger.error(f"Errore lettura cache di testo per notizia {news_id}: {e}")

                if not testo_notizia_generato or not audio_path.exists():
                    logger.info(f"    [AI Pipeline Trigger] Notizia '{news_id}' non presente in cache. Esecuzione scansione documenti e ricerca web...")
                    testo_locale = estrai_testo_da_file(news_dir)
                    testo_web = estrai_e_leggi_link(testo_locale)
                    contesto = testo_locale + "\n" + testo_web
                    
                    if contesto.strip():
                        testo_notizia_generato = genera_notizia_con_llm(contesto)
                        if testo_notizia_generato:
                            txt_path.write_text(testo_notizia_generato, encoding='utf-8')
                            await genera_audio_neurale(testo_notizia_generato, audio_path)
                            logger.info(f"    [AI Pipeline Success] Generazione articolo LLM e file MP3 TTS completata per '{news_id}'.")
                        else:
                            testo_notizia_generato = "Contenuto in fase di aggiornamento."
                    else:
                        testo_notizia_generato = "Nessun documento sorgente trovato nella cartella."

                struttura_notizia = {
                    "testuali": {
                        "id": news_id,
                        "titolo": f"Notizia {news_id} - {cat_nome}",
                        "testo_notizia": testo_notizia_generato,
                    },
                    "contenuti": {
                        "immagine_ambiente_360": ambiente_360,
                        "immagine_panoramica_180": immagine_panoramica_180,
                        "immagini_2d": immagini_2d,
                        "video_2d": video_2d,
                        "video_360": video_360,
                        "audio_narrazione": f"generated_tts/{audio_filename}" if audio_path.exists() else None,
                        "modelli_3d": modelli_3d,
                    },
                    "timeline": {"timestamp_inizio": 0.0, "durata": 0.0}
                }
                struttura_categoria["notizie"].append(struttura_notizia)
            
            if len(struttura_categoria["notizie"]) > 0:
                DATABASE_CASSETTE[cassette_id]["categorie"].append(struttura_categoria)

    logger.info("=== SCANSIONE EXPANDED COMPLETATA: SERVER PRONTO ===")

def _static_url(request: Request, asset_name: str | None) -> str | None:
    if not asset_name: 
        return None
    if asset_name.startswith("http://") or asset_name.startswith("https://"): 
        return asset_name
    return str(request.url_for("static", path=asset_name.replace("\\", "/").lstrip("/")))

@app.get("/api/cassetta/{cassette_id}")
async def get_cassette_data(cassette_id: str, request: Request):
    if cassette_id not in DATABASE_CASSETTE: 
        raise HTTPException(status_code=404, detail="Comune non trovato.")
    
    payload = copy.deepcopy(DATABASE_CASSETTE[cassette_id])
    payload["stemma_comune_url"] = _static_url(request, payload.get("stemma_comune_url"))
    
    for categoria in payload.get("categorie", []):
        for notizia in categoria.get("notizie", []):
            contenuti = notizia.setdefault("contenuti", {})
            
            contenuti["immagine_ambiente_360"] = _static_url(request, contenuti.get("immagine_ambiente_360"))
            contenuti["immagine_panoramica_180"] = _static_url(request, contenuti.get("immagine_panoramica_180"))
            contenuti["video_360"] = _static_url(request, contenuti.get("video_360"))
            
            for key in ("immagini_2d", "video_2d", "modelli_3d"):
                contenuti[key] = [url for url in (_static_url(request, a) for a in contenuti.get(key, [])) if url]
            
            if contenuti.get("audio_narrazione"):
                contenuti["audio_narrazione"] = _static_url(request, contenuti["audio_narrazione"])
                
    return payload

@app.post("/api/chat/notizia")
async def chat_con_notizia(request: ChatRequest, req_context: Request):
    news_dir = FONTI_DIR / request.cassette_id / request.categoria_nome / request.news_id
    if not news_dir.exists() or not news_dir.is_dir():
        raise HTTPException(status_code=404, detail="Contesto non trovato.")
    
    testo_contesto = estrai_testo_da_file(news_dir)
    risposta_testo = genera_risposta_conversazionale(testo_contesto if testo_contesto.strip() else "", request.domanda_utente)
    
    timestamp = int(time.time())
    audio_filename = f"chat_{request.cassette_id}_{request.news_id}_{timestamp}.mp3".replace(" ", "_").lower()
    audio_path = TTS_DIR / audio_filename
    await genera_audio_neurale(risposta_testo, audio_path)
    
    audio_url = _static_url(req_context, f"generated_tts/{audio_filename}") if audio_path.exists() else None
    return {"risposta_testo": risposta_testo, "audio_url": audio_url}

if __name__ == "__main__":
    uvicorn.run(app, host="0.0.0.0", port=5000)