// Accélère les vidéos de lancement : le jeu enchaîne alors lui-même,
// avertissement de photosensibilité compris.
using System;
using UnityEngine;

namespace Fm27ManagerChildren;

static class IntroSkipper
{
    public static bool Enabled;
    static bool _seen, _failed;

    public static void Tick()
    {
        if (!Enabled || _failed) return;
        try
        {
            var controller = SplashScreenController.s_instance;
            if (controller == null) return;
            var player = controller.m_activeVideoPlayer;
            if (player == null || !player.isPlaying) return;
            if (!_seen) { _seen = true; Plugin.Logger.LogInfo($"Vidéo d'intro détectée ({player.length:0.0} s), avance rapide."); }
            // Accélérer seulement : sauter à la fin laissait le jeu sur un écran noir.
            player.playbackSpeed = 10f;   // maximum accepté par Unity
        }
        catch (Exception ex)
        {
            _failed = true;
            Plugin.Logger.LogError($"Intro non passée : {ex}");
        }
    }
}
