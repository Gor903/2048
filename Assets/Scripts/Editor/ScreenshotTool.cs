using System.Collections.Generic;
using System.IO;
using Tilevault.Core;
using Tilevault.Game;
using Tilevault.Game.Screens;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tilevault.Editor
{
    // Renders the real UI with real seeded moves; no frame ticks in the editor, so every step forces layout.
    public static class ScreenshotTool
    {
        const int Width = 1080;
        const int Height = 1920;
        static string OutputDirectory => Path.Combine(ReleaseSettings.StoreArtDirectory, "screenshots");

        [MenuItem("Tilevault/Art/Capture Screenshots")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputDirectory);

            var shots = new List<string>();

            shots.Add(Capture("01-game-4x4", app =>
            {
                GameScreen screen = Screen(app);
                app.Stack.Replace(screen);
                app.Save.SubmitScore(4, GameMode.Classic, 4120);
                screen.CaptureStart(4, GameMode.Classic, 20481);
                PlayPattern(screen, 90);
            }));

            shots.Add(Capture("02-game-bigger-tiles", app =>
            {
                GameScreen screen = Screen(app);
                app.Stack.Replace(screen);
                app.Save.SubmitScore(4, GameMode.Classic, 21880);
                screen.CaptureStart(4, GameMode.Classic, 77003);
                PlayPattern(screen, 260);
            }));

            shots.Add(Capture("03-stones-mode", app =>
            {
                GameScreen screen = Screen(app);
                app.Stack.Replace(screen);
                app.Save.SubmitScore(5, GameMode.Stones, 9640);
                screen.CaptureStart(5, GameMode.Stones, 31337);
                // Fewer moves than the stone lifetime, or every stone has crumbled before the shot.
                PlayPattern(screen, 9);
            }));

            shots.Add(Capture("04-dark-theme", app =>
            {
                app.Themes.Unlock(Theme.Dark);
                app.Themes.Select(Theme.Dark);
                GameScreen screen = Screen(app);
                app.Stack.Replace(screen);
                app.Save.SubmitScore(4, GameMode.Classic, 15300);
                screen.CaptureStart(4, GameMode.Classic, 909);
                PlayPattern(screen, 150);
            }));

            shots.Add(Capture("05-home", app =>
            {
                app.Save.SubmitScore(4, GameMode.Classic, 18640);
                app.GoHome();
            }));

            shots.Add(Capture("06-game-over", app =>
            {
                GameScreen screen = Screen(app);
                app.Stack.Replace(screen);
                app.Save.SubmitScore(4, GameMode.Classic, 12480);
                screen.CaptureStart(4, GameMode.Classic, 5150);
                PlayPattern(screen, 200);
                screen.CaptureShowGameOver(12480);
            }));

            AssetDatabase.Refresh();
            Debug.Log($"[Tilevault] Captured {shots.Count} screenshots into {OutputDirectory}");
        }

        static GameScreen Screen(App app) => app.GetComponentInChildren<GameScreen>(true);

        // Deterministic, so re-running produces the same frames and a small diff.
        static void PlayPattern(GameScreen screen, int moves)
        {
            Direction[] cycle = { Direction.Left, Direction.Down, Direction.Right, Direction.Down };
            for (int i = 0; i < moves; i++)
            {
                if (screen.Game != null && screen.Game.IsGameOver) break;
                screen.CapturePlay(cycle[i % cycle.Length]);
            }
        }

        static string Capture(string name, System.Action<App> arrange)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            GameObject appGo = null;
            GameObject camGo = null;

            try
            {
                appGo = new GameObject("CaptureApp");
                var app = appGo.AddComponent<App>();
                app.EditorBootstrap();

                camGo = new GameObject("CaptureCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = app.Theme.Background;
                cam.targetTexture = rt;
                cam.cullingMask = ~0;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;

                // Overlay canvases cannot be captured; a camera canvas renders into a texture.
                Canvas canvas = app.Canvas;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;

                // The safe area belongs to the editor window, not the captured frame.
                var fitter = app.SafeRoot.GetComponent<SafeAreaFitter>();
                if (fitter != null) Object.DestroyImmediate(fitter);
                UIFactory.Fill(app.SafeRoot);

                // Fix the canvas to the capture resolution rather than the editor's.
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
                var canvasRect = (RectTransform)canvas.transform;
                canvasRect.sizeDelta = new Vector2(Width, Height);

                // Captures share a save file, so a theme chosen for one shot would repaint every later one.
                app.Save.ResetAll();
                app.Themes.Select(Theme.Classic);
                app.ApplyTheme();

                Settle(app);
                arrange(app);
                Settle(app);

                GameScreen screen = Screen(app);
                if (screen != null && screen.Visible) screen.CaptureRelayout();
                Settle(app);

                cam.backgroundColor = app.Theme.Background;
                cam.Render();

                string path = Path.Combine(OutputDirectory, name + ".png");
                WriteTexture(rt, path);
                return path;
            }
            finally
            {
                if (camGo != null) Object.DestroyImmediate(camGo);
                if (appGo != null) Object.DestroyImmediate(appGo);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        static void Settle(App app)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)app.Canvas.transform);
            LayoutRebuilder.ForceRebuildLayoutImmediate(app.SafeRoot);
            Canvas.ForceUpdateCanvases();
        }

        static void WriteTexture(RenderTexture rt, string path)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();

            RenderTexture.active = previous;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        public static void CI()
        {
            CaptureAll();
            EditorApplication.Exit(0);
        }
    }
}
