using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RelayEyeEncounter : bossArena
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speakerName;
        [TextArea] public string text;
        public AudioClip voiceClip;
    }

    [Header("Phase 1 uses Boss Music above")]
    [Tooltip("Both drone waves share this loop. Leave empty to keep the current music.")]
    public AudioClip phaseTwoMusic;
    [Tooltip("Starts when the grid activates. Leave empty to keep the current music.")]
    public AudioClip phaseThreeMusic;

    [Header("Intro and shutdown")]
    public dialogueBox dialoguePrefab;
    public DialogueLine[] intro;
    public DialogueLine[] ending;
    public SpriteRenderer remains;
    public Sprite offline, standby, online;
    public BossVoiceLines voice;

    CinemachineCamera view;
    Transform originalFollow;
    float originalSize;
    player lockedPlayer;
    dialogueBox dialogue;
    AudioClip wantedMusic;
    Coroutine musicWatch;

    /// <summary>Subscribes to the voice event so music can be cut when a line starts.</summary>
    void OnEnable()
    {
        if (voice != null) voice.Started += OnVoiceStarted;
    }

    protected override void EnterArena(player entrant)
    {
        StartCoroutine(Boot(entrant));
    }

    void LockPlayer(player entrant)
    {
        lockedPlayer = entrant;
        var inventory = FindAnyObjectByType<inventoryUI>();
        if (inventory != null && inventory.isOpen) inventory.setOpen(false);
        entrant.canAct = entrant.isDashing = entrant.isSprinting = false;
        entrant.GetComponent<PlayerMeleeAttack>()?.CancelAttack();
        entrant.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        view = FindAnyObjectByType<CinemachineCamera>();
        if (view != null)
        {
            originalFollow = view.Follow;
            originalSize = view.Lens.OrthographicSize;
            view.Follow = transform;
            view.Lens.OrthographicSize = Mathf.Max(1.95f, 1.85f / Camera.main.aspect);
        }

    }

    IEnumerator Boot(player entrant)
    {
        LockPlayer(entrant);
        yield return new WaitForSeconds(.35f);
        remains.sprite = standby;
        yield return new WaitForSeconds(.35f);
        remains.sprite = online;

        if (!saveSystem.relayIntroSeen && intro.Length > 0)
        {
            dialogue = Instantiate(dialoguePrefab);
            yield return Speak(intro, true);
            saveSystem.relayIntroSeen = true;
        }

        ReleaseInput();
        remains.enabled = false;
        startFight(false);
        PlayMusicAfterVoice(bossMusic);
        ((RelayEyeBoss)boss).Begin(entrant, this);
    }

    /// <summary>Cuts the music as soon as a voice line starts, then restores it once the line ends.</summary>
    void OnVoiceStarted()
    {
        Debug.Log("voice started, cutting music"); // temporary, remove once it works
        StopMusic();
        if (musicWatch != null) StopCoroutine(musicWatch);
        musicWatch = StartCoroutine(ResumeAfterVoice());
    }

    /// <summary>Waits for the voice to finish, then plays whichever music is currently wanted.</summary>
    IEnumerator ResumeAfterVoice()
    {
        yield return null; // let the voice source start this frame
        while (voice.IsPlaying) yield return null;
        musicWatch = null;
        PlayMusic(wantedMusic);
    }

    /// <summary>Sets the music for the current phase. Plays now, or after the voice line if one is playing.</summary>
    public void PlayMusicAfterVoice(AudioClip clip)
    {
        if (clip != null) wantedMusic = clip;
        if (musicWatch == null) PlayMusic(wantedMusic);
    }

    IEnumerator Speak(DialogueLine[] lines, bool skippable)
    {
        dialogue.showContinueHint(true);
        float held = 0;
        foreach (var line in lines)
        {
            dialogue.showLine(line.speakerName, line.text);
            if (line.voiceClip != null)
            {
                voice.Play(line.voiceClip);
            }

            while (held < .6f)
            {
                yield return null;
                var keys = Keyboard.current;
                if (pauseMenu.GameIsPaused || keys == null) continue;
                held = skippable && keys.spaceKey.isPressed ? held + Time.deltaTime : 0;
                if (!keys.eKey.wasPressedThisFrame) continue;
                if (dialogue.isTyping) dialogue.finishLine();
                else break;
            }
            if (held >= .6f) break;
        }
        //voice.Play(null);
        dialogue.hide();
    }

    void ReleaseInput()
    {
        if (dialogue != null) Destroy(dialogue.gameObject);
        if (lockedPlayer != null) lockedPlayer.canAct = true;
        lockedPlayer = null;
    }

    protected override void OnVictory(bool restored)
    {
        if (!restored) saveSystem.save();
        StartCoroutine(AfterBattle(restored));
    }

    IEnumerator AfterBattle(bool restored)
    {
        // Cover the hanging chassis up to the wall, with a rounded lower edge at the lens.
        var shell = remains.gameObject.AddComponent<CapsuleCollider2D>();
        shell.size = new Vector2(.8f, 1.88f);
        shell.offset = new Vector2(0, .54f);
        if (!restored) yield return Shutdown();

        var p = FindAnyObjectByType<player>();
        dialogue = Instantiate(dialoguePrefab);
        while (p != null)
        {
            Vector2 pos = p.transform.position;
            bool nearby = p.canAct && p.health > 0 && !pauseMenu.GameIsPaused &&
                          (shell.ClosestPoint(pos) - pos).sqrMagnitude <= .4f * .4f;
            dialogue.showPrompt(nearby);
            if (nearby && Keyboard.current?.eKey.wasPressedThisFrame == true) break;
            yield return null;
        }
        if (p == null) yield break;
        dialogue.showPrompt(false);
        LockPlayer(p);
        yield return Reboot();
        yield return Speak(ending, false);
        yield return EndScreen();
    }

    IEnumerator Reboot()
    {
        var flash = new GameObject("Reboot Flash").AddComponent<SpriteRenderer>();
        flash.transform.SetParent(remains.transform, false);
        flash.sprite = offline;
        flash.sharedMaterial = gameFeel.Instance.whiteFlash;
        flash.sortingLayerID = remains.sortingLayerID;
        flash.sortingOrder = remains.sortingOrder + 1;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            flash.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        flash.color = Color.white;
        yield return new WaitForSeconds(.15f);
        remains.sprite = standby;
        Destroy(flash.gameObject);
        yield return new WaitForSeconds(.35f);
        remains.sprite = online;
        yield return new WaitForSeconds(.4f);
    }

    IEnumerator EndScreen()
    {
        var menu = FindAnyObjectByType<pauseMenu>();
        menu.Pause();
        menu.pauseMenuUI.SetActive(false);
        menu.enabled = false;

        var canvas = new GameObject("Ending", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        var background = new GameObject("Black").AddComponent<Image>();
        background.transform.SetParent(canvas.transform, false);
        background.color = Color.black;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.sizeDelta = Vector2.zero;
        var title = new GameObject("The End").AddComponent<TextMeshProUGUI>();
        title.transform.SetParent(canvas.transform, false);
        title.rectTransform.sizeDelta = new Vector2(600, 200);
        title.font = dialogue.lineText.font;
        title.alignment = TextAlignmentOptions.Center;
        title.fontSize = 52;
        title.text = "THE END\n\n<size=20>[E] Exit</size>";

        // The press that dismissed the final line must not also quit.
        do { yield return null; } while (Keyboard.current?.eKey.wasPressedThisFrame != true);
        menu.QuitGame();
    }

    IEnumerator Shutdown()
    {
        remains.enabled = true;
        remains.sprite = online;
        gameFeel.Instance.enemyHurt(remains.gameObject);
        yield return new WaitForSeconds(.3f);
        for (int i = 0; i < 8; i++)
        {
            remains.sprite = i % 2 == 0 ? offline : (i < 4 ? online : standby);
            yield return new WaitForSeconds(.075f + .02f * i);
        }
        remains.sprite = offline;
        yield return new WaitForSeconds(.6f);
        RestoreView();
    }

    void RestoreView()
    {
        if (view == null) return;
        view.Follow = originalFollow;
        view.Lens.OrthographicSize = originalSize;
        view = null;
    }

    void OnDisable()
    {
        if (voice != null) voice.Started -= OnVoiceStarted;
        ReleaseInput();
        RestoreView();
    }
}