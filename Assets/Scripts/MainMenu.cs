// The main menu, shown when the game opens: the title and Start game for now. Start game
// plays the opening conversations one after another (the menu stays until the opening's black
// screen has covered it, then goes unseen) (the captioned
// prologue after introduction1, then introduction2 to introduction5 over the world map), then the tutorial's first steps.
// Things outside the menu (hideWhileShowing, e.g. the gem counter) are hidden while it shows.

using System.Collections;
using UnityEngine;

public sealed class MainMenu : MonoBehaviour
{
    [Tooltip("In the scene: the dialogue interface that plays the opening.")]
    [SerializeField] DialogueView dialogue;
    [Tooltip("The conversations Start game plays, in order (ids in Data/dialogue.json).")]
    [SerializeField] string[] opening = { "introduction1", "prologue_reading", "prologue", "introduction2", "introduction3", "introduction4", "introduction5" };
    [Tooltip("In the scene: the tutorial, begun when the opening ends.")]
    [SerializeField] Tutorial tutorial;
    [SerializeField] CanvasGroup group;
    [Tooltip("In the scene: things outside the menu hidden while it shows (e.g. the gem counter).")]
    [SerializeField] GameObject[] hideWhileShowing = System.Array.Empty<GameObject>();

    bool[] _hiddenWere; // whether each of hideWhileShowing was showing, while hidden

    public string[] Opening => opening;

    void Awake()
    {
        gameObject.SetActive(true);
        group.alpha = 1f;
        group.blocksRaycasts = true;
        _hiddenWere = System.Array.ConvertAll(hideWhileShowing, g => g != null && g.activeSelf);
        foreach (var g in hideWhileShowing) if (g != null) g.SetActive(false);
    }

    // Puts back what the menu hid (before the opening, which hides and puts back its own).
    void ShowOthers()
    {
        if (_hiddenWere == null) return;
        for (int i = 0; i < hideWhileShowing.Length; i++)
            if (hideWhileShowing[i] != null && _hiddenWere[i]) hideWhileShowing[i].SetActive(true);
        _hiddenWere = null;
    }

    // Hooked to the Start game button.
    public void StartGame()
    {
        if (!group.blocksRaycasts) return;
        group.blocksRaycasts = false;
        // The menu stays until the opening has covered the screen, then goes at once, unseen.
        dialogue.Play(opening, tutorial != null ? tutorial.Begin : null, covered: () =>
        {
            ShowOthers();
            gameObject.SetActive(false);
        });
    }

    // Dev mode: gone at once, without the opening.
    public void Close()
    {
        StopAllCoroutines();
        group.blocksRaycasts = false;
        ShowOthers();
        gameObject.SetActive(false);
    }
}
