// The dialogue interface: plays a conversation (Data/dialogue.json) over whatever is on
// screen, and says when it's over. Each conversation sets its own look: an optional
// background picture (without one, the screen behind shows through, dimmed), the
// characters on the left and right, and the box at the bottom or the top. A line is
// spoken by one or two of the characters standing there, or by the player (who doesn't
// stand on either side), or is narration (no name, in italics). Speakers are shown bright
// and the others darkened; two at once share the name plate ("A&B"). A conversation can
// give its characters other shown names (e.g. before they're introduced); a character
// without art (portraits) stands as a placeholder with its name. A character is an outfit
// (freude1, freude2...): when another outfit of the one standing on a side speaks, it takes
// that side (e.g. she changes partway through). A conversation can have its characters enter:
// each stays off screen until their first line, and fades in with it. A conversation can name
// music: it starts with the conversation (from silence, slowly, as the screen goes black if it
// starts from black), loops, and fades out as the conversations end (a later one naming
// another track changes to it). Each line types out; a
// click (or Space / Enter) shows the whole line, the next click moves on. Auto moves on by
// itself a while after a line is shown, longer the longer the line; Skip ends the conversation.
// Log (or the mouse wheel rolled up) opens the backlog (BacklogView): this conversation's lines
// so far, while the conversation holds still.
// A conversation can instead play as captions (a cinematic): no box and no characters, each
// line over its own background picture. A caption line's text is cut into rows, one caption
// each at the bottom of the screen, fading in and out: its key's .1, .2 ... in the current
// language, as many as that language has (so the language is locked while captions play).
// A pause line shows its background alone for a while. Captions start on Auto and each row
// stays a little longer the longer it is; Auto and Skip sit in the bottom right corner.
// Several conversations can play one after another; one can start from a black screen,
// held a moment (the screen fades to black, then into it). Otherwise one conversation changes
// straight into the next: the old box, characters and caption fade out, the backdrop (the
// background picture and the dim) changes from the old to the new, and the new box,
// characters and caption fade in. The screen behind shows in between only when one of the two
// shows it. Each step takes the old conversation's last line's transition, or DEFAULT_TRANSITION_SECONDS.
// Things outside the dialogue
// (hideDuringDialogue, e.g. the gem counter) are hidden until the last one ends.
// The black screen is its own layer (its own canvas, drawn over every screen but the top bar,
// the main menu included), over the conversation's (Content, which fades as one), so
// nothing of a conversation shows until the screen is fully black: the black fades in alone
// over whatever is on screen, and only then is the conversation set up (under it) and the black
// lifted. Whoever starts a conversation can hand Play a "covered" step, run once the screen is
// covered (fully black, or at once for a conversation without black), for changes the player
// shouldn't see happen (the main menu leaving); the things hidden during dialogue go then too.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

public sealed class DialogueView : MonoBehaviour
{
    // ---------- Tuning ----------
    // Dialogue box: typing, and with Auto on, how long a fully typed line stays
    // (seconds per character x characters + base seconds).
    const float DIALOGUE_TYPING_SPEED = 45f;                 // characters typed per second
    const float DIALOGUE_AUTO_SECONDS_PER_CHARACTER = 0.13f;
    const float DIALOGUE_AUTO_BASE_SECONDS = 1.5f;

    // Cinematic captions: with Auto on, how long a caption stays once faded in (same formula),
    // its fade, and where Auto and Skip sit (from the bottom right corner).
    const float CINEMATIC_AUTO_SECONDS_PER_CHARACTER = 0.15f;
    const float CINEMATIC_AUTO_BASE_SECONDS = 1.4f;
    const float CINEMATIC_CAPTION_FADE_SECONDS = 0.4f;
    static Vector2 CINEMATIC_BUTTONS_OFFSET => new Vector2(-40f, 40f);

    // Transitions: each step of a change between conversations when its line sets no transition
    // (and the dialogue fading in at the start and out at the end); fading to and from black.
    const float DEFAULT_TRANSITION_SECONDS = 0.25f;
    const float BLACK_SCREEN_FADE_SECONDS = 0.6f;
    const float ENTER_FADE_SECONDS = 0.3f;                   // a character entering with their first line
    const float MUSIC_FADE_IN_SECONDS = 4f;                  // a conversation's music rising from silence as it starts
    const float MUSIC_FADE_OUT_SECONDS = 1.5f;               // and falling away as the conversations end
    const float MUSIC_GAIN = 0.5f;                           // a conversation's music, under the music volume (0.5: half as loud)

    // Colors.
    static Color SILENT_CHARACTER_TINT => new Color(0.42f, 0.43f, 0.46f, 1f); // multiplies the character who isn't speaking
    static Color PLACEHOLDER_COLOR => new Color(0.925f, 0.922f, 0.91f, 1f);
    static Color AUTO_BUTTON_OFF_COLOR => new Color(1f, 1f, 1f, 0.06f);
    static Color AUTO_BUTTON_ON_COLOR => new Color(0.949f, 0.651f, 0.353f, 1f);
    static Color AUTO_LABEL_OFF_COLOR => new Color(0.925f, 0.922f, 0.91f, 1f);
    static Color AUTO_LABEL_ON_COLOR => new Color(0.106f, 0.071f, 0.031f, 1f);

    [Serializable]
    public struct Portrait
    {
        public string id;  // a character id (an outfit: freude1...), as in Data/dialogue.json
        public Sprite art;
    }

    [SerializeField] GameDataSource data;
    [Tooltip("Character art by id (an outfit: freude1...). A character without art stands as a placeholder with its name.")]
    [SerializeField] Portrait[] portraits = Array.Empty<Portrait>();
    [Tooltip("The pictures a conversation's background can name (by the picture's name).")]
    [SerializeField] Sprite[] backgrounds = Array.Empty<Sprite>();
    [Tooltip("The tracks a conversation's music can name (by the clip's name).")]
    [SerializeField] AudioClip[] music = Array.Empty<AudioClip>();

    [Header("Parts")]
    [Tooltip("The conversation's layer (background, dim, characters, box, caption): it fades as one, under the black screen.")]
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
    [Tooltip("The Log button (hidden for captions) and the backlog it opens.")]
    [SerializeField] GameObject logButton;
    [SerializeField] BacklogView backlog;
    [Tooltip("The Auto and Skip buttons; in the box, or in the bottom right corner for captions.")]
    [SerializeField] RectTransform buttons;
    [Tooltip("The caption line at the bottom of the screen.")]
    [SerializeField] LocalizedText caption;
    [Tooltip("The black screen some conversations start from, over everything (outside the conversation's layer).")]
    [SerializeField] UIShape black;
    [Tooltip("In the scene: things outside the dialogue hidden while conversations play (e.g. the gem counter).")]
    [FormerlySerializedAs("hideForCaptions")]
    [SerializeField] GameObject[] hideDuringDialogue = Array.Empty<GameObject>();

    DialogueDef _def;
    int _index;
    string _leftNow, _rightNow;  // the outfit standing on each side now (null: none)
    bool _leftIn, _rightIn;      // whether each side's character is on screen (enter: not until their first line)
    readonly List<Coroutine> _entering = new();
    bool _music;                 // whether music a conversation named is playing
    int _row;                    // captions: the row of the line showing (1, 2...)
    float _shown, _wait;
    bool _auto, _playing;
    bool _dialogueAuto;          // the player's Auto choice for ordinary conversations
    TMP_Text _captionText;
    Transform _buttonsHome;      // where the buttons sit in the box
    bool[] _hiddenWere;          // whether each of hideDuringDialogue was showing, while hidden
    DialogueDef[] _queue = Array.Empty<DialogueDef>(); // the conversations playing, in order
    int _at;                     // which of them is playing
    Vector2 _buttonsMin, _buttonsMax, _buttonsPivot, _buttonsPos;
    Action _done, _covered;
    TMP_Text _lineText;
    CanvasGroup[] _parts;
    float _boxEdge = float.NaN;

    public bool Playing => _playing;

    void Awake()
    {
        if (!_playing) gameObject.SetActive(false);
    }

    // Plays the conversation with this id; done is called once it has ended (and faded out),
    // covered once the screen is covered (see the top).
    public void Play(string id, Action done = null, Action covered = null) => Play(new[] { id }, done, covered);

    // Plays these conversations one after another; done is called once the last has ended.
    public void Play(string[] ids, Action done = null, Action covered = null)
    {
        _queue = ids.Select(id =>
        {
            if (data.Data.Dialogues.TryGetValue(id, out var def)) return def;
            Debug.LogError($"[Dialogue] \"{id}\" isn't a conversation in Data/dialogue.json", this);
            return null;
        }).Where(d => d != null).ToArray();
        _at = -1;
        _done = done;
        _covered = covered;
        _playing = false;
        if (!gameObject.activeSelf) { group.alpha = 0f; SetBlack(0f); }
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Next());
    }

    // Ends whatever is playing at once, without calling done (dev mode skipping ahead).
    public void Stop()
    {
        StopAllCoroutines();
        _playing = false;
        _done = null;
        _covered = null;
        _queue = Array.Empty<DialogueDef>();
        CloseBacklog();
        StopMusic(0f);
        Language.Locked = false;
        ShowOthers();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        SetParts(1f);
        SetBlack(0f);
        gameObject.SetActive(false);
    }

    // Moves on to the next conversation (fading through black if it asks), or ends.
    IEnumerator Next()
    {
        _playing = false;
        _at++;
        bool showing = group.alpha > 0f;
        if (_at >= _queue.Length)
        {
            Language.Locked = false;
            StopMusic(MUSIC_FADE_OUT_SECONDS);
            yield return Fade(group.alpha, 0f);
            ShowOthers();
            gameObject.SetActive(false);
            var done = _done;
            _done = null;
            done?.Invoke();
            yield break;
        }
        var def = _queue[_at];
        StartMusic(def);
        if (def.Black > 0f)
        {
            // The black fades in alone, over whatever is showing (nothing new shows through it);
            // fully black, the screen is covered, and the conversation is set up underneath.
            if (!showing) group.alpha = 0f;
            yield return BlackTo(1f);
            Covered();
            yield return new WaitForSeconds(def.Black);
            SetParts(1f);
            Begin(def);
            group.alpha = 1f;
            group.blocksRaycasts = true;
            yield return BlackTo(0f);
            _playing = true;
        }
        else if (showing)
        {
            // Straight into the next: the old parts fade out, the backdrop changes, the new parts
            // fade in (the new conversation plays from then on).
            float time = _def.Lines[^1].Transition > 0f ? _def.Lines[^1].Transition : DEFAULT_TRANSITION_SECONDS;
            yield return FadeParts(0f, time);
            Sprite artWas = background.gameObject.activeSelf ? background.sprite : null;
            float dimWas = dim.FillColor.a;
            Covered();
            Begin(def);
            yield return ChangeBackdrop(artWas, dimWas, time);
            _playing = true;
            yield return FadeParts(1f, time);
        }
        else
        {
            SetParts(1f);
            SetBlack(0f);
            Covered();
            Begin(def);
            _playing = true;
            yield return Fade(0f, 1f);
        }
    }

    // A conversation's music, if it names any (the track already on carries on).
    void StartMusic(DialogueDef def)
    {
        if (def.Music == null) return;
        var clip = music.FirstOrDefault(m => m != null && m.name == def.Music);
        if (clip == null)
        {
            Debug.LogWarning($"[Dialogue] {def.Id}: no music named \"{def.Music}\" on the DialogueView", this);
            return;
        }
        Music.Play(clip, MUSIC_FADE_IN_SECONDS, MUSIC_GAIN);
        _music = true;
    }

    void StopMusic(float fadeSeconds)
    {
        if (!_music) return;
        Music.Stop(fadeSeconds);
        _music = false;
    }

    void Begin(DialogueDef def)
    {
        CloseBacklog(); // the backlog is this conversation's
        _def = def;
        Language.Locked = def.Captions; // a caption line's rows differ by language
        _auto = def.Captions || _dialogueAuto;
        Look();
        ShowAuto();
        Show(0);
    }

    // The parts that fade on their own in a change between conversations (each has a CanvasGroup).
    CanvasGroup[] Parts => _parts ??= new Component[] { left, right, box, caption, buttons }.Select(c => c.GetComponent<CanvasGroup>()).ToArray();

    void SetParts(float alpha)
    {
        foreach (var p in Parts) p.alpha = alpha;
    }

    IEnumerator FadeParts(float to, float time)
    {
        var from = Parts.Select(p => p.alpha).ToArray();
        yield return WorldMap.Animate(time, WorldMap.FadeEase, t =>
        {
            for (int i = 0; i < Parts.Length; i++) Parts[i].alpha = Mathf.Lerp(from[i], to, t);
        });
        SetParts(to);
    }

    // From the old backdrop (its picture, or none, and its dim) to the one now set: the picture
    // fades in or out as the dim moves, so nothing else shows unless one side lets the screen
    // behind show. Two different pictures go through black (there is one picture layer).
    IEnumerator ChangeBackdrop(Sprite artWas, float dimWas, float time)
    {
        Sprite art = background.gameObject.activeSelf ? background.sprite : null;
        float dimNow = dim.FillColor.a;
        if (artWas != null && art != null && artWas != art)
        {
            ShowArt(artWas, 1f);
            yield return WorldMap.Animate(time, WorldMap.FadeEase, t => SetDim(Mathf.Lerp(dimWas, 1f, t)));
            ShowArt(art, 1f);
            yield return WorldMap.Animate(time, WorldMap.FadeEase, t => SetDim(Mathf.Lerp(1f, dimNow, t)));
            yield break;
        }
        // A side that is solid black (fully dimmed) hides the picture anyway: the picture stays
        // whole under the dim while only the dim moves, so the screen behind never shows through.
        float from = artWas != null || dimWas >= 0.999f ? 1f : 0f, to = art != null || dimNow >= 0.999f ? 1f : 0f;
        ShowArt(art ?? artWas, from);
        yield return WorldMap.Animate(time, WorldMap.FadeEase, t =>
        {
            ShowArt(art ?? artWas, Mathf.Lerp(from, to, t));
            SetDim(Mathf.Lerp(dimWas, dimNow, t));
        });
        ShowArt(art, 1f);
        SetDim(dimNow);
    }

    void ShowArt(Sprite art, float alpha)
    {
        background.gameObject.SetActive(art != null);
        background.sprite = art;
        background.color = Clear(background.color, alpha);
    }

    void SetDim(float a) => dim.FillColor = Clear(dim.FillColor, a);

    IEnumerator BlackTo(float to)
    {
        float from = black.FillColor.a;
        black.raycastTarget = true; // nothing behind it takes clicks while it's on
        yield return WorldMap.Animate(BLACK_SCREEN_FADE_SECONDS, WorldMap.FadeEase, t => SetBlack(Mathf.Lerp(from, to, t)));
        SetBlack(to);
    }

    // The black screen's strength; at 0 it's off (and lets clicks through).
    void SetBlack(float a)
    {
        black.FillColor = Clear(black.FillColor, a);
        black.raycastTarget = a > 0f;
    }

    // The screen is covered: the caller's covered step runs (once), then the things hidden
    // during dialogue go (after it, so what it puts back is hidden too).
    void Covered()
    {
        var covered = _covered;
        _covered = null;
        covered?.Invoke();
        HideOthers();
    }

    static Color Clear(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // Hooked to the click catcher behind the box (and the box itself).
    public void Advance()
    {
        if (!_playing || BacklogOpen) return;
        if (_def.Captions && _wait < 0f) return; // the caption is still changing
        if (_shown < Total) { _shown = Total; Reveal(); return; }
        if (_def.Captions && NextRow()) return;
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

    // Hooked to the Log button (and the mouse wheel rolled up): this conversation's lines so far.
    public void OpenBacklog()
    {
        if (!_playing || _def == null || _def.Captions || backlog == null) return;
        backlog.Open(_def, _index);
    }

    bool BacklogOpen => backlog != null && backlog.IsOpen;

    void CloseBacklog()
    {
        if (BacklogOpen) backlog.Close();
    }

    // A line's speaker as the name plate shows it, in the current language (null: narration).
    public static string NameOf(DialogueDef def, DialogueLine l)
    {
        if (l.Voice != null) return Language.Get(l.Voice);
        if (l.Speakers.Length == 1) return Language.Get(def.NameKey(l.Speakers[0]));
        if (l.Speakers.Length == 2)
            return Language.Get("dialogue.together")
                .Replace("{first}", Language.Get(def.NameKey(l.Speakers[0])))
                .Replace("{second}", Language.Get(def.NameKey(l.Speakers[1])));
        return null;
    }

    // Hooked to the Skip button.
    public void Skip()
    {
        if (_playing) Finish();
    }

    void Look()
    {
        SetBackground(_def.Background);
        var c = dim.FillColor;
        dim.FillColor = new Color(c.r, c.g, c.b, DimAlpha(_def.Dim));
        foreach (var e in _entering) if (e != null) StopCoroutine(e);
        _entering.Clear();
        _leftIn = _rightIn = !_def.Enter;
        Stand(left, _leftNow = _def.Captions ? null : _def.Left);
        Stand(right, _rightNow = _def.Captions ? null : _def.Right);
        box.gameObject.SetActive(!_def.Captions);
        if (logButton != null) logButton.SetActive(!_def.Captions);
        caption.gameObject.SetActive(_def.Captions);
        _captionText ??= caption.GetComponent<TMP_Text>();
        _captionText.alpha = 0f;
        PlaceButtons();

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
        _hiddenWere = hideDuringDialogue.Select(g => g != null && g.activeSelf).ToArray();
        foreach (var g in hideDuringDialogue) if (g != null) g.SetActive(false);
    }

    void ShowOthers()
    {
        if (_hiddenWere == null) return;
        for (int i = 0; i < hideDuringDialogue.Length; i++)
            if (hideDuringDialogue[i] != null && _hiddenWere[i]) hideDuringDialogue[i].SetActive(true);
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
            buttons.SetParent(group.transform, false); // in the conversation's layer, under the black screen
            buttons.SetAsLastSibling();
            buttons.anchorMin = buttons.anchorMax = buttons.pivot = Vector2.right;
            buttons.anchoredPosition = CINEMATIC_BUTTONS_OFFSET;
        }
        else
        {
            buttons.SetParent(_buttonsHome, false);
            buttons.anchorMin = _buttonsMin; buttons.anchorMax = _buttonsMax;
            buttons.pivot = _buttonsPivot; buttons.anchoredPosition = _buttonsPos;
        }
    }

    // The background picture by its name (none: hidden, the screen behind shows through).
    void SetBackground(string name)
    {
        var art = string.IsNullOrEmpty(name) ? null : backgrounds.FirstOrDefault(b => b != null && b.name == name);
        if (!string.IsNullOrEmpty(name) && art == null)
            Debug.LogWarning($"[Dialogue] {_def.Id}: no background picture named \"{name}\" on the DialogueView", this);
        background.gameObject.SetActive(art != null);
        background.sprite = art;
        background.color = Clear(background.color, 1f); // whole again, should a change have stopped partway
    }

    // The dim layer's alpha for a darkness as it looks (0.6: the screen looks 60% darker).
    // The project blends in linear light, where a layer at that alpha darkens far less.
    static float DimAlpha(float darkness) =>
        QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - darkness, 2.2f) : darkness;

    void Stand(RectTransform side, string character)
    {
        side.gameObject.SetActive(!string.IsNullOrEmpty(character) && (side == left ? _leftIn : _rightIn));
        if (string.IsNullOrEmpty(character)) return;
        var sprite = portraits.FirstOrDefault(p => p.id == character).art;
        var image = side.Find("Art").GetComponent<Image>();
        image.gameObject.SetActive(sprite != null);
        image.sprite = sprite;
        var holder = side.Find("Placeholder");
        holder.gameObject.SetActive(sprite == null);
        holder.Find("Name").GetComponent<LocalizedText>().Key = _def.NameKey(character);
    }

    void Show(int index)
    {
        _index = index;
        var l = _def.Lines[index];
        if (_def.Captions)
        {
            _row = 1;
            SetBackground(l.Background);
            StartCoroutine(ShowCaption(l.Text == null ? null : RowKey(1), index > 0));
            return;
        }
        bool narration = l.Speakers.Length == 0 && l.Voice == null;
        speaker.gameObject.SetActive(!narration);
        if (l.Voice != null) speaker.Key = l.Voice; // heard, not seen: a name, no character lit
        else if (l.Speakers.Length == 1) speaker.Key = _def.NameKey(l.Speakers[0]);
        else if (l.Speakers.Length == 2)
        {
            speaker.SetValue("first", "@" + _def.NameKey(l.Speakers[0]));
            speaker.SetValue("second", "@" + _def.NameKey(l.Speakers[1]));
            speaker.Key = "dialogue.together";
        }
        line.Key = l.Text;
        _lineText ??= line.GetComponent<TMP_Text>();
        _lineText.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;
        _lineText.ForceMeshUpdate();
        _shown = 0f;
        _wait = 0f;
        Reveal();
        foreach (var who in l.Speakers) // another outfit of the one standing on a side takes it
        {
            if (who == _leftNow || who == _rightNow || who == DialogueDef.Player) continue;
            if (DialogueDef.Person(who) == DialogueDef.Person(_leftNow)) Stand(left, _leftNow = who);
            else if (DialogueDef.Person(who) == DialogueDef.Person(_rightNow)) Stand(right, _rightNow = who);
        }
        if (!_leftIn && l.Speakers.Contains(_leftNow)) { _leftIn = true; Enter(left); }
        if (!_rightIn && l.Speakers.Contains(_rightNow)) { _rightIn = true; Enter(right); }
        Tint(left, l.Speakers.Contains(_leftNow));
        Tint(right, l.Speakers.Contains(_rightNow));
    }

    // A caption line's row n: its key's .n text.
    string RowKey(int n) => $"{_def.Lines[_index].Text}.{n}";

    // The caption line's next row, if the current language has one.
    bool NextRow()
    {
        if (_def.Lines[_index].Text == null || !Language.Has(RowKey(_row + 1))) return false;
        _row++;
        StartCoroutine(ShowCaption(RowKey(_row), true));
        return true;
    }

    bool Pausing => _def.Captions && _def.Lines[_index].Text == null;

    // Fades the old caption out (if there was one) and the new one in (none on a pause); Auto
    // waits meanwhile.
    IEnumerator ShowCaption(string key, bool fadeOld)
    {
        _wait = -1f;
        if (fadeOld)
        {
            float from = _captionText.alpha;
            yield return WorldMap.Animate(CINEMATIC_CAPTION_FADE_SECONDS, WorldMap.FadeEase, t => _captionText.alpha = Mathf.Lerp(from, 0f, t));
        }
        caption.Key = key ?? "";
        _captionText.ForceMeshUpdate();
        _shown = Total;
        if (key != null) yield return WorldMap.Animate(CINEMATIC_CAPTION_FADE_SECONDS, WorldMap.FadeEase, t => _captionText.alpha = t);
        _wait = 0f;
    }

    // A character comes on screen, fading in.
    void Enter(RectTransform side)
    {
        side.gameObject.SetActive(true);
        var g = side.GetComponent<CanvasGroup>();
        g.alpha = 0f;
        _entering.Add(StartCoroutine(WorldMap.Animate(ENTER_FADE_SECONDS, WorldMap.FadeEase, t => g.alpha = t)));
    }

    void Tint(RectTransform side, bool speaking)
    {
        if (!side.gameObject.activeSelf) return;
        var c = speaking ? Color.white : SILENT_CHARACTER_TINT;
        side.Find("Art").GetComponent<Image>().color = c;
        side.Find("Placeholder").GetComponent<UIShape>().FillColor = PLACEHOLDER_COLOR * c;
    }

    int Total => (_def != null && _def.Captions ? _captionText : _lineText) is TMP_Text t ? t.textInfo.characterCount : 0;

    void Reveal()
    {
        if (!_def.Captions) _lineText.maxVisibleCharacters = Mathf.FloorToInt(_shown);
    }

    void Update()
    {
        if (!_playing || BacklogOpen) return; // the backlog holds the conversation still
        if (_shown < Total)
        {
            _shown = Mathf.Min(Total, _shown + DIALOGUE_TYPING_SPEED * Time.deltaTime);
            Reveal();
        }
        else if (_wait >= 0f && (_auto || Pausing)) // a pause moves on by itself, Auto or not
        {
            _wait += Time.deltaTime;
            float hold = Pausing ? _def.Lines[_index].Pause
                : _def.Captions ? CINEMATIC_AUTO_BASE_SECONDS + Total * CINEMATIC_AUTO_SECONDS_PER_CHARACTER
                : DIALOGUE_AUTO_BASE_SECONDS + Total * DIALOGUE_AUTO_SECONDS_PER_CHARACTER;
            if (_wait >= hold) Advance();
        }
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Advance();
        var m = Mouse.current;
        if (!_def.Captions && m != null && m.scroll.ReadValue().y > 0f) OpenBacklog();
    }

    void ShowAuto()
    {
        autoButton.FillColor = _auto ? AUTO_BUTTON_ON_COLOR : AUTO_BUTTON_OFF_COLOR;
        autoButton.GetComponentInChildren<TMP_Text>().color = _auto ? AUTO_LABEL_ON_COLOR : AUTO_LABEL_OFF_COLOR;
    }

    void Finish()
    {
        CloseBacklog();
        _playing = false;
        StopAllCoroutines();
        StartCoroutine(Next());
    }

    IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = to > 0f;
        yield return WorldMap.Animate(DEFAULT_TRANSITION_SECONDS, WorldMap.FadeEase, t => group.alpha = Mathf.Lerp(from, to, t));
    }
}
