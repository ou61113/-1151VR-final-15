using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using System.Collections.Generic;

public class XRDebug : MonoBehaviour
{
    void OnGUI()
    {
        GUI.skin.label.fontSize = 30;

        var manager = XRGeneralSettings.Instance?.Manager;
        var loader = manager?.activeLoader;

        string info = "XR Debug\n";

        info += "XR Enabled: " + XRSettings.enabled + "\n";

        info += "Initialized: " +
            (manager != null && manager.isInitializationComplete)
            + "\n";

        info += "Loader: " +
            (loader != null ? loader.name : "None")
            + "\n";

        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);

        info += "Display Count: " + displays.Count + "\n";

        foreach (var display in displays)
        {
            info += "Display Running: " +
                display.running + "\n";
        }

        info += "Stereo Enabled: " +
            (Camera.main != null && Camera.main.stereoEnabled)
            + "\n";

        info += "Graphics API: " +
            SystemInfo.graphicsDeviceType;

        GUI.Label(
            new Rect(30, 30, Screen.width - 60, 500),
            info
        );
    }
}