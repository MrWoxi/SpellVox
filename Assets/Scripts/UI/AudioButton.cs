using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class AudioButton : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    [SerializeField] private AudioSource MyFx;
    [SerializeField] private AudioClip HoverFx;
    [SerializeField] private AudioClip ClickFx;

    private Selectable selectable;
    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable.IsInteractable())
        {
            HoverSound();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable.IsInteractable())
        {
            ClickSound();
        }
    }

    public void HoverSound()
    {
        if(HoverFx != null)
            MyFx.PlayOneShot(HoverFx);
    }

    public void ClickSound()
    {
        if (ClickFx != null)
            MyFx.PlayOneShot(ClickFx);
    }

}
