// The main menu, shown when the game opens: the title and Start game for now. Start game
// fades the menu out and plays the opening conversations one after another (the captioned
// prologue, then the first conversation over the world map), then the tutorial's first steps.

using System.Collections;
using UnityEngine;

public sealed class MainMenu : MonoBehaviour
{
    [Tooltip("In the scene: the dialogue interface that plays the opening.")]
    [SerializeField] DialogueView dialogue;
    [Tooltip("The conversations Start game plays, in order (ids in Data/dialogue.json).")]
    [SerializeField] string[] opening = { "prologue", "intro" };
    [Tooltip("In the scene: the tutorial, begun when the opening ends.")]
    [SerializeField] Tutorial tutorial;
    [SerializeField] CanvasGroup group;
    [Tooltip("Seconds for the menu to fade out.")]
    [SerializeField] float fadeTime = 0.35f;

    void Awake()
    {
        gameObject.SetActive(true);
        group.alpha = 1f;
        group.blocksRaycasts = true;
    }

    // Hooked to the Start game button.
    public void StartGame()
    {
        if (!group.blocksRaycasts) return;
        group.blocksRaycasts = false;
        PlayFrom(0);
        StartCoroutine(Leave());
    }

    void PlayFrom(int i)
    {
        if (i < opening.Length) dialogue.Play(opening[i], () => PlayFrom(i + 1));
        else if (tutorial != null) tutorial.Begin();
    }

    IEnumerator Leave()
    {
        yield return WorldMap.Animate(fadeTime, WorldMap.FadeEase, t => group.alpha = 1f - t);
        gameObject.SetActive(false);
    }
}
