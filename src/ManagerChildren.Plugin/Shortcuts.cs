// Pendant la saisie, les raccourcis clavier du jeu (espace = continuer, etc.) sont suspendus.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fm27ManagerChildren;

static class Shortcuts
{
    static readonly List<InputAction> _paused = new();
    static float _next;
    static bool _logged;

    // Rappelé régulièrement : le jeu peut réactiver des actions pendant que l'écran est ouvert.
    public static void Suspend()
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + 0.3f;
        var enabled = new Il2CppSystem.Collections.Generic.List<InputAction>();
        InputSystem.ListEnabledActions(enabled);
        for (int i = 0; i < enabled.Count; i++)
        {
            var action = enabled[i];
            // La description d'une action liste les touches qui la déclenchent.
            if (action.ToString().IndexOf("Keyboard", StringComparison.OrdinalIgnoreCase) < 0) continue;
            action.Disable();
            _paused.Add(action);
        }
        if (!_logged) { _logged = true; Plugin.Logger.LogInfo($"Raccourcis clavier suspendus : {_paused.Count} sur {enabled.Count} actions."); }
    }

    public static void Restore()
    {
        if (_paused.Count == 0) return;
        foreach (var action in _paused) action.Enable();
        _paused.Clear();
        _next = 0;
        _logged = false;
    }
}
