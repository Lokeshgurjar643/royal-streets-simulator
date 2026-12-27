#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BharatDrive.Editor
{
    /// <summary>
    /// Applies Unity WebGL release settings (Gzip, stripping, 1280x720 responsive canvas)
    /// and patches Builds/WebGL with SEO metadata, robots.txt, sitemap.xml,
    /// mobile touch CSS (100dvh, touch-action: none), and one-tap Fullscreen + Landscape Auto-Rotate.
    /// </summary>
    public static class WebOptimizer
    {
        [MenuItem("Royal Streets Simulator/Apply WebGL Release Settings")]
        public static void ApplyWebSettings()
        {
            PlayerSettings.companyName = "Royal Streets Studio";
            PlayerSettings.productName = "Royal Streets Simulator";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;

            Application.targetFrameRate = -1;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            QualitySettings.shadowDistance = 58f;

            AssetDatabase.SaveAssets();
            Debug.Log("[WebOptimizer] Applied Royal Streets Simulator WebGL release settings.");
        }

        [MenuItem("Royal Streets Simulator/Build WebGL Player")]
        public static void BuildWebGL()
        {
            if (!File.Exists("Assets/Scenes/JaipurMain.unity") || !File.Exists("Assets/Settings/VehicleAssetRegistry.asset"))
                BharatDriveSceneSetup.SetupMainScene();
            ApplyWebSettings();

            string outDir = "Builds/WebGL";
            Directory.CreateDirectory(outDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/JaipurMain.unity" },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[WebOptimizer] WebGL Build result: {report.summary.result}, size: {report.summary.totalSize / (1024 * 1024)} MB, errors: {report.summary.totalErrors}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }
            PatchWebGLForMobile(outDir);
        }

        public static void PatchWebGLForMobile(string outDir)
        {
            const string siteUrl = "https://royal-streets-simulator.vercel.app/";

            string cssPath = Path.Combine(outDir, "TemplateData", "style.css");
            Directory.CreateDirectory(Path.GetDirectoryName(cssPath));
            File.WriteAllText(cssPath, @"html, body {
  width: 100%; height: 100%; margin: 0; padding: 0; overflow: hidden;
  background: #0d0f14; color: #f4f6f9; font-family: system-ui, -apple-system, Segoe UI, Roboto, sans-serif;
  touch-action: none; user-select: none; -webkit-user-select: none; -webkit-touch-callout: none; overscroll-behavior: none;
}
#unity-container {
  position: fixed; inset: 0; width: 100%; height: 100dvh; height: 100%;
  display: flex; align-items: center; justify-content: center; background: #0d0f14;
}
#unity-fullscreen-container, #unity-canvas {
  width: 100%; height: 100%; display: block;
  touch-action: none; user-select: none; -webkit-user-select: none;
}
#unity-loading-container {
  position: absolute; inset: 0; display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px;
  background: radial-gradient(circle at 50% 35%, #1d222c, #0b0d12); z-index: 20;
}
#rs-load-title { margin: 0; font-size: clamp(20px, 4vw, 34px); font-weight: 800; letter-spacing: 1px; color: #f6bc2a; text-transform: uppercase; text-align: center; padding: 0 16px; }
#rs-load-sub { margin: 0; font-size: 13px; color: #cbd5e1; text-align: center; }
#rs-seo-summary { max-width: 520px; margin: 6px 20px 0; font-size: 12px; line-height: 1.5; color: #94a3b8; text-align: center; }
#rs-noscript { position: fixed; inset: 0; z-index: 50; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 24px; text-align: center; background: #0d0f14; color: #f4f6f9; }
#rs-noscript h2 { color: #f6bc2a; margin: 0 0 10px; }
#rs-noscript p { max-width: 520px; color: #cbd5e1; line-height: 1.5; }
#unity-progress-bar-empty { width: min(280px, 72vw); height: 10px; border-radius: 999px; background: rgba(255,255,255,0.14); overflow: hidden; }
#unity-progress-bar-full { width: 0%; height: 100%; background: linear-gradient(90deg, #f59e0b, #fbbf24); transition: width 0.15s ease; }
#rs-launch-overlay {
  position: fixed; inset: 0; z-index: 30; display: none; align-items: center; justify-content: center;
  background: rgba(8, 10, 14, 0.72); backdrop-filter: blur(6px);
}
#rs-launch-card {
  width: min(360px, 88vw); padding: 20px 22px; border-radius: 16px; text-align: center;
  background: rgba(18, 20, 25, 0.94); border: 1px solid rgba(245, 158, 11, 0.45);
  box-shadow: 0 18px 45px rgba(0, 0, 0, 0.55);
}
#rs-launch-card h2 { margin: 0 0 8px; font-size: 20px; color: #fbbf24; }
#rs-launch-card p { margin: 0 0 16px; font-size: 13px; color: #d1d5db; line-height: 1.45; }
#rs-play-btn {
  width: 100%; padding: 12px 16px; border: 0; border-radius: 10px; cursor: pointer;
  background: linear-gradient(135deg, #f59e0b, #d97706); color: #111827;
  font-size: 15px; font-weight: 800; letter-spacing: 0.3px;
}
#rs-skip-btn {
  margin-top: 10px; background: transparent; border: 0; color: #9ca3af;
  font-size: 12px; cursor: pointer; text-decoration: underline;
}
#rs-fs-pill {
  position: fixed; top: 8px; left: 50%; transform: translateX(-50%); z-index: 15;
  padding: 5px 12px; border-radius: 999px; border: 1px solid rgba(255,255,255,0.22);
  background: rgba(14, 16, 20, 0.78); color: #f8fafc; font-size: 11px; font-weight: 700;
  cursor: pointer; backdrop-filter: blur(4px);
}
#unity-warning { position: fixed; top: 10px; left: 50%; transform: translateX(-50%); z-index: 40; display: none; padding: 8px 14px; border-radius: 8px; font-size: 13px; }
.sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0,0,0,0); white-space: nowrap; }
");

            string htmlPath = Path.Combine(outDir, "index.html");
            string html = @"<!DOCTYPE html>
<html lang=""en"">
  <head>
    <meta charset=""utf-8"">
    <meta http-equiv=""Content-Type"" content=""text/html; charset=utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover"">
    <title>Royal Streets Simulator — Free 3D Open World Jaipur Driving Game Online</title>
    <meta name=""description"" content=""Play Royal Streets Simulator online for free. Explore a 3D open-world Jaipur driving simulator right in your browser with WebGL."">
    <meta name=""keywords"" content=""Royal Streets Simulator, Jaipur driving game, 3D open world game, browser driving simulator, free WebGL car game"">
    <meta name=""author"" content=""Royal Streets Studio"">
    <meta name=""robots"" content=""index, follow"">
    <meta name=""theme-color"" content=""#0d0f14"">
    <link rel=""canonical"" href=""" + siteUrl + @""">
    <meta property=""og:type"" content=""website"">
    <meta property=""og:site_name"" content=""Royal Streets Simulator"">
    <meta property=""og:title"" content=""Royal Streets Simulator — Free 3D Open World Jaipur Driving Game Online"">
    <meta property=""og:description"" content=""Play Royal Streets Simulator online for free. Explore a 3D open-world Jaipur driving simulator right in your browser with WebGL."">
    <meta property=""og:url"" content=""" + siteUrl + @""">
    <meta name=""twitter:card"" content=""summary_large_image"">
    <meta name=""twitter:title"" content=""Royal Streets Simulator — Free 3D Open World Jaipur Driving Game Online"">
    <meta name=""twitter:description"" content=""Play Royal Streets Simulator online for free. Explore a 3D open-world Jaipur driving simulator right in your browser with WebGL."">
    <link rel=""shortcut icon"" href=""TemplateData/favicon.ico"">
    <link rel=""stylesheet"" href=""TemplateData/style.css"">
    <script async src=""https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js?client=ca-pub-8786808092869935""
     crossorigin=""anonymous""></script>
    <script type=""application/ld+json"">
    {
      ""@context"": ""https://schema.org"",
      ""@type"": ""VideoGame"",
      ""name"": ""Royal Streets Simulator"",
      ""url"": """ + siteUrl + @""",
      ""genre"": [""Driving Simulator"", ""Open World"", ""Racing""],
      ""gamePlatform"": [""Web Browser"", ""Mobile Web"", ""Desktop Web""],
      ""applicationCategory"": ""Game"",
      ""operatingSystem"": ""Android, iOS, Windows, macOS, Linux"",
      ""playMode"": ""SinglePlayer"",
      ""description"": ""3D open-world Jaipur driving simulator featuring 16 Indian vehicles, Pink City heritage landmarks, AI traffic, and multi-touch phone controls.""
    }
    </script>
  </head>
  <body>
    <main id=""unity-container"">
      <div id=""unity-fullscreen-container"">
        <canvas id=""unity-canvas"" width=""1280"" height=""720"" tabindex=""-1""></canvas>
        <section id=""unity-loading-container"" aria-label=""About Royal Streets Simulator"">
          <h1 id=""rs-load-title"">Royal Streets Simulator</h1>
          <p id=""rs-load-sub"">Loading Jaipur Open World...</p>
          <div id=""unity-progress-bar-empty"">
            <div id=""unity-progress-bar-full""></div>
          </div>
          <p id=""rs-seo-summary"">Explore a free 3D open-world Jaipur driving simulator right in your browser with WebGL. Drive Indian vehicles including the Thar 4x4 SUV, auto-rickshaws, sedans, and city buses past Pink City, Albert Hall Museum, Hawa Mahal, and the Aravalli hills with keyboard or mobile touch controls.</p>
        </section>
      </div>
      <button id=""rs-fs-pill"" type=""button"" title=""Fullscreen & Auto-Rotate Landscape"">&#x26F6; Fullscreen &amp; Rotate</button>
      <div id=""rs-launch-overlay"">
        <div id=""rs-launch-card"">
          <h2>Royal Streets Simulator</h2>
          <p>Tap below to enter Fullscreen and auto-rotate to Landscape for easy mobile driving controls.</p>
          <button id=""rs-play-btn"" type=""button"">Play Fullscreen &amp; Rotate</button>
          <button id=""rs-skip-btn"" type=""button"">Continue in window</button>
        </div>
      </div>
      <div id=""unity-warning""></div>
      <noscript>
        <section id=""rs-noscript"">
          <h2>Royal Streets Simulator — Free 3D Open World Jaipur Driving Game Online</h2>
          <p>Play Royal Streets Simulator online for free in your browser. Explore a 3D open-world Jaipur driving simulator featuring Pink City, Albert Hall, Hawa Mahal, Thar 4x4 SUV, auto-rickshaws, and Indian traffic. Enable JavaScript and WebGL to launch the game.</p>
        </section>
      </noscript>
    </main>
    <script>
      (function () {
        var container = document.querySelector('#unity-container');
        var canvas = document.querySelector('#unity-canvas');
        var loadingContainer = document.querySelector('#unity-loading-container');
        var progressBarFull = document.querySelector('#unity-progress-bar-full');
        var launchOverlay = document.querySelector('#rs-launch-overlay');
        var playBtn = document.querySelector('#rs-play-btn');
        var skipBtn = document.querySelector('#rs-skip-btn');
        var fsPill = document.querySelector('#rs-fs-pill');
        var unityInst = null;

        function syncViewportSize() {
          var vv = window.visualViewport;
          var w = vv ? Math.round(vv.width) : window.innerWidth;
          var h = vv ? Math.round(vv.height) : window.innerHeight;
          container.style.width = w + 'px';
          container.style.height = h + 'px';
        }
        syncViewportSize();
        window.addEventListener('resize', syncViewportSize);
        if (window.visualViewport) window.visualViewport.addEventListener('resize', syncViewportSize);

        async function enterFullscreenAndRotate() {
          try {
            var root = document.documentElement;
            if (!document.fullscreenElement) {
              if (root.requestFullscreen) await root.requestFullscreen();
              else if (root.webkitRequestFullscreen) root.webkitRequestFullscreen();
              else if (unityInst) unityInst.SetFullscreen(1);
            }
          } catch (e) {
            try { if (unityInst) unityInst.SetFullscreen(1); } catch (_) {}
          }
          try {
            if (screen.orientation && screen.orientation.lock) {
              await screen.orientation.lock('landscape');
            }
          } catch (_) {}
          if (launchOverlay) launchOverlay.style.display = 'none';
          syncViewportSize();
        }

        if (playBtn) playBtn.addEventListener('click', enterFullscreenAndRotate);
        if (fsPill) fsPill.addEventListener('click', enterFullscreenAndRotate);
        if (skipBtn) skipBtn.addEventListener('click', function () {
          launchOverlay.style.display = 'none';
        });

        function unityShowBanner(msg, type) {
          var warningBanner = document.querySelector('#unity-warning');
          var div = document.createElement('div');
          div.innerHTML = msg;
          warningBanner.appendChild(div);
          warningBanner.style.display = 'block';
          if (type === 'error') div.style.background = '#b91c1c';
          else {
            div.style.background = '#92400e';
            setTimeout(function () {
              if (div.parentNode) div.parentNode.removeChild(div);
              warningBanner.style.display = warningBanner.children.length ? 'block' : 'none';
            }, 5000);
          }
        }

        var config = {
          arguments: [],
          dataUrl: 'Build/WebGL.data.unityweb',
          frameworkUrl: 'Build/WebGL.framework.js.unityweb',
          codeUrl: 'Build/WebGL.wasm.unityweb',
          streamingAssetsUrl: 'StreamingAssets',
          companyName: 'Royal Streets Studio',
          productName: 'Royal Streets Simulator',
          productVersion: '1.0.0',
          devicePixelRatio: Math.min(window.devicePixelRatio || 1, 1.5),
          showBanner: unityShowBanner
        };

        var script = document.createElement('script');
        script.src = 'Build/WebGL.loader.js';
        script.onload = function () {
          createUnityInstance(canvas, config, function (progress) {
            loadingContainer.style.display = 'flex';
            progressBarFull.style.width = (100 * progress) + '%';
          }).then(function (instance) {
            unityInst = instance;
            loadingContainer.style.display = 'none';
            var isTouch = ('ontouchstart' in window) || (navigator.maxTouchPoints > 0) || /Android|iPhone|iPad|iPod|Mobile/i.test(navigator.userAgent);
            if (isTouch && !document.fullscreenElement) {
              launchOverlay.style.display = 'flex';
            }
          }).catch(function (message) {
            unityShowBanner(String(message), 'error');
          });
        };
        document.body.appendChild(script);
      })();
    </script>
  </body>
</html>
";
            File.WriteAllText(htmlPath, html);

            File.WriteAllText(Path.Combine(outDir, "robots.txt"),
                "User-agent: *\nAllow: /\nSitemap: " + siteUrl + "sitemap.xml\n");

            File.WriteAllText(Path.Combine(outDir, "google304d805736b348f8.html"),
                "google-site-verification: google304d805736b348f8.html");

            File.WriteAllText(Path.Combine(outDir, "sitemap.xml"),
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n" +
                "  <url>\n" +
                "    <loc>" + siteUrl + "</loc>\n" +
                "    <changefreq>weekly</changefreq>\n" +
                "    <priority>1.0</priority>\n" +
                "  </url>\n" +
                "</urlset>\n");

            Debug.Log("[WebOptimizer] Applied Royal Streets Simulator SEO, robots.txt, sitemap.xml, 100dvh mobile CSS, and Fullscreen+Auto-Rotate launcher.");
        }
    }
}
#endif
