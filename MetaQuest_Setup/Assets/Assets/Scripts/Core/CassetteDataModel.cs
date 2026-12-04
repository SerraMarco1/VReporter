using System.Collections.Generic;
using Newtonsoft.Json;

public class CassetteDataModel
{
    [JsonProperty("comune")]
    public string Comune { get; set; }

    [JsonProperty("language")]
    public string Language { get; set; }

    [JsonProperty("stemma_comune_url")]
    public string StemmaComuneUrl { get; set; }

    [JsonProperty("categorie")]
    public List<CategoriaModel> Categorie { get; set; }
}

public class CategoriaModel
{
    [JsonProperty("nome")]
    public string Nome { get; set; }

    [JsonProperty("notizie")]
    public List<NotiziaModel> Notizie { get; set; }
}

public class NotiziaModel
{
    [JsonProperty("testuali")]
    public TestualiModel Testuali { get; set; }

    [JsonProperty("contenuti")]
    public ContenutiModel Contenuti { get; set; }

    [JsonProperty("timeline")]
    public TimelineModel Timeline { get; set; }
}

public class TestualiModel
{
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("titolo")]
    public string Titolo { get; set; }

    [JsonProperty("data")]
    public string Data { get; set; }

    [JsonProperty("fonte")]
    public string Fonte { get; set; }

    [JsonProperty("link_web")]
    public string LinkWeb { get; set; }

    [JsonProperty("testo_notizia")]
    public string TestoNotizia { get; set; }

    [JsonProperty("geografia")]
    public GeografiaModel Geografia { get; set; }
}

public class GeografiaModel
{
    [JsonProperty("latitudine")]
    public double Latitudine { get; set; }

    [JsonProperty("longitudine")]
    public double Longitudine { get; set; }

    [JsonProperty("indirizzo")]
    public string Indirizzo { get; set; }
}

public class ContenutiModel
{
    [JsonProperty("immagine_ambiente_360")]
    public string ImmagineAmbiente360 { get; set; }

    // NUOVO PARAMETRO: Mappa l'URL della panoramica parziale a 180 gradi
    [JsonProperty("immagine_panoramica_180")]
    public string ImmaginePanoramica180 { get; set; }

    [JsonProperty("immagini_2d")]
    public List<string> Immagini2D { get; set; }

    [JsonProperty("video_2d")]
    public List<string> Video2D { get; set; }

    // NUOVO PARAMETRO: Mappa l'URL del video sferico o 3D stereoscopico
    [JsonProperty("video_360")]
    public string Video360 { get; set; }

    [JsonProperty("modelli_3d")]
    public List<string> Modelli3D { get; set; }

    [JsonProperty("audio_narrazione")]
    public string AudioNarrazione { get; set; } 
}

public class TimelineModel
{
    [JsonProperty("timestamp_inizio")]
    public float TimestampInizio { get; set; }

    [JsonProperty("durata")]
    public float Durata { get; set; }

    [JsonProperty("titolo_sezione")]
    public string TitoloSezione { get; set; }
}