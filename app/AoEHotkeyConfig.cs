// AoE Hotkey Mod — Ứng dụng cấu hình phím tắt & Profile (WinForms, C# 5, biên dịch bằng csc.exe)
// Nguyên tắc: KHÔNG cheat, KHÔNG ăn gian — chỉ tùy chỉnh phím tắt & cải tiến trải nghiệm (QoL).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AoEHotkeyConfig
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // ---------------------------------------------------------------- Định nghĩa danh mục quân & nhà
    class HotkeyDef
    {
        public string KeyId;       // định danh trong profile (vd: "unit_camel", "bldg_house")
        public string Group;       // tên nhà / nhóm (để kiểm tra trùng phím trong cùng nhóm)
        public string Label;       // tên hiển thị
        public char DefaultKey;    // phím mặc định gốc của game
        public char QwertyKey;     // phím gợi ý trong profile QWERTY (theo vị trí ô + xử lý conflict)
        public int[] MasterIds;    // các master_id trong empires.dat (kể cả bản nâng cấp)
        public int[] StringIds;    // các hotkey string ID trong language.dll (16xxx)
        public bool IsBuilding;

        public HotkeyDef(string keyId, string group, string label, char defKey, char qwertyKey, int[] masterIds, int[] strIds, bool isBldg)
        {
            KeyId = keyId; Group = group; Label = label; DefaultKey = defKey; QwertyKey = qwertyKey;
            MasterIds = masterIds; StringIds = strIds; IsBuilding = isBldg;
        }
    }

    static class Catalog
    {
        public static readonly HotkeyDef[] Units = {
            // Nhà chính (TC)
            new HotkeyDef("u_villager", "Nhà chính (TC)", "Dân (Villager)", 'C', 'Q', new[] { 83 }, new[] { 16175 }, false),
            // Nhà BB (Barracks)
            new HotkeyDef("u_club",    "Nhà BB (Barracks)", "Lính Chùy / Rìu (Clubman / Axeman)", 'T', 'Q', new[] { 73, 74 }, new[] { 16184, 16185 }, false),
            new HotkeyDef("u_sword",   "Nhà BB (Barracks)", "Lính Kiếm / Legion (Swordsman)", 'Z', 'W', new[] { 75, 76, 77, 282 }, new[] { 16186, 16187, 16188, 16307 }, false),
            new HotkeyDef("u_slinger", "Nhà BB (Barracks)", "Quẩy đá (Slinger)", 'L', 'A', new[] { 347 }, new[] { 16350 }, false),
            // Nhà BA (Archery Range)
            new HotkeyDef("u_bow",     "Nhà BA (Archery)", "Cung T (Bowman)", 'T', 'Q', new[] { 4 }, new[] { 16171 }, false),
            new HotkeyDef("u_compbow", "Nhà BA (Archery)", "Cung A (Improved / Composite Bowman)", 'A', 'W', new[] { 5, 6 }, new[] { 16172, 16173 }, false),
            new HotkeyDef("u_charch",  "Nhà BA (Archery)", "Cung R (Chariot Archer)", 'R', 'E', new[] { 41 }, new[] { 16181 }, false),
            new HotkeyDef("u_harch",   "Nhà BA (Archery)", "Ngựa tên (Horse Archer / Heavy)", 'C', 'R', new[] { 39, 281 }, new[] { 16179, 16306 }, false),
            new HotkeyDef("u_elearch", "Nhà BA (Archery)", "Voi tên (Elephant Archer)", 'E', 'T', new[] { 25 }, new[] { 16182 }, false),
            // Nhà BL (Stable)
            new HotkeyDef("u_scout",   "Nhà BL (Stable)", "Ngựa dò (Scout)", 'T', 'Q', new[] { 299 }, new[] { 16191 }, false),
            new HotkeyDef("u_cav",     "Nhà BL (Stable)", "Ngựa chém / Song mã (Cavalry / Cataphract)", 'C', 'W', new[] { 37, 38, 283 }, new[] { 16176, 16177, 16308 }, false),
            new HotkeyDef("u_chariot", "Nhà BL (Stable)", "Ngựa C / Chém đôi (Chariot / Scythe)", 'R', 'E', new[] { 40, 339 }, new[] { 16180, 16353 }, false),
            new HotkeyDef("u_camel",   "Nhà BL (Stable)", "Lạc đà (Camel Rider)", 'L', 'A', new[] { 338 }, new[] { 16351 }, false),
            new HotkeyDef("u_warele",  "Nhà BL (Stable)", "Voi húc / Voi điên (War / Armored Elephant)", 'E', 'R', new[] { 46, 345 }, new[] { 16183, 16354 }, false),
            // Nhà BY (Academy)
            new HotkeyDef("u_hoplite", "Nhà BY (Academy)", "Lính Y (Hoplite / Phalanx / Centurion)", 'T', 'Q', new[] { 93, 94, 291 }, new[] { 16189, 16190, 16309 }, false),
            // Nhà BK (Siege Workshop)
            new HotkeyDef("u_catapult","Nhà BK (Siege)", "Pháo đá / Cẩu đá (Stone Thrower / Catapult)", 'C', 'Q', new[] { 35, 36, 280 }, new[] { 16175, 16305 }, false),
            new HotkeyDef("u_ballista","Nhà BK (Siege)", "Pháo tên / Pháo bẹt (Ballista / Helepolis)", 'B', 'W', new[] { 11, 279 }, new[] { 16174, 16304 }, false),
            // Nhà BP (Temple)
            new HotkeyDef("u_priest",  "Nhà BP (Temple)", "Phù thủy (Priest) — ưu tiên Q ở Temple", 'T', 'Q', new[] { 125 }, new[] { 16154 }, false),
            // Nhà BC (Dock)
            new HotkeyDef("u_fish",    "Nhà BC (Dock)", "Thuyền đánh cá (Fishing Boat / Ship)", 'F', 'Q', new[] { 13, 14 }, new[] { 16010, 16011 }, false),
            new HotkeyDef("u_trade",   "Nhà BC (Dock)", "Thuyền buôn (Trade / Merchant Ship)", 'R', 'W', new[] { 15, 16 }, new[] { 16012, 16013 }, false),
            new HotkeyDef("u_trans",   "Nhà BC (Dock)", "Thuyền chở (Transport)", 'T', 'E', new[] { 17, 18 }, new[] { 16014, 16015 }, false),
            new HotkeyDef("u_warship", "Nhà BC (Dock)", "Thuyền chiến (Scout / Galley / Trireme)", 'E', 'R', new[] { 19, 20, 21 }, new[] { 16016, 16017, 16018 }, false),
            new HotkeyDef("u_catship", "Nhà BC (Dock)", "Thuyền pháo (Catapult Trireme / Juggernaught)", 'C', 'T', new[] { 250, 277 }, new[] { 16019, 16303 }, false),
            new HotkeyDef("u_fireship","Nhà BC (Dock)", "Thuyền lửa (Fire Galley)", 'G', 'A', new[] { 360 }, new[] { 16352 }, false),
        };

        public static readonly HotkeyDef[] Buildings = {
            // Nhóm Kinh tế (Hàng 1 / 2)
            new HotkeyDef("b_house",    "Xây nhà", "Nhà dân (BE - House)", 'E', 'Q', new[] { 70 }, new[] { 16120 }, true),
            new HotkeyDef("b_granary",  "Xây nhà", "Nhà quả / lương (BG - Granary)", 'G', 'W', new[] { 68 }, new[] { 16107 }, true),
            new HotkeyDef("b_storage",  "Xây nhà", "Nhà kho (BS - Storage Pit)", 'S', 'E', new[] { 103 }, new[] { 16194 }, true),
            new HotkeyDef("b_dock",     "Xây nhà", "Nhà thuyền (BD - Dock)", 'D', 'R', new[] { 45 }, new[] { 16084 }, true),
            new HotkeyDef("b_farm",     "Xây nhà", "Ruộng (BF - Farm)", 'F', 'T', new[] { 50 }, new[] { 16089 }, true),
            new HotkeyDef("b_market",   "Xây nhà", "Chợ (BM - Market)", 'M', 'A', new[] { 84 }, new[] { 16133 }, true),
            new HotkeyDef("b_gov",      "Xây nhà", "Nhà Chính phủ (BC - Government Center)", 'C', 'S', new[] { 82 }, new[] { 16106 }, true),
            new HotkeyDef("b_tc",       "Xây nhà", "Nhà chính (BN - Town Center)", 'N', 'D', new[] { 109 }, new[] { 16256 }, true),
            new HotkeyDef("b_wonder",   "Xây nhà", "Kỳ quan (BO - Wonder)", 'O', 'F', new[] { 276 }, new[] { 16310 }, true),
            // Nhóm Quân sự (Trang 2 hoặc gán phím riêng tránh conflict)
            new HotkeyDef("b_barracks", "Xây nhà", "Nhà BB (Barracks)", 'B', 'Z', new[] { 12 }, new[] { 16008 }, true),
            new HotkeyDef("b_archery",  "Xây nhà", "Nhà BA (Archery Range)", 'A', 'X', new[] { 87 }, new[] { 16155 }, true),
            new HotkeyDef("b_stable",   "Xây nhà", "Nhà BL (Stable)", 'L', 'C', new[] { 101 }, new[] { 16193 }, true),
            new HotkeyDef("b_academy",  "Xây nhà", "Nhà BY (Academy)", 'Y', 'V', new[] { 0 }, new[] { 16002 }, true),
            new HotkeyDef("b_siege",    "Xây nhà", "Nhà BK (Siege Workshop)", 'K', 'B', new[] { 49 }, new[] { 16163 }, true),
            new HotkeyDef("b_temple",   "Xây nhà", "Nhà BP (Temple)", 'P', 'N', new[] { 104 }, new[] { 16196 }, true),
            new HotkeyDef("b_wall",     "Xây nhà", "Tường thành (BW - Wall)", 'W', 'G', new[] { 72, 117, 155 }, new[] { 16298, 16299, 16300 }, true),
            new HotkeyDef("b_tower",    "Xây nhà", "Chòi canh (BT - Watch / Guard / Ballista Tower)", 'T', 'H', new[] { 79, 199, 200, 201 }, new[] { 16118, 16161, 16301 }, true),
        };
    }

    // ---------------------------------------------------------------- Mô hình Profile
    class HotkeyProfile
    {
        public string Name;
        public bool ReadOnly;           // true cho profile "Mặc định"
        public bool GridMode;           // true cho profile QWERTY (ánh xạ theo vị trí ô trên màn hình)
        public bool UpgGrid = true;     // bật phím tắt nâng cấp theo lưới QWERTY / ASDFG
        public bool IdleHotkeys = true;
        public bool RallyPoints = true;
        public bool FixRClick = true;
        public int FlagDurationMs = 2000;
        public string UpgRow1 = "QWERTY";
        public string UpgRow2 = "ASDFGH";
        public char TemplePriestKey = 'Q';
        public Dictionary<string, char> Keys = new Dictionary<string, char>();

        public static HotkeyProfile CreateDefault()
        {
            var p = new HotkeyProfile {
                Name = "Mặc định (Gốc AoE)",
                ReadOnly = true,
                GridMode = false,
                UpgGrid = false,
                TemplePriestKey = 'T',
            };
            foreach (var d in Catalog.Units) p.Keys[d.KeyId] = d.DefaultKey;
            foreach (var d in Catalog.Buildings) p.Keys[d.KeyId] = d.DefaultKey;
            return p;
        }

        public static HotkeyProfile CreateQwerty()
        {
            var p = new HotkeyProfile {
                Name = "QWERTY (Theo vị trí ô)",
                ReadOnly = false,
                GridMode = true,
                UpgGrid = true,
                UpgRow1 = "QWERTY",
                UpgRow2 = "ASDFGH",
                TemplePriestKey = 'Q',
            };
            foreach (var d in Catalog.Units) p.Keys[d.KeyId] = d.QwertyKey;
            foreach (var d in Catalog.Buildings) p.Keys[d.KeyId] = d.QwertyKey;
            return p;
        }

        public static HotkeyProfile CreateClassicPlus()
        {
            var p = new HotkeyProfile {
                Name = "Cơ bản + Lạc đà/Quẩy A",
                ReadOnly = false,
                GridMode = false,
                UpgGrid = true,
                UpgRow1 = "QWERTY",
                UpgRow2 = "ASDFGH",
                TemplePriestKey = 'Q',
            };
            foreach (var d in Catalog.Units) p.Keys[d.KeyId] = d.DefaultKey;
            foreach (var d in Catalog.Buildings) p.Keys[d.KeyId] = d.DefaultKey;
            p.Keys["u_camel"] = 'A';
            p.Keys["u_slinger"] = 'A';
            p.Keys["u_priest"] = 'Q';
            return p;
        }

        public HotkeyProfile Clone(string newName)
        {
            var c = new HotkeyProfile {
                Name = newName,
                ReadOnly = false,
                GridMode = GridMode,
                UpgGrid = UpgGrid,
                IdleHotkeys = IdleHotkeys,
                RallyPoints = RallyPoints,
                FixRClick = FixRClick,
                FlagDurationMs = FlagDurationMs,
                UpgRow1 = UpgRow1,
                UpgRow2 = UpgRow2,
                TemplePriestKey = TemplePriestKey,
                Keys = new Dictionary<string, char>(Keys),
            };
            return c;
        }

        public char GetKey(HotkeyDef def)
        {
            char c;
            return Keys.TryGetValue(def.KeyId, out c) ? c : def.DefaultKey;
        }

        public void SaveProfileFile(string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("; AoE Hotkey Profile");
            sb.AppendLine("name=" + Name);
            sb.AppendLine("grid_mode=" + (GridMode ? 1 : 0));
            sb.AppendLine("upg_grid=" + (UpgGrid ? 1 : 0));
            sb.AppendLine("idle_hotkeys=" + (IdleHotkeys ? 1 : 0));
            sb.AppendLine("rally_points=" + (RallyPoints ? 1 : 0));
            sb.AppendLine("fix_rclick=" + (FixRClick ? 1 : 0));
            sb.AppendLine("flag_duration_ms=" + FlagDurationMs);
            sb.AppendLine("upg_row1=" + UpgRow1);
            sb.AppendLine("upg_row2=" + UpgRow2);
            sb.AppendLine("temple_priest_key=" + TemplePriestKey);
            foreach (var kv in Keys.OrderBy(k => k.Key))
                sb.AppendLine("k_" + kv.Key + "=" + kv.Value);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        public static HotkeyProfile LoadProfileFile(string path)
        {
            var p = CreateDefault();
            p.ReadOnly = false;
            p.Name = Path.GetFileNameWithoutExtension(path);
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8)) {
                string l = raw.Trim();
                if (l.Length == 0 || l[0] == ';' || l[0] == '#') continue;
                int eq = l.IndexOf('=');
                if (eq <= 0) continue;
                string k = l.Substring(0, eq).Trim(), v = l.Substring(eq + 1).Trim();
                int n; int.TryParse(v, out n);
                if (k == "name" && v.Length > 0) p.Name = v;
                else if (k == "grid_mode") p.GridMode = n != 0;
                else if (k == "upg_grid") p.UpgGrid = n != 0;
                else if (k == "idle_hotkeys") p.IdleHotkeys = n != 0;
                else if (k == "rally_points") p.RallyPoints = n != 0;
                else if (k == "fix_rclick") p.FixRClick = n != 0;
                else if (k == "flag_duration_ms") p.FlagDurationMs = Math.Max(250, Math.Min(10000, n));
                else if (k == "upg_row1" && v.Length == 6) p.UpgRow1 = v.ToUpperInvariant();
                else if (k == "upg_row2" && v.Length == 6) p.UpgRow2 = v.ToUpperInvariant();
                else if (k == "temple_priest_key" && v.Length > 0) p.TemplePriestKey = char.ToUpperInvariant(v[0]);
                else if (k.StartsWith("k_") && v.Length > 0) p.Keys[k.Substring(2)] = char.ToUpperInvariant(v[0]);
            }
            return p;
        }

        // Xuất ra file aoe_hotkey.ini chuẩn cho dsound.dll nạp ngay lập tức
        public void ExportToGameIni(string gameDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("; Được tạo bởi AoE Hotkey Config — Profile: " + Name);
            sb.AppendLine("profile=" + Name);
            sb.AppendLine("custom_hotkeys=" + (ReadOnly ? 0 : 1));
            sb.AppendLine("grid_mode=" + (GridMode ? 1 : 0));
            sb.AppendLine("upg_grid=" + (UpgGrid ? 1 : 0));
            sb.AppendLine("idle_hotkeys=" + (IdleHotkeys ? 1 : 0));
            sb.AppendLine("rally_points=" + (RallyPoints ? 1 : 0));
            sb.AppendLine("fix_rclick=" + (FixRClick ? 1 : 0));
            sb.AppendLine("flag_duration_ms=" + FlagDurationMs);
            sb.AppendLine("upg_row1=" + UpgRow1);
            sb.AppendLine("upg_row2=" + UpgRow2);
            sb.AppendLine("temple_priest_key=" + TemplePriestKey);

            if (!ReadOnly) {
                sb.AppendLine("; --- Xin quân / Lính ---");
                foreach (var d in Catalog.Units) {
                    char c = GetKey(d);
                    if (c == d.DefaultKey && !GridMode) continue;
                    foreach (var mid in d.MasterIds) sb.AppendLine("unit_" + mid + "=" + c);
                    foreach (var sid in d.StringIds) sb.AppendLine("str_" + sid + "=" + c);
                }
                sb.AppendLine("; --- Xây nhà ---");
                foreach (var d in Catalog.Buildings) {
                    char c = GetKey(d);
                    if (c == d.DefaultKey && !GridMode) continue;
                    foreach (var mid in d.MasterIds) sb.AppendLine("bldg_" + mid + "=" + c);
                    foreach (var sid in d.StringIds) sb.AppendLine("str_" + sid + "=" + c);
                }
            }
            File.WriteAllText(Path.Combine(gameDir, "aoe_hotkey.ini"), sb.ToString(), new UTF8Encoding(false));
        }
    }

    // ---------------------------------------------------------------- Nút bắt phím (Key Capture)
    class KeyButton : Button
    {
        public HotkeyDef Def;
        public int GridSlot = -1;
        public bool Capturing;
        public event Action<KeyButton, char> KeyCaptured;

        public KeyButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 1;
            Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            Size = new Size(76, 30);
        }

        public void SetKey(char c, bool conflict, bool readOnly)
        {
            Capturing = false;
            Text = c.ToString();
            Enabled = !readOnly;
            BackColor = readOnly ? Color.FromArgb(46, 48, 54)
                      : conflict ? Color.FromArgb(130, 52, 42)
                                 : Color.FromArgb(56, 60, 68);
            ForeColor = readOnly ? Color.FromArgb(150, 154, 162) : Color.White;
            FlatAppearance.BorderColor = conflict ? Color.FromArgb(240, 180, 41) : Color.FromArgb(80, 84, 94);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Capturing = true;
            Text = "Nhấn phím...";
            BackColor = Color.FromArgb(0, 110, 190);
            FlatAppearance.BorderColor = Color.FromArgb(76, 194, 255);
            Focus();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (Capturing) { Capturing = false; if (KeyCaptured != null) KeyCaptured(this, '\0'); }
        }

        protected override bool IsInputKey(Keys keyData) { return Capturing || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!Capturing) { base.OnKeyDown(e); return; }
            e.SuppressKeyPress = true;
            e.Handled = true;
            if (e.KeyCode == Keys.Escape) {
                Capturing = false;
                if (KeyCaptured != null) KeyCaptured(this, '\0');
                return;
            }
            char c = '\0';
            if (e.KeyCode >= Keys.A && e.KeyCode <= Keys.Z) c = (char)('A' + (e.KeyCode - Keys.A));
            else if (e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9) c = (char)('0' + (e.KeyCode - Keys.D0));
            if (c != '\0') {
                Capturing = false;
                if (KeyCaptured != null) KeyCaptured(this, c);
            }
        }
    }

    // ---------------------------------------------------------------- Cửa sổ chính
    class MainForm : Form
    {
        static readonly Color BgDark = Color.FromArgb(30, 31, 34);
        static readonly Color CardDark = Color.FromArgb(43, 45, 49);
        static readonly Color CtrlDark = Color.FromArgb(56, 58, 64);
        static readonly Color TextLight = Color.FromArgb(242, 243, 245);
        static readonly Color TextMuted = Color.FromArgb(168, 173, 182);
        static readonly Color Accent = Color.FromArgb(76, 194, 255);
        static readonly Color WarnCol = Color.FromArgb(240, 180, 41);
        static readonly Color OkCol = Color.FromArgb(87, 242, 135);

        readonly string appRoot, profilesDir;
        readonly List<HotkeyProfile> profiles = new List<HotkeyProfile>();
        HotkeyProfile current;
        bool loadingUi;

        ComboBox cbProfile;
        Label lblLockBadge, lblStatus, lblConflictSummary;
        Button btnSaveProf, btnCloneProf, btnDelProf, btnApply;
        TabControl tabs;
        readonly List<KeyButton> unitBtns = new List<KeyButton>();
        readonly List<KeyButton> bldgBtns = new List<KeyButton>();
        readonly KeyButton[] gridBtns = new KeyButton[12];
        KeyButton btnTemplePriest;
        CheckBox chkGridMode, chkUpgGrid, chkIdle, chkRally, chkFixRClick;
        NumericUpDown numFlagMs;
        TextBox txtGameDir;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        public MainForm()
        {
            appRoot = FindRepoRoot();
            profilesDir = Path.Combine(appRoot, "profiles");
            Directory.CreateDirectory(profilesDir);

            Text = "AoE Hotkey Config — Tùy chỉnh phím tắt & Profile (No-Cheat QoL)";
            Size = new Size(980, 680);
            MinimumSize = new Size(880, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 9.5f);

            HandleCreated += delegate {
                try { int dark = 1; DwmSetWindowAttribute(Handle, 20, ref dark, 4); } catch { }
            };

            LoadProfiles();
            BuildUi();
            SelectProfile(profiles.Count > 1 ? 1 : 0);
        }

        static string FindRepoRoot()
        {
            string d = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            if (Path.GetFileName(d).Equals("build", StringComparison.OrdinalIgnoreCase))
                return Path.GetDirectoryName(d);
            return d;
        }

        static string SafeFileName(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString().Trim('_');
        }

        void LoadProfiles()
        {
            profiles.Clear();
            // 1. Profile Mặc định (luôn khóa, không cho sửa/xóa)
            profiles.Add(HotkeyProfile.CreateDefault());

            // 2. Nạp các profile đã lưu trong thư mục profiles\
            string qwertyPath = Path.Combine(profilesDir, "qwerty.ini");
            if (!File.Exists(qwertyPath)) {
                HotkeyProfile.CreateQwerty().SaveProfileFile(qwertyPath);
            }
            string classicPath = Path.Combine(profilesDir, "co_ban_camel_slinger_A.ini");
            if (!File.Exists(classicPath)) {
                HotkeyProfile.CreateClassicPlus().SaveProfileFile(classicPath);
            }

            foreach (var f in Directory.GetFiles(profilesDir, "*.ini").OrderBy(x => x)) {
                try { profiles.Add(HotkeyProfile.LoadProfileFile(f)); } catch { }
            }
        }

        string ProfilePath(HotkeyProfile p)
        {
            if (p.Name.StartsWith("QWERTY")) return Path.Combine(profilesDir, "qwerty.ini");
            if (p.Name.StartsWith("Cơ bản")) return Path.Combine(profilesDir, "co_ban_camel_slinger_A.ini");
            return Path.Combine(profilesDir, SafeFileName(p.Name) + ".ini");
        }

        Button MakeBtn(string text, bool primary, int w = 120)
        {
            var b = new Button {
                Text = text, Size = new Size(w, 32), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                BackColor = primary ? Color.FromArgb(0, 120, 212) : CtrlDark,
                ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9.5f)
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(80, 84, 94);
            return b;
        }

        void BuildUi()
        {
            // ---------- Thanh Profile trên cùng
            var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = CardDark, Padding = new Padding(16, 12, 16, 12) };
            var lblP = new Label { Text = "Profile:", AutoSize = true, Location = new Point(16, 20), ForeColor = TextMuted, Font = new Font("Segoe UI Semibold", 10f) };
            cbProfile = new ComboBox {
                Location = new Point(78, 16), Width = 250, DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = CtrlDark, ForeColor = TextLight, FlatStyle = FlatStyle.Flat
            };
            cbProfile.SelectedIndexChanged += delegate { if (!loadingUi && cbProfile.SelectedIndex >= 0) SelectProfile(cbProfile.SelectedIndex); };

            lblLockBadge = new Label {
                Text = "🔒 Mặc định (Chỉ đọc)", AutoSize = true, Location = new Point(338, 20),
                ForeColor = WarnCol, Font = new Font("Segoe UI Semibold", 9f), Visible = false
            };

            btnApply = MakeBtn("Áp dụng vào Game", true, 150);
            btnApply.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnApply.Location = new Point(top.Width - 166, 15);
            btnApply.Click += delegate { ApplyToGame(); };

            btnSaveProf = MakeBtn("Lưu Profile", false, 100);
            btnSaveProf.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSaveProf.Location = new Point(top.Width - 274, 15);
            btnSaveProf.Click += delegate { SaveCurrentProfile(); };

            btnCloneProf = MakeBtn("Tạo mới / Nhân bản", false, 145);
            btnCloneProf.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCloneProf.Location = new Point(top.Width - 427, 15);
            btnCloneProf.Click += delegate { CloneProfileDialog(); };

            btnDelProf = MakeBtn("Xóa", false, 64);
            btnDelProf.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDelProf.Location = new Point(top.Width - 499, 15);
            btnDelProf.Click += delegate { DeleteCurrentProfile(); };

            top.Controls.AddRange(new Control[] { lblP, cbProfile, lblLockBadge, btnDelProf, btnCloneProf, btnSaveProf, btnApply });
            Controls.Add(top);

            // ---------- Thanh trạng thái dưới cùng
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = CardDark };
            lblStatus = new Label { Text = "Sẵn sàng. Chọn profile và bấm \"Áp dụng vào Game\" để cập nhật (không cần tắt game).", Location = new Point(16, 9), AutoSize = true, ForeColor = TextMuted };
            lblConflictSummary = new Label { Text = "", Dock = DockStyle.Right, Width = 320, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 16, 0), ForeColor = WarnCol, Font = new Font("Segoe UI Semibold", 9f) };
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(lblConflictSummary);
            Controls.Add(bottom);

            // ---------- Tabs chính
            tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
            tabs.TabPages.Add(BuildUnitsTab());
            tabs.TabPages.Add(BuildBuildingsTab());
            tabs.TabPages.Add(BuildUpgradesTab());
            tabs.TabPages.Add(BuildSettingsTab());
            Controls.Add(tabs);
            tabs.BringToFront();

            RefreshProfileList();
        }

        TabPage BuildListTab(string title, HotkeyDef[] defs, List<KeyButton> bucket, string hint)
        {
            var tp = new TabPage(title) { BackColor = BgDark, ForeColor = TextLight };
            var hdr = new Label {
                Text = hint, Dock = DockStyle.Top, Height = 34, Padding = new Padding(14, 8, 14, 0),
                ForeColor = TextMuted, BackColor = BgDark
            };
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgDark, Padding = new Padding(12) };
            int y = 8;
            string lastGroup = null;
            foreach (var def in defs) {
                if (def.Group != lastGroup) {
                    lastGroup = def.Group;
                    scroll.Controls.Add(new Label {
                        Text = "▸ " + def.Group, Location = new Point(12, y + 6), AutoSize = true,
                        ForeColor = Accent, Font = new Font("Segoe UI Semibold", 10f)
                    });
                    y += 32;
                }
                var row = new Panel { Location = new Point(12, y), Size = new Size(880, 38), BackColor = CardDark, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                row.Controls.Add(new Label { Text = def.Label, Location = new Point(14, 9), Width = 460, ForeColor = TextLight });
                row.Controls.Add(new Label { Text = "Mặc định: " + def.DefaultKey, Location = new Point(490, 9), Width = 120, ForeColor = TextMuted });
                row.Controls.Add(new Label { Text = "QWERTY: " + def.QwertyKey, Location = new Point(620, 9), Width = 110, ForeColor = TextMuted });
                var btn = new KeyButton { Def = def, Location = new Point(770, 4), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                btn.KeyCaptured += OnUnitOrBldgKeyCaptured;
                row.Controls.Add(btn);
                bucket.Add(btn);
                scroll.Controls.Add(row);
                y += 42;
            }
            tp.Controls.Add(scroll);
            tp.Controls.Add(hdr);
            return tp;
        }

        TabPage BuildUnitsTab()
        {
            return BuildListTab("Xin quân / Lính", Catalog.Units, unitBtns,
                "Bấm vào ô phím bên phải rồi nhấn phím mới (A–Z, 0–9) để gán. Các phím trùng nhau trong cùng 1 nhà sẽ được tô vàng cảnh báo.");
        }

        TabPage BuildBuildingsTab()
        {
            return BuildListTab("Xây nhà", Catalog.Buildings, bldgBtns,
                "Tùy chỉnh phím xây nhà (sau khi bấm B). Profile Mặc định bị khóa; hãy chọn QWERTY hoặc Tạo mới để tùy chỉnh.");
        }

        TabPage BuildUpgradesTab()
        {
            var tp = new TabPage("Nâng cấp (QWERTY / ASDFG)") { BackColor = BgDark, ForeColor = TextLight, Padding = new Padding(18) };
            int y = 14;
            tp.Controls.Add(new Label {
                Text = "Lưới phím tắt cho Nâng cấp (tương ứng 2 hàng × 6 ô nút lệnh dưới đáy màn hình game):",
                Location = new Point(18, y), AutoSize = true, ForeColor = TextLight, Font = new Font("Segoe UI Semibold", 10.5f)
            });
            y += 32;

            var gridCard = new Panel { Location = new Point(18, y), Size = new Size(680, 140), BackColor = CardDark };
            gridCard.Controls.Add(new Label { Text = "Hàng 1 (Ô 1–6):", Location = new Point(16, 26), AutoSize = true, ForeColor = TextMuted });
            gridCard.Controls.Add(new Label { Text = "Hàng 2 (Ô 7–12):", Location = new Point(16, 82), AutoSize = true, ForeColor = TextMuted });
            for (int i = 0; i < 12; i++) {
                int row = i / 6, col = i % 6;
                var kb = new KeyButton { GridSlot = i, Location = new Point(140 + col * 86, 16 + row * 56), Size = new Size(74, 42) };
                kb.KeyCaptured += OnGridKeyCaptured;
                gridBtns[i] = kb;
                gridCard.Controls.Add(kb);
            }
            tp.Controls.Add(gridCard);
            y += 158;

            var templeCard = new Panel { Location = new Point(18, y), Size = new Size(680, 66), BackColor = CardDark };
            templeCard.Controls.Add(new Label {
                Text = "Quy tắc riêng Nhà Phù thủy (Temple):",
                Location = new Point(16, 10), AutoSize = true, ForeColor = Accent, Font = new Font("Segoe UI Semibold", 10f)
            });
            templeCard.Controls.Add(new Label {
                Text = "Phím này ưu tiên Xin Phù thủy (mặc định Q); các nâng cấp của Nhà Phù thủy tự động dùng các ô còn lại để tránh xung đột.",
                Location = new Point(16, 34), Width = 540, ForeColor = TextMuted
            });
            btnTemplePriest = new KeyButton { Location = new Point(584, 18), Size = new Size(76, 32) };
            btnTemplePriest.KeyCaptured += (b, c) => {
                if (current.ReadOnly) return;
                if (c != '\0') { current.TemplePriestKey = c; current.Keys["u_priest"] = c; }
                RefreshAllViews();
            };
            templeCard.Controls.Add(btnTemplePriest);
            tp.Controls.Add(templeCard);
            y += 82;

            chkUpgGrid = new CheckBox {
                Text = "Bật phím tắt Nâng cấp theo lưới QWERTY / ASDFG ở trên",
                Location = new Point(18, y), AutoSize = true, ForeColor = TextLight
            };
            chkUpgGrid.CheckedChanged += delegate { if (!loadingUi && !current.ReadOnly) { current.UpgGrid = chkUpgGrid.Checked; } };
            tp.Controls.Add(chkUpgGrid);
            y += 30;

            chkGridMode = new CheckBox {
                Text = "Bật chế độ Profile QWERTY (tự động gán phím Xin quân / Xây nhà / Nâng cấp theo vị trí ô trên màn hình; các phím bạn custom riêng ở 2 tab trước sẽ ưu tiên dùng để xử lý conflict)",
                Location = new Point(18, y), Size = new Size(880, 44), ForeColor = TextLight
            };
            chkGridMode.CheckedChanged += delegate { if (!loadingUi && !current.ReadOnly) { current.GridMode = chkGridMode.Checked; } };
            tp.Controls.Add(chkGridMode);

            return tp;
        }

        TabPage BuildSettingsTab()
        {
            var tp = new TabPage("Cải tiến & Cài đặt") { BackColor = BgDark, ForeColor = TextLight, Padding = new Padding(18) };
            int y = 16;

            var dirCard = new Panel { Location = new Point(18, y), Size = new Size(880, 86), BackColor = CardDark, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            dirCard.Controls.Add(new Label { Text = "Thư mục game AoE HD (chứa empires.exe hoặc EMPIRESX.EXE):", Location = new Point(16, 12), AutoSize = true, ForeColor = TextLight, Font = new Font("Segoe UI Semibold", 9.5f) });
            txtGameDir = new TextBox {
                Location = new Point(16, 40), Width = 620, BackColor = CtrlDark, ForeColor = TextLight,
                BorderStyle = BorderStyle.FixedSingle, Text = DetectGameDir(), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var btnBrowse = MakeBtn("Chọn thư mục...", false, 125);
            btnBrowse.Location = new Point(646, 36); btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.Click += delegate {
                using (var dlg = new FolderBrowserDialog { SelectedPath = txtGameDir.Text }) {
                    if (dlg.ShowDialog(this) == DialogResult.OK) txtGameDir.Text = dlg.SelectedPath;
                }
            };
            var btnOpenDir = MakeBtn("Mở", false, 84);
            btnOpenDir.Location = new Point(780, 36); btnOpenDir.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnOpenDir.Click += delegate { if (Directory.Exists(txtGameDir.Text)) Process.Start("explorer.exe", "\"" + txtGameDir.Text + "\""); };
            dirCard.Controls.AddRange(new Control[] { txtGameDir, btnBrowse, btnOpenDir });
            tp.Controls.Add(dirCard);
            y += 102;

            var qolCard = new Panel { Location = new Point(18, y), Size = new Size(880, 178), BackColor = CardDark, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            qolCard.Controls.Add(new Label { Text = "Các tính năng cải tiến trải nghiệm (QoL — Không cheat):", Location = new Point(16, 12), AutoSize = true, ForeColor = Accent, Font = new Font("Segoe UI Semibold", 10f) });

            chkIdle = new CheckBox { Text = "Tìm dân / quân đứng chơi ('.' dân rảnh, 'Shift + .' chọn toàn bộ dân rảnh tối đa 25, ',' quân rảnh)", Location = new Point(18, 42), AutoSize = true, ForeColor = TextLight };
            chkRally = new CheckBox { Text = "Cắm cờ tập kết (Rally Point) kiểu AoE2 cho Nhà chính & Nhà quân (hiện cờ dò đường khi chuột phải)", Location = new Point(18, 72), AutoSize = true, ForeColor = TextLight };
            chkFixRClick = new CheckBox { Text = "Sửa lỗi mất click chuột phải khi click nhanh hoặc vừa rê chuột vừa click", Location = new Point(18, 102), AutoSize = true, ForeColor = TextLight };

            var lblFlag = new Label { Text = "Thời gian hiển thị cờ tập kết (ms):", Location = new Point(18, 136), AutoSize = true, ForeColor = TextMuted };
            numFlagMs = new NumericUpDown { Location = new Point(230, 133), Width = 90, Minimum = 250, Maximum = 10000, Increment = 250, Value = 2000, BackColor = CtrlDark, ForeColor = TextLight };

            chkIdle.CheckedChanged += delegate { if (!loadingUi && !current.ReadOnly) current.IdleHotkeys = chkIdle.Checked; };
            chkRally.CheckedChanged += delegate { if (!loadingUi && !current.ReadOnly) current.RallyPoints = chkRally.Checked; };
            chkFixRClick.CheckedChanged += delegate { if (!loadingUi && !current.ReadOnly) current.FixRClick = chkFixRClick.Checked; };
            numFlagMs.ValueChanged += delegate { if (!loadingUi && !current.ReadOnly) current.FlagDurationMs = (int)numFlagMs.Value; };

            qolCard.Controls.AddRange(new Control[] { chkIdle, chkRally, chkFixRClick, lblFlag, numFlagMs });
            tp.Controls.Add(qolCard);
            y += 196;

            var btnInstall = MakeBtn("Cài Mod (dsound.dll) vào Game", true, 230);
            btnInstall.Location = new Point(18, y);
            btnInstall.Click += delegate { InstallMod(false); };

            var btnUninstall = MakeBtn("Gỡ Mod khỏi Game", false, 160);
            btnUninstall.Location = new Point(260, y);
            btnUninstall.Click += delegate { InstallMod(true); };

            var btnLog = MakeBtn("Xem log mod", false, 120);
            btnLog.Location = new Point(432, y);
            btnLog.Click += delegate {
                string f = Path.Combine(txtGameDir.Text.Trim(), "aoe_hotkey.log");
                if (File.Exists(f)) Process.Start("notepad.exe", "\"" + f + "\"");
                else SetStatus("Chưa có file aoe_hotkey.log (sẽ tự tạo sau khi mở game).", WarnCol);
            };

            tp.Controls.AddRange(new Control[] { btnInstall, btnUninstall, btnLog });
            return tp;
        }

        string DetectGameDir()
        {
            string[] cands = {
                Path.Combine(Path.GetDirectoryName(appRoot) ?? "", "game_files"),
                @"D:\repos\AOE\game_files",
                @"C:\Program Files\XArena\Game\AoE-HD",
                @"C:\Program Files (x86)\XArena\Game\AoE-HD"
            };
            foreach (var c in cands)
                if (Directory.Exists(c) && (File.Exists(Path.Combine(c, "empires.exe")) || File.Exists(Path.Combine(c, "EMPIRESX.EXE"))))
                    return c;
            return "";
        }

        void RefreshProfileList()
        {
            loadingUi = true;
            cbProfile.Items.Clear();
            foreach (var p in profiles) cbProfile.Items.Add(p.Name);
            loadingUi = false;
        }

        void SelectProfile(int index)
        {
            if (index < 0 || index >= profiles.Count) return;
            current = profiles[index];
            loadingUi = true;
            cbProfile.SelectedIndex = index;
            lblLockBadge.Visible = current.ReadOnly;
            btnSaveProf.Enabled = !current.ReadOnly;
            btnDelProf.Enabled = !current.ReadOnly && !current.Name.StartsWith("QWERTY");

            chkGridMode.Checked = current.GridMode; chkGridMode.Enabled = !current.ReadOnly;
            chkUpgGrid.Checked = current.UpgGrid; chkUpgGrid.Enabled = !current.ReadOnly;
            chkIdle.Checked = current.IdleHotkeys; chkIdle.Enabled = !current.ReadOnly;
            chkRally.Checked = current.RallyPoints; chkRally.Enabled = !current.ReadOnly;
            chkFixRClick.Checked = current.FixRClick; chkFixRClick.Enabled = !current.ReadOnly;
            numFlagMs.Value = Math.Max(250, Math.Min(10000, current.FlagDurationMs)); numFlagMs.Enabled = !current.ReadOnly;
            loadingUi = false;

            RefreshAllViews();
        }

        void OnUnitOrBldgKeyCaptured(KeyButton btn, char c)
        {
            if (current.ReadOnly) return;
            if (c != '\0') {
                current.Keys[btn.Def.KeyId] = c;
                if (btn.Def.KeyId == "u_priest") current.TemplePriestKey = c;
            }
            RefreshAllViews();
        }

        void OnGridKeyCaptured(KeyButton btn, char c)
        {
            if (current.ReadOnly) return;
            if (c != '\0') {
                if (btn.GridSlot < 6) {
                    var arr = current.UpgRow1.PadRight(6, 'Q').ToCharArray();
                    arr[btn.GridSlot] = c;
                    current.UpgRow1 = new string(arr);
                } else {
                    var arr = current.UpgRow2.PadRight(6, 'A').ToCharArray();
                    arr[btn.GridSlot - 6] = c;
                    current.UpgRow2 = new string(arr);
                }
            }
            RefreshAllViews();
        }

        void RefreshAllViews()
        {
            int conflicts = 0;
            conflicts += RefreshBucket(unitBtns, Catalog.Units);
            conflicts += RefreshBucket(bldgBtns, Catalog.Buildings);

            string r1 = current.UpgRow1.PadRight(6, ' ');
            string r2 = current.UpgRow2.PadRight(6, ' ');
            var seenGrid = new HashSet<char>();
            var dupGrid = new HashSet<char>();
            foreach (char c in (r1 + r2)) { if (!seenGrid.Add(c)) dupGrid.Add(c); }
            for (int i = 0; i < 12; i++) {
                char ch = i < 6 ? r1[i] : r2[i - 6];
                gridBtns[i].SetKey(ch, dupGrid.Contains(ch), current.ReadOnly);
            }
            btnTemplePriest.SetKey(current.TemplePriestKey, false, current.ReadOnly);

            lblConflictSummary.Text = conflicts > 0
                ? string.Format("⚠ Phát hiện {0} phím bị trùng trong cùng nhóm!", conflicts)
                : "✓ Không có xung đột phím";
            lblConflictSummary.ForeColor = conflicts > 0 ? WarnCol : OkCol;
        }

        int RefreshBucket(List<KeyButton> btns, HotkeyDef[] defs)
        {
            var counts = new Dictionary<string, int>();
            foreach (var d in defs) {
                string gk = d.Group + "|" + current.GetKey(d);
                counts[gk] = counts.ContainsKey(gk) ? counts[gk] + 1 : 1;
            }
            int dupCount = 0;
            foreach (var b in btns) {
                char k = current.GetKey(b.Def);
                bool conf = counts[b.Def.Group + "|" + k] > 1;
                if (conf) dupCount++;
                b.SetKey(k, conf, current.ReadOnly);
            }
            return dupCount;
        }

        void SaveCurrentProfile()
        {
            if (current.ReadOnly) {
                SetStatus("Profile Mặc định được khóa. Hãy bấm \"Tạo mới / Nhân bản\" để tạo profile riêng.", WarnCol);
                return;
            }
            current.SaveProfileFile(ProfilePath(current));
            SetStatus("Đã lưu profile \"" + current.Name + "\".", OkCol);
        }

        void CloneProfileDialog()
        {
            using (var dlg = new Form {
                Text = "Tạo profile mới", Size = new Size(380, 150), StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                BackColor = BgDark, ForeColor = TextLight
            }) {
                var lbl = new Label { Text = "Tên profile mới (nhân bản từ \"" + current.Name + "\"):", Location = new Point(16, 14), AutoSize = true };
                var txt = new TextBox { Location = new Point(16, 40), Width = 330, BackColor = CtrlDark, ForeColor = TextLight, Text = current.ReadOnly ? "Custom 1" : current.Name + " Copy" };
                var ok = MakeBtn("Tạo", true, 90); ok.Location = new Point(160, 74); ok.DialogResult = DialogResult.OK;
                var cancel = MakeBtn("Hủy", false, 90); cancel.Location = new Point(256, 74); cancel.DialogResult = DialogResult.Cancel;
                dlg.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string name = txt.Text.Trim();
                if (string.IsNullOrEmpty(name)) return;
                if (profiles.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) {
                    SetStatus("Tên profile đã tồn tại!", WarnCol);
                    return;
                }
                var np = current.Clone(name);
                np.SaveProfileFile(ProfilePath(np));
                profiles.Add(np);
                RefreshProfileList();
                SelectProfile(profiles.Count - 1);
                SetStatus("Đã tạo profile \"" + name + "\".", OkCol);
            }
        }

        void DeleteCurrentProfile()
        {
            if (current.ReadOnly || current.Name.StartsWith("QWERTY")) return;
            if (MessageBox.Show(this, "Xóa profile \"" + current.Name + "\"?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try { File.Delete(ProfilePath(current)); } catch { }
            profiles.Remove(current);
            RefreshProfileList();
            SelectProfile(0);
            SetStatus("Đã xóa profile.", TextMuted);
        }

        void ApplyToGame()
        {
            string dir = txtGameDir.Text.Trim();
            if (!Directory.Exists(dir) || (!File.Exists(Path.Combine(dir, "empires.exe")) && !File.Exists(Path.Combine(dir, "EMPIRESX.EXE")))) {
                tabs.SelectedIndex = 3;
                SetStatus("Chưa chọn đúng thư mục game! Hãy chọn ở tab Cải tiến & Cài đặt.", WarnCol);
                return;
            }
            if (!current.ReadOnly) current.SaveProfileFile(ProfilePath(current));
            current.ExportToGameIni(dir);
            SetStatus("Đã áp dụng profile \"" + current.Name + "\" vào " + dir + "\\aoe_hotkey.ini (game đang mở sẽ tự cập nhật sau ~1.5s).", OkCol);
        }

        void InstallMod(bool uninstall)
        {
            string dir = txtGameDir.Text.Trim();
            if (!Directory.Exists(dir)) { SetStatus("Thư mục game không tồn tại!", WarnCol); return; }
            string script = Path.Combine(appRoot, "scripts", "install.ps1");
            string args = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -GameDir \"" + dir + "\"" + (uninstall ? " -Uninstall" : "");
            try {
                var p = Process.Start(new ProcessStartInfo("powershell.exe", args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true });
                string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode == 0) {
                    if (!uninstall) current.ExportToGameIni(dir);
                    SetStatus(uninstall ? "Đã gỡ AoE Hotkey Mod khỏi thư mục game." : "Đã cài dsound.dll và áp dụng profile vào thư mục game!", OkCol);
                } else {
                    SetStatus("Lỗi: " + o.Trim().Split('\n')[0], WarnCol);
                }
            } catch (Exception ex) {
                SetStatus("Lỗi: " + ex.Message, WarnCol);
            }
        }

        void SetStatus(string msg, Color c) { lblStatus.Text = msg; lblStatus.ForeColor = c; }
    }
}
