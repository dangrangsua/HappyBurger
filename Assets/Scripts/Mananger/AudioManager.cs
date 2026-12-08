using UnityEngine;
using UnityEngine.SceneManagement;
using FMODUnity; 

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    [Header("Nhạc nền (Theme 1 mặc định)")]
    public EventReference bgmSound;
    [Header("Nhạc nền theo từng Theme (Để trống sẽ dùng lại bgmSound)")]
    public EventReference bgmTheme2;
    public EventReference bgmTheme3;
    [Header("Ambience nền theo từng Theme (Tuỳ chọn)")]
    public EventReference ambTheme1;
    public EventReference ambTheme2;
    public EventReference ambTheme3;
    [Header("Hiệu ứng nhặt tiền ngoài đường")]
    public EventReference moneySound; 
    [Header("Hiệu ứng ở Canvas Nâng cấp")]
    public EventReference payMoneySound; // Ô MỚI: Dành riêng cho tiếng tiêu tiền
    public EventReference upgradeSound;  // Dành cho tiếng nâng cấp xong
    [Header("Hiệu ứng Burger")]
    public EventReference burgerSound;       // Tiếng lúc nhân vật nhặt
    public EventReference spawnBurgerSound;  // MỚI: Tiếng "Pop" lúc máy nhả ra burger
    public EventReference placeBurgerSound; // Đặt burger
    [Header("Âm thanh UI")]
    public FMODUnity.EventReference uiClickSound;
    [Header("SFX Gameplay & UI bổ sung")]
    public EventReference cleanTrashSound;
    public EventReference buySound;
    public EventReference claimRewardSound;
    public EventReference carHornSound;
    public EventReference achievementCompleteSound;


    private FMOD.Studio.EventInstance bgmInstance;
    private FMOD.Studio.EventInstance ambInstance;
    private string activeBgmKey = string.Empty;
    private string activeAmbKey = string.Empty;
    
    // Biến để quản lý riêng tiếng lúc "đứng trừ tiền"
    private FMOD.Studio.EventInstance payMoneyInstance; 

    void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
            if (transform.parent != null) transform.SetParent(null, false);
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else if (Instance != this)
        {
            Instance.MergeMissingReferences(this);
            Instance.RefreshAudioForActiveScene();
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (Instance == this)
        {
            RefreshAudioForActiveScene();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance == this)
        {
            ApplyAudioForTheme(ResolveThemeIndex(scene));
        }
    }

    /// <summary>
    /// Cập nhật lại BGM & Ambience khớp đúng Theme của Scene đang mở.
    /// </summary>
    public void RefreshAudioForActiveScene()
    {
        ApplyAudioForTheme(ResolveThemeIndex(SceneManager.GetActiveScene()));
    }

    public void ApplyAudioForTheme(int themeIndex)
    {
        EventReference targetBgm = bgmSound;
        if (themeIndex == 2 && !bgmTheme2.IsNull) targetBgm = bgmTheme2;
        else if (themeIndex == 3 && !bgmTheme3.IsNull) targetBgm = bgmTheme3;

        EventReference targetAmb = ambTheme1;
        if (themeIndex == 2) targetAmb = ambTheme2;
        else if (themeIndex == 3) targetAmb = ambTheme3;

        SwitchLoopEvent(ref bgmInstance, ref activeBgmKey, targetBgm);
        SwitchLoopEvent(ref ambInstance, ref activeAmbKey, targetAmb);
    }

    private int ResolveThemeIndex(Scene scene)
    {
        ProgressionManager pm = FindFirstObjectByType<ProgressionManager>();
        if (pm != null && pm.themeIndex >= 1 && pm.themeIndex <= 3)
            return pm.themeIndex;

        string name = scene.name ?? string.Empty;
        if (name.Contains("2")) return 2;
        if (name.Contains("3")) return 3;
        return 1;
    }

    private void MergeMissingReferences(AudioManager other)
    {
        if (other == null) return;
        if (bgmSound.IsNull && !other.bgmSound.IsNull) bgmSound = other.bgmSound;
        if (bgmTheme2.IsNull && !other.bgmTheme2.IsNull) bgmTheme2 = other.bgmTheme2;
        if (bgmTheme3.IsNull && !other.bgmTheme3.IsNull) bgmTheme3 = other.bgmTheme3;
        if (ambTheme1.IsNull && !other.ambTheme1.IsNull) ambTheme1 = other.ambTheme1;
        if (ambTheme2.IsNull && !other.ambTheme2.IsNull) ambTheme2 = other.ambTheme2;
        if (ambTheme3.IsNull && !other.ambTheme3.IsNull) ambTheme3 = other.ambTheme3;
        if (moneySound.IsNull && !other.moneySound.IsNull) moneySound = other.moneySound;
        if (payMoneySound.IsNull && !other.payMoneySound.IsNull) payMoneySound = other.payMoneySound;
        if (upgradeSound.IsNull && !other.upgradeSound.IsNull) upgradeSound = other.upgradeSound;
        if (burgerSound.IsNull && !other.burgerSound.IsNull) burgerSound = other.burgerSound;
        if (spawnBurgerSound.IsNull && !other.spawnBurgerSound.IsNull) spawnBurgerSound = other.spawnBurgerSound;
        if (placeBurgerSound.IsNull && !other.placeBurgerSound.IsNull) placeBurgerSound = other.placeBurgerSound;
        if (uiClickSound.IsNull && !other.uiClickSound.IsNull) uiClickSound = other.uiClickSound;
        if (cleanTrashSound.IsNull && !other.cleanTrashSound.IsNull) cleanTrashSound = other.cleanTrashSound;
        if (buySound.IsNull && !other.buySound.IsNull) buySound = other.buySound;
        if (claimRewardSound.IsNull && !other.claimRewardSound.IsNull) claimRewardSound = other.claimRewardSound;
        if (carHornSound.IsNull && !other.carHornSound.IsNull) carHornSound = other.carHornSound;
        if (achievementCompleteSound.IsNull && !other.achievementCompleteSound.IsNull) achievementCompleteSound = other.achievementCompleteSound;
    }

    private static string GetEventKey(EventReference ev)
    {
        if (ev.IsNull) return string.Empty;
        if (!ev.Guid.IsNull) return ev.Guid.ToString();
#if UNITY_EDITOR
        return ev.Path ?? string.Empty;
#else
        return string.Empty;
#endif
    }

    private static void SwitchLoopEvent(ref FMOD.Studio.EventInstance inst, ref string activeKey, EventReference target)
    {
        string nextKey = GetEventKey(target);
        if (nextKey == activeKey && (string.IsNullOrEmpty(nextKey) || inst.isValid()))
            return;

        if (inst.isValid())
        {
            inst.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            inst.release();
            inst.clearHandle();
        }
        activeKey = string.Empty;

        if (!target.IsNull)
        {
            inst = RuntimeManager.CreateInstance(target);
            inst.start();
            activeKey = nextKey;
        }
    }

    // 1. Dùng khi nhặt tiền ngoài đường
    public void PlayMoneySound()
    {
        if (!moneySound.IsNull) 
        {
            RuntimeManager.PlayOneShot(moneySound);
        }
    }

    // 2. Dùng khi đứng ở Canvas (ĐÃ ĐỔI SANG DÙNG payMoneySound MỚI)
    public void PlayPayMoneySound()
    {
        if (!payMoneySound.IsNull)
        {
            // Tắt và giải phóng tiếng đang kêu dở (nếu có) để tránh rò rỉ EventInstance
            StopAndReleasePayMoneyInstance();

            payMoneyInstance = RuntimeManager.CreateInstance(payMoneySound);
            payMoneyInstance.start();
        }
    }

    // 3. Khi Nâng cấp xong
    public void PlayUpgradeSound()
    {
        // Dập tắt ngay lập tức tiếng trừ tiền để nhường chỗ cho tiếng BÙM
        StopAndReleasePayMoneyInstance();

        if (!upgradeSound.IsNull) 
        {
            RuntimeManager.PlayOneShot(upgradeSound);
        }
    }

    private void StopAndReleasePayMoneyInstance()
    {
        if (payMoneyInstance.isValid())
        {
            payMoneyInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            payMoneyInstance.release();
            payMoneyInstance.clearHandle();
        }
    }
    // Nhặt Burger
    public void PlaySpawnBurgerSound()
    {
        if (!spawnBurgerSound.IsNull) 
        {
            RuntimeManager.PlayOneShot(spawnBurgerSound);
        }
    }

    // --- HÀM MỚI: ĐẶT BÁNH CHO KHÁCH (TĂNG TONE) ---
    // --- HÀM: ĐẶT BÁNH CHO KHÁCH (TĂNG TONE) ---
    public void PlayPlaceBurgerSound(int burgerCount)
    {
        // Đã đổi từ burgerSound sang placeBurgerSound
        if (!placeBurgerSound.IsNull) 
        {
            FMOD.Studio.EventInstance placeInstance = RuntimeManager.CreateInstance(placeBurgerSound);
            
            // Truyền thông số số lượng bánh sang FMOD
            placeInstance.setParameterByName("BurgerCount", burgerCount);
            
            placeInstance.start();
            placeInstance.release(); 
        }
    }

    // click UI
    public void PlayUIClick()
    {
        // PlayOneShot: Phát âm thanh 1 lần rồi tự hủy, rất nhẹ máy
        PlayOneShotSafe(uiClickSound);
    }

    public void PlayCleanTrashSound() => PlayOneShotSafe(cleanTrashSound);
    public void PlayBuySound() => PlayOneShotSafe(buySound);
    public void PlayClaimRewardSound() => PlayOneShotSafe(claimRewardSound);
    public void PlayCarHornSound() => PlayOneShotSafe(carHornSound);
    public void PlayAchievementCompleteSound() => PlayOneShotSafe(achievementCompleteSound);

    private static void PlayOneShotSafe(EventReference ev)
    {
        if (!ev.IsNull)
        {
            RuntimeManager.PlayOneShot(ev);
        }
    }
    
    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        StopAndReleasePayMoneyInstance();
        if (bgmInstance.isValid())
        {
            bgmInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            bgmInstance.release();
            bgmInstance.clearHandle();
        }
        if (ambInstance.isValid())
        {
            ambInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            ambInstance.release();
            ambInstance.clearHandle();
        }
    }
}