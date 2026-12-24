// Widgy-Setup.exe: kurulum/install.ps1'i (main'deki son sürüm) indirip çalıştıran küçük kurulum penceresi.
// Kurulum mantığı install.ps1'dedir; bu yalnız penceresi. Derleme (Windows, .NET Framework csc):
//   csc /nologo /target:winexe /codepage:65001 /win32manifest:kurulum\setup.manifest /win32icon:widgy.ico /resource:widgy.ico /out:Widgy-Setup.exe kurulum\Setup.cs
// --auto: düğmeye basmadan kurar, bitince çıkar (çıkış kodu install.ps1'inki; deneme için).
// WIDGY_INSTALL_PS1: indirmek yerine bu dosyayı çalıştırır (yalnız deneme için).
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Setup
{
    const string ScriptUrl = "https://raw.githubusercontent.com/mew1010/Widgy/main/kurulum/install.ps1";

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var form = new SetupForm(Array.IndexOf(args, "--auto") >= 0);
        Application.Run(form);
        return form.ExitCode;
    }

    sealed class SetupForm : Form
    {
        readonly bool auto;
        readonly Label status = new Label();
        readonly ProgressBar bar = new ProgressBar();
        readonly TextBox log = new TextBox();
        readonly Button button = new Button();
        readonly Bitmap logo;
        bool running;
        static readonly string LogPath = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Widgy"), "setup.log");
        public int ExitCode = 1;

        public SetupForm(bool auto)
        {
            this.auto = auto;
            Text = "Widgy Kurulumu";
            using (Stream ico = typeof(Setup).Assembly.GetManifestResourceStream("widgy.ico"))
                if (ico != null) { Icon = new Icon(ico); logo = IcoPng(ico, 64); }
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(520, 330);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var pic = new PictureBox { Location = new Point(20, 18), Size = new Size(48, 48), SizeMode = PictureBoxSizeMode.Zoom };
            pic.Image = logo;
            var title = new Label { Text = "Widgy", Location = new Point(80, 16), AutoSize = true, Font = new Font("Segoe UI Semilight", 20f) };
            var sub = new Label { Text = "Masaüstü widget'ları: not defteri ve yapay zeka limitleri",
                Location = new Point(83, 54), AutoSize = true, ForeColor = SystemColors.GrayText };
            status.SetBounds(20, 88, 480, 40);
            status.Text = "İnternetten indirilip bu kullanıcı için kurulur; yönetici yetkisi gerekmez. Notlarına dokunulmaz.";
            bar.SetBounds(20, 132, 480, 8);
            bar.Style = ProgressBarStyle.Marquee;
            bar.Visible = false;
            log.SetBounds(20, 150, 480, 122);
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
            log.Font = new Font("Consolas", 8.5f);
            button.SetBounds(380, 284, 120, 30);
            button.Text = "Kur";
            button.Click += delegate { Start(); };
            Controls.AddRange(new Control[] { pic, title, sub, status, bar, log, button });
            AcceptButton = button;
            // En sonda: denetimlerden önce ayarlanırsa onlar ölçeklenmez, %150 ekranda yazılar kesilir.
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            if (auto) Shown += delegate { Start(); };
        }

        // .ico içindeki PNG kare (Icon.ToBitmap PNG sıkıştırılmış kareleri bozuk çizer)
        static Bitmap IcoPng(Stream ico, int size)
        {
            var r = new BinaryReader(ico);
            ico.Position = 4;
            int n = r.ReadUInt16();
            for (int i = 0; i < n; i++)
            {
                ico.Position = 6 + 16 * i;
                int w = r.ReadByte();
                ico.Position = 6 + 16 * i + 8;
                int len = r.ReadInt32(), off = r.ReadInt32();
                if ((w == 0 ? 256 : w) != size) continue;
                ico.Position = off;
                return new Bitmap(new MemoryStream(r.ReadBytes(len)));
            }
            return null;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;   // yarıda kesilmesin
            base.OnFormClosing(e);
        }

        void Start()
        {
            running = true;
            button.Enabled = false;
            bar.Visible = true;
            log.Clear();
            status.Text = "Kuruluyor...";
            new Thread(Run) { IsBackground = true }.Start();
        }

        void Append(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            try { File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + line + Environment.NewLine, Encoding.UTF8); } catch { }
            BeginInvoke((MethodInvoker)delegate
            {
                log.AppendText(line + Environment.NewLine);
                if (!line.StartsWith(" ") && line.Length < 160) status.Text = line;
            });
        }

        void Run()
        {
            int code = 1;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                string script = Environment.GetEnvironmentVariable("WIDGY_INSTALL_PS1");
                bool temp = string.IsNullOrEmpty(script);
                if (temp)
                {
                    script = Path.Combine(Path.GetDirectoryName(LogPath), "widgy-install-" + Guid.NewGuid().ToString("N") + ".ps1");
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
                    using (var wc = new WebClient()) wc.DownloadFile(ScriptUrl, script);
                }
                try
                {
                    var psi = new ProcessStartInfo("powershell.exe",
                        "-NoProfile -ExecutionPolicy Bypass -Command \"$ErrorActionPreference = 'Stop'; [Console]::OutputEncoding = [Text.Encoding]::UTF8; & '" + script.Replace("'", "''") + "'; if ($null -eq $LASTEXITCODE) { exit 1 }; exit $LASTEXITCODE\"");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                    using (var p = Process.Start(psi))
                    {
                        p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { Append(e.Data); };
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { Append(e.Data); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        // süresiz WaitForExit() çıktı akışının kapanmasını da bekler; akışı devralan bir alt süreç (açılan Widgy) olursa hiç bitmez
                        while (!p.WaitForExit(500)) { }
                        Thread.Sleep(300);   // son satırlar okunsun
                        code = p.ExitCode;
                    }
                }
                finally { if (temp) try { File.Delete(script); } catch { } }
            }
            catch (Exception ex) { Append("HATA: " + ex.Message); }
            BeginInvoke((MethodInvoker)delegate { Finish(code); });
        }

        void Finish(int code)
        {
            running = false;
            ExitCode = code;
            bar.Visible = false;
            button.Enabled = true;
            if (code == 0)
            {
                status.Text = "Kuruldu, Widgy açıldı.";
                button.Enabled = false;
                // Yazı görülsün, sonra kendiliğinden kapansın.
                var close = new System.Windows.Forms.Timer { Interval = 1500 };
                close.Tick += delegate { close.Stop(); Close(); };
                close.Start();
            }
            else
            {
                status.Text = "Kurulamadı. Ayrıntı aşağıda; düzeltip yeniden dene.";
                button.Text = "Yeniden dene";
            }
            if (auto) Close();
        }
    }
}
