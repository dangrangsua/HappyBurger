using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class UIDebugger : MonoBehaviour
{
    void Update()
    {
        // Mỗi khi bạn click chuột trái
        if (Input.GetMouseButtonDown(0))
        {
            PointerEventData pointerData = new PointerEventData(EventSystem.current);
            pointerData.position = Input.mousePosition;

            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            if (results.Count > 0)
            {
                // In ra tên của cái ĐẦU TIÊN mà chuột chạm trúng
                Debug.Log("<color=cyan>Chuột của bạn vừa bấm trúng: </color>" + results[0].gameObject.name, results[0].gameObject);
            }
            else
            {
                Debug.Log("<color=red>Chuột bấm vào khoảng không, không trúng UI nào cả!</color>");
            }
        }
    }
}