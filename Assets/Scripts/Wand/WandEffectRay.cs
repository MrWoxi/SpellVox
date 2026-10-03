using System.Collections.Generic;
using UnityEngine;

public class WandEffectRay : WandEffect
{
    bool IsPressedLeft = false;
    bool IsPressedRight= false;
    Ray ray;
    public override void OnLeftClickStarted() => IsPressedLeft =  true;
    public override void OnLeftClickCanceled() => IsPressedLeft = false;
    

    public override void OnRightClickStarted() => IsPressedRight = true;
    public override void OnRightClickCanceled() => IsPressedRight = false;

    ChunkManager MainChunkManager;

    private void Awake()
    {
        GameObject rootObject = GameObject.Find("/ChunkManagerObject");
        MainChunkManager = rootObject.GetComponent<ChunkManager>();
    }
    public void EffectLeft()
    {
        ray = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        Vector3 Start = ray.origin;
        Vector3 End  = Start + ray.direction * 1000;
        MainChunkManager.RayDestroyBlocks(Start, End, 32);
    }

    public void EffectRight() { }
    private void FixedUpdate()
    {


        if (IsPressedLeft) 
        {
            EffectLeft();
        }

        if (IsPressedRight)
        {
            EffectRight();
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(200, 0, 200);
        Gizmos.DrawRay(ray.origin, ray.direction * 100f);
    }
}
