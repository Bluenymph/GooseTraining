using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

public class FixPlayerStartPosition : MonoBehaviour
{
    private IEnumerator Start()
    {
        // Espera 1 frame a que XR Origin / Simulador terminen de inicializarse
        yield return null;

        var xrOrigin = GetComponentInChildren<XROrigin>();
        if (xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null)
        {
            xrOrigin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
        }
    }
}
