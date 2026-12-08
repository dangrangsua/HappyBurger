using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using FMODUnity;

public class SettingsManager : MonoBehaviour
{
    [Header("Giao diện UI")]
    public GameObject settingsPanel;
    public TextMeshProUGUI bgmButtonText; // Chữ của nút BGM
    public TextMeshProUGUI sfxButtonText; // Chữ của nút SFX
    
    [Header("Thanh trượt âm lượng")]
    public Slider bgmSlider; 
    public Slider sfxSlider; 

    [Header("Menu Pause (Bên trong SettingsPanel)")]
    public bool pauseGameWhenOpen = true;
    public bool allowEscapeKey = true;
    public Button resumeButton;
    public Button resetSaveButton;
    public Button quitButton;

    private FMOD.Studio.Bus bgmBus;
    private FMOD.Studio.Bus sfxBus;

    // Lưu trạng thái
    private bool isBgmOn = true;
    private bool isSfxOn = true;
    private float currentBgmVol = 1f;
    private float currentSfxVol = 1f;

    void Start()
    {
        bgmBus = RuntimeManager.GetBus("bus:/BGM");
        sfxBus = RuntimeManager.GetBus("bus:/SFX");

        // Lấy dữ liệu đã lưu
        isBgmOn = PlayerPrefs.GetInt("BGM_STATE", 1) == 1;
        isSfxOn = PlayerPrefs.GetInt("SFX_STATE", 1) == 1;
        currentBgmVol = PlayerPrefs.GetFloat("BGM_VOLUME", 1f);
        currentSfxVol = PlayerPrefs.GetFloat("SFX_VOLUME", 1f);

        // Khởi tạo Slider
        if (bgmSlider != null)
        {
            bgmSlider.value = currentBgmVol;
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }
        if (sfxSlider != null)
        {
            sfxSlider.value = currentSfxVol;
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (resetSaveButton != null) resetSaveButton.onClick.AddListener(ResetGameProgress);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

        ApplySettings();
        SyncPauseState();
    }

    private void Update()
    {
        if (allowEscapeKey && Input.GetKeyDown(KeyCode.Escape))
        {
            if (HappyBurgerUIController.Instance != null && HappyBurgerUIController.Instance.HasAnyOverlayPopupOpen())
            {
                HappyBurgerUIController.Instance.CloseAllPopups();
                return;
            }
            ToggleSettingsPanel();
        }
    }

    public void ToggleSettingsPanel()
    {
        if (settingsPanel == null) return;

        bool nextState = !settingsPanel.activeSelf;
        settingsPanel.SetActive(nextState);
        SyncPauseState();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }

    public void ResumeGame()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        SyncPauseState();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }

    public void ResetGameProgress()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        Time.timeScale = 1f;

        // Xóa sạch toàn bộ dữ liệu UI / Kim cương / Claim 10 Level / Daily Mission / Offline Reward / Shop
        for (int t = 1; t <= 3; t++)
        {
            for (int lv = 1; lv <= 10; lv++)
            {
                PlayerPrefs.DeleteKey($"HB_LVREWARD_T{t}_LV{lv}");
            }
        }
        PlayerPrefs.DeleteKey("HB_TOTAL_GEMS");
        PlayerPrefs.DeleteKey("HB_LAST_SEEN_UTC");
        PlayerPrefs.DeleteKey("HB_SHOP_STARTER_OWNED");
        PlayerPrefs.DeleteKey("HB_SHOP_NOADS_OWNED");
        PlayerPrefs.DeleteKey("HB_SHOP_CHEFHAT_OWNED");
        DailyMissionManager.ResetAllMissions();
        PlayerPrefs.Save();

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.ResetSaveAndReloadScene();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void QuitGame()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        if (SaveManager.Instance != null) SaveManager.Instance.SaveGame();

        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SyncPauseState()
    {
        if (!pauseGameWhenOpen) return;
        bool isOpen = settingsPanel != null && settingsPanel.activeSelf;
        Time.timeScale = isOpen ? 0f : 1f;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // --- HÀM CHO NÚT BẤM (Đã khôi phục) ---
    public void ToggleBGM()
    {
        isBgmOn = !isBgmOn;
        PlayerPrefs.SetInt("BGM_STATE", isBgmOn ? 1 : 0);
        PlayerPrefs.Save();
        ApplySettings();
    }

    public void ToggleSFX()
    {
        isSfxOn = !isSfxOn;
        PlayerPrefs.SetInt("SFX_STATE", isSfxOn ? 1 : 0);
        PlayerPrefs.Save();
        ApplySettings();
    }

    // --- HÀM CHO SLIDER ---
    public void SetBGMVolume(float volume)
    {
        currentBgmVol = volume;
        PlayerPrefs.SetFloat("BGM_VOLUME", volume);
        PlayerPrefs.Save();
        
        // Nếu kéo thanh trượt lên > 0 mà nút đang tắt, tự động bật lại nút
        if (volume > 0 && !isBgmOn)
        {
            isBgmOn = true;
            PlayerPrefs.SetInt("BGM_STATE", 1);
        }
        ApplySettings();
    }

    public void SetSFXVolume(float volume)
    {
        currentSfxVol = volume;
        PlayerPrefs.SetFloat("SFX_VOLUME", volume);
        PlayerPrefs.Save();

        if (volume > 0 && !isSfxOn)
        {
            isSfxOn = true;
            PlayerPrefs.SetInt("SFX_STATE", 1);
        }
        ApplySettings();
    }

    // --- CẬP NHẬT TỔNG THỂ ---
    private void ApplySettings()
    {
        // Nhạc nền (BGM)
        if (bgmBus.isValid()) bgmBus.setVolume(isBgmOn ? currentBgmVol : 0f); // Nếu tắt = 0, bật = theo thanh trượt

        // Hiệu ứng (SFX)
        if (sfxBus.isValid()) sfxBus.setVolume(isSfxOn ? currentSfxVol : 0f);

        // Cập nhật chữ trên nút
        if (bgmButtonText != null) bgmButtonText.text = isBgmOn ? "Nhạc nền: BẬT" : "Nhạc nền: TẮT";
        if (sfxButtonText != null) sfxButtonText.text = isSfxOn ? "Hiệu ứng: BẬT" : "Hiệu ứng: TẮT";
    }
}