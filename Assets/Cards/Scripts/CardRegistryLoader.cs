using UnityEngine;

public class CardRegistryLoader : MonoBehaviour
{
    [Header("Card References")]
    [SerializeField] private CardBase[] cardsToRegister;

    void Awake()
    {
        CardRegistry.Clear();

        foreach (var card in cardsToRegister)
        {
            CardRegistry.Register(card);
        }
    }
}
