// One option of the settings panel's language picker (EN, 中, ...): clicking it switches
// to its language, and the current language's option is filled with the accent color.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class LanguageOption : MonoBehaviour
{
    [SerializeField] string code = "en";
    [SerializeField] UIShape background;
    [SerializeField] TMP_Text label;
    [SerializeField] Color chosenFill = new Color(0.949f, 0.651f, 0.353f);  // --accent
    [SerializeField] Color chosenText = new Color(0.106f, 0.071f, 0.031f);  // #1b1208
    [SerializeField] Color otherText = new Color(0.639f, 0.659f, 0.690f);   // --muted

    void Awake() => GetComponent<Button>().onClick.AddListener(() => Language.Set(code));

    void OnEnable()
    {
        Language.Changed += Show;
        Language.LockChanged += Show;
        Show();
    }

    void OnDisable()
    {
        Language.Changed -= Show;
        Language.LockChanged -= Show;
    }

    void Show()
    {
        GetComponent<Button>().interactable = !Language.Locked; // no switching during a cinematic's captions
        bool chosen = Language.Current == code;
        background.FillColor = chosen ? chosenFill : new Color(chosenFill.r, chosenFill.g, chosenFill.b, 0f);
        label.color = chosen ? chosenText : otherText;
    }
}
