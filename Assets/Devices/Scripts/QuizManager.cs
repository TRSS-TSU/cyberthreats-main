using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class QuizManager : MonoBehaviour
{

    // ─────────────────────────────────────────────────────────────
    // 🎯 Canvas Configurations
    // ─────────────────────────────────────────────────────────────
    [Header("Canvas Sections")]
    [SerializeField] private GameObject desktopBackground;
    [SerializeField] private GameObject quizBackground;

    [Header("Control Buttons")]

    [SerializeField] private Button quizCloseButton;

    // ─────────────────────────────────────────────────────────────
    // 🎯 Quiz Configuration
    // ─────────────────────────────────────────────────────────────
    [Header("Question Source")]
    public QuestionDatabase questionDatabase;

    [Header("Card Reward Pools")]
    public List<CardBase> attackerCardPool;
    public List<CardBase> defenderCardPool;

    // ─────────────────────────────────────────────────────────────
    // 📋 Runtime Quiz State
    // ─────────────────────────────────────────────────────────────
    private List<QuestionData> activeQuestions = new();
    private QuestionData currentQuestion;
    private bool answered = false;
    private ComputerDevice activeDevice;

    // ─────────────────────────────────────────────────────────────
    // 🖼️ UI Elements
    // ─────────────────────────────────────────────────────────────
    [Header("UI Elements")]
    public TextMeshProUGUI questionText;
    public TextMeshProUGUI feedbackText;
    public GameObject multipleChoicePanel;
    public GameObject trueFalsePanel;
    public List<Button> answerButtons;
    public Button trueButton;
    public Button falseButton;
    public Button nextButton;
    [SerializeField] private Button trainingButton;


    // ─────────────────────────────────────────────────────────────
    // 🖼️ Device Information
    // ─────────────────────────────────────────────────────────────
    [Header("Device Info UI")]
    [SerializeField] private TextMeshProUGUI deviceNameText;
    [SerializeField] private TextMeshProUGUI deviceHealthText;


    void Awake()
    {

        if (quizCloseButton != null)
        {
            quizCloseButton.onClick.RemoveAllListeners();
            quizCloseButton.onClick.AddListener(HideQuiz);
        }

        if (trainingButton != null)
        {
            trainingButton.onClick.RemoveAllListeners();
            trainingButton.onClick.AddListener(ShowQuiz);
        }
    }

    void Start()
    {
        if (questionDatabase == null || questionDatabase.questions.Count == 0)
        {
            questionText.text = "No questions available.";
            return;
        }

        activeQuestions = new List<QuestionData>(questionDatabase.questions);
        Shuffle(activeQuestions);

        nextButton.onClick.AddListener(LoadNextQuestion);
        LoadNextQuestion();
    }

    public void SetupForDevice(ComputerDevice device)
    {
        activeDevice = device;
    }


    void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randIndex = Random.Range(i, list.Count);
            (list[i], list[randIndex]) = (list[randIndex], list[i]);
        }
    }

    void LoadNextQuestion()
    {
        feedbackText.text = "";
        answered = false;

        DisableAllAnswerButtons();
        feedbackText.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);


        if (activeQuestions.Count == 0)
        {
            questionText.text = "Training complete!";
            multipleChoicePanel.SetActive(false);
            trueFalsePanel.SetActive(false);

            return;
        }

        currentQuestion = activeQuestions[0];
        activeQuestions.RemoveAt(0);
        questionText.text = currentQuestion.questionText;

        if (currentQuestion.isTrueFalse)
            SetupTrueFalse();
        else
            SetupMultipleChoice();
    }

    void SetupTrueFalse()
    {
        trueFalsePanel.SetActive(true);
        multipleChoicePanel.SetActive(false);

        trueButton.gameObject.SetActive(true);
        falseButton.gameObject.SetActive(true);

        trueButton.interactable = true;
        falseButton.interactable = true;

        trueButton.onClick.RemoveAllListeners();
        falseButton.onClick.RemoveAllListeners();

        trueButton.onClick.AddListener(() => HandleAnswer(0));
        falseButton.onClick.AddListener(() => HandleAnswer(1));
    }


    void SetupMultipleChoice()
    {
        trueFalsePanel.SetActive(false);
        multipleChoicePanel.SetActive(true);

        QuestionData questionAtAssignment = currentQuestion; // capture for closure

        for (int i = 0; i < answerButtons.Count; i++)
        {
            answerButtons[i].onClick.RemoveAllListeners();

            if (i < questionAtAssignment.answers.Count)
            {
                answerButtons[i].gameObject.SetActive(true);
                answerButtons[i].interactable = true;
                answerButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = questionAtAssignment.answers[i];

                int index = i; // local copy for closure
                answerButtons[i].onClick.AddListener(() =>
                {
                    if (questionAtAssignment == currentQuestion)
                        HandleAnswer(index);
                });
            }
            else
            {
                answerButtons[i].gameObject.SetActive(false);
            }
        }
    }

    void HandleAnswer(int selectedIndex)
    {
        DisableAllAnswerButtons();

        if (selectedIndex < 0 || selectedIndex >= currentQuestion.answers.Count)
        {
            feedbackText.text = "Invalid answer selection.";
            return;
        }

        bool correct = selectedIndex == currentQuestion.correctAnswerIndex;
        feedbackText.text = correct
            ? "Correct!"
            : $"Incorrect. Correct was: {currentQuestion.answers[currentQuestion.correctAnswerIndex]}";

        if (correct)
        {
            GivePlayerRandomCard();
        }
    }

    void DisableAllAnswerButtons()
    {
        foreach (var btn in answerButtons)
        {
            btn.interactable = false;
        }

        trueButton.interactable = false;
        falseButton.interactable = false;
        feedbackText.gameObject.SetActive(true);
        nextButton.gameObject.SetActive(true);

    }

    void GivePlayerRandomCard()
    {
        if (answered) return;
        answered = true;

        GameObject player = GetLocalPlayerObject();
        if (player == null) return;

        var playerRole = player.GetComponent<PlayerRole>();
        if (playerRole == null) return;

        var cardManager = player.GetComponentInChildren<PlayerCardManager>();
        if (cardManager == null) return;

        List<CardBase> cardPool = playerRole.AssignedRole.Value == RoleType.Attacker
            ? attackerCardPool
            : defenderCardPool;

        if (cardPool == null || cardPool.Count == 0) return;

        CardBase reward = GetWeightedRandomCard(cardPool);

        var instance = new CardInstance(reward.cardName);  // ✅ create instance with ID
        cardManager.AddCardToServerHandServerRpc(instance.cardName, instance.instanceId, instance.isInfected, "");
    }
    CardBase GetWeightedRandomCard(List<CardBase> pool)
    {
        float uncommonWeight = 0.3f;
        float rareWeight = 0.1f;

        float roll = Random.value;
        CardRarity chosenRarity = CardRarity.Common;

        if (roll < rareWeight)
            chosenRarity = CardRarity.Rare;
        else if (roll < rareWeight + uncommonWeight)
            chosenRarity = CardRarity.Uncommon;

        List<CardBase> filtered = pool.FindAll(card => card.rarity == chosenRarity);
        if (filtered.Count == 0) filtered = pool;

        return filtered[Random.Range(0, filtered.Count)];
    }

    GameObject GetLocalPlayerObject()
    {
        foreach (var player in GameObject.FindGameObjectsWithTag("Player"))
        {
            var netObj = player.GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsOwner)
                return player;
        }
        return null;
    }

    public void ResetQuiz()
    {
        activeQuestions = new List<QuestionData>(questionDatabase.questions);
        Shuffle(activeQuestions);
        LoadNextQuestion();
    }

    public void ShowQuiz()
    {
        if (desktopBackground != null)
            desktopBackground.SetActive(false);

        if (quizBackground != null)
            quizBackground.SetActive(true);

        if (multipleChoicePanel != null) multipleChoicePanel.SetActive(false);
        if (trueFalsePanel != null) trueFalsePanel.SetActive(false);

        ResetQuiz();
    }

    public void HideQuiz()
    {
        if (quizBackground != null)
            quizBackground.SetActive(false);

        if (desktopBackground != null)
            desktopBackground.SetActive(true);
    }

}
