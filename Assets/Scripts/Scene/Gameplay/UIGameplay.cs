using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIGameplay : MonoBehaviour
{
    [Header("Panels")] [SerializeField] private GameObject panelHUD;
    [SerializeField] private GameObject panelPause;
    [SerializeField] private GameObject panelSettings;
    [SerializeField] private GameObject panelDefeat;
    [SerializeField] private GameObject panelVictory;

    [Header("HUD Elements")] [SerializeField]
    private TextMeshProUGUI enemyCounterText;

    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Image healthBarFill;
    [SerializeField] private TextMeshProUGUI ammoText;
    [SerializeField] private TextMeshProUGUI ammoStatusText;
    [SerializeField] private Image damageFlashOverlay;

    [Header("Pause & Menu Buttons")] 

    [SerializeField] private Button buttonSettings;
    [SerializeField] private Button buttonResume;
    [SerializeField] private Button buttonExit;
    [SerializeField] private Button buttonSettingsExit;
    [SerializeField] private Button buttonDefeatExit;
    [SerializeField] private Button buttonRetry;
    [SerializeField] private Button buttonRetryPause;
    [SerializeField] private Button buttonRetryWin;
    [SerializeField] private Button buttonExitWin;

    [Header("References")] [SerializeField]
    private MonoBehaviour cameraLookScript;

    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip uiClickClip;

    private IEventBus _eventBus;
    private bool isPaused = false;
    private bool gameEnded = false;

    private float targetHealthRatio = 1f;
    private float displayedHealthRatio = 1f;
    private float damageFlashAlpha = 0f;
    private float lastKnownHealth = -1f;

    private void Awake()
    {
        _eventBus = ServiceLocator.GetService<IEventBus>();

        buttonSettings.onClick.AddListener(OnSettingsClicked);
        buttonResume.onClick.AddListener(TogglePause);
        buttonExit.onClick.AddListener(OnExitClicked);
        buttonSettingsExit.onClick.AddListener(OnBackFromSettingsClicked);
        buttonDefeatExit.onClick.AddListener(OnExitClicked);
        buttonRetry.onClick.AddListener(OnRetryClicked);
        buttonRetryPause.onClick.AddListener(OnRetryClicked);
        buttonRetryWin.onClick.AddListener(OnRetryClicked);
        buttonExitWin.onClick.AddListener(OnExitClicked);

        _eventBus.Subscribe<EnemiesCountChangedEvent>(OnEnemiesCountChanged);
        _eventBus.Subscribe<PlayerHealthChangedEvent>(OnHealthChanged);
        _eventBus.Subscribe<AmmoChangedEvent>(OnAmmoChanged);
        _eventBus.Subscribe<PlayerDeathEvent>(OnGameEndedEvent);
        _eventBus.Subscribe<GameWonEvent>(OnGameWonEvent);

        uiAudioSource.ignoreListenerPause = true;

        panelPause.SetActive(false);
        panelSettings.SetActive(false);
        panelDefeat.SetActive(false);
        panelVictory.SetActive(false);
        panelHUD.SetActive(true);
    }

    private void Update()
    {
        if (!gameEnded && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame))
        {
            TogglePause();
        }

        UpdateHudAnimations();
        SyncHudVisibility();
    }

    private void UpdateHudAnimations()
    {
        displayedHealthRatio = Mathf.Lerp(displayedHealthRatio, targetHealthRatio, Time.unscaledDeltaTime * 10f);
        if (Mathf.Abs(displayedHealthRatio - targetHealthRatio) < 0.002f)
        {
            displayedHealthRatio = targetHealthRatio;
        }

        healthBarFill.fillAmount = displayedHealthRatio;

        Color healthy = new Color(0.24f, 0.78f, 0.42f, 1f);
        Color warn = new Color(0.95f, 0.70f, 0.12f, 1f);
        Color critical = new Color(0.90f, 0.20f, 0.20f, 1f);
        healthBarFill.color = displayedHealthRatio > 0.5f
            ? Color.Lerp(warn, healthy, (displayedHealthRatio - 0.5f) * 2f)
            : Color.Lerp(critical, warn, displayedHealthRatio * 2f);

        damageFlashAlpha = Mathf.Max(0f, damageFlashAlpha - Time.unscaledDeltaTime * 1.4f);
        Color color = damageFlashOverlay.color;
        color.a = damageFlashAlpha;
        damageFlashOverlay.color = color;
    }

    private void SyncHudVisibility()
    {
        bool cantBeActive = isPaused || panelPause.activeSelf
                                     || panelSettings.activeSelf
                                     || panelDefeat.activeSelf
                                     || panelVictory.activeSelf;

        if (panelHUD.activeSelf == cantBeActive)
        {
            panelHUD.SetActive(!cantBeActive);
        }
    }

    private void OnDestroy()
    {
        buttonResume.onClick.RemoveAllListeners();
        buttonSettings.onClick.RemoveAllListeners();
        buttonExit.onClick.RemoveAllListeners();
        buttonSettingsExit.onClick.RemoveAllListeners();
        buttonDefeatExit.onClick.RemoveAllListeners();
        buttonRetry.onClick.RemoveAllListeners();
        buttonRetryPause.onClick.RemoveAllListeners();
        buttonRetryWin.onClick.RemoveAllListeners();
        buttonExitWin.onClick.RemoveAllListeners();

        if (_eventBus != null)
        {
            _eventBus.Unsubscribe<EnemiesCountChangedEvent>(OnEnemiesCountChanged);
            _eventBus.Unsubscribe<PlayerHealthChangedEvent>(OnHealthChanged);
            _eventBus.Unsubscribe<AmmoChangedEvent>(OnAmmoChanged);
            _eventBus.Unsubscribe<PlayerDeathEvent>(OnGameEndedEvent);
            _eventBus.Unsubscribe<GameWonEvent>(OnGameWonEvent);
        }
    }

    private void OnEnemiesCountChanged(EnemiesCountChangedEvent eventData)
    {
        enemyCounterText.text = $"ENEMIES: {eventData.remaining} / {eventData.total}";
    }

    private void OnHealthChanged(PlayerHealthChangedEvent eventData)
    {
        if (lastKnownHealth >= 0f && eventData.currentHealth < lastKnownHealth)
        {
            damageFlashAlpha = 0.35f;
        }

        lastKnownHealth = eventData.currentHealth;

        targetHealthRatio =
            eventData.maxHealth > 0f ? Mathf.Clamp01(eventData.currentHealth / eventData.maxHealth) : 0f;

        if (healthText != null)
        {
            healthText.text = $"{Mathf.RoundToInt(eventData.currentHealth)} / {Mathf.RoundToInt(eventData.maxHealth)}";
        }
    }

    private void OnAmmoChanged(AmmoChangedEvent eventData)
    {
        ammoText.text = $"{eventData.currentBullets} / {eventData.reserveAmmo}";

        if (eventData.isReloading)
        {
            ammoStatusText.text = "RELOADING...";
            ammoStatusText.color = new Color(0.95f, 0.70f, 0.12f, 1f);
        }
        else if (eventData.currentBullets == 0 && eventData.reserveAmmo == 0)
        {
            ammoStatusText.text = "EMPTY";
            ammoStatusText.color = new Color(0.90f, 0.24f, 0.24f, 1f);
        }
        else
        {
            ammoStatusText.text = "AMMO";
            ammoStatusText.color = new Color(0.75f, 0.78f, 0.82f, 1f);
        }
    }

    private void OnGameEndedEvent(PlayerDeathEvent eventData)
    {
        gameEnded = true;
        panelHUD.SetActive(false);
    }

    private void OnGameWonEvent(GameWonEvent eventData)
    {
        gameEnded = true;
        panelHUD.SetActive(false);
    }

    private void PlayClick()
    {
        if (uiAudioSource != null && uiClickClip != null)
        {
            uiAudioSource.PlayOneShot(uiClickClip);
        }
    }

    private void TogglePause()
    {
        if (gameEnded)
            return;
        if (panelDefeat.activeInHierarchy || panelVictory.activeInHierarchy)
        {
            return;
        }

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0.0f : 1.0f;
        panelPause.SetActive(isPaused);

        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPaused;

        cameraLookScript.enabled = !isPaused;

        if (!isPaused)
        {
            panelSettings.SetActive(false);
        }

        SyncHudVisibility();
    }

    private void OnRetryClicked()
    {
        PlayClick();
        Time.timeScale = 1.0f;

        panelDefeat.SetActive(false);
        panelVictory.SetActive(false);

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnBackFromSettingsClicked()
    {
        PlayClick();

        panelSettings.SetActive(false);
        panelPause.SetActive(true);

        SyncHudVisibility();
    }

    private void OnExitClicked()
    {
        PlayClick();
        if (isPaused || panelDefeat.activeInHierarchy || panelVictory.activeInHierarchy)
        {
            Time.timeScale = 1.0f;
            _eventBus.Publish(new ExitToMenuEvent());
        }
    }

    private void OnSettingsClicked()
    {
        PlayClick();
        if (isPaused)
        {
            panelPause.SetActive(false);
            panelSettings.SetActive(true);
            
            SyncHudVisibility();
        }
    }
}