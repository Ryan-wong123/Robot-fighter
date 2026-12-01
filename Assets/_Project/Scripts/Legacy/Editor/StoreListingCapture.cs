using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WobbleBrawl.EditorTools
{
    internal static class StoreListingCapture
    {
        private const string Menu = "Wobble Brawl/Store Listing/Capture Gameplay Frame _F8";

        [MenuItem(Menu, true)]
        private static bool CanCapture() => EditorApplication.isPlaying && !EditorApplication.isPaused;

        [MenuItem(Menu)]
        private static void Capture()
        {
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/StoreListing"));
            Directory.CreateDirectory(directory);
            string scene = SceneManager.GetActiveScene().name;
            string stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff", CultureInfo.InvariantCulture);
            string path = Path.Combine(directory, $"{scene}-{stamp}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"Store listing screenshot requested at {path}");
        }
    }
}
