using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Imlec ustune gelince ses ve hafif buyume. Yalniz hareket surerken calisir.</summary>
public class UstuneGel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action gir, cik;
    public bool buyu = true;
    float hedef = 1;

    Selectable s;

    void Awake()
    {
        enabled = false;
        s = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (s && !s.interactable) { gir?.Invoke(); return; }
        Ses.Cal2("uzer", .22f);
        gir?.Invoke();
        if (buyu) { hedef = 1.025f; enabled = true; }
    }

    public void OnPointerExit(PointerEventData e)
    {
        cik?.Invoke();
        if (buyu) { hedef = 1; enabled = true; }
    }

    void Update()
    {
        float o = Mathf.Lerp(transform.localScale.x, hedef, Time.unscaledDeltaTime * 18);
        if (Mathf.Abs(o - hedef) < .0008f) { o = hedef; enabled = false; }
        transform.localScale = new Vector3(o, o, 1);
    }

    void OnDisable()
    {
        if (gameObject.activeInHierarchy) return;
        hedef = 1;
        transform.localScale = Vector3.one;
    }
}
