import os

import requests
from dotenv import load_dotenv

load_dotenv()

# Il Server Access Token non va salvato nel repository.
WIT_TOKEN = os.getenv("WIT_SERVER_TOKEN")
if not WIT_TOKEN:
    raise SystemExit(
        "Variabile WIT_SERVER_TOKEN non configurata. "
        "Copia .env.example in .env e inserisci il token Wit.ai."
    )

URL = "https://api.wit.ai/utterances"

headers = {
    "Authorization": f"Bearer {WIT_TOKEN}",
    "Content-Type": "application/json"
}

# 2. Array completo con TUTTI i 7 intenti e relative frasi di addestramento
utterances = [
    # Intent_Pausa
    {"text": "metti in pausa", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "pausa", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "ferma tutto", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "stoppa tutto", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "ferma", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "stop", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "alt", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "stoppa la notizia", "intent": "Intent_Pausa", "entities": [], "traits": []},
    {"text": "ferma la notizia", "intent": "Intent_Pausa", "entities": [], "traits": []},

    # Intent_Avvia
    {"text": "riprendi", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "avvia la riproduzione", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "play", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "continua", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "riparti", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "ricomincia", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "avvia", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "riavvia", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "riavvia la notizia", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "ricomincia la narrazione", "intent": "Intent_Avvia", "entities": [], "traits": []},
    {"text": "riprendi la narrazione", "intent": "Intent_Avvia", "entities": [], "traits": []},

    # Intent_Silenzia
    {"text": "silenzia la voce", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "silenzia", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "togli l'audio", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "zitto", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "muto", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "silenzio", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "stoppa la voce", "intent": "Intent_Silenzia", "entities": [], "traits": []},
    {"text": "audio off", "intent": "Intent_Silenzia", "entities": [], "traits": []},

    # Intent_AttivaAudio
    {"text": "attiva l'audio", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "rimetti la voce", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "parla", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "riattiva l'audio", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "audio on", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "voglio sentire l'audio", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "voce", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "accendi l'audio", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},
    {"text": "fammi sentire", "intent": "Intent_AttivaAudio", "entities": [], "traits": []},

    # Intent_Avanti
    {"text": "vai avanti", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "salta", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "avanti dieci secondi", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "manda avanti", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "avanti", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "prossimo", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "vai oltre", "intent": "Intent_Avanti", "entities": [], "traits": []},
    {"text": "manda un po' avanti", "intent": "Intent_Avanti", "entities": [], "traits": []},

    # Intent_Indietro
    {"text": "vai indietro", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "torna indietro", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "indietro dieci secondi", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "riascolta", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "indietro", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "ritorna indietro", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "fammi risentire", "intent": "Intent_Indietro", "entities": [], "traits": []},
    {"text": "torna un po' indietro", "intent": "Intent_Indietro", "entities": [], "traits": []},

    # Intent_Espelli
    {"text": "espelli la cassetta", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "togli la cassetta", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "rimuovi la cassetta", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "espelli", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "fuori la cassetta", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "cambia cassetta", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "toglila", "intent": "Intent_Espelli", "entities": [], "traits": []},
    {"text": "estrai", "intent": "Intent_Espelli", "entities": [], "traits": []}
]

print(f"Invio di {len(utterances)} frasi a Wit.ai in corso...")

# 3. Esegui la chiamata API
response = requests.post(URL, headers=headers, json=utterances)

if response.status_code == 200:
    print("Addestramento massivo inviato con successo!")
    print("Risposta dal server:", response.json())
else:
    print(f"Errore {response.status_code}:", response.text)
