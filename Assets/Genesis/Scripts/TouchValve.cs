using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
namespace Genesis {
 public sealed class TouchValve : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IDragHandler, IEndDragHandler {
    public Action<Vector2,bool> drag;
    Vector3 baseScale = Vector3.one;
    bool cached;
    float target = 1f;
    bool releasing;
    void CacheScale(){
        if(cached) return;
        baseScale = transform.localScale.sqrMagnitude > 0.0001f ? transform.localScale : Vector3.one;
        cached = true;
    }
    public void OnPointerDown(PointerEventData e){ CacheScale(); releasing = false; target = 0.92f; enabled = true; }
    public void OnPointerUp(PointerEventData e){ CacheScale(); releasing = true; target = 1.035f; enabled = true; }
    public void OnPointerExit(PointerEventData e){ CacheScale(); releasing = false; target = 1f; enabled = true; }
    public void OnDrag(PointerEventData e){ drag?.Invoke(e.position,false); }
    public void OnEndDrag(PointerEventData e){ drag?.Invoke(e.position,true); }
    void Update(){
        CacheScale();
        float speed = releasing ? 3.2f : 4.2f;
        Vector3 dest = baseScale * target;
        transform.localScale = Vector3.MoveTowards(transform.localScale, dest, Time.unscaledDeltaTime * speed);
        if((transform.localScale - dest).sqrMagnitude < 0.00001f){
            transform.localScale = dest;
            if(releasing && target > 1f){ releasing = false; target = 1f; }
            else { releasing = false; enabled = false; }
        }
    }
 }
}
