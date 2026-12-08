using System;
using UnityEngine;

/// <summary>
/// Quản lý tiến độ & nhận thưởng Daily Mission (tự lưu PlayerPrefs theo ngày & theo Theme):
/// Theme 1: Deliver 100 Burgers / 100 Coffees / Earn $1,000 Cash
/// Theme 2: Deliver 100 BBQ     / 100 Ice Cream & Mocktails / Earn $1,000 Cash
/// Theme 3: Deliver 100 Popcorn / 100 Cola / Earn $1,000 Cash
/// </summary>
public static class DailyMissionManager
{
    public struct MissionDef
    {
        public string id;
        public string title;
        public string subtitle;
        public int target;
        public int rewardCash;
    }

    private static readonly MissionDef[] Theme1Missions = new MissionDef[]
    {
        new MissionDef { id = "deliver_burger_100", title = "DELIVER 100 BURGERS", subtitle = "Serve 100 burgers to guests", target = 100, rewardCash = 500 },
        new MissionDef { id = "deliver_coffee_100", title = "DELIVER 100 COFFEES", subtitle = "Serve 100 coffees to guests", target = 100, rewardCash = 600 },
        new MissionDef { id = "earn_cash_1000",     title = "EARN $1,000 CASH",    subtitle = "Collect $1,000 from customers", target = 1000, rewardCash = 400 }
    };

    private static readonly MissionDef[] Theme2Missions = new MissionDef[]
    {
        new MissionDef { id = "t2_deliver_bbq_100",   title = "DELIVER 100 BBQ",       subtitle = "Serve 100 grilled skewers to beach guests", target = 100, rewardCash = 500 },
        new MissionDef { id = "t2_deliver_drink_100", title = "DELIVER 100 ICE CREAM", subtitle = "Serve 100 ice creams & mocktails", target = 100, rewardCash = 600 },
        new MissionDef { id = "t2_earn_cash_1000",    title = "EARN $1,000 CASH",      subtitle = "Collect $1,000 at Tropical Beach", target = 1000, rewardCash = 400 }
    };

    private static readonly MissionDef[] Theme3Missions = new MissionDef[]
    {
        new MissionDef { id = "t3_deliver_pop_100",  title = "DELIVER 100 POPCORN", subtitle = "Serve 100 popcorn & hotdogs to guests", target = 100, rewardCash = 500 },
        new MissionDef { id = "t3_deliver_cola_100", title = "DELIVER 100 COLA",    subtitle = "Serve 100 cold colas to moviegoers", target = 100, rewardCash = 600 },
        new MissionDef { id = "t3_earn_cash_1000",   title = "EARN $1,000 CASH",    subtitle = "Collect $1,000 at Cinema Lounge", target = 1000, rewardCash = 400 }
    };

    public static MissionDef[] GetMissionsForTheme(int themeIndex)
    {
        if (themeIndex == 2) return Theme2Missions;
        if (themeIndex == 3) return Theme3Missions;
        return Theme1Missions;
    }

    public static MissionDef[] Missions
    {
        get
        {
            int t = ProgressionManager.Instance != null ? ProgressionManager.Instance.themeIndex : 1;
            return GetMissionsForTheme(t);
        }
    }

    public static event Action OnMissionsChanged;

    private static string DayPrefix => $"HB_DM_{DateTime.Now:yyyyMMdd}_";

    private static string ProgKey(int index) => DayPrefix + Missions[index].id + "_prog";
    private static string ClaimKey(int index) => DayPrefix + Missions[index].id + "_claimed";

    public static int GetProgress(int index)
    {
        var list = Missions;
        if (index < 0 || index >= list.Length) return 0;
        return Mathf.Clamp(PlayerPrefs.GetInt(ProgKey(index), 0), 0, list[index].target);
    }

    public static bool IsClaimed(int index)
    {
        var list = Missions;
        if (index < 0 || index >= list.Length) return false;
        return PlayerPrefs.GetInt(ClaimKey(index), 0) == 1;
    }

    public static bool CanClaim(int index)
    {
        var list = Missions;
        if (index < 0 || index >= list.Length) return false;
        return !IsClaimed(index) && GetProgress(index) >= list[index].target;
    }

    public static bool HasAnyClaimable()
    {
        var list = Missions;
        for (int i = 0; i < list.Length; i++)
        {
            if (CanClaim(i)) return true;
        }
        return false;
    }

    public static void NotifyFoodDelivered(FoodType foodType, int amount = 1)
    {
        if (amount <= 0) return;

        int missionIdx = (foodType == FoodType.Coffee || foodType == FoodType.Mocktail || foodType == FoodType.Cola || foodType == FoodType.IceCream)
            ? 1 : 0;

        AddProgress(missionIdx, amount);
    }

    public static void NotifyCashEarned(int amount)
    {
        if (amount <= 0) return;
        AddProgress(2, amount);
    }

    private static void AddProgress(int index, int delta)
    {
        var list = Missions;
        if (index < 0 || index >= list.Length || IsClaimed(index)) return;

        int cur = GetProgress(index);
        if (cur >= list[index].target) return;

        int next = Mathf.Min(list[index].target, cur + delta);
        PlayerPrefs.SetInt(ProgKey(index), next);
        OnMissionsChanged?.Invoke();
    }

    public static bool TryClaim(int index)
    {
        if (!CanClaim(index)) return false;

        PlayerPrefs.SetInt(ClaimKey(index), 1);
        PlayerPrefs.Save();

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(Missions[index].rewardCash);
        }

        OnMissionsChanged?.Invoke();
        return true;
    }

    public static void ResetAllMissions()
    {
        MissionDef[][] allSets = new[] { Theme1Missions, Theme2Missions, Theme3Missions };
        foreach (var set in allSets)
        {
            foreach (var m in set)
            {
                PlayerPrefs.DeleteKey(DayPrefix + m.id + "_prog");
                PlayerPrefs.DeleteKey(DayPrefix + m.id + "_claimed");
            }
        }
        PlayerPrefs.Save();
        OnMissionsChanged?.Invoke();
    }
}
