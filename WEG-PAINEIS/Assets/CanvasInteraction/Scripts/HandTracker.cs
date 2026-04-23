using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class HandTracker : MonoBehaviour
{
    private OVRCameraRig oVRCameraRig;
    private OVRInputModule inputModule;
    private OVRGazePointer OVRGazePointer;

    public static OVRInput.Controller ActiveController { get; private set; } = OVRInput.Controller.RTouch;
    public static event Action<OVRInput.Controller, Transform> OnActiveControllerChange;

    private void Start()
    {
        oVRCameraRig = FindAnyObjectByType<OVRCameraRig>();
        inputModule = FindAnyObjectByType<OVRInputModule>();
        OVRGazePointer = FindAnyObjectByType<OVRGazePointer>();

        ActiveController = OVRInput.Controller.RTouch;
        OnActiveControllerChange?.Invoke(ActiveController, GetActiveHandTransform());

        inputModule.rayTransform = GetActiveHandTransform();
        OVRGazePointer.rayTransform = GetActiveHandTransform();
    }

    void Update()
    {
        var otherHand = ActiveController == OVRInput.Controller.RTouch ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        if (OVRInput.GetDown(OVRInput.Button.Any, otherHand))
        {
            ActiveController = otherHand;
            var t = GetActiveHandTransform();

            OnActiveControllerChange?.Invoke(ActiveController, t);

            inputModule.rayTransform = t;
            OVRGazePointer.rayTransform = t;
        }
    }

    private Transform GetActiveHandTransform()
    {
        return ActiveController switch
        {
            OVRInput.Controller.RTouch => oVRCameraRig.rightControllerAnchor,
            OVRInput.Controller.LTouch => oVRCameraRig.leftControllerAnchor,
            _ => null,
        };
    }
}