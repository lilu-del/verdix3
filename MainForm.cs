using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace BlockCraftLauncher;

public sealed class MainForm : Form
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    private const string ManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
    private readonly string gameDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
    private readonly ComboBox versions = new(), memory = new();
    private readonly TextBox username = new(), javaPath = new();
    private readonly Label status = new();
    private readonly ProgressBar progress = new();
    private readonly TextBox log = new();
    private readonly Button refresh = new(), install = new(), launch = new();
    private readonly CheckBox snapshot = new();

    public MainForm()
    {
        Text = "BlockCraft Launcher"; MinimumSize = new Size(850, 650); Size = new Size(980, 760);
        StartPosition = FormStartPosition.CenterScreen; BackColor = Color.FromArgb(15, 18, 26);
        ForeColor = Color.White; Font = new Font("Segoe UI", 9.5f); BuildUi();
        Load += async (_, _) => await LoadVersions();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = Color.FromArgb(23, 30, 43) };
        header.Controls.Add(new Label { Text = "BLOCKCRAFT", AutoSize = true, Location = new Point(25, 12), Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = Color.FromArgb(94, 220, 157) });
        header.Controls.Add(new Label { Text = "MINECRAFT JAVA  •  WINDOWS 11 x64", AutoSize = true, Location = new Point(30, 58), ForeColor = Color.Silver, Font = new Font("Segoe UI", 8, FontStyle.Bold) });
        Controls.Add(header);
        var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26), BackColor = BackColor, AutoScroll = true }; Controls.Add(root); header.BringToFront();
        root.Controls.Add(new Label { Text = "Твоя игровая станция", AutoSize = true, Location = new Point(26, 18), Font = new Font("Segoe UI", 19, FontStyle.Bold) });
        AddLabel(root, "ИМЯ ИГРОКА (OFFLINE)", 28, 70); username.SetBounds(28, 94, 290, 36); StyleInput(username); username.Text = Environment.UserName; root.Controls.Add(username);
        AddLabel(root, "ВЕРСИЯ", 340, 70); versions.SetBounds(340, 94, 260, 36); versions.DropDownStyle = ComboBoxStyle.DropDownList; StyleInput(versions); root.Controls.Add(versions);
        refresh.Text = "↻"; StyleButton(refresh, 610, 94, 44, 36, Color.FromArgb(48, 61, 82)); refresh.Click += async (_, _) => await LoadVersions(); root.Controls.Add(refresh);
        snapshot.Text = "Показывать снапшоты"; snapshot.AutoSize = true; snapshot.Location = new Point(670, 101); snapshot.ForeColor = Color.Gainsboro; snapshot.Checked = true; snapshot.CheckedChanged += async (_, _) => await LoadVersions(); root.Controls.Add(snapshot);
        AddLabel(root, "JAVA (оставь пустым для поиска в PATH)", 28, 150); javaPath.SetBounds(28, 174, 490, 34); StyleInput(javaPath); root.Controls.Add(javaPath);
        var browse = new Button { Text = "Обзор…" }; StyleButton(browse, 530, 174, 100, 34, Color.FromArgb(48, 61, 82)); browse.Click += (_, _) => { using var d = new OpenFileDialog { Filter = "Java (javaw.exe;java.exe)|javaw.exe;java.exe|Все файлы|*.*" }; if (d.ShowDialog() == DialogResult.OK) javaPath.Text = d.FileName; }; root.Controls.Add(browse);
        install.Text = "УСТАНОВИТЬ ВЕРСИЮ"; StyleButton(install, 28, 230, 220, 48, Color.FromArgb(42, 145, 102)); install.Click += async (_, _) => await InstallSelected(); root.Controls.Add(install);
        launch.Text = "ЗАПУСТИТЬ ИГРУ"; StyleButton(launch, 262, 230, 190, 48, Color.FromArgb(54, 107, 177)); launch.Click += (_, _) => LaunchSelected(); root.Controls.Add(launch);
        var folder = new Button { Text = "Папка .minecraft" }; StyleButton(folder, 466, 230, 164, 48, Color.FromArgb(48, 61, 82)); folder.Click += (_, _) => OpenFolder(gameDir); root.Controls.Add(folder);
        progress.SetBounds(28, 300, 780, 18); progress.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; progress.Style = ProgressBarStyle.Continuous; root.Controls.Add(progress);
        status.Text = "Готов к работе"; status.AutoSize = true; status.Location = new Point(28, 328); status.ForeColor = Color.FromArgb(157, 179, 201); root.Controls.Add(status);
        AddLabel(root, "ЖУРНАЛ", 28, 365); log.SetBounds(28, 390, 780, 190); log.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; StyleInput(log); log.Font = new Font("Consolas", 9); root.Controls.Add(log);
        var info = new Label { Text = "Vanilla: загрузка файлов Mojang, аргументы запуска из metadata и извлечение Windows natives.\nOffline-режим не заменяет лицензионную авторизацию Microsoft. Для официального онлайн-аккаунта нужен Microsoft OAuth.\nForge/Fabric/NeoForge и автоматическая установка Java пока не входят в эту сборку.", AutoSize = true, MaximumSize = new Size(800, 0), Location = new Point(28, 600), ForeColor = Color.FromArgb(226, 187, 112) }; root.Controls.Add(info);
    }

    private static void AddLabel(Control p, string t, int x, int y) => p.Controls.Add(new Label { Text = t, AutoSize = true, Location = new Point(x, y), ForeColor = Color.FromArgb(145, 165, 190), Font = new Font("Segoe UI", 8, FontStyle.Bold) });
    private static void StyleInput(Control c) { c.BackColor = Color.FromArgb(30, 39, 55); c.ForeColor = Color.White; if (c is TextBox t) t.BorderStyle = BorderStyle.FixedSingle; c.Font = new Font("Segoe UI", 10); }
    private static void StyleButton(Button b, int x, int y, int w, int h, Color color) { b.SetBounds(x, y, w, h); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = color; b.ForeColor = Color.White; b.Font = new Font("Segoe UI", 9, FontStyle.Bold); b.Cursor = Cursors.Hand; }
    private void Say(string s) { if (InvokeRequired) { BeginInvoke((Action)(() => Say(s))); return; } log.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}"); }
    private void SetStatus(string s) { if (InvokeRequired) { BeginInvoke((Action)(() => SetStatus(s))); return; } status.Text = s; }

    private async Task LoadVersions()
    {
        refresh.Enabled = false; SetStatus("Загружаю официальный список Mojang…");
        try { using var doc = await JsonDocument.ParseAsync(await Http.GetStreamAsync(ManifestUrl)); var arr = doc.RootElement.GetProperty("versions").EnumerateArray();
            var entries = arr.Where(v => v.GetProperty("type").GetString() == "release" || (snapshot.Checked && v.GetProperty("type").GetString() == "snapshot"))
                .Select(v => new VersionEntry(v.GetProperty("id").GetString()!, v.GetProperty("type").GetString()!, v.GetProperty("url").GetString()!)).ToList();
            versions.BeginUpdate(); versions.Items.Clear(); foreach (var e in entries) versions.Items.Add(e); if (versions.Items.Count > 0) versions.SelectedIndex = 0; versions.EndUpdate();
            SetStatus($"Список обновлён: {entries.Count} версий."); Say($"Получено версий: {entries.Count}"); }
        catch (Exception ex) { SetStatus("Ошибка загрузки списка версий"); Say(ex.Message); }
        finally { refresh.Enabled = true; }
    }

    private async Task InstallSelected()
    {
        if (versions.SelectedItem is not VersionEntry selected) { MessageBox.Show("Сначала выбери версию."); return; }
        ToggleBusy(true); progress.Value = 0;
        try
        {
            Directory.CreateDirectory(gameDir); var metaDir = Path.Combine(gameDir, "versions", selected.Id); Directory.CreateDirectory(metaDir);
            SetStatus("Получаю метаданные версии…"); Say("Установка " + selected.Id);
            using var metaDoc = await JsonDocument.ParseAsync(await Http.GetStreamAsync(selected.Url)); var root = metaDoc.RootElement;
            var metaPath = Path.Combine(metaDir, selected.Id + ".json"); await File.WriteAllTextAsync(metaPath, root.GetRawText());
            var downloads = root.GetProperty("downloads"); var client = downloads.GetProperty("client");
            var clientPath = Path.Combine(metaDir, selected.Id + ".jar"); await DownloadVerified(client.GetProperty("url").GetString()!, clientPath, GetLong(client, "size"), GetString(client, "sha1"));
            var libraries = root.TryGetProperty("libraries", out var libs) ? libs.EnumerateArray().ToList() : new(); int total = libraries.Count + 1, done = 1;
            foreach (var lib in libraries)
            {
                if (!Allowed(lib)) continue;
                if (lib.TryGetProperty("downloads", out var dl))
                {
                    if (dl.TryGetProperty("artifact", out var art))
                    {
                        var rel = art.GetProperty("path").GetString()!; var dest = Path.Combine(gameDir, "libraries", rel.Replace('/', Path.DirectorySeparatorChar));
                        await DownloadVerified(art.GetProperty("url").GetString()!, dest, GetLong(art, "size"), GetString(art, "sha1"));
                    }
                    if (dl.TryGetProperty("classifiers", out var classifiers) && lib.TryGetProperty("natives", out var natives) && natives.TryGetProperty("windows", out var winNative))
                    {
                        var classifier = winNative.GetString()!.Replace("${arch}", Environment.Is64BitProcess ? "64" : "32");
                        if (classifiers.TryGetProperty(classifier, out var native))
                        {
                            var rel = native.GetProperty("path").GetString()!; var dest = Path.Combine(gameDir, "libraries", rel.Replace('/', Path.DirectorySeparatorChar));
                            await DownloadVerified(native.GetProperty("url").GetString()!, dest, GetLong(native, "size"), GetString(native, "sha1"));
                        }
                    }
                }
                done++; progress.Value = Math.Min(95, done * 95 / Math.Max(1, total));
            }
            if (root.TryGetProperty("assetIndex", out var ai))
            {
                SetStatus("Загружаю индекс ресурсов…"); var id = ai.GetProperty("id").GetString()!; var indexPath = Path.Combine(gameDir, "assets", "indexes", id + ".json");
                await DownloadVerified(ai.GetProperty("url").GetString()!, indexPath, GetLong(ai, "size"), GetString(ai, "sha1"));
                using var indexDoc = JsonDocument.Parse(await File.ReadAllTextAsync(indexPath)); var objects = indexDoc.RootElement.GetProperty("objects").EnumerateObject().ToList(); int n = 0;
                foreach (var obj in objects) { var hash = obj.Value.GetProperty("hash").GetString()!; var dest = Path.Combine(gameDir, "assets", "objects", hash[..2], hash); await DownloadVerified($"https://resources.download.minecraft.net/{hash[..2]}/{hash}", dest, GetLong(obj.Value, "size"), hash); n++; if (n % 40 == 0) { progress.Value = Math.Min(99, 95 + n * 4 / Math.Max(1, objects.Count)); SetStatus($"Ресурсы: {n}/{objects.Count}"); } }
            }
            progress.Value = 100; SetStatus($"{selected.Id} установлена. Можно запускать."); Say("Установка завершена.");
        }
        catch (Exception ex) { SetStatus("Ошибка установки"); Say(ex.ToString()); MessageBox.Show(ex.Message, "BlockCraft Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { ToggleBusy(false); }
    }

    private static bool Allowed(JsonElement item)
    {
        if (!item.TryGetProperty("rules", out var rules)) return true;
        bool allowed = false;
        foreach (var rule in rules.EnumerateArray())
        {
            bool match = true;
            if (rule.TryGetProperty("os", out var os))
            {
                if (os.TryGetProperty("name", out var name) && name.GetString() != "windows") match = false;
                if (os.TryGetProperty("arch", out var arch) && arch.GetString() is string a && !RuntimeInformation.ProcessArchitecture.ToString().Equals(a, StringComparison.OrdinalIgnoreCase)) match = false;
                if (os.TryGetProperty("version", out var ver) && ver.GetString() is string pattern && !System.Text.RegularExpressions.Regex.IsMatch(Environment.OSVersion.VersionString, pattern)) match = false;
            }
            if (rule.TryGetProperty("features", out var features))
                foreach (var feature in features.EnumerateObject()) if (feature.Value.ValueKind == JsonValueKind.True) match = false;
            if (match) allowed = rule.GetProperty("action").GetString() == "allow";
        }
        return allowed;
    }

    private static string Substitute(string value, Dictionary<string, string> vars)
    {
        foreach (var pair in vars) value = value.Replace("${" + pair.Key + "}", pair.Value, StringComparison.Ordinal);
        return value;
    }

    private static IEnumerable<string> ReadArgument(JsonElement arg, Dictionary<string, string> vars)
    {
        if (arg.ValueKind == JsonValueKind.String) return new[] { Substitute(arg.GetString()!, vars) };
        if (arg.ValueKind != JsonValueKind.Object || !Allowed(arg)) return Array.Empty<string>();
        if (!arg.TryGetProperty("value", out var value)) return Array.Empty<string>();
        var values = value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().Select(x => x.GetString() ?? "") : new[] { value.GetString() ?? "" };
        return values.Select(x => Substitute(x, vars));
    }

    private static void ExtractNatives(string archive, string destination)
    {
        Directory.CreateDirectory(destination);
        using var zip = ZipFile.OpenRead(archive);
        foreach (var entry in zip.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name) || entry.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase)) continue;
            if (!entry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
            var target = Path.Combine(destination, entry.Name);
            entry.ExtractToFile(target, true);
        }
    }

    private static long GetLong(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;
    private static string? GetString(JsonElement e, string p) => e.TryGetProperty(p, out var v) ? v.GetString() : null;
    private static async Task DownloadVerified(string url, string path, long size, string? sha1)
    {
        if (File.Exists(path)) { var fi = new FileInfo(path); if ((size == 0 || fi.Length == size) && (string.IsNullOrEmpty(sha1) || string.Equals(await HashFile(path), sha1, StringComparison.OrdinalIgnoreCase))) return; }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!); using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead); response.EnsureSuccessStatusCode(); await using var input = await response.Content.ReadAsStreamAsync(); await using var output = File.Create(path); await input.CopyToAsync(output); await output.FlushAsync();
        if (size > 0 && new FileInfo(path).Length != size) throw new InvalidDataException("Размер файла не совпал: " + path);
        if (!string.IsNullOrEmpty(sha1) && !string.Equals(await HashFile(path), sha1, StringComparison.OrdinalIgnoreCase)) { File.Delete(path); throw new InvalidDataException("SHA-1 не совпал: " + path); }
    }
    private static async Task<string> HashFile(string path) { await using var s = File.OpenRead(path); return Convert.ToHexString(await SHA1.HashDataAsync(s)).ToLowerInvariant(); }

    private void LaunchSelected()
    {
        if (versions.SelectedItem is not VersionEntry v) { MessageBox.Show("Выбери версию."); return; }
        var name = username.Text.Trim();
        if (name.Length is < 3 or > 16 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')) { MessageBox.Show("Ник должен содержать 3–16 символов: A-Z, 0-9 или _."); return; }
        var dir = Path.Combine(gameDir, "versions", v.Id); var jsonPath = Path.Combine(dir, v.Id + ".json"); var jarPath = Path.Combine(dir, v.Id + ".jar");
        if (!File.Exists(jsonPath) || !File.Exists(jarPath)) { MessageBox.Show("Сначала установи выбранную версию."); return; }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath)); var root = doc.RootElement;
            var java = javaPath.Text.Trim(); if (string.IsNullOrWhiteSpace(java)) java = FindJava();
            if (string.IsNullOrWhiteSpace(java) || !File.Exists(java)) { MessageBox.Show("Java не найдена. Установи Java подходящей версии или укажи путь к javaw.exe."); return; }
            var nativeDir = Path.Combine(dir, "natives"); Directory.CreateDirectory(nativeDir);
            var cp = new List<string> { jarPath };
            if (root.TryGetProperty("libraries", out var libs)) foreach (var lib in libs.EnumerateArray())
            {
                if (!Allowed(lib) || !lib.TryGetProperty("downloads", out var dl)) continue;
                if (dl.TryGetProperty("artifact", out var art))
                {
                    var artifactPath = Path.Combine(gameDir, "libraries", art.GetProperty("path").GetString()!.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(artifactPath)) cp.Add(artifactPath);
                }
                if (dl.TryGetProperty("classifiers", out var classifiers) && lib.TryGetProperty("natives", out var natives) && natives.TryGetProperty("windows", out var winNative))
                {
                    var classifier = winNative.GetString()!.Replace("${arch}", Environment.Is64BitProcess ? "64" : "32");
                    if (classifiers.TryGetProperty(classifier, out var native))
                    {
                        var nativePath = Path.Combine(gameDir, "libraries", native.GetProperty("path").GetString()!.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(nativePath)) ExtractNatives(nativePath, nativeDir);
                    }
                }
            }
            var assetIndex = root.TryGetProperty("assetIndex", out var ai) ? ai.GetProperty("id").GetString() ?? "legacy" : "legacy";
            var mainClass = root.GetProperty("mainClass").GetString()!;
            var vars = new Dictionary<string, string>
            {
                ["auth_player_name"] = name, ["version_name"] = v.Id, ["game_directory"] = gameDir,
                ["assets_root"] = Path.Combine(gameDir, "assets"), ["assets_index_name"] = assetIndex,
                ["auth_uuid"] = "00000000000000000000000000000000", ["auth_access_token"] = "0", ["auth_session"] = "0",
                ["user_type"] = "legacy", ["version_type"] = "BlockCraft", ["natives_directory"] = nativeDir,
                ["launcher_name"] = "BlockCraft", ["launcher_version"] = "0.4", ["classpath"] = string.Join(Path.PathSeparator, cp),
                ["classpath_separator"] = Path.PathSeparator.ToString(), ["library_directory"] = Path.Combine(gameDir, "libraries"),
                ["clientid"] = "", ["auth_xuid"] = "", ["user_properties"] = "{}", ["resolution_width"] = "854", ["resolution_height"] = "480"
            };
            var args = new List<string> { "-Xmx2G", "-Xms512M", "-Djava.library.path=" + nativeDir };
            if (root.TryGetProperty("arguments", out var modern) && modern.TryGetProperty("jvm", out var jvmArgs))
            {
                foreach (var a in jvmArgs.EnumerateArray()) args.AddRange(ReadArgument(a, vars));
                args.Add(mainClass);
                if (modern.TryGetProperty("game", out var gameArgs)) foreach (var a in gameArgs.EnumerateArray()) args.AddRange(ReadArgument(a, vars));
            }
            else
            {
                args.Add("-cp"); args.Add(vars["classpath"]); args.Add(mainClass);
                if (root.TryGetProperty("minecraftArguments", out var legacy))
                    foreach (var token in legacy.GetString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries)) args.Add(Substitute(token, vars));
                else args.AddRange(new[] { "--username", name, "--version", v.Id, "--gameDir", gameDir, "--assetsDir", vars["assets_root"], "--assetIndex", assetIndex, "--uuid", vars["auth_uuid"], "--accessToken", "0", "--userType", "legacy", "--versionType", "BlockCraft" });
            }
            var psi = new ProcessStartInfo(java) { UseShellExecute = false, WorkingDirectory = gameDir };
            foreach (var a in args) psi.ArgumentList.Add(a);
            Process.Start(psi); SetStatus($"Запущен {v.Id} (offline)"); Say("Minecraft запущен. Offline-режим; серверы с online-mode требуют Microsoft-авторизацию.");
        }
        catch (Exception ex) { Say(ex.ToString()); MessageBox.Show(ex.Message, "Ошибка запуска"); }
    }
    private static string? FindJava() { var paths = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator); foreach (var p in paths) { var f = Path.Combine(p, "javaw.exe"); if (File.Exists(f)) return f; f = Path.Combine(p, "java.exe"); if (File.Exists(f)) return f; } return null; }
    private void ToggleBusy(bool busy) { install.Enabled = !busy; refresh.Enabled = !busy; versions.Enabled = !busy; }
    private static void OpenFolder(string p) { Directory.CreateDirectory(p); Process.Start(new ProcessStartInfo("explorer.exe", p) { UseShellExecute = true }); }
    private sealed record VersionEntry(string Id, string Type, string Url) { public override string ToString() => $"{Id}  •  {Type}"; }
}
