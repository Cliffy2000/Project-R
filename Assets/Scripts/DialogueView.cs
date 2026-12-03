// The dialogue interface: plays a conversation (Data/dialogue.json) over whatever is on
// screen, and says when it's over. Each conversation sets its own look: an optional
// background picture (without one, the screen behind shows through, dimmed), the
// characters on the left and right, and the box at the bottom or the top. The speaker is
// shown bright and the other character darkened; a line without a speaker is narration
// (no name, both darkened, in italics); a character without art (portraits)
// stands as a placeholder with its name. Each line types out; a click (or Space /
// Enter) shows the whole line, the next click moves on. Auto moves on by itself a moment
// after a line is shown; Skip ends the conversation.
// A conversation can instead play as captions: no box and no characters, each line on its
// own at the bottom of the screen, fading in and out. Captions start on Auto and stay a
// little longer the longer the line; Auto and Skip sit in the bottom right corner. Things
// outside the dialogue (hideForCaptions, e.g. the gem counter) are hidden meanwhile.

using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class DialogueView : MonoBehaviour
{
    [Serializable]
    public struct Portrait
    {
        public string id;  // a character id, as in Data/dialogue.json
        public Sprite art;
    }

    [SerializeField] GameDataSource data;
    [Tooltip("Character art by id. A character without art stands as a placeholder with its name.")]
    [SerializeField] Portrait[] portraits = Array.Empty<Portrait>();
    [Tooltip("The pictures a conversation's background can name (by the picture's name).")]
    [SerializeField] Sprite[] backgrounds = Array.Empty<Sprite>();

    [Header("Parts")]
    [SerializeField] CanvasGroup group;
    [SerializeField] Image background;
    [SerializeField] UIShape dim;
    [Tooltip("The character on each side: an Art image, and a Placeholder shape with its Name.")]
    [SerializeField] RectTransform left;
    [SerializeField] RectTransform right;
    [Tooltip("The dialogue box; it sits at the bottom or the top, the same distance from the edge.")]
    [SerializeField] RectTransform box;
    [SerializeField] LocalizedText speaker;
    [SerializeField] LocalizedText line;
    [SerializeField] UIShape autoButton;
    [Tooltip("The Auto and Skip buttons; in the box, or in the bottom right corner for captions.")]
    [SerializeField] RectTransform buttons;
    [Tooltip("The caption line at the bottom of the screen.")]
    [SerializeField] LocalizedText caption;
    [Tooltip("In the scene: things outside the dialogue hidden while captions play (e.g. the gem counter).")]
    [SerializeField] GameObject[] hideForCaptions = Array.Empty<GameObject>();

    [Header("Timing")]
    [Tooltip("How fast a line types out.")]
    [SerializeField] float charactersPerSecond = 45f;
    [Tooltip("With Auto on: seconds a fully shown line stays before the next.")]
    [SerializeField] float autoDelay = 1.4f;
    [Tooltip("Seconds to fade in and out.")]
    [SerializeField] float fadeTime = 0.25f;
    [Tooltip("With Auto on: seconds a caption stays per character, on top of the Auto delay.")]
    [SerializeField] float captionSecondsPerCharacter = 0.15f;
    [Tooltip("Seconds for a caption to fade in or out.")]
    [SerializeField] float captionFadeTime = 0.4f;
    [Tooltip("For captions: where the Auto and Skip buttons sit, from the bottom right corner.")]
    [SerializeField] Vector2 captionButtonsCorner = new Vector2(-40f, 40f);

    [Header("Colors")]
    [Tooltip("Multiplies the character who isn't speaking.")]
    [SerializeField] Color listening = new Color(0.42f, 0.43f, 0.46f, 1f);
    [SerializeField] Color placeholderFill = new Color(0.925f, 0.922f, 0.91f, 1f);
    [SerializeField] Color autoOff = new Color(1f, 1f, 1f, 0.06f);
    [SerializeField] Color autoOn = new Color(0.949f, 0.651f, 0.353f, 1f);
    [SerializeField] Color autoTextOff = new Color(0.925f, 0.922f, 0.91f, 1f);
    [SerializeField] Color autoTextOn = new Color(0.106f, 0.071f, 0.031f, 1f);

    DialogueDef _def;
    int _index;
    float _shown, _wait;
    bool _auto, _playing;
    bool _dialogueAuto;          // the player's Auto choice for ordinary conversations
    TMP_Text _captionText;
    Transform _buttonsHome;      // where the buttons sit in the box
    bool[] _hiddenWere;          // whether each of hideForCaptions was showing, while hidden
    Vector2 _buttonsMin, _buttonsMax, _buttonsPivot, _buttonsPos;
    Action _done;
    TMP_Text _lineText;
    float _boxEdge = float.NaN;

    public bool Playing => _playing;

    void Awake()
    {
        if (!_playing) gameObject.SetActive(false);
    }

    // Plays the conversation with this id; done is called once it has ended (and faded out).
    public void Play(string id, Action done = null)
    {
        if (!data.Data.Dialogues.TryGetValue(id, out var def))
        {
            Debug.LogError($"[Dialogue] \"{id}\" isn't a conversation in Data/dialogue.json", this);
            done?.Invoke();
            return;
        }
        _def = def;
        _done = done;
        _playing = true;
        gameObject.SetActive(true);
        StopAllCoroutines();
        _auto = def.Captions || _dialogueAuto;
        Look();
        ShowAuto();
        Show(0);
        StartCoroutine(Fade(0f, 1f));
    }

    // Hooked to the click catcher behind the box (and the box itself).
    public void Advance()
    {
        if (!_playing) return;
        if (_def.Captions && _wait < 0f) return; // the caption is still changing
        if (_shown < Total) { _shown = Total; Reveal(); return; }
        if (_index + 1 < _def.Lines.Length) Show(_index + 1);
        else Finish();
    }

    // Hooked to the Auto button.
    public void ToggleAuto()
    {
        _auto = !_auto;
        if (!_def.Captions) _dialogueAuto = _auto;
        if (_wait > 0f) _wait = 0f;
        ShowAuto();
    }

    // Hooked to the Skip button.
    public void Skip()
    {
        if (_playing) Finish();
    }

    void Look()
    {
        var art = string.IsNullOrEmpty(_def.Background) ? null : backgrounds.FirstOrDefault(b => b != null && b.name == _def.Background);
        if (!string.IsNullOrEmpty(_def.Background) && art == null)
            Debug.LogWarning($"[Dialogue] {_def.Id}: no background picture named \"{_def.Background}\" on the DialogueView", this);
        background.gameObject.SetActive(art != null);
        background.sprite = art;
        var c = dim.FillColor;
        dim.FillColor = new Color(c.r, c.g, c.b, DimAlpha(_def.Dim));
        Stand(left, _def.Captions ? null : _def.Left);
        Stand(right, _def.Captions ? null : _def.Right);
        box.gameObject.SetActive(!_def.Captions);
        caption.gameObject.SetActive(_def.Captions);
        _captionText ??= caption.GetComponent<TMP_Text>();
        _captionText.alpha = 0f;
        PlaceButtons();
        if (_def.Captions) HideOthers(); else ShowOthers();

        if (float.IsNaN(_boxEdge)) _boxEdge = Mathf.Abs(box.anchoredPosition.y);
        float y = _def.BoxTop ? 1f : 0f;
        box.anchorMin = new Vector2(box.anchorMin.x, y);
        box.anchorMax = new Vector2(box.anchorMax.x, y);
        box.pivot = new Vector2(box.pivot.x, y);
        box.anchoredPosition = new Vector2(box.anchoredPosition.x, _def.BoxTop ? -_boxEdge : _boxEdge);
    }

    void HideOthers()
    {
        if (_hiddenWere != null) return;
        _hiddenWere = hideForCaptions.Select(g => g != null && g.activeSelf).ToArray();
        foreach (var g in hideForCaptions) if (g != null) g.SetActive(false);
    }

    void ShowOthers()
    {
        if (_hiddenWere == null) return;
        for (int i = 0; i < hideForCaptions.Length; i++)
            if (hideForCaptions[i] != null && _hiddenWere[i]) hideForCaptions[i].SetActive(true);
        _hiddenWere = null;
    }

    void PlaceButtons()
    {
        if (_buttonsHome == null)
        {
            _buttonsHome = buttons.parent;
            _buttonsMin = buttons.anchorMin; _buttonsMax = buttons.anchorMax;
            _buttonsPivot = buttons.pivot; _buttonsPos = buttons.anchoredPosition;
        }
        if (_def.Captions)
        {
            buttons.SetParent(transform, false);
            buttons.anchorMin = buttons.anchorMax = buttons.pivot = Vector2.right;
            buttons.anchoredPosition = captionButtonsCorner;
        }
        else
        {
            buttons.SetParent(_buttonsHome, false);
            buttons.anchorMin = _buttonsMin; buttons.anchorMax = _buttonsMax;
            buttons.pivot = _buttonsPivot; buttons.anchoredPosition = _buttonsPos;
        }
    }

    // The dim layer's alpha for a darkness as it looks (0.6: the screen looks 60% darker).
    // The project blends in linear light, where a layer at that alpha darkens far less.
    static float DimAlpha(float darkness) =>
        QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - darkness, 2.2f) : darkness;

    void Stand(RectTransform side, string character)
    {
        side.gameObject.SetActive(!string.IsNullOrEmpty(character));
        if (string.IsNullOrEmpty(character)) return;
        var sprite = portraits.FirstOrDefault(p => p.id == character).art;
        var image = side.Find("Art").GetComponent<Image>();
        image.gameObject.SetActive(sprite != null);
        image.sprite = sprite;
        var holder = side.Find("Placeholder");
        holder.gameObject.SetActive(sprite == null);
        holder.Find("Name").GetComponent<LocalizedText>().Key = $"unit.{character}";
    }

    void Show(int index)
    {
        _index = index;
        var l = _def.Lines[index];
        if (_def.Captions) { StartCoroutine(ShowCaption(l.Text, index > 0)); return; }
        bool narration = l.Speaker == null;
        speaker.gameObject.SetActive(!narration);
        if (!narration) speaker.Key = $"unit.{l.Speaker}";
        line.Key = l.Text;
        _lineText ??= line.GetComponent<TMP_Text>();
        _lineText.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;
        _lineText.ForceMeshUpdate();
        _shown = 0f;
        _wait = 0f;
        Reveal();
        Tint(left, !narration && l.Speaker == _def.Left);
        Tint(right, !narration && l.Speaker == _def.Right);
    }

    // Fades the old caption out (if there was one) and the new one in; Auto waits meanwhile.
    IEnumerator ShowCaption(string key, bool fadeOld)
    {
        _wait = -1f;
        if (fadeOld)
        {
            float from = _captionText.alpha;
            yield return WorldMap.Animate(captionFadeTime, WorldMap.FadeEase, t => _captionText.alpha = Mathf.Lerp(from, 0f, t));
        }
        caption.Key = key;
        _captionText.ForceMeshUpdate();
        _shown = Total;
        yield return WorldMap.Animate(captionFadeTime, WorldMap.FadeEase, t => _captionText.alpha = t);
        _wait = 0f;
    }

    void Tint(RectTransform side, bool speaking)
    {
        if (!side.gameObject.activeSelf) return;
        var c = speaking ? Color.white : listening;
        side.Find("Art").GetComponent<Image>().color = c;
        side.Find("Placeholder").GetComponent<UIShape>().FillColor = placeholderFill * c;
    }

    int Total => (_def != null && _def.Captions ? _captionText : _lineText) is TMP_Text t ? t.textInfo.characterCount : 0;

    void Reveal()
    {
        if (!_def.Captions) _lineText.maxVisibleCharacters = Mathf.FloorToInt(_shown);
    }

    void Update()
    {
        if (!_playing) return;
        if (_shown < Total)
        {
            _shown = Mathf.Min(Total, _shown + charactersPerSecond * Time.deltaTime);
            Reveal();
        }
        else if (_auto && _wait >= 0f)
        {
            _wait += Time.deltaTime;
            float hold = _def.Captions ? autoDelay + Total * captionSecondsPerCharacter : autoDelay;
            if (_wait >= hold) Advance();
        }
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Advance();
    }

    void ShowAuto()
    {
        autoButton.FillColor = _auto ? autoOn : autoOff;
        autoButton.GetComponentInChildren<TMP_Text>().color = _auto ? autoTextOn : autoTextOff;
    }

    void Finish()
    {
        _playing = false;
        StopAllCoroutines();
        StartCoroutine(FinishRoutine());
    }

    IEnumerator FinishRoutine()
    {
        yield return Fade(group.alpha, 0f);
        ShowOthers();
        gameObject.SetActive(false);
        var done = _done;
        _done = null;
        done?.Invoke();
    }

    IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = to > 0f;
        yield return WorldMap.Animate(fadeTime, WorldMap.FadeEase, t => group.alpha = Mathf.Lerp(from, to, t));
    }
}
