using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RavenStudio.AvatarTextures
{
    public sealed class AvatarTextureWindow : EditorWindow
    {
        private const string Label = "Avatar Texture Analyzer";
        private const string LangKey = "RavenStudio.ATA.English";
        [SerializeField] private GameObject root;
        [SerializeField] private bool includeInactive = true;
        private bool en;
        private string query = "", error = "";
        private int capIndex = 1, filter, sort, expanded = -1;
        private Vector2 scroll;
        private TextureReport report;
        private Dictionary<int, Texture2D> images;
        private List<TextureRecord> visible = new List<TextureRecord>();
        private long projected;
        private int reviewCount, sharedCount, projectable;
        private int Cap => TextureReport.Caps[capIndex];
        private string T(string ja, string english) => en ? english : ja;
        private static Color Accent => EditorGUIUtility.isProSkin ?
            new Color(.44f,.88f,.81f) : new Color(.02f,.39f,.35f);
        private static Color Muted => EditorGUIUtility.isProSkin ?
            new Color(.74f,.78f,.84f) : new Color(.24f,.28f,.34f);
        private static Color Tint => new Color(.27f,.65f,.62f, EditorGUIUtility.isProSkin ? .13f : .18f);

        [MenuItem("RavenStudio/Avatar Texture Analyzer")]
        public static void Open()
        {
            var win = GetWindow<AvatarTextureWindow>();
            if (!win.root && Selection.activeGameObject) win.SetRoot(Selection.activeGameObject);
            win.Show();
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            titleContent = new GUIContent(Label);
            minSize = new Vector2(610, 440);
            en = EditorPrefs.GetBool(LangKey, Application.systemLanguage != SystemLanguage.Japanese);
        }

        private void SetRoot(GameObject value)
        {
            root = value;
            report = null;
            images = null;
            visible.Clear();
            error = query = "";
            filter = 0;
            expanded = -1;
            scroll = Vector2.zero;
        }

        private void Analyze()
        {
            error = "";
            try
            {
                report = TextureScan.Run(root, includeInactive, out images);
                sharedCount = report.Rows.Values.Count(r => r.Shared);
                reviewCount = report.Rows.Values.Count(r => r.Review);
                expanded = -1;
                Refresh();
            }
            catch (Exception ex)
            {
                SetRoot(root);
                error = ex.Message;
            }
        }

        private void Refresh()
        {
            if (report == null) return;
            scroll = Vector2.zero;
            var all = report.Rows.Values;
            projected = all.Sum(r => r.Saving(Cap));
            projectable = all.Count(r => r.Savings.ContainsKey(Cap));
            string term = query.Trim();
            var matches = all.Where(r => r.Matches(term) &&
                (filter == 0 || (filter == 1 && r.Shared) || (filter == 2 && r.Review) ||
                 (filter == 3 && r.Saving(Cap) > 0) || (filter == 4 && r.Readable)));
            var ordered = sort == 1 ? matches.OrderByDescending(r => r.Saving(Cap)) :
                          sort == 2 ? matches.OrderByDescending(r => r.Uses.Count) :
                          sort == 3 ? matches.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase) :
                                      matches.OrderByDescending(r => r.Bytes);
            visible = ordered.ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.Id).ToList();
        }

        private static void Text(Rect rect, string value, int size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft, string tooltip = null)
        {
            var style = new GUIStyle(EditorStyles.label) { fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = align,
                clipping = TextClipping.Clip, wordWrap = false, richText = false };
            style.normal.textColor = color;
            GUI.Label(rect, new GUIContent(value, tooltip ?? value), style);
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove) Repaint();
            if (!root && report != null) SetRoot(null);
            var head = EditorGUILayout.GetControlRect(false, 46);
            EditorGUI.DrawRect(new Rect(head.x, head.y + 7, 3, 32), Accent);
            Text(new Rect(head.x + 11, head.y + 2, 240, 16), "RAVENSTUDIO    /    0.1.0", 10, Accent, true);
            Text(new Rect(head.x + 10, head.y + 16, 330, 26), Label, 16, EditorStyles.label.normal.textColor, true);
            Text(new Rect(head.xMax - 236, head.y + 10, 158, 24), T("読み取り専用", "READ ONLY"), 11, Muted,
                false, TextAnchor.MiddleRight);
            if (GUI.Button(new Rect(head.xMax - 66, head.y + 12, 60, 21), en ? "日本語" : "English"))
            {
                en = !en;
                EditorPrefs.SetBool(LangKey, en);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                var pick = (GameObject)EditorGUILayout.ObjectField(root, typeof(GameObject), true);
                if (pick != root) SetRoot(pick);
                using (new EditorGUI.DisabledScope(!Selection.activeGameObject))
                    if (GUILayout.Button(T("選択を使用", "Use selection"), GUILayout.Width(102)))
                        SetRoot(Selection.activeGameObject);
                bool incl = GUILayout.Toggle(includeInactive, T("非アクティブも含む", "Include inactive"), GUILayout.Width(139));
                if (incl != includeInactive) { includeInactive = incl; SetRoot(root); }
                using (new EditorGUI.DisabledScope(!root))
                {
                    Color bg = GUI.backgroundColor;
                    GUI.backgroundColor = new Color(.48f, .96f, .84f);
                    if (GUILayout.Button(report == null ? T("解析", "Scan") : T("再解析", "Rescan"),
                        GUILayout.Width(90))) Analyze();
                    GUI.backgroundColor = bg;
                }
            }

            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (report == null)
            {
                GUILayout.Space(18);
                EditorGUILayout.HelpBox(T("Hierarchy からアバターのルートを上の欄にドラッグして「解析」を押します。Prefab も指定できます。",
                    "Drag the avatar root from the Hierarchy or a prefab into the field above, then select Scan."), MessageType.Info);
                GUILayout.Space(8);
                EditorGUILayout.LabelField(T("調べられること", "What you can inspect"), EditorStyles.boldLabel);
                EditorGUILayout.LabelField(T("・同じ画像を使っている衣装、マテリアル、シェーダーのプロパティ",
                    "• Where each image is referenced by renderers, materials and shader properties"));
                EditorGUILayout.LabelField(T("・全ミップレベルの推定容量と、解像度を下げた場合の削減目安",
                    "• Estimated full mip footprint and potential savings from a lower resolution"));
                EditorGUILayout.LabelField(T("・解像度が大きい画像や Read/Write が有効な画像",
                    "• Large textures and images with Read/Write enabled"));
                return;
            }
            GUILayout.Space(5);
            DrawSummary();
            if (report.Errors > 0 || report.Unknown > 0)
                EditorGUILayout.HelpBox(T("一部を集計できませんでした。推定不能 ", "Partial results. Unknown sizes: ") +
                    report.Unknown + T(" 枚、エラー ", "   Errors: ") + report.Errors + "\n" + report.FirstWarning, MessageType.Warning);
            if (report.Rows.Count == 0)
            {
                EditorGUILayout.HelpBox(T("Texture2D の参照がありません。対象とマテリアル、非アクティブの設定を確認してください。",
                    "No Texture2D references. Check the root, material slots and inactive objects."), MessageType.Info);
                return;
            }
            DrawToolbar();
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                if (visible.Count == 0) EditorGUILayout.LabelField(T("条件に合う画像がありません。", "No matches."));
                foreach (var r in visible)
                {
                    Rect line = EditorGUILayout.GetControlRect(false, 48);
                    if (line.yMax >= scroll.y - 48 && line.y <= scroll.y + position.height)
                        DrawRow(line, r);
                    if (expanded == r.Id) DrawDetails(r);
                }
            }
            EditorGUILayout.HelpBox(T("全体は同じ画像を1回だけ集計。全ミップ使用時の推定値です。変更後は再解析してください。",
                "Totals count each texture once, assuming all mips. Rescan after changes."), MessageType.None);
        }

        private static void Metric(Rect area, string caption, string value, Color ink)
        {
            EditorGUI.DrawRect(area, Tint);
            Text(new Rect(area.x + 9, area.y + 4, area.width - 13, 17), caption, 11, Muted);
            Text(new Rect(area.x + 9, area.y + 20, area.width - 13, 26), value, 16, ink, true);
        }

        private void DrawSummary()
        {
            Rect area = EditorGUILayout.GetControlRect(false, 52);
            float w = (area.width - 12) / 3f;
            var normal = EditorStyles.label.normal.textColor;
            Metric(new Rect(area.x, area.y, w, 52), T("推定容量・全体", "Full footprint"),
                report.Unknown == report.Rows.Count && report.Unknown > 0 ? "—" : TextureBudget.Size(report.Total), normal);
            Metric(new Rect(area.x + w + 6, area.y, w, 52), T("画像数  /  共有  /  要確認", "Unique  /  shared  /  review"),
                report.Rows.Count + "  /  " + sharedCount + "  /  " + reviewCount, normal);
            Metric(new Rect(area.x + 2*w + 12, area.y, w, 52),
                T("長辺 ", "Cap ") + Cap + T("px で削減見込", " px · savings"),
                projectable == 0 ? "—" : TextureBudget.Size(projected), Accent);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"Renderer {report.RendererCount}    Material {report.Materials.Count}    " +
                    T("対象外 ", "Other ") + report.Skipped.Count + T("    空の材質枠 ", "    Empty slots ") +
                    report.EmptySlots, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(T("試算する長辺上限", "Preview cap"), GUILayout.Width(110));
                int next = EditorGUILayout.Popup(capIndex, new[] { "4096 px", "2048 px", "1024 px", "512 px" }, GUILayout.Width(86));
                if (next != capIndex) { capIndex = next; Refresh(); }
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                query = EditorGUILayout.TextField(query, EditorStyles.toolbarSearchField, GUILayout.MinWidth(95));
                filter = EditorGUILayout.Popup(filter, new[] { T("すべて", "All textures"), T("共有のみ", "Shared"),
                    T("要確認", "Review"), T("削減候補", "Potential savings"), "Read/Write" }, EditorStyles.toolbarPopup, GUILayout.Width(123));
                sort = EditorGUILayout.Popup(sort, new[] { T("容量順", "Largest"), T("削減量順", "Most saved"),
                    T("参照数順", "Most references"), T("名前順", "Name") }, EditorStyles.toolbarPopup, GUILayout.Width(123));
                if (EditorGUI.EndChangeCheck()) Refresh();
                GUILayout.Label(visible.Count + " / " + report.Rows.Count, EditorStyles.miniLabel, GUILayout.Width(72));
                using (new EditorGUI.DisabledScope(visible.Count == 0))
                    if (GUILayout.Button(new GUIContent(T("CSVをコピー", "Copy CSV"),
                        T("表示中の行のみ。画像のパスや階層名を含みます。", "Filtered rows only. Includes asset paths and hierarchy names.")),
                        EditorStyles.toolbarButton, GUILayout.Width(100)))
                    {
                        EditorGUIUtility.systemCopyBuffer = TextureReport.Csv(visible, Cap);
                        ShowNotification(new GUIContent(T("表示中の行をコピーしました", "Visible rows copied")));
                    }
            }
        }

        private void DrawRow(Rect line, TextureRecord r)
        {
            bool open = expanded == r.Id;
            bool hover = line.Contains(Event.current.mousePosition);
            if (open || hover) EditorGUI.DrawRect(line, Tint);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                expanded = open ? -1 : r.Id;
                Event.current.Use();
                Repaint();
            }
            float right = line.xMax;
            float start = line.x + 18;
            var normal = EditorStyles.label.normal.textColor;
            Text(new Rect(line.x + 2, line.y + 14, 16, 16), open ? "▼" : "▶", 10, Muted);
            string name = string.IsNullOrEmpty(r.Name) ? T("(名前なし)", "(unnamed)") : r.Name;
            Text(new Rect(start, line.y + 2, line.width - 303, 20), name, 12, normal, true, TextAnchor.MiddleLeft, r.Path);
            Text(new Rect(start, line.y + 21, line.width - 303, 18),
                $"{r.Width} × {r.Height}   ·   {r.Format}", 10, Muted);
            Text(new Rect(right - 280, line.y + 3, 120, 18), T("参照 ", "Refs ") + r.Uses.Count +
                (r.Shared ? T("   共有", "   Shared") : ""), 11, r.Shared ? Accent : Muted);
            Text(new Rect(right - 280, line.y + 21, 132, 18), "Mip " + r.Levels +
                (r.Readable ? "  ·  R/W" : "") + (r.Streaming ? "  ·  Stream" : ""), 10, Muted);
            Text(new Rect(right - 143, line.y + 3, 135, 18), TextureBudget.Size(r.Bytes), 12, normal, true, TextAnchor.MiddleRight);
            Text(new Rect(right - 158, line.y + 21, 150, 18), r.Saving(Cap) > 0 ? "−" + TextureBudget.Size(r.Saving(Cap)) :
                (r.Review ? T("要確認", "Review") : ""), 11, Accent, false, TextAnchor.MiddleRight);
            Rect bar = new Rect(start, line.yMax - 4, line.width - 28, 2);
            EditorGUI.DrawRect(bar, Tint);
            if (report.Total > 0 && r.Bytes > 0)
            {
                bar.width *= (float)r.Bytes / report.Total;
                EditorGUI.DrawRect(bar, Accent);
            }
        }

        private void DrawDetails(TextureRecord r)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(string.IsNullOrEmpty(r.Path) ? T("実行時生成・パスなし", "Runtime or no asset path") : r.Path,
                        EditorStyles.wordWrappedMiniLabel);
                    var texture = images[r.Id];
                    using (new EditorGUI.DisabledScope(!texture))
                        if (GUILayout.Button(T("画像を探す", "Ping texture"), GUILayout.Width(100))) EditorGUIUtility.PingObject(texture);
                }
                if (r.Saving(Cap) > 0)
                    Tip(T($"同じ形式で長辺 {Cap}px 以下なら約 {TextureBudget.Size(r.Bytes-r.Saving(Cap))}。顔・文字・マスクの細部は複製で比較してください。",
                        $"At ≤ {Cap}px in the same format: {TextureBudget.Size(r.Bytes-r.Saving(Cap))}. Compare facial detail, text and masks on a copy."));
                if (r.Bytes >= 8388608 && r.Saving(Cap) <= 0)
                    Tip(T("容量が大きめです。圧縮形式と用途を確認し、長辺の上限を変えて試算できます。",
                        "Large texture. Check the format and its purpose, or preview a lower cap."));
                if (r.Readable) Tip(T("Read/Write が有効。CPU 側で読む処理があるか確認してください。CPU 分は集計外です。",
                    "Read/Write enabled. Check whether scripts need CPU access. The CPU copy is excluded."));
                if (r.Streaming) Tip(T("ストリーミング中の実際の常駐量は変動します。", "Streaming residency can vary."));
                if (r.Shared) Tip(T("共有画像です。変更すると下の参照先すべてに影響します。",
                    "Shared image. Changes may affect every use listed below."));
                EditorGUILayout.LabelField(T("参照先", "References") + $"   ·   Renderer {r.Renderers.Count}   /   Material {r.Materials.Count}",
                    EditorStyles.boldLabel);
                foreach (var use in r.Uses) GUILayout.Label(use.ToString(), EditorStyles.wordWrappedMiniLabel);
            }
        }
        private static void Tip(string value) => GUILayout.Label(value, EditorStyles.wordWrappedLabel);
    }
}
