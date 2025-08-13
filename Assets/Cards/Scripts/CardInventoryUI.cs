using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;
using System.Collections;


public class CardInventoryUI : MonoBehaviour
{
    [Header("Card UI References")]
    public List<Button> cardSlotButtons;
    public List<Image> cardImages;
    public List<GameObject> borderHighlights;
    public Sprite emptyCardSprite;
    public GameObject cardPreviewPanel;
    public Image cardImage;
    [SerializeField] private TextMeshProUGUI cardDescriptionText;

    private int selectedCardIndex = -1;

    [SerializeField] private GameObject useButton;
    [SerializeField] private GameObject deselectButton;

    [SerializeField] private GameObject cardInventoryPanel;

    [SerializeField] private TextMeshProUGUI spoofedLabelText;
    [SerializeField] private GameObject spoofGroup;

    [SerializeField] private TextMeshProUGUI errorText;

    private Coroutine hideErrorCoroutine;


    private void Awake()
    {
        if (useButton != null) useButton.SetActive(false);
        if (deselectButton != null) deselectButton.SetActive(false);
    }


    public void DisplayCards(List<CardBase> cards, bool keepSelection = false)
    {
        for (int i = 0; i < cardImages.Count; i++)
        {
            if (i < cards.Count && cards[i] != null)
            {
                cardImages[i].sprite = cards[i].cardIcon;
                cardImages[i].color = Color.white;
                cardSlotButtons[i].interactable = true;
            }
            else
            {
                ResetCardSlot(i);
            }
            borderHighlights[i].SetActive(false);
            cardImages[i].rectTransform.localScale = Vector3.one;
        }
        if (!keepSelection) selectedCardIndex = -1;
        UpdateSelectionVisuals();
    }

    public void DisplayCards(List<CardInstance> cardInstances, bool keepSelection = false)
    {
        for (int i = 0; i < cardImages.Count; i++)
        {
            if (i < cardInstances.Count && cardInstances[i] != null)
            {
                CardBase baseCard = cardInstances[i].GetCardBase();
                cardImages[i].sprite = baseCard?.cardIcon;
                cardImages[i].color = Color.white;
                cardSlotButtons[i].interactable = true;

                // 🦠 Show infection marker if infected
                Transform marker = cardSlotButtons[i].transform.Find("EnemyCardInfectionIndicator");
                if (marker != null)
                    marker.gameObject.SetActive(cardInstances[i].isInfected);

                // 🕵️ Show spoof overlay icon if card was phished
                string spoofedName = PlayerCardManagerInstance()?.TryGetSpoofedName(cardInstances[i].instanceId);

                // Show spoof overlay icon
                Transform spoofIcon = cardSlotButtons[i].transform.Find("CardImage_" + i + "/SpoofOverlayIcon");
                if (spoofIcon != null)
                {
                    bool isSpoofed = !string.IsNullOrEmpty(spoofedName);
                    spoofIcon.gameObject.SetActive(isSpoofed);
                }

            }
            else
            {
                ResetCardSlot(i);
            }

            borderHighlights[i].SetActive(false);
            cardImages[i].rectTransform.localScale = Vector3.one;
        }

        if (!keepSelection)
            selectedCardIndex = -1;

        UpdateSelectionVisuals();
    }


    private void ResetCardSlot(int i)
    {
        cardImages[i].sprite = emptyCardSprite;
        cardImages[i].color = new Color(1, 1, 1, 0.5f);
        cardSlotButtons[i].interactable = false;

        // 🦠 Infection marker cleanup
        Transform marker = cardSlotButtons[i].transform.Find("Card/EnemyCardInfectionIndicator");
        if (marker != null)
            marker.gameObject.SetActive(false);

        // 🕵️ Spoof icon cleanup
        Transform spoofIcon = cardSlotButtons[i].transform.Find("CardImage_" + i + "/SpoofOverlayIcon");
        if (spoofIcon != null)
            spoofIcon.gameObject.SetActive(false);
    }


    public void OnCardSlotClicked(int index)
    {
        selectedCardIndex = index;
        UpdateSelectionVisuals();

        if (index >= 0 && index < cardImages.Count)
        {
            var instance = PlayerCardManagerInstance()?.cardHandManager?.Hand[index];
            var card = instance?.GetCardBase();
            if (card != null)
            {
                ShowCardPreview(instance);
            }
        }

        if (useButton != null) useButton.SetActive(true);
        if (deselectButton != null) deselectButton.SetActive(true);
    }


    public void DeselectCard()
    {
        selectedCardIndex = -1;
        UpdateSelectionVisuals();
        HideCardPreview();
        if (useButton != null) useButton.SetActive(false);
        if (deselectButton != null) deselectButton.SetActive(false);
    }


    public int GetSelectedCardIndex()
    {
        return selectedCardIndex;
    }


    private void UpdateSelectionVisuals()
    {
        for (int i = 0; i < cardImages.Count; i++)
        {
            bool isSelected = (i == selectedCardIndex);
            cardImages[i].rectTransform.localScale = isSelected ? Vector3.one * 1.1f : Vector3.one;
            borderHighlights[i].SetActive(isSelected);
        }
    }


    public void ShowCardPreview(CardInstance instance)
    {
        if (instance == null)
        {
            Debug.LogWarning("⚠️ [CardInventoryUI] Cannot show preview. CardInstance is null.");
            return;
        }

        CardBase card = instance.GetCardBase();
        if (card == null || card.cardIcon == null)
        {
            Debug.LogWarning("⚠️ [CardInventoryUI] Cannot show preview. CardBase or icon is null.");
            return;
        }

        cardImage.sprite = card.cardIcon;

        // ✅ Set card description (if linked)
        if (cardDescriptionText != null)
        {
            cardDescriptionText.text = card.description;
        }

        // 🕵️ Show spoofed name if available
        string spoofedName = PlayerCardManagerInstance()?.TryGetSpoofedName(instance.instanceId);
        if (!string.IsNullOrEmpty(spoofedName))
        {
            spoofedLabelText.text = $"🕵️ Spoofed from: {spoofedName}";
            spoofGroup.SetActive(true);
        }
        else
        {
            spoofGroup.SetActive(false);
        }

        cardPreviewPanel.SetActive(true);
    }



    public void HideCardPreview()
    {
        cardPreviewPanel.SetActive(false);
    }


    private PlayerCardManager PlayerCardManagerInstance()
    {
        foreach (var player in GameObject.FindGameObjectsWithTag("Player"))
        {
            var netObj = player.GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsOwner)
            {
                return player.GetComponentInChildren<PlayerCardManager>();
            }
        }
        return null;
    }


    public void HideCardControls()
    {
        if (useButton != null) useButton.SetActive(false);
        if (deselectButton != null) deselectButton.SetActive(false);
    }


    public void SetInventoryPanelVisible(bool isVisible)
    {
        if (cardInventoryPanel != null)
            cardInventoryPanel.SetActive(isVisible);
    }

    public void ShowError(string message, float duration = 2f)
    {
        if (errorText == null)
        {
            Debug.LogWarning("⚠️ [CardInventoryUI] ErrorText is not assigned.");
            return;
        }

        errorText.text = message;
        errorText.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(HideErrorAfter(duration));
    }

    private IEnumerator HideErrorAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (errorText != null)
            errorText.gameObject.SetActive(false);
    }
}