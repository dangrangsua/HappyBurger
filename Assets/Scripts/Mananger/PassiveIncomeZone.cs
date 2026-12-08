using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gắn lên khu Nhà vệ sinh (WC - Lv8) để tự động sinh tiền xu định kỳ (Passive Income).
/// </summary>
public class PassiveIncomeZone : MonoBehaviour
{
    [Header("Cài đặt Thu nhập thụ động")]
    public GameObject moneyPrefab;
    public Transform moneyDropPoint;
    public float generateInterval = 3.5f;
    public int maxMoneyCount = 12;
    public int moneyValuePerStack = 20;

    [Header("Lưới xếp tiền")]
    public float moneySpacing = 0.4f;
    public float moneyHeight = 0.2f;
    public int gridX = 2;
    public int gridZ = 2;

    private readonly List<GameObject> activeMoneyList = new List<GameObject>();
    private float timer;

    private void Update()
    {
        if (moneyPrefab == null) return;

        activeMoneyList.RemoveAll(m => m == null);
        if (activeMoneyList.Count >= maxMoneyCount) return;

        timer += Time.deltaTime;
        if (timer >= generateInterval)
        {
            timer = 0f;
            SpawnOneMoney();
        }
    }

    private void SpawnOneMoney()
    {
        Vector3 startPos = moneyDropPoint != null ? moneyDropPoint.position : transform.position;
        int safeX = Mathf.Max(1, gridX);
        int safeZ = Mathf.Max(1, gridZ);
        int perLayer = safeX * safeZ;

        int idx = activeMoneyList.Count;
        int layer = idx / perLayer;
        int posInLayer = idx % perLayer;

        int xPos = posInLayer % safeX;
        int zPos = posInLayer / safeX;

        Vector3 targetPos = startPos + new Vector3(
            xPos * moneySpacing,
            layer * moneyHeight,
            zPos * moneySpacing
        );

        GameObject moneyObj = Instantiate(moneyPrefab, targetPos, moneyPrefab.transform.rotation);
        if (moneyValuePerStack > 0)
        {
            MoneyItem item = moneyObj.GetComponent<MoneyItem>();
            if (item != null) item.moneyValue = moneyValuePerStack;
        }

        activeMoneyList.Add(moneyObj);
    }
}
