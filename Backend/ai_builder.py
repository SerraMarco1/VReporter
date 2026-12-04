import os
import re
import logging
import json
import asyncio
from pathlib import Path
import requests
from bs4 import BeautifulSoup
from PyPDF2 import PdfReader
import docx
import edge_tts

# GESTIONE ADATTIVA DEGLI IMPORT (Risolve il conflitto di versione LangChain 0.1.x / 0.2.x)
try:
    from langchain_ollama import ChatOllama
except ImportError:
    try:
        from langchain.chat_models import ChatOllama
    except ImportError:
        from langchain_community.chat_models import ChatOllama

try:
    from langchain_ollama import OllamaEmbeddings
except ImportError:
    try:
        from langchain.embeddings import OllamaEmbeddings
    except ImportError:
        from langchain_community.embeddings import OllamaEmbeddings

try:
    from langchain.text_splitter import RecursiveCharacterTextSplitter
except ImportError:
    from langchain_text_splitters import RecursiveCharacterTextSplitter

from langchain_core.messages import SystemMessage, HumanMessage

# Configurazione Logging Strutturato
logging.basicConfig(level=logging.INFO, format="%(asctime)s - %(levelname)s - %(message)s")
logger = logging.getLogger("AI_News_Builder")

# =====================================================================
# CONFIGURAZIONE MODELLI - COMPLIANCE VRAM RTX 4060
# =====================================================================
LLM_MODEL = "gemma4:e2b"  
EMBEDDING_MODEL = "embeddinggemma"
VOICE_MODEL = "it-IT-IsabellaNeural"

def estrai_testo_da_file(percorso_cartella: Path) -> str:
    """Estrae tutto il testo dai documenti TXT, PDF e DOCX presenti nella cartella."""
    testo_completo = ""
    if not percorso_cartella.exists():
        logger.warning(f"[Estrattore] Il percorso {percorso_cartella} non esiste.")
        return testo_completo

    for file in percorso_cartella.iterdir():
        if file.suffix.lower() == '.txt':
            try:
                with open(file, 'r', encoding='utf-8') as f:
                    testo_completo += f.read() + "\n\n"
                    logger.info(f"Letto file TXT: {file.name}")
            except Exception as e:
                logger.error(f"Errore lettura TXT {file.name}: {e}")
                
        elif file.suffix.lower() == '.pdf':
            try:
                reader = PdfReader(file)
                for page in reader.pages:
                    testo_completo += page.extract_text() + "\n"
                logger.info(f"Letto file PDF: {file.name}")
            except Exception as e:
                logger.error(f"Errore lettura PDF {file.name}: {e}")
                
        elif file.suffix.lower() == '.docx':
            try:
                doc = docx.Document(file)
                for para in doc.paragraphs:
                    testo_completo += para.text + "\n"
                logger.info(f"Letto file DOCX: {file.name}")
            except Exception as e:
                logger.error(f"Errore lettura DOCX {file.name}: {e}")

    return testo_completo

def estrai_e_leggi_link(testo: str) -> str:
    """Esegue lo scraping dei link web trovati all'interno dei documenti."""
    url_pattern = re.compile(r'https?://\S+')
    urls = url_pattern.findall(testo)
    testo_web = ""
    
    headers = {
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36'
    }
    
    for url in set(urls):
        logger.info(f"Scraping del link: {url}")
        try:
            response = requests.get(url, headers=headers, timeout=10)
            if response.status_code == 200:
                soup = BeautifulSoup(response.text, 'html.parser')
                paragrafi = soup.find_all('p')
                testo_estratto = " ".join([p.get_text() for p in paragrafi])
                testo_web += f"\n--- Contenuto da {url} ---\n{testo_estratto}\n"
        except Exception as e:
            logger.error(f"Errore scraping {url}: {e}")
            
    return testo_web

def genera_notizia_con_llm(testo_sorgente: str) -> str:
    """Genera la notizia estesa in formato JSON strutturato tramite Gemma 4."""
    if not testo_sorgente.strip():
        return ""

    max_chars = 25000 
    if len(testo_sorgente) > max_chars:
        testo_sorgente = testo_sorgente[:max_chars]

    logger.info(f"[Ollama] Avvio sintesi approfondita con {LLM_MODEL} (Context: 8192, Max Tokens: 1024)...")
    
    # FIX CRITICO: Aggiunto num_predict=1024 per consentire il completamento di testi lunghi senza troncamenti
    llm = ChatOllama(model=LLM_MODEL, temperature=0.3, num_ctx=8192, num_predict=1024, format="json")
    
    system_prompt = """Sei un giornalista professionista radiofonico. Il tuo unico compito è scrivere una notizia approfondita, dettagliata e scorrevole in lingua italiana.
REQUISITO NARRATIVO: La notizia deve essere lunga ed estesa, composta da almeno 3 ampi paragrafi (circa 250-300 parole complessive), ricca di contesto per garantire una narrazione vocale duratura (1-2 minuti).
REQUISITO TECNICO TASSATIVO: Devi restituire ESCLUSIVAMENTE un oggetto JSON valido con la singola chiave "notizia". NESSUNA parola fuori dal JSON.
{
    "notizia": "scrivi qui l'articolo esteso, dettagliato e strutturato in più paragrafi..."
}"""
    
    contenuto_grezzo = ""
    try:
        risposta = llm.invoke([
            SystemMessage(content=system_prompt), 
            HumanMessage(content=f"MATERIALE SORGENTE DA ELABORARE:\n{testo_sorgente}")
        ])
        
        contenuto_grezzo = risposta.content.strip()
        logger.info(f"[Ollama Debug] Payload grezzo ricevuto da {LLM_MODEL}: {contenuto_grezzo}")
        
        # Tentativo di parsing JSON standard
        dati_json = json.loads(contenuto_grezzo)
        testo_generato = dati_json.get("notizia", "").strip()
        
        if not testo_generato:
            for alt_key in ["text", "content", "articolo", "news", "summary"]:
                if alt_key in dati_json:
                    testo_generato = dati_json[alt_key]
                    break
            if not testo_generato and len(dati_json) == 1:
                testo_generato = list(dati_json.values())[0]

        if isinstance(testo_generato, str) and testo_generato.strip():
            testo_pulito = testo_generato.strip()
            logger.info(f"[Ollama Success] Notizia compilata via JSON. Parole: {len(testo_pulito.split())}")
            return testo_pulito

    except (json.JSONDecodeError, Exception) as e:
        logger.warning(f"[Ollama Fallback] Parsing JSON fallito ({e}). Attivazione estrattore Regex d'emergenza...")
        
        if contenuto_grezzo:
            # Sgancia il testo compreso tra il tag "notizia": " e la fine del payload (gestisce anche testi troncati)
            match = re.search(r'"notizia"\s*:\s*"(.*?)"', contenuto_grezzo, re.DOTALL)
            if not match:
                match = re.search(r'"notizia"\s*:\s*"(.*)', contenuto_grezzo, re.DOTALL)
            
            if match:
                testo_estratto = match.group(1).strip()
                # Pulisce eventuali rimasugli di chiusura JSON se il testo era parzialmente troncato
                testo_estratto = re.sub(r'"?\s*}?\s*$', '', testo_estratto).strip()
                testo_estratto = testo_estratto.replace('\\n', '\n').replace('\\"', '"')
                
                if len(testo_estratto) > 20:
                    logger.info(f"[Ollama Regex Success] Testo recuperato e ricostruito dalle macerie del JSON. Parole: {len(testo_estratto.split())}")
                    return testo_estratto

        logger.error("[Ollama Errore Catastrofico] Impossibile recuperare testo utilizzabile dal modello.")
        
    return "Contenuto in fase di aggiornamento nei nostri archivi digitali."

async def genera_audio_neurale(testo: str, percorso_output: Path):
    """Genera il file audio MP3 della narrazione tramite Edge TTS."""
    if not testo.strip():
        return
    try:
        comunicazione = edge_tts.Communicate(testo, VOICE_MODEL)
        await comunicazione.save(str(percorso_output))
        logger.info(f"[TTS] Creato file audio neurale con successo: {percorso_output.name}")
    except Exception as e:
        logger.error(f"Errore TTS: {e}")

def genera_risposta_conversazionale(testo_contesto: str, domanda_utente: str) -> str:
    """Pipeline RAG Contestuale: esegue il chunking ed estrae i frammenti tramite embeddinggemma."""
    if not testo_contesto.strip():
        return "Non ho abbastanza informazioni sui documenti di questa notizia per rispondere."

    logger.info(f"[LangChain RAG] Avvio scomposizione semantica dei documenti...")

    try:
        # 1. Chunking del testo tramite lo splitter adattato di LangChain
        text_splitter = RecursiveCharacterTextSplitter(chunk_size=500, chunk_overlap=100)
        chunks = text_splitter.split_text(testo_contesto)
        
        if not chunks:
            return "I documenti non contengono testo sufficiente."

        # 2. Generazione vettori tramite la classe di Embedding LangChain
        logger.info(f"[LangChain RAG] Generazione vettori tramite modello: {EMBEDDING_MODEL}...")
        embeddings_engine = OllamaEmbeddings(model=EMBEDDING_MODEL)
        
        vettori_chunks = embeddings_engine.embed_documents(chunks)
        vettore_query = embeddings_engine.embed_query(domanda_utente)

        # 3. Calcolo matematico di somiglianza (Similarità Coseno)
        punteggi = []
        for i, v_chunk in enumerate(vettori_chunks):
            dot_product = sum(x * y for x, y in zip(vettore_query, v_chunk))
            norm_q = sum(x * x for x in vettore_query) ** 0.5
            norm_c = sum(x * x for x in v_chunk) ** 0.5
            similarita = dot_product / (norm_q * norm_c) if (norm_q * norm_c) > 0 else 0
            punteggi.append((chunks[i], similarita))

        punteggi.sort(key=lambda x: x[1], reverse=True)
        contesto_filtrato = "\n\n".join([item[0] for item in punteggi[:3]])
        
        logger.info(f"[LangChain RAG Success] Estratti i 3 frammenti più pertinenti.")

    except Exception as e:
        logger.error(f"[LangChain RAG Errore] Fallimento calcolo vettoriale: {e}")
        return "Si è verificato un errore nell'allineamento dei dati vettoriali LangChain."

    # 4. Generazione della risposta tramite ChatOllama di LangChain (Context bilanciato a 4096 per la chat)
    logger.info(f"[LangChain LLM] Invocazione modello conversazionale {LLM_MODEL}...")
    llm = ChatOllama(model=LLM_MODEL, temperature=0.0, num_ctx=4096)
    
    system_prompt = """Sei l'assistente vocale olografico dell'Hub giornalistico VR. Rispondi alla domanda basandoti ESCLUSIVAMENTE sul materiale sorgente fornito tra tripli apici.

VINCOLI DI RISPOSTA TASSATIVI:
1. Se la domanda cerca dati numerici o puntuali, isola solo quelli senza fare riassunti generici.
2. Rispondi in modo sintetico (massimo 1-2 frasi, sotto le 30 parole). L'utente indossa un visore.
3. Evita preamboli come "In base ai documenti..." o saluti iniziali. Rispondi direttamente.
4. Se il dato non è presente nei documenti, rispondi esplicitamente: "Mi dispiace, questo dato specifico non è presente nei documenti di questa notizia." """
    
    human_prompt = f"MATERIALE SORGENTE FILTRATO DI CONTESTO:\n\"\"\"\n{contesto_filtrato}\n\"\"\"\n\nDOMANDA SPECIFICA DELL'UTENTE:\n{domanda_utente}\n\nRisposta diretta:"
    
    try:
        risposta = llm.invoke([SystemMessage(content=system_prompt), HumanMessage(content=human_prompt)])
        return risposta.content.strip()
    except Exception as e:
        logger.error(f"[LangChain LLM Errore] Errore di inferenza chat: {e}")
        return "Si è verificato un errore nell'elaborazione della risposta vocale."