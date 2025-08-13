using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class RGBTextCycler : MonoBehaviour
{
    public GameObject parentObject; // Assign your Canvas or UI container here
    public float speed = 2f; // Speed of the color cycle

    private List<Text> uiTexts = new List<Text>();
    private List<TextMeshProUGUI> tmpTexts = new List<TextMeshProUGUI>();
    private float hue = 0f;

    void Start()
    {
        if (parentObject == null)
        {
            return;
        }

        // Find all Text components (no filtering needed for these)
        uiTexts.AddRange(parentObject.GetComponentsInChildren<Text>(true));

        // Filter TMP components to exclude those with tag "NoCycle"
        TextMeshProUGUI[] allTMPs = parentObject.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var tmp in allTMPs)
        {
            bool skip = false;
            Transform current = tmp.transform;
            while (current != null)
            {
                if (current.CompareTag("NoCycle"))
                {
                    skip = true;
                    break;
                }
                current = current.parent;
            }

            if (!skip)
            {
                tmpTexts.Add(tmp);
            }
        }
    }


    void Update()
    {
        hue += speed * Time.deltaTime;
        if (hue > 1f) hue -= 1f;

        Color rgbColor = Color.HSVToRGB(hue, 1f, 1f);

        // Apply color to all UI Text components
        foreach (Text text in uiTexts)
        {
            text.color = rgbColor;
        }

        // Apply color to all TextMeshProUGUI components
        foreach (TextMeshProUGUI tmpText in tmpTexts)
        {
            tmpText.color = rgbColor;
        }
    }
}
