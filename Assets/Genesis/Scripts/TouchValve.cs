using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
namespace Genesis {
 public sealed class TouchValve : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler {
    public Action<Vector2,bool> drag;
    float target=1;
    public void OnPointerDown(PointerEventData e){target=.92f;enabled=true;}
    public void OnPointerUp(PointerEventData e){target=1;enabled=true;}
    public void OnDrag(PointerEventData e){drag?.Invoke(e.position,false);}
    public void OnEndDrag(PointerEventData e){drag?.Invoke(e.position,true);}
    void Update(){transform.localScale=Vector3.MoveTowards(transform.localScale,Vector3.one*target,Time.unscaledDeltaTime*1.8f);if(transform.localScale.x==target)enabled=false;}
 }
}
