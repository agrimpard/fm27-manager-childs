// Plugin BepInEx : écran « Mes enfants » (F9) et vidéos de lancement accélérées.
using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace Fm27ManagerChildren;

[BepInPlugin("fm27.managerchildren", "FM27 Manager Children", "0.2.0")]
public sealed class Plugin : BasePlugin
{
    internal static ManualLogSource Logger;

    public override void Load()
    {
        Logger = Log;
        IntroSkipper.Enabled = Config.Bind("Confort", "PasserLesIntros", true, "Passer les vidéos au lancement").Value;
        AddComponent<Window>();
        Log.LogInfo("Plugin chargé. F9 : mes enfants.");
    }
}

public sealed class Window : MonoBehaviour
{
    bool _failed;

    public Window(IntPtr pointer) : base(pointer) { }

    void Update()
    {
        IntroSkipper.Tick();
        Screen.Tick();
    }

    void OnGUI()
    {
        if (_failed) return;
        try
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F9) Screen.Toggle();
        }
        catch (Exception ex)
        {
            _failed = true;   // une seule trace, pas une par image
            Plugin.Logger.LogError($"Affichage impossible : {ex}");
        }
    }
}
