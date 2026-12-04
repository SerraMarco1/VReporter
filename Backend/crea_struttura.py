import os
from pathlib import Path

# Lista ufficiale dei comuni forniti
COMUNI = [
    "Bolognola", "Castelsantangelo", "Fiastra", "Gualdo", "Montecavallo",
    "Montesanmartino", "Muccia", "Pennasangiovanni", "Sanginesio", "Serravalle",
    "Ussita", "Valfornace", "Visso", "Cessapalombo", "Pievetorina",
    "Santangelopontano", "Sierravalledichienti"
]

# Lista ufficiale delle categorie richieste
CATEGORIE = [
    "Amministrazione e Politica",
    "Territorio e Urbanistica",
    "Eventi e Cultura",
    "Turismo e Promozione",
    "Ambiente e Salute",
    "Scuola e Istruzione",
    "Sociale e Volontariato"
]

BASE_DIR = Path(__file__).resolve().parent
FONTI_DIR = BASE_DIR / "static" / "fonti"

def genera_albero_libreria():
    print("=== AVVIO GENERAZIONE AUTOMATICA ALBERATURA LIBRERIA ===")
    FONTI_DIR.mkdir(parents=True, exist_ok=True)
    
    contatore_cartelle = 0
    
    for comune in COMUNI:
        comune_path = FONTI_DIR / comune
        comune_path.mkdir(exist_ok=True)
        print(f"[Libreria] Creazione struttura per: {comune}")
        
        for categoria in CATEGORIE:
            # Sostituiamo caratteri speciali per sicurezza sui percorsi del file system se necessario, 
            # ma manteniamo i nomi esatti per il matching con la UI
            cat_path = comune_path / categoria
            cat_path.mkdir(exist_ok=True)
            
            # Generiamo una cartella segnaposto per la prima notizia "001"
            # In questo modo il redattore deve solo incollare i file dentro questa cartella
            notizia_placeholder = cat_path / "001"
            notizia_placeholder.mkdir(exist_ok=True)
            contatore_cartelle += 1
            
    print(f"=== CONFIGURAZIONE COMPLETATA: Generate {contatore_cartelle} sotto-cartelle categoria/notizia ===")
    print(f"Percorso radice fonti: {FONTI_DIR}")

if __name__ == "__main__":
    genera_albero_libreria()