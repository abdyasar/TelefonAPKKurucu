using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;

namespace TelefonApkKurucu;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly string root = AppContext.BaseDirectory;
    private string AdbPath => Path.Combine(root, "platform-tools", "adb.exe");
    private string? selectedApk;
    private readonly ComboBox devices = new();
    private readonly Label fileName = new();
    private readonly Label status = new();
    private readonly Button scanButton = new();
    private readonly Button installButton = new();
    private readonly Panel dropPanel = new();

    private readonly Color bg = Color.FromArgb(16, 22, 34);
    private readonly Color panel = Color.FromArgb(27, 36, 52);
    private readonly Color panel2 = Color.FromArgb(34, 45, 64);
    private readonly Color blue = Color.FromArgb(65, 145, 255);
    private readonly Color white = Color.FromArgb(239, 244, 252);
    private readonly Color muted = Color.FromArgb(155, 170, 192);
    private readonly Color green = Color.FromArgb(72, 195, 142);

    public MainForm()
    {
        Text = "Telefon APK Kurucu";
        ClientSize = new Size(720, 550);
        MinimumSize = new Size(736, 589);
        MaximumSize = new Size(736, 589);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        ForeColor = white;
        Font = new Font("Segoe UI", 9.5f);
        AllowDrop = true;
        BuildInterface();
        Shown += async (_, _) => await RefreshDevicesAsync();
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
    }

    private Label MakeLabel(string text, int x, int y, int w, int h, float size, Color color, bool bold = false)
        => new()
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            ForeColor = color, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };

    private Panel Card(int x, int y, int w, int h)
    {
        var p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = panel };
        Controls.Add(p);
        return p;
    }

    private Button MakeButton(string text, Point location, Size size, Color color)
    {
        var b = new Button
        {
            Text = text, Location = location, Size = size, BackColor = color, ForeColor = white,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Semibold", 9.5f)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private void BuildInterface()
    {
        var header = new Panel { Location = new Point(0, 0), Size = new Size(720, 116), BackColor = panel };
        Controls.Add(header);
        var logo = new Panel { Location = new Point(24, 24), Size = new Size(58, 58), BackColor = blue };
        logo.Controls.Add(new Label
        {
            Text = "APK", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = white, Font = new Font("Segoe UI", 15, FontStyle.Bold), BackColor = Color.Transparent
        });
        header.Controls.Add(logo);
        header.Controls.Add(MakeLabel("Telefon APK Kurucu", 98, 24, 500, 36, 21, white, true));
        header.Controls.Add(MakeLabel("USB üzerinden Android uygulamalarını yükleyin veya güncelleyin.", 100, 64, 590, 25, 9.5f, muted));
        header.Controls.Add(MakeLabel("WINDOWS", 615, 28, 80, 20, 8, muted, true));

        var apk = Card(24, 136, 672, 142);
        apk.Controls.Add(MakeLabel("01  APK DOSYASI", 18, 13, 250, 22, 9, blue, true));
        apk.Controls.Add(MakeLabel("Kurmak istediğiniz APK dosyasını seçin", 18, 38, 500, 24, 12, white, true));

        dropPanel.Location = new Point(18, 72);
        dropPanel.Size = new Size(455, 54);
        dropPanel.BackColor = panel2;
        dropPanel.BorderStyle = BorderStyle.FixedSingle;
        dropPanel.AllowDrop = true;
        dropPanel.Controls.Add(MakeLabel("APK dosyasını buraya sürükleyip bırakın", 10, 5, 430, 20, 9.5f, muted));
        fileName.Location = new Point(10, 27);
        fileName.Size = new Size(430, 19);
        fileName.ForeColor = green;
        fileName.Font = new Font("Segoe UI", 8.5f);
        dropPanel.Controls.Add(fileName);
        dropPanel.DragEnter += OnDragEnter;
        dropPanel.DragDrop += OnDragDrop;
        apk.Controls.Add(dropPanel);

        var choose = MakeButton("Dosya Seç", new Point(490, 80), new Size(160, 38), blue);
        choose.Click += (_, _) => ChooseApk();
        apk.Controls.Add(choose);

        var device = Card(24, 294, 672, 126);
        device.Controls.Add(MakeLabel("02  HEDEF CİHAZ", 18, 13, 250, 22, 9, blue, true));
        device.Controls.Add(MakeLabel("Bağlı telefonlardan birini seçin", 18, 38, 400, 24, 12, white, true));

        devices.Location = new Point(18, 75);
        devices.Size = new Size(455, 30);
        devices.DropDownStyle = ComboBoxStyle.DropDownList;
        devices.FlatStyle = FlatStyle.Flat;
        devices.BackColor = panel2;
        devices.ForeColor = white;
        devices.Font = new Font("Segoe UI", 9.5f);
        device.Controls.Add(devices);

        scanButton.Text = "Telefonları Tara";
        scanButton.Location = new Point(490, 71);
        scanButton.Size = new Size(160, 36);
        scanButton.BackColor = panel2;
        scanButton.ForeColor = white;
        scanButton.FlatStyle = FlatStyle.Flat;
        scanButton.FlatAppearance.BorderSize = 0;
        scanButton.Click += async (_, _) => await RefreshDevicesAsync();
        device.Controls.Add(scanButton);

        installButton.Text = "TELEFONA APK YÜKLE";
        installButton.Location = new Point(24, 436);
        installButton.Size = new Size(672, 54);
        installButton.BackColor = blue;
        installButton.ForeColor = white;
        installButton.FlatStyle = FlatStyle.Flat;
        installButton.FlatAppearance.BorderSize = 0;
        installButton.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        installButton.Click += async (_, _) => await InstallAsync();
        Controls.Add(installButton);

        var statusPanel = new Panel { Location = new Point(24, 502), Size = new Size(672, 34), BackColor = panel };
        statusPanel.Controls.Add(MakeLabel("●", 12, 7, 18, 20, 10, muted, true));
        status.Location = new Point(34, 6);
        status.Size = new Size(625, 22);
        status.ForeColor = muted;
        status.Font = new Font("Segoe UI", 8.5f);
        status.Text = "Başlatılıyor. Telefonunuzu USB ile bağlayın.";
        statusPanel.Controls.Add(status);
        Controls.Add(statusPanel);
    }

    private void SetStatus(string message, Color? color = null)
    {
        status.Text = message;
        status.ForeColor = color ?? muted;
    }

    private void ChooseApk()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Android uygulama paketi (*.apk)|*.apk",
            Title = "Kurulacak APK dosyasını seçin"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) SetApk(dialog.FileName);
    }

    private void SetApk(string path)
    {
        if (!File.Exists(path) || !string.Equals(Path.GetExtension(path), ".apk", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Lütfen geçerli bir .apk dosyası seçin.", "APK dosyası gerekli",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        selectedApk = Path.GetFullPath(path);
        fileName.Text = Path.GetFileName(selectedApk);
        SetStatus("APK hazır. Hedef telefonu seçerek kurulumu başlatabilirsiniz.", green);
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
        => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            SetApk(files[0]);
    }

    private async Task EnsureAdbAsync()
    {
        if (File.Exists(AdbPath)) return;
        SetStatus("Google Android Platform Tools indiriliyor...", blue);
        string zipPath = Path.Combine(root, "platform-tools.zip");
        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TelefonAPKKurucu/2.1");
        var bytes = await http.GetByteArrayAsync("https://dl.google.com/android/repository/platform-tools-latest-windows.zip");
        await File.WriteAllBytesAsync(zipPath, bytes);
        ZipFile.ExtractToDirectory(zipPath, root, true);
        File.Delete(zipPath);
        if (!File.Exists(AdbPath)) throw new FileNotFoundException("ADB indirildi ancak adb.exe bulunamadı.");
    }

    private async Task<(int ExitCode, string Output)> RunAdbAsync(params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = AdbPath,
            WorkingDirectory = Path.GetDirectoryName(AdbPath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = psi };
        process.Start();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, (await stdout) + (await stderr));
    }

    private async Task RefreshDevicesAsync()
    {
        scanButton.Enabled = false;
        try
        {
            await EnsureAdbAsync();
            var result = await RunAdbAsync("devices");
            devices.Items.Clear();
            foreach (var line in result.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1))
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[1] == "device") devices.Items.Add(parts[0]);
            }
            if (devices.Items.Count == 1) devices.SelectedIndex = 0;
            SetStatus(devices.Items.Count == 0
                ? "Telefon bulunamadı. USB hata ayıklama iznini kontrol edin."
                : $"{devices.Items.Count} telefon bulundu. Hedef cihazı seçin.",
                devices.Items.Count == 0 ? Color.FromArgb(240, 170, 90) : green);
        }
        catch (Exception ex)
        {
            SetStatus("ADB hazırlanamıyor: " + ex.Message, Color.Tomato);
            MessageBox.Show(this, ex.Message, "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { scanButton.Enabled = true; }
    }

    private async Task InstallAsync()
    {
        if (string.IsNullOrWhiteSpace(selectedApk))
        {
            MessageBox.Show(this, "Önce bir APK dosyası seçin.", "APK seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (devices.SelectedItem is null)
        {
            MessageBox.Show(this, "Önce telefonları tarayın ve bir cihaz seçin.", "Telefon seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        installButton.Enabled = false;
        scanButton.Enabled = false;
        try
        {
            await EnsureAdbAsync();
            SetStatus("Kurulum yapılıyor. Telefonun bağlantısını kesmeyin...", blue);
            var result = await RunAdbAsync("-s", devices.SelectedItem.ToString()!, "install", "-r", selectedApk);
            if (result.ExitCode == 0 && result.Output.Contains("Success", StringComparison.OrdinalIgnoreCase))
            {
                SetStatus("Kurulum başarılı: " + Path.GetFileName(selectedApk), green);
                MessageBox.Show(this, "APK telefona başarıyla yüklendi.", "Kurulum tamamlandı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                SetStatus("Kurulum başarısız. Hata ayrıntılarını kontrol edin.", Color.Tomato);
                MessageBox.Show(this, result.Output.Trim(), "Kurulum hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Hata: " + ex.Message, Color.Tomato);
            MessageBox.Show(this, ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            installButton.Enabled = true;
            scanButton.Enabled = true;
        }
    }
}