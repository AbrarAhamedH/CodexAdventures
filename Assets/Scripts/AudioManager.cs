using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Manages background music for different game states.
/// Handles music transitions and playback.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("Music Tracks")]
    [Tooltip("Music that plays in the main menu.")]
    [SerializeField] private AudioClip mainMenuMusic;
    
    [Tooltip("Music that plays during class selection.")]
    [SerializeField] private AudioClip classSelectionMusic;
    
    [Tooltip("Default gameplay music when Chapter Data has no Chapter Gameplay Music assigned.")]
    [SerializeField] private AudioClip round1Music;
    
    [Tooltip("Music for Chapter_Intro comic (Play button → intro story).")]
    [SerializeField] private AudioClip comicChapter1Music;
    
    [Tooltip("Music for Chapter_AfterChapterSelection comic (after picking a chapter, before legend select).")]
    [SerializeField] private AudioClip comicAfterChapterSelectionMusic;
    
    [Tooltip("Chapter 1 only: music for Chapter1_RoundBefore comic (after legend select, before round 1).")]
    [FormerlySerializedAs("comicChapter2Music")]
    [SerializeField] private AudioClip comicChapter1RoundBeforeMusic;

    [Tooltip("Chapter 1 only: music for the comic after all Chapter 1 waves are cleared.")]
    [SerializeField] private AudioClip comicChapter1CompleteMusic;

    [Tooltip("Chapter 4 only: music for the after-round comic (1st finale comic, Next button).")]
    [SerializeField] private AudioClip comicChapter4AfterRoundMusic;

    [Tooltip("Chapter 4 only: music for the game-complete comic (2nd finale comic, End button).")]
    [SerializeField] private AudioClip comicGameCompleteMusic;
    
    [Header("Chapter Selection Button SFX")]
    [Tooltip("One clip per chapter button (index 0 = Chapter 1 .. 3 = Chapter 4). Plays only while hovered.")]
    [SerializeField] private AudioClip[] chapterButtonClips = new AudioClip[4];
    [Tooltip("Loop chapter hover clips while the pointer stays on a chapter button.")]
    [SerializeField] private bool loopChapterHoverClips = true;
    
    [Header("Audio Settings")]
    [Tooltip("Volume for background music (0.0 to 1.0).")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.7f;

    [Header("UI & gameplay SFX (optional)")]
    [Tooltip("Short click for buttons and menus.")]
    [SerializeField] private AudioClip uiButtonClickClip;
    [Tooltip("Short tap when a player-side (SET A) card is clicked.")]
    [SerializeField] private AudioClip cardClickClip;
    [Tooltip("Short tap / flip when an enemy-side (SET B) card is clicked.")]
    [SerializeField] private AudioClip enemyCardClickClip;
    [Tooltip("When a correct pair is matched (not the final round-clearing match; that uses round won).")]
    [SerializeField] private AudioClip matchCorrectClip;
    [Tooltip("When a wrong pair is confirmed.")]
    [SerializeField] private AudioClip matchIncorrectClip;
    
    [Header("Legend match SFX (optional)")]
    [Tooltip("Legend voice/SFX played on a correct match. Order must match PlayerClass enum: Elves, Orcs, Dwarfs, Humans.")]
    [SerializeField] private AudioClip[] legendMatchCorrectClips = new AudioClip[4];
    [Tooltip("Legend voice/SFX played on a wrong match. Order must match PlayerClass enum: Elves, Orcs, Dwarfs, Humans.")]
    [SerializeField] private AudioClip[] legendMatchIncorrectClips = new AudioClip[4];

    [Tooltip("When the round is won (all pairs matched).")]
    [SerializeField] private AudioClip roundWonClip;
    [Tooltip("When the round is lost (out of turns).")]
    [SerializeField] private AudioClip roundLostClip;
    [Tooltip("When the player chooses to replay the round (e.g. Rewrite the codex).")]
    [SerializeField] private AudioClip roundReplayClip;
    [Tooltip("Volume for one-shot SFX (0–1).")]
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.85f;
    
    [Tooltip("Should music loop?")]
    [SerializeField] private bool loopMusic = true;
    
    [Tooltip("Fade duration when switching music (in seconds).")]
    [SerializeField] private float fadeDuration = 1f;
    
    private AudioSource audioSource;
    /// <summary>Separate from music: short UI/card sounds via PlayOneShot.</summary>
    private AudioSource sfxSource;
    /// <summary>Chapter selection panel: one clip at a time while a button is hovered.</summary>
    private AudioSource chapterHoverSource;
    private int _chapterHoverClipIndex = -1;
    private bool _chapterSelectionHoverEnabled = true;
    private AudioClip targetClip;
    private bool isFading = false;
    private Coroutine _musicFadeCoroutine;
    
    // Singleton instance
    public static AudioManager Instance { get; private set; }
    
    private void Awake()
    {
        // Singleton pattern - ensure only one AudioManager exists
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Create AudioSource component if it doesn't exist
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            
            // Configure AudioSource
            audioSource.loop = loopMusic;
            audioSource.volume = musicVolume;
            audioSource.playOnAwake = false;

            SetupSfxSource();
            SetupChapterHoverSource();
        }
        else
        {
            // If another AudioManager exists, destroy this one
            Destroy(gameObject);
        }
    }

    private void SetupSfxSource()
    {
        Transform existing = transform.Find("SfxPlayer");
        GameObject sfxGo = existing != null ? existing.gameObject : new GameObject("SfxPlayer");
        sfxGo.transform.SetParent(transform, false);
        sfxSource = sfxGo.GetComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = sfxGo.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 1f;
    }

    private void SetupChapterHoverSource()
    {
        Transform existing = transform.Find("ChapterHoverPlayer");
        GameObject hoverGo = existing != null ? existing.gameObject : new GameObject("ChapterHoverPlayer");
        hoverGo.transform.SetParent(transform, false);
        chapterHoverSource = hoverGo.GetComponent<AudioSource>();
        if (chapterHoverSource == null)
            chapterHoverSource = hoverGo.AddComponent<AudioSource>();
        chapterHoverSource.playOnAwake = false;
        chapterHoverSource.loop = loopChapterHoverClips;
        chapterHoverSource.spatialBlend = 0f;
        chapterHoverSource.volume = sfxVolume;
    }

    /// <summary>Plays the assigned UI button click clip (no-op if clip missing).</summary>
    public void PlayUIButtonClick()
    {
        if (sfxSource == null || uiButtonClickClip == null) return;
        sfxSource.PlayOneShot(uiButtonClickClip, Mathf.Clamp01(sfxVolume));
    }

    /// <summary>Plays the player-side card tap clip (legacy alias).</summary>
    public void PlayCardClick()
    {
        PlayPlayerCardClick();
    }

    /// <summary>Player SET A card clicked.</summary>
    public void PlayPlayerCardClick()
    {
        PlaySfxOneShot(cardClickClip);
    }

    /// <summary>Enemy SET B card clicked (reveal / flip). Falls back to player clip if enemy clip missing.</summary>
    public void PlayEnemyCardClick()
    {
        PlaySfxOneShot(enemyCardClickClip != null ? enemyCardClickClip : cardClickClip);
    }

    /// <summary>Enable or disable chapter-button hover audio (off after a chapter is chosen).</summary>
    public void SetChapterSelectionHoverAudioEnabled(bool enabled)
    {
        _chapterSelectionHoverEnabled = enabled;
        if (!enabled)
            StopChapterButtonHover();
    }

    /// <summary>Play chapter hover clip while pointer is on that button (0–3). Stops any other chapter hover clip first.</summary>
    public void PlayChapterButtonHover(int chapterIndex0Based)
    {
        if (!_chapterSelectionHoverEnabled || chapterHoverSource == null)
            return;

        if (chapterIndex0Based == _chapterHoverClipIndex && chapterHoverSource.isPlaying)
            return;

        StopChapterButtonHover();

        AudioClip clip = GetChapterButtonClip(chapterIndex0Based);
        if (clip == null)
            return;

        _chapterHoverClipIndex = chapterIndex0Based;
        chapterHoverSource.clip = clip;
        chapterHoverSource.loop = loopChapterHoverClips;
        chapterHoverSource.volume = sfxVolume;
        chapterHoverSource.Play();
    }

    /// <summary>Stop chapter hover audio (pointer left a chapter button or panel closed).</summary>
    public void StopChapterButtonHover()
    {
        if (chapterHoverSource != null && chapterHoverSource.isPlaying)
            chapterHoverSource.Stop();
        _chapterHoverClipIndex = -1;
    }

    private AudioClip GetChapterButtonClip(int chapterIndex0Based)
    {
        if (chapterButtonClips != null
            && chapterIndex0Based >= 0
            && chapterIndex0Based < chapterButtonClips.Length)
            return chapterButtonClips[chapterIndex0Based];
        return null;
    }

    /// <summary>Correct pair matched (partial progress).</summary>
    public void PlayMatchCorrect()
    {
        PlaySfxOneShot(matchCorrectClip);
    }

    /// <summary>Wrong pair confirmed.</summary>
    public void PlayMatchIncorrect()
    {
        PlaySfxOneShot(matchIncorrectClip);
    }

    /// <summary>Legend-specific SFX layered on top of match correct SFX.</summary>
    public void PlayLegendMatchCorrect(PlayerClass legend)
    {
        PlaySfxOneShot(GetLegendClip(legendMatchCorrectClips, legend));
    }

    /// <summary>Legend-specific SFX layered on top of match incorrect SFX.</summary>
    public void PlayLegendMatchIncorrect(PlayerClass legend)
    {
        PlaySfxOneShot(GetLegendClip(legendMatchIncorrectClips, legend));
    }

    private static AudioClip GetLegendClip(AudioClip[] clips, PlayerClass legend)
    {
        if (clips == null) return null;
        int idx = (int)legend;
        if (idx < 0 || idx >= clips.Length) return null;
        return clips[idx];
    }

    /// <summary>Round cleared successfully.</summary>
    public void PlayRoundWon()
    {
        PlaySfxOneShot(roundWonClip);
    }

    /// <summary>Round failed (out of turns).</summary>
    public void PlayRoundLost()
    {
        PlaySfxOneShot(roundLostClip);
    }

    /// <summary>Player chose to replay the current round.</summary>
    public void PlayRoundReplay()
    {
        if (roundReplayClip != null)
            PlaySfxOneShot(roundReplayClip);
        else
            PlaySfxOneShot(uiButtonClickClip);
    }

    private void PlaySfxOneShot(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume));
    }
    
    /// <summary>
    /// Play main menu music.
    /// </summary>
    public void PlayMainMenuMusic()
    {
        if (mainMenuMusic != null)
        {
            PlayMusic(mainMenuMusic);
        }
        else
        {
            Debug.LogWarning("AudioManager: Main menu music not assigned!");
        }
    }
    
    /// <summary>
    /// Play class selection music.
    /// </summary>
    public void PlayClassSelectionMusic()
    {
        if (classSelectionMusic != null)
        {
            PlayMusic(classSelectionMusic);
        }
        else
        {
            Debug.LogWarning("AudioManager: Class selection music not assigned!");
        }
    }
    
    /// <summary>
    /// Play gameplay music for the selected chapter (same track for all 3 waves).
    /// Falls back to default gameplay music when chapterMusic is null.
    /// </summary>
    public void PlayChapterGameplayMusic(AudioClip chapterMusic)
    {
        AudioClip clip = chapterMusic != null ? chapterMusic : round1Music;
        if (clip != null)
            PlayMusic(clip);
        else
            Debug.LogWarning("AudioManager: No chapter gameplay music or default gameplay music assigned!");
    }

    /// <summary>Legacy name — use PlayChapterGameplayMusic with chapter clip instead.</summary>
    public void PlayRound1Music()
    {
        PlayChapterGameplayMusic(null);
    }
    
    /// <summary>Music for Chapter_Intro comic (before chapter selection).</summary>
    public void PlayComicChapter1Music()
    {
        if (comicChapter1Music != null)
        {
            PlayMusic(comicChapter1Music);
        }
        else
        {
            Debug.LogWarning("AudioManager: Comic Intro (Chapter_Intro) music not assigned!");
        }
    }

    /// <summary>Music for Chapter_AfterChapterSelection comic.</summary>
    public void PlayComicAfterChapterSelectionMusic()
    {
        if (comicAfterChapterSelectionMusic != null)
        {
            PlayMusic(comicAfterChapterSelectionMusic);
        }
        else
        {
            Debug.LogWarning("AudioManager: Comic After Chapter Selection music not assigned!");
        }
    }
    
    /// <summary>Chapter 1 only: music for Chapter1_RoundBefore comic.</summary>
    public void PlayComicChapter1RoundBeforeMusic()
    {
        if (comicChapter1RoundBeforeMusic != null)
        {
            PlayMusic(comicChapter1RoundBeforeMusic);
        }
        else
        {
            Debug.LogWarning("AudioManager: Chapter 1 round-before comic music not assigned!");
        }
    }

    /// <summary>Chapter 1 only: music after all Chapter 1 waves are cleared.</summary>
    public void PlayComicChapter1CompleteMusic()
    {
        if (comicChapter1CompleteMusic != null)
            PlayMusic(comicChapter1CompleteMusic);
        else
            Debug.LogWarning("AudioManager: Chapter 1 complete comic music not assigned!");
    }

    /// <summary>Chapter 4 only: after-round comic (before game-complete finale). Does not overlap prior track.</summary>
    public void PlayComicChapter4AfterRoundMusic()
    {
        if (comicChapter4AfterRoundMusic != null)
            PlayExclusiveComicMusic(comicChapter4AfterRoundMusic);
        else
            Debug.LogWarning("AudioManager: Chapter 4 after-round comic music not assigned!");
    }

    /// <summary>Chapter 4 only: final game-complete comic. Stops after-round comic music before playing.</summary>
    public void PlayComicGameCompleteMusic()
    {
        if (comicGameCompleteMusic != null)
            PlayExclusiveComicMusic(comicGameCompleteMusic);
        else
            Debug.LogWarning("AudioManager: Game-complete comic music not assigned!");
    }

    /// <summary>
    /// Hard switch: stop current music (and any fade), then play. Use for back-to-back comics so tracks never overlap.
    /// </summary>
    public void PlayExclusiveComicMusic(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: Attempted to play null exclusive comic music!");
            return;
        }

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }

        isFading = false;
        targetClip = clip;

        if (audioSource == null)
            return;

        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.loop = loopMusic;
        audioSource.volume = musicVolume;
        audioSource.Play();
    }
    
    /// <summary>
    /// Play a specific music clip.
    /// </summary>
    private void PlayMusic(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: Attempted to play null audio clip!");
            return;
        }
        
        // If same music is already playing or fading to it, don't restart
        if ((audioSource.clip == clip && audioSource.isPlaying) || (isFading && targetClip == clip))
            return;

        targetClip = clip;

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
            isFading = false;
        }

        // If music is currently playing, fade out then fade in new music
        if (audioSource.isPlaying && fadeDuration > 0)
            _musicFadeCoroutine = StartCoroutine(FadeOutAndPlay());
        else
        {
            audioSource.clip = clip;
            audioSource.volume = musicVolume;
            audioSource.Play();
        }
    }
    
    /// <summary>
    /// Fade out current music, then fade in new music.
    /// </summary>
    private System.Collections.IEnumerator FadeOutAndPlay()
    {
        isFading = true;
        
        // Fade out
        float startVolume = audioSource.volume;
        float elapsed = 0f;
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
            yield return null;
        }
        
        audioSource.Stop();
        
        // Fade in new music
        audioSource.clip = targetClip;
        audioSource.volume = 0f;
        audioSource.Play();
        
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(0f, musicVolume, elapsed / fadeDuration);
            yield return null;
        }
        
        audioSource.volume = musicVolume;
        isFading = false;
        _musicFadeCoroutine = null;
    }

    /// <summary>
    /// Stop music playback.
    /// </summary>
    public void StopMusic()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
            isFading = false;
        }
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();
    }
    
    /// <summary>
    /// Set music volume.
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (audioSource != null && !isFading)
        {
            audioSource.volume = musicVolume;
        }
    }
    
    /// <summary>
    /// Get current music volume.
    /// </summary>
    public float GetMusicVolume()
    {
        return musicVolume;
    }
}









