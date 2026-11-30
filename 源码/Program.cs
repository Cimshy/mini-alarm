using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MiniAlarm
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool probe = args.Length > 0 && string.Equals(args[0], "--probe", StringComparison.OrdinalIgnoreCase);
            bool shot = args.Length > 0 && string.Equals(args[0], "--shot", StringComparison.OrdinalIgnoreCase);
            Application.Run(new MainForm(probe, shot));
        }
    }

    internal class MainForm : Form
    {
        private readonly WebView2 view = new WebView2();
        private readonly bool probe;
        private readonly bool shot;
        private readonly string appDir;
        private readonly string dataDir;
        private readonly string pageFile = "极简闹钟.html";

        public MainForm(bool probe, bool shot)
        {
            this.probe = probe;
            this.shot = shot;
            this.appDir = AppDomain.CurrentDomain.BaseDirectory;
            this.dataDir = ResolveDataDir(appDir);

            Text = "极简闹钟";
            ClientSize = new Size(920, 812);
            MinimumSize = new Size(430, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ColorTranslator.FromHtml("#f3f2ee");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            view.Dock = DockStyle.Fill;
            try { view.DefaultBackgroundColor = Color.Transparent; } catch { }
            Controls.Add(view);

            Shown += async delegate { await InitAsync(); };
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.F5 && view.CoreWebView2 != null) { view.CoreWebView2.Reload(); e.Handled = true; }
            };
        }

        private static string ResolveDataDir(string appDir)
        {
            try
            {
                string dir = Path.Combine(appDir, "数据");
                Directory.CreateDirectory(dir);
                string test = Path.Combine(dir, ".w");
                File.WriteAllText(test, "1");
                File.Delete(test);
                return dir;
            }
            catch
            {
                string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "极简闹钟");
                Directory.CreateDirectory(alt);
                return alt;
            }
        }

        private async Task InitAsync()
        {
            if (!File.Exists(Path.Combine(appDir, pageFile)))
            {
                MessageBox.Show(this, "同目录下找不到 " + pageFile + "，请把整个文件夹一起拷贝。", "极简闹钟",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            try
            {
                var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                var env = await CoreWebView2Environment.CreateAsync(null, dataDir, options);
                await view.EnsureCoreWebView2Async(env);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "无法启动内嵌浏览器（WebView2）。\r\n请先安装 Microsoft Edge WebView2 Runtime 后重试。\r\n\r\nhttps://go.microsoft.com/fwlink/p/?LinkId=2124703\r\n\r\n" + ex.Message,
                    "极简闹钟", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            var core = view.CoreWebView2;
            core.SetVirtualHostNameToFolderMapping("alarm.local", appDir, CoreWebView2HostResourceAccessKind.Allow);
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = probe;
            core.Settings.AreDefaultContextMenusEnabled = probe;
            core.Settings.IsZoomControlEnabled = true;
            core.Settings.IsSwipeNavigationEnabled = false;

            // 桌面版里语音无需用户先点击：把浏览器专用的小提示藏掉
            await core.AddScriptToExecuteOnDocumentCreatedAsync(
                "(function(){var add=function(){var s=document.createElement('style');" +
                "s.textContent='.voice-tip{display:none!important}';document.head.appendChild(s);};" +
                "if(document.head){add();}else{document.addEventListener('DOMContentLoaded',add);}})();");

            core.PermissionRequested += delegate(object s, CoreWebView2PermissionRequestedEventArgs e)
            {
                if (e.PermissionKind == CoreWebView2PermissionKind.Notifications)
                {
                    e.State = CoreWebView2PermissionState.Allow;
                    e.Handled = true;
                }
            };
            core.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e)
            {
                e.Handled = true;
                try { Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true }); } catch { }
            };
            core.NavigationCompleted += async delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
            {
                if (shot) await RunShotAsync(e.IsSuccess);
                if (probe) await RunProbeAsync(e.IsSuccess);
            };

            core.Navigate("https://alarm.local/" + Uri.EscapeDataString(pageFile));
        }

        private async Task RunShotAsync(bool navOk)
        {
            await Task.Delay(3000);
            try
            {
                using (var fs = File.Create(Path.Combine(dataDir, "shot.png")))
                {
                    await view.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
                }
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(dataDir, "shot.err.txt"), ex.ToString(), Encoding.UTF8); } catch { }
            }
            Close();
        }

        private async Task RunProbeAsync(bool navOk)
        {
            var sb = new StringBuilder();
            sb.AppendLine("navOk=" + navOk);
            try
            {
                string info = await view.CoreWebView2.ExecuteScriptAsync(
                    "(function(){var r={};try{localStorage.setItem('__p','1');r.ls=localStorage.getItem('__p');}catch(e){r.ls='ERR:'+e.message;}" +
                    "r.origin=location.origin;r.hasSynth=!!window.speechSynthesis;" +
                    "r.voices=window.speechSynthesis?window.speechSynthesis.getVoices().length:-1;" +
                    "try{r.voiceNames=window.speechSynthesis.getVoices().map(function(v){return v.name+'/'+v.lang;}).join('|');}catch(e){}" +
                    "try{var rq=indexedDB.open('__probe',1);rq.onsuccess=function(){window.__idb='ok';};rq.onerror=function(){window.__idb='err';};}catch(e){window.__idb='throw';}" +
                    "window.__sp={s:0,e:0,err:'',done:0};" +
                    "try{var u=new SpeechSynthesisUtterance('测试语音播报');u.lang='zh-CN';" +
                    "u.onstart=function(){window.__sp.s++;};" +
                    "u.onerror=function(ev){window.__sp.err=ev.error;};" +
                    "u.onend=function(){window.__sp.done=1;};" +
                    "window.speechSynthesis.speak(u);}catch(e){window.__sp.err='throw:'+e.message;}" +
                    "return JSON.stringify(r);})()");
                sb.AppendLine("info=" + info.Replace("\\\"", "\""));
            }
            catch (Exception ex) { sb.AppendLine("scriptErr=" + ex.Message); }

            await Task.Delay(2600);

            try
            {
                string sp = await view.CoreWebView2.ExecuteScriptAsync(
                    "JSON.stringify({sp:window.__sp,idb:window.__idb||'pending',speaking:window.speechSynthesis.speaking,pending:window.speechSynthesis.pending})");
                sb.AppendLine("speech=" + sp.Replace("\\\"", "\""));
            }
            catch (Exception ex) { sb.AppendLine("scriptErr2=" + ex.Message); }

            try { File.WriteAllText(Path.Combine(dataDir, "probe.txt"), sb.ToString(), Encoding.UTF8); } catch { }
            Close();
        }
    }
}
