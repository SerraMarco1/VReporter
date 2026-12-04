import asyncio
from pathlib import Path
import edge_tts

# CONFIGURAZIONE VOCI DISPONIBILI:
# "it-IT-ElsaNeural" (Voce assistente di sistema limpida)
# "it-IT-IsabellaNeural" (La voce usata per le notizie)
# "it-IT-DiegoNeural" (Voce maschile profonda)
VOICE_MODEL = "it-IT-ElsaNeural"

async def genera_audio_sistema(testo: str, nome_file: str):
    percorso_output = Path(nome_file)
    print(f"[TTS Sistema] Generazione: '{testo}' con voce {VOICE_MODEL}")
    
    try:
        comunicazione = edge_tts.Communicate(testo, VOICE_MODEL)
        await comunicazione.save(percorso_output)
        print(f"[TTS Sistema] SUCCESSO: Creato file neurale -> {percorso_output.resolve()}\n")
    except Exception as e:
        print(f"[TTS Sistema] ERRORE critico per {nome_file}: {e}\n")

async def main():
    print("=== AVVIO GENERAZIONE AUDIO PROMPT DI SISTEMA ===")
    
    # Generazione dei due file in formato nativo MP3 (pienamente supportato da Unity 6)
    await genera_audio_sistema(
        "Inserisci una cassetta nel lettore per iniziare.", 
        "prompt_inserisci_cassetta.mp3"
    )
    await genera_audio_sistema(
        "Seleziona un capitolo dal pannello per ascoltare la notizia.", 
        "prompt_seleziona_categoria.mp3"
    )

if __name__ == "__main__":
    asyncio.run(main())