using UnityEngine;

public class WandEffect : MonoBehaviour
{
    public Camera mainCamera;
    public Transform muzzle;

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (muzzle == null)
        {
            muzzle = transform;
        }
    }
    public virtual void OnLeftClickStarted()
    {
        Debug.Log("Нажали ЛКМ");
    }

    public virtual void OnLeftClickCanceled()
    {
        Debug.Log("Отпустили ЛКМ");
    }

    public virtual void OnRightClickStarted()
    {
        Debug.Log("Нажали ПКМ");
    }

    public virtual void OnRightClickCanceled()
    {
        Debug.Log("Отпустили ПКМ");
    }


}
