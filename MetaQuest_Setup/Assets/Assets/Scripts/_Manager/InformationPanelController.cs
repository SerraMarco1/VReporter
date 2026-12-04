using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Oculus.Interaction;

public class InformationPanelController : MonoBehaviour
{
    [Header("Riferimenti presenti in scena")]
    [SerializeField] private GameObject categoryButtonsRoot;
    [SerializeField] private GameObject textViewRoot;
    [SerializeField] private TextMeshProUGUI bodyText;
    [SerializeField] private GameObject backButtonRoot;
    [SerializeField] private Button backButton;
    [SerializeField] private PokeInteractable backButtonInteractable;

    [Header("Comportamento")]
    [SerializeField] private float debounceSeconds = 0.25f;

    private readonly List<HelpCategory> categories = new List<HelpCategory>();
    private readonly List<SceneButtonBinding> activeBindings = new List<SceneButtonBinding>();
    private readonly List<TextMeshProUGUI> categoryLabels = new List<TextMeshProUGUI>();

    private int selectedCategoryIndex = -1;

    private class HelpCategory
    {
        public string Title;
        public string Body;
    }

    private class SceneButtonBinding
    {
        private readonly Button button;
        private readonly Toggle toggle;
        private readonly PokeInteractable pokeInteractable;
        private readonly Action callback;
        private readonly float debounceSeconds;
        private float lastPressTime = -999f;

        public SceneButtonBinding(Button button, Toggle toggle, PokeInteractable pokeInteractable, Action callback, float debounceSeconds)
        {
            this.button = button;
            this.toggle = toggle;
            this.pokeInteractable = pokeInteractable;
            this.callback = callback;
            this.debounceSeconds = debounceSeconds;

            if (this.button != null)
            {
                this.button.onClick.AddListener(HandleClick);
            }

            if (this.toggle != null)
            {
                this.toggle.SetIsOnWithoutNotify(false);
                this.toggle.onValueChanged.AddListener(HandleToggleChanged);
            }

            if (this.pokeInteractable != null)
            {
                this.pokeInteractable.WhenStateChanged += HandleStateChanged;
            }
        }

        public void Dispose()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }

            if (toggle != null)
            {
                toggle.onValueChanged.RemoveListener(HandleToggleChanged);
            }

            if (pokeInteractable != null)
            {
                pokeInteractable.WhenStateChanged -= HandleStateChanged;
            }
        }

        private void HandleClick()
        {
            InvokeDebounced();
        }

        private void HandleToggleChanged(bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            if (toggle != null)
            {
                toggle.SetIsOnWithoutNotify(false);
            }

            InvokeDebounced();
        }

        private void HandleStateChanged(InteractableStateChangeArgs args)
        {
            if (args.NewState != InteractableState.Select)
            {
                return;
            }

            InvokeDebounced();
        }

        private void InvokeDebounced()
        {
            if (Time.unscaledTime - lastPressTime < debounceSeconds)
            {
                return;
            }

            lastPressTime = Time.unscaledTime;
            callback?.Invoke();
        }
    }

    private void Awake()
    {
        PopulateHelpCategories();
        ResolveMissingSceneReferences();
        ConfigureSceneButtons();
        ConfigureBodyText();
        ShowCategoryList();
    }

    private void OnDestroy()
    {
        ClearBindings();
    }

    private void ResolveMissingSceneReferences()
    {
        if (categoryButtonsRoot == null)
        {
            Transform menu = transform.Find("CanvasRoot/HelpMenuRoot");
            if (menu != null)
            {
                categoryButtonsRoot = menu.gameObject;
            }
            else
            {
                Transform grid = transform.Find("CanvasRoot/UIBackplate+GridLayoutGroup");
                if (grid != null)
                {
                    categoryButtonsRoot = grid.gameObject;
                }
            }
        }

        if (textViewRoot == null)
        {
            Transform textView = transform.Find("CanvasRoot/HelpTextView");
            if (textView != null)
            {
                textViewRoot = textView.gameObject;
            }
        }

        if (bodyText == null && textViewRoot != null)
        {
            TextMeshProUGUI[] labels = textViewRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI label in labels)
            {
                if (label.name == "HelpBodyText")
                {
                    bodyText = label;
                    break;
                }
            }
        }

        if (backButtonRoot == null && textViewRoot != null)
        {
            Transform back = textViewRoot.transform.Find("Help_BackButton");
            if (back == null)
            {
                back = textViewRoot.transform.Find("Help_BackButton_UI");
            }

            if (back != null)
            {
                backButtonRoot = back.gameObject;
            }
        }

        if (backButton == null && backButtonRoot != null)
        {
            backButton = backButtonRoot.GetComponentInChildren<Button>(true);
        }

        if (backButtonInteractable == null && backButtonRoot != null)
        {
            backButtonInteractable = backButtonRoot.GetComponentInChildren<PokeInteractable>(true);
        }
    }

    private void ConfigureSceneButtons()
    {
        ClearBindings();
        categoryLabels.Clear();

        if (categoryButtonsRoot == null)
        {
            Debug.LogError("[InformationPanelController] categoryButtonsRoot non assegnato: il pannello informazioni deve avere i bottoni in scena.");
            return;
        }

        List<Transform> buttonRoots = FindDirectButtonRoots(categoryButtonsRoot.transform);
        int buttonCount = Mathf.Min(buttonRoots.Count, categories.Count);

        for (int i = 0; i < buttonCount; i++)
        {
            ConfigureCategoryButton(buttonRoots[i], categories[i].Title, i);
        }

        for (int i = buttonCount; i < buttonRoots.Count; i++)
        {
            buttonRoots[i].gameObject.SetActive(false);
        }

        Toggle backToggle = backButtonRoot != null ? backButtonRoot.GetComponentInChildren<Toggle>(true) : null;
        if (backButtonRoot == null || (backButton == null && backToggle == null && backButtonInteractable == null))
        {
            Debug.LogError("[InformationPanelController] Bottone Indietro non assegnato o senza Button/Toggle/PokeInteractable.");
            return;
        }

        ConfigureButtonText(backButtonRoot.transform, "Indietro");
        activeBindings.Add(new SceneButtonBinding(backButton, backToggle, backButtonInteractable, ShowCategoryList, debounceSeconds));
    }

    private List<Transform> FindDirectButtonRoots(Transform parent)
    {
        List<Transform> buttons = new List<Transform>();
        foreach (Transform child in parent)
        {
            if (child.GetComponentInChildren<Button>(true) != null ||
                child.GetComponentInChildren<Toggle>(true) != null ||
                child.GetComponentInChildren<PokeInteractable>(true) != null)
            {
                buttons.Add(child);
            }
        }

        return buttons;
    }

    private void ConfigureCategoryButton(Transform buttonRoot, string title, int index)
    {
        buttonRoot.gameObject.SetActive(true);
        TextMeshProUGUI label = ConfigureButtonText(buttonRoot, title);
        categoryLabels.Add(label);

        Button button = buttonRoot.GetComponentInChildren<Button>(true);
        Toggle toggle = buttonRoot.GetComponentInChildren<Toggle>(true);
        PokeInteractable pokeInteractable = buttonRoot.GetComponentInChildren<PokeInteractable>(true);
        if (button == null && toggle == null && pokeInteractable == null)
        {
            Debug.LogWarning($"[InformationPanelController] Il bottone '{buttonRoot.name}' non ha Button/Toggle/PokeInteractable.");
            return;
        }

        int capturedIndex = index;
        activeBindings.Add(new SceneButtonBinding(button, toggle, pokeInteractable, () => SelectCategory(capturedIndex), debounceSeconds));
    }

    private TextMeshProUGUI ConfigureButtonText(Transform buttonRoot, string title)
    {
        TextMeshProUGUI primaryLabel = FindPrimaryLabel(buttonRoot);
        TextMeshProUGUI[] labels = buttonRoot.GetComponentsInChildren<TextMeshProUGUI>(true);

        foreach (TextMeshProUGUI label in labels)
        {
            bool isPrimary = label == primaryLabel;
            label.gameObject.SetActive(isPrimary);
            label.raycastTarget = false;

            if (!isPrimary)
            {
                label.text = string.Empty;
            }
        }

        DisableDecorativeButtonChildren(buttonRoot);

        if (primaryLabel == null)
        {
            return null;
        }

        primaryLabel.gameObject.SetActive(true);
        primaryLabel.text = title;
        primaryLabel.alignment = TextAlignmentOptions.Center;
        primaryLabel.enableAutoSizing = true;
        primaryLabel.fontSizeMin = 8f;
        primaryLabel.fontSizeMax = 15f;
        primaryLabel.textWrappingMode = TextWrappingModes.Normal;
        primaryLabel.fontStyle = FontStyles.Bold;
        primaryLabel.color = Color.white;

        RectTransform labelRect = primaryLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 6f);
        labelRect.offsetMax = new Vector2(-8f, -6f);

        return primaryLabel;
    }

    private TextMeshProUGUI FindPrimaryLabel(Transform buttonRoot)
    {
        TextMeshProUGUI[] labels = buttonRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI label in labels)
        {
            if (label.name == "Label")
            {
                return label;
            }
        }

        return labels.Length > 0 ? labels[0] : null;
    }

    private void DisableDecorativeButtonChildren(Transform buttonRoot)
    {
        Transform[] children = buttonRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child == buttonRoot)
            {
                continue;
            }

            string childName = child.name.ToLowerInvariant();
            if (childName == "icon" || childName == "space")
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void ConfigureBodyText()
    {
        if (bodyText == null)
        {
            Debug.LogError("[InformationPanelController] bodyText non assegnato: il testo spiegazione deve essere un TextMeshProUGUI presente in scena.");
            return;
        }

        bodyText.richText = true;
        bodyText.raycastTarget = false;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        bodyText.overflowMode = TextOverflowModes.Overflow;
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 10f;
        bodyText.fontSizeMax = Mathf.Max(18f, bodyText.fontSize);
    }

    private void SelectCategory(int index)
    {
        if (index < 0 || index >= categories.Count)
        {
            return;
        }

        selectedCategoryIndex = index;

        if (categoryButtonsRoot != null)
        {
            categoryButtonsRoot.SetActive(false);
        }

        if (textViewRoot != null)
        {
            textViewRoot.SetActive(true);
        }

        if (backButtonRoot != null)
        {
            backButtonRoot.SetActive(true);
        }

        HelpCategory category = categories[index];
        if (bodyText != null)
        {
            bodyText.text = $"<b>{category.Title}</b>\n\n{category.Body}";
        }

        UpdateCategoryLabelState();
    }

    private void ShowCategoryList()
    {
        selectedCategoryIndex = -1;

        if (categoryButtonsRoot != null)
        {
            categoryButtonsRoot.SetActive(true);
        }

        if (textViewRoot != null)
        {
            textViewRoot.SetActive(false);
        }

        if (bodyText != null)
        {
            bodyText.text = string.Empty;
        }

        UpdateCategoryLabelState();
    }

    private void UpdateCategoryLabelState()
    {
        for (int i = 0; i < categoryLabels.Count; i++)
        {
            if (categoryLabels[i] == null)
            {
                continue;
            }

            bool selected = i == selectedCategoryIndex;
            categoryLabels[i].fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            categoryLabels[i].color = selected ? Color.white : new Color(0.92f, 0.96f, 1f, 1f);
        }
    }

    private void ClearBindings()
    {
        foreach (SceneButtonBinding binding in activeBindings)
        {
            binding.Dispose();
        }

        activeBindings.Clear();
    }

    private void PopulateHelpCategories()
    {
        categories.Clear();
        categories.Add(new HelpCategory { Title = "Panoramica", Body = OverviewText() });
        categories.Add(new HelpCategory { Title = "Cassetta", Body = CassetteText() });
        categories.Add(new HelpCategory { Title = "Categorie", Body = CategoriesText() });
        categories.Add(new HelpCategory { Title = "Timeline", Body = TimelineText() });
        categories.Add(new HelpCategory { Title = "Pulsantiera", Body = ControlsText() });
        categories.Add(new HelpCategory { Title = "Media e 3D", Body = MediaText() });
        categories.Add(new HelpCategory { Title = "Voce e comfort", Body = VoiceAndComfortText() });
    }

    private string OverviewText()
    {
        return "Il sistema usa la metafora fisica della cassetta per caricare le notizie di un Comune. "
            + "Dopo l'inserimento, il backend invia categorie, notizie, media, ambiente 360, modelli 3D e testo. "
            + "L'utente resta seduto e controlla tutto con pannelli, timeline e pulsanti fisici.";
    }

    private string CassetteText()
    {
        return "La cassetta contiene l'ID del Comune. Inserendola nel lettore, la Snap Zone la aggancia, la anima verso l'interno e poi chiede i dati al CassetteManager. "
            + "Espellendola o rimuovendola, il sistema ferma i contenuti, svuota timeline e modelli, e torna allo stato di default.";
    }

    private string CategoriesText()
    {
        return "Il pannello capitoli mostra solo le categorie con almeno una notizia. "
            + "Toccando una categoria, la timeline viene popolata con le notizie disponibili e parte la prima notizia della sezione selezionata.";
    }

    private string TimelineText()
    {
        return "La timeline consente di scegliere le notizie e scorrere il tempo del contenuto attivo. "
            + "Durante lo scrub, video e narrazione vengono sincronizzati evitando seek troppo frequenti, cosi' il visore mantiene un framerate piu' stabile.";
    }

    private string ControlsText()
    {
        return "La pulsantiera gestisce indietro 10 secondi, avanti 10 secondi, pausa/avvio, silenzia voce ed espulsione cassetta. "
            + "Se non c'e' una cassetta o una notizia attiva, i tasti mostrano un messaggio di stato invece di eseguire azioni ambigue.";
    }

    private string MediaText()
    {
        return "Lo schermo centrale riproduce immagini e video 2D. Il pannello testo notizia mostra il testo completo della notizia, cosi' l'utente puo' leggere oltre che ascoltare. "
            + "I modelli 3D associati vengono caricati sul tavolino laterale e rimossi al cambio notizia.";
    }

    private string VoiceAndComfortText()
    {
        return "La parte vocale sara' collegata in una fase successiva agli stessi comandi della pulsantiera. "
            + "L'esperienza resta pensata per uso da seduti, senza locomozione artificiale, con fade-to-black nei cambi ambiente per ridurre disorientamento e motion sickness.";
    }
}
